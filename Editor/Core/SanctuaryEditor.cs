using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Storage;
using Sanctuary.Tracking;
using Sanctuary.Serialization;
using Sanctuary.Editor.Attributes;
using Sanctuary.Editor.Extensions;
#if PERSISTENCE_HAS_UNITASK
using TaskType = Cysharp.Threading.Tasks.UniTask;
using ShardStoreTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.ShardStore>;
using SaveSlotHeaderTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.SaveSlotHeader>;
using SaveSlotInfoListTask = Cysharp.Threading.Tasks.UniTask<System.Collections.Generic.List<Sanctuary.SaveSlotInfo>>;
#else
using TaskType = System.Threading.Tasks.Task;
using ShardStoreTask = System.Threading.Tasks.Task<Sanctuary.ShardStore>;
using SaveSlotHeaderTask = System.Threading.Tasks.Task<Sanctuary.SaveSlotHeader>;
using SaveSlotInfoListTask = System.Threading.Tasks.Task<System.Collections.Generic.List<Sanctuary.SaveSlotInfo>>;
#endif

namespace Sanctuary.Editor.Core
{
    /// <summary>
    /// The Sanctuary Editor Window allows you to inspect and manage save data
    /// </summary>
    /// <remarks>
    /// Shows a window where you can inspect and manage save data.
    /// </remarks>
    public class SanctuaryEditor : EditorWindow
    {
        private const string MenuPath = "Window/Sanctuary/";

        private Dictionary<SaveManagerIdentifier, ShardStoreSource> Registry => SaveableTracking.registry;

        [NonSerialized] private readonly SemaphoreSlim refreshLock = new(1, 1);

        #region Save Management Variables

        // Registered saves
        [NonSerialized] private ShardStore _selectedStore;
        [NonSerialized] private SaveSlotHeader _selectedHeader;
        [NonSerialized] private List<SaveSlotInfo> _slots;
        [NonSerialized] private List<SerializableGuid> _identifiers;

        // Data caches
        [NonSerialized] private readonly Dictionary<string, string> _chunkNames = new();

        #endregion

        #region GUI Variables

        // Reorderable list for the store tracker section
        [NonSerialized] private ReorderableList trackerList, shardsList = null;
        [NonSerialized] private readonly Dictionary<SaveManager, bool> foldouts = new();

        // Search string for filtering locations
        private string searchString = string.Empty;

        // Save slot data
        private Vector2 _slotsScrollPos = Vector2.zero;
        private bool showingSaveSlotOptions;
        private string _selectedSlotId;

        // Current selections
        private string _currentShards;
        private string _currentLocation;
        private int _selectedSectionIndex;

        // Scroll positions for the two main data viewing sections
        private Vector2 _shardsScrollPos;
        private Vector2 _dataScrollPos;

        // Scroll position for the store tracker section
        private Vector2 _storeScrollPos;

        // Section resizing
        private Vector2 minSectionSplit = new(150f, 235f);
        private Vector2 sectionSplit = new(300f, 400f);
        private Rect dataSectionRect;
        private bool resizingSection;

        // Chunk / Location settings
        private bool showNestedLocations = false;

        // Data area resizing
        private Vector2 minDataSplit = new(150f, 150f);
        private Vector2 dataSplit = new(300f, 300f);
        private bool resizingData;

        #endregion

        #region GUI Styles

        private GUIStyle _emptyStateStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _listItemStyle;
        private GUIStyle _toolButtonStyle;
        private GUIStyle _saveSlotStyle, _expandedSaveSlotStyle;
        private GUIStyle _miniButtonStyle;

        #endregion

        #region Pointer Properties

        private bool HorizontalLayout => Screen.width > Screen.height;
        private bool HasSaves => _slots != null && _slots.Count > 0;
        private bool ShowLocation => SanctuaryEditorProcessor.showLocationWhenNamed;
        private bool FilterData => SanctuaryEditorProcessor.filterData;
        private static string DefaultPath => Path.Combine(Application.persistentDataPath, "Save_Data");
        private const string DefaultExtension = ".sav";

        #endregion

        // Tabs for the two main sections
        private static readonly string[] sectionNames = new string[] { 
            "Data Viewer", 
            "Store Tracker", 
            "Configuration" 
        };

        // Toolbar event
        private static event Action OnDrawToolbar = delegate { };

        [MenuItem(MenuPath + "Editor")]
        private static void Open()
        {
            // Get or create the Sanctuary Editor window
            SanctuaryEditor window = GetWindow<SanctuaryEditor>("Sanctuary");

            // Find the icon texture
            Texture icon = EditorGUIUtility.FindTexture("Assets/Plugins/Sanctuary/Editor/EditorResources/SanctuaryWindow.png");

            // Set the window icon
            window.titleContent = new GUIContent("Sanctuary", icon);
        }

        [MenuItem(MenuPath + "Clear Cache")]
        public static void ClearCache() => SaveableTracking.ClearRegistry();

        private void OnEnable()
        {
            // Subscribe to the OnSaveCompleted and OnDeleteCompleted events to refresh the save slots when a save or delete operation is completed
            SaveableTracking.OnSaveCompleted += Refresh;
            SaveableTracking.OnDeleteCompleted += Refresh;

            // Get all methods with the InspectorHeaderToolbarButtonAttribute
            var methods = TypeCache.GetMethodsWithAttribute<SanctuaryToolbarButtonAttribute>();

            // Iterate through the methods and create toolbar buttons
            foreach (var method in methods)
            {
                // Skip non-static methods
                if (!method.IsStatic) continue;

                // Create a delegate for the method
                var action = (Action)Delegate.CreateDelegate(typeof(Action), method);

                // Add the action to the onDrawToolbar event
                OnDrawToolbar += action;
            }

            // Refresh the list of save slots when the window is enabled
            Refresh();
        }

        private void OnDisable()
        {
            // Unsubscribe from the OnSaveCompleted and OnDeleteCompleted events to avoid memory leaks
            SaveableTracking.OnSaveCompleted -= Refresh;
            SaveableTracking.OnDeleteCompleted -= Refresh;

            // Unsubscribe all toolbar button methods
            OnDrawToolbar = delegate { };

            // Clear the data caches
            ClearCache();
        }

        private void OnFocus()
        {
            // Clear styles
            ClearStyles();

            // Repaint the window when it gains focus
            Repaint();
        }

        private async void OnGUI()
        {
            // Ensure styles are initialized
            GetStyles();

            // Start checking for changes in the GUI
            EditorGUI.BeginChangeCheck();

            // Draw the action menu section
            DrawActionMenu();

            // Adjust the layout based on the current mouse position and window rect
            SaveSlotDrawerHelper.CreateSectionSplit(this, HorizontalLayout, position, Event.current.mousePosition, minDataSplit, minSectionSplit, ref sectionSplit, ref resizingSection);

            // Draw the save data section
            DrawSection(_selectedSectionIndex);
        }

        private async void Refresh()
        {
            // Await the semaphore to ensure that only one refresh operation is running at a time
            await refreshLock.WaitAsync();

            // Refresh the list of save slots from the default path (To be implemented: Add support for custom paths)
            try
            {
                // Refresh the list of save slots from the default path
                _slots = await RefreshSlots(DefaultPath);

                // If the currently selected slot is no longer in the refreshed list, clear the selection, otherwise, reload the selected header and shard store for the selected slot
                if (_slots == null || !_slots.Any(s => s.Slot == _selectedSlotId))
                {
                    _selectedSlotId = null;
                    _selectedStore = null;
                    _identifiers = null;
                    _currentShards = null;
                    _currentLocation = null;
                }
                else
                {
                    // Retrieve the save slot information for the currently selected slot to ensure that the displayed information is up-to-date
                    await RetrieveSaveSlotInformation();
                }
            }
            finally
            {
                // Release the semaphore to allow other refresh operations to proceed
                refreshLock.Release();
            }

            // Repaint the window when it gains focus
            Repaint();
        }

        #region Draw Action Menu 

        private void DrawActionMenu()
        {
            // Start the area for the actions section, if using horizontal layout
            SaveSlotDrawerHelper.StartActionArea(HorizontalLayout, position, sectionSplit);

            // Add some space before the save slot selection
            EditorGUILayout.Space(1f);

            // Draw the save slot selection
            DrawSaveSlots(_slots);

            // Push actions to the bottom, if using horizontal layout
            GUILayout.FlexibleSpace();

            // Draw the save slot actions if there are any existing saves
            DrawSaveSlotActions();

            // Draw the dynamic toolbar
            DrawDynamicToolbar();

            // End the area for the actions section
            GUILayout.EndArea();
        }

        private void DrawSaveSlots(List<SaveSlotInfo> slots)
        {
            // Draw a save slot button for the current save slot
            GUILayout.Box("Save Slots", _sectionStyle);

            // Start a scroll view for the save slots if there are more than the minimum save slots
            _slotsScrollPos = GUILayout.BeginScrollView(_slotsScrollPos);

            // Disable GUI if there are no existing saves
            GUI.enabled = HasSaves;

            // If there are no save slots, display a help box indicating that no save slots were found
            if (slots == null || slots.Count == 0)
            {
                // Show the help box indicating no save slots found
                EditorGUILayout.HelpBox("No save slots found. Please create a new save slot or load existing data.", MessageType.Info);
            }
            else
            {
                // Draw the save slots
                foreach (var info in slots)
                {
                    // Draw the save slot button for the current save slot
                    if (_selectedSlotId == info.Slot)
                    {
                        // Draw the save slot button for the current save slot with the selected header
                        DrawSaveSlot(info, _selectedHeader);
                    }
                    else
                    {
                        // Draw the save slot button for the current save slot
                        DrawSaveSlot(info);
                    }

                    // Get the slot ID for the current save slot
                    var slotID = info.Slot;

                    // If this save slot is selected, draw the save slot options
                    if (_selectedSlotId == slotID)
                    {
                        // If the save slot is selected, attempt to retrieve the corresponding SaveManager and ShardStore from the registry
                        if (TryGetSlotInfo(slotID, out var manager, out var store))
                        {
                            // Draw the save slot options for the selected save slot
                            DrawSaveSlotOptions(manager, slotID, store);
                        }
                        else
                        {
                            // Show the help box indicating that the save slot could not be found
                            EditorGUILayout.HelpBox($"'{slotID}' could not be found in the registry.\nPlease register the save manager in the registry.", MessageType.Warning);
                        }
                    }
                }
            }

            // End the scroll view if there are more than the minimum save slots
            GUILayout.EndScrollView();

            // Re-enable GUI
            GUI.enabled = true;
        }

        private async void DrawSaveSlot(SaveSlotInfo info)
        {
            // Combine the info into a string
            string combinedInfo = SaveSlotDrawerHelper.CompileSlotInfo(info.Slot, info.ModifiedUtc, info.TotalBytes, info.KeyCount);

            // Draw the button
            if (GUILayout.Button(combinedInfo, _saveSlotStyle)) await HandleSelection(info);
        }

        private async void DrawSaveSlot(SaveSlotInfo info, SaveSlotHeader header)
        {          
            // Combine the info into a string
            string combinedInfo = SaveSlotDrawerHelper.CompileAllInfo(info.Slot, header.WrittenUtc, info.ModifiedUtc, 0, info.TotalBytes, info.KeyCount, header.FormatVersion);

            // Draw the button
            if (GUILayout.Button(combinedInfo, _saveSlotStyle)) await HandleSelection(info);
        }

        private async TaskType HandleSelection(SaveSlotInfo info)
        {
            // Toggle the save slot options
            if (_selectedSlotId == info.Slot)
            {
                // Toggle the save slot options if selecting the same slot
                showingSaveSlotOptions = !showingSaveSlotOptions;
            }
            else
            {
                // Set the current save slot ID to this slot's ID
                _selectedSlotId = info.Slot;

                // Show the save slot options when selecting a new slot
                showingSaveSlotOptions = true;

                // Scroll to the top of the shards scroll view when selecting a new slot
                _shardsScrollPos.y = 0f;

                // Retrieve the save slot information for the newly selected slot
                await RetrieveSaveSlotInformation();
            }
        }

        private void DrawSaveSlotActions()
        {
            // Disable GUI if there are no existing saves
            GUI.enabled = HasSaves;

            // Draw a horizontal line to separate the save slots from the buttons
            HorizontalLine();

            // Change the color of the button to a darker gray
            GUI.backgroundColor = new Color(0.75f, 0.75f, 0.75f);

            // Change the color of the text to yellow
            GUI.contentColor = Color.yellowNice;

            // Begin a horizontal layout for the buttons
            EditorGUILayout.BeginHorizontal();

            // Create New Game Content
            GUIContent newGameContent = EditorGUIUtility.IconContent("d_Toolbar Plus");
            newGameContent.tooltip = $"Create a New Save with Default Settings";

            // Draw the button for creating a new save in this slot
            if (GUILayout.Button(newGameContent, _miniButtonStyle))
            {
                // Start the process of creating a new save
                Create();

                // Repaint the window
                Repaint();

                // Scroll to the bottom of the save slots
                _slotsScrollPos.y = float.MaxValue;
            }

            // Create Delete All Saves Content
            GUIContent deleteAllSavesContent = EditorGUIUtility.IconContent("d_Grid.EraserTool");
            deleteAllSavesContent.tooltip = "Delete All Save Files";

            // Draw a button to delete all saves
            if (GUILayout.Button(deleteAllSavesContent, _miniButtonStyle))
            {
                // Confirm deletion
                if (EditorUtility.DisplayDialog("Delete All Saves", "Are you sure you want to delete all save files? This action cannot be undone.", "Yes", "No"))
                {
                    // Delete all saves
                    DeleteAll();
                }
            }

            // Re-enable GUI
            GUI.enabled = true;

            // Create Refresh Slots Content
            GUIContent refreshSlotsContent = EditorGUIUtility.IconContent("d_Refresh");
            refreshSlotsContent.tooltip = "Refresh the list of save slots";

            // Draw a button to refresh the list of save slots
            if (GUILayout.Button(refreshSlotsContent, _miniButtonStyle)) Refresh();

            // End the horizontal layout for the buttons
            EditorGUILayout.EndHorizontal();

            // Reset the colors to the default
            GUI.backgroundColor = Color.white;
            GUI.contentColor = Color.white;
        }

        private void DrawSaveSlotOptions(SaveManager manager, string id, ShardStore store)
        {
            // If has no save hide the save slot options
            if (!HasSaves) showingSaveSlotOptions = false;

            // If not showing the save slot options, return
            if (!showingSaveSlotOptions) return;

            // Create Content for the overwrite button
            GUIContent overwriteContent = EditorGUIUtility.IconContent("d_SaveAs");
            overwriteContent.tooltip = "Overwrite this Save File";

            // Create Content for the load button
            GUIContent loadContent = EditorGUIUtility.IconContent("Import");
            loadContent.tooltip = "Load this Save File";

            // Create Content for the delete button
            GUIContent deleteContent = EditorGUIUtility.IconContent("d_Grid.EraserTool");
            deleteContent.tooltip = "Delete this Save File";

            // Begin a horizontal layout 
            EditorGUILayout.BeginHorizontal();

            // Draw a mini button to overwrite this save
            if (GUILayout.Button(overwriteContent, _miniButtonStyle)) Save(manager, id, store);

            // Draw a mini button to load this save
            if (GUILayout.Button(loadContent, _miniButtonStyle)) Load(manager, id);

            // Draw a mini button to delete this save
            if (GUILayout.Button(deleteContent, _miniButtonStyle)) Delete(manager, id);

            // End the horizontal layout
            EditorGUILayout.EndHorizontal();
        }

        private static void DrawDynamicToolbar()
        {
            // Begin the horizontal toolbar layout
            GUILayout.BeginHorizontal(EditorStyles.toolbar);

            // Add some space at the start of the toolbar
            GUILayout.FlexibleSpace();

            // Invoke the registered toolbar button method
            OnDrawToolbar.Invoke();

            // End the horizontal toolbar layout
            GUILayout.EndHorizontal();
        }

        #endregion

        #region Draw Data Sections

        private void DrawSection(int sectionIndex)
        {
            // Draw the section based on the selected index
            switch (sectionIndex)
            {
                case 0: // Draw the save data section
                    DrawSaveData();
                    break;
                case 1: // Draw the store tracker section
                    DrawStoreTracker();
                    break;
                case 2: // Draw the config section
                    DrawConfiguration();
                    break;
            }
        }

        private void DrawSaveData()
        {
            // Begin the area for the right section, if using horizontal layout
            SaveSlotDrawerHelper.StartLayoutTabArea(ref dataSectionRect, HorizontalLayout, position, minSectionSplit, sectionSplit);

            // Draw the information header for the save data section
            DrawInformationHeader();

            // Handle the empty state when no saves are found
            if (!HasSaves)
            {
                // Display a message when no saves are found
                GUILayout.Box("No existing save managers found.\nOnce created, they'll appear in this window.", _emptyStateStyle);
            }
            else
            {
                // Reset the current chunk and location if the selected save changes
                if (EditorGUI.EndChangeCheck())
                {
                    // Clear cached formatted data when switching saves
                    _currentShards = null;

                    // Reset the current location when the chunk changes
                    _currentLocation = null;
                }

                // Get the save data for the selected slot
                ShardStore data = _selectedStore;

                // Check if the current save data is null
                if (data == null)
                {
                    // Show the help box indicating no save data found
                    EditorGUILayout.HelpBox("No save data found for the selected slot.\nPlease create a snapshot or load existing data.", MessageType.Warning);
                }
                else
                {
                    // Show the main layout GUI for the current save data
                    LayoutGUI(data);
                }
            }

            // Push the section toolbar to the bottom of the section
            GUILayout.FlexibleSpace();

            // Draw the section toolbar
            SectionToolbar(dataSectionRect.width - (HorizontalLayout ? 6 : 0));

            // End the area for the right section, if using horizontal layout
            GUILayout.EndArea();
        }

        private void DrawStoreTracker()
        {
            // Begin the area for the right section, if using horizontal layout
            SaveSlotDrawerHelper.StartLayoutTabArea(ref dataSectionRect, HorizontalLayout, position, minSectionSplit, sectionSplit);

            // Draw the tracking header for the store tracker section
            DrawTrackingHeader();

            // Add a space between the label and the list of save stores
            EditorGUILayout.Separator();

            // Draw the store tracker GUI
            StoreTrackerGUI();

            // Push the section toolbar to the bottom of the section
            GUILayout.FlexibleSpace();

            // Draw the section toolbar
            SectionToolbar(dataSectionRect.width - (HorizontalLayout ? 6 : 0));

            // End the area for the right section, if using horizontal layout
            GUILayout.EndArea();
        }

        private void DrawConfiguration()
        {
            // Begin the area for the right section, if using horizontal layout
            SaveSlotDrawerHelper.StartLayoutTabArea(ref dataSectionRect, HorizontalLayout, position, minSectionSplit, sectionSplit);

            // Add some space between the edge and the search field
            EditorGUILayout.BeginHorizontal();

            // Draw the config section header
            GUILayout.Box(sectionNames[2], _sectionStyle);

            // End the horizontal layout for the config section header
            EditorGUILayout.EndHorizontal();

            // Push the config options to the bottom of the section
            GUILayout.FlexibleSpace();

            // Add some space between the edge and the search field
            EditorGUILayout.BeginHorizontal();

            // Add some space between the edge and the search field
            GUILayout.Space(3f);

            // Draw the config options here

            // Draw the section toolbar
            SectionToolbar(dataSectionRect.width - (HorizontalLayout ? 6 : 0));

            // End the horizontal layout for the config options
            EditorGUILayout.EndHorizontal();

            // End the area for the right section, if using horizontal layout
            GUILayout.EndArea();
        }

        #endregion

        #region Save Data Viewer

        private void DrawInformationHeader()
        {
            // Start a horizontal layout for save file features
            EditorGUILayout.BeginHorizontal();

            // Add some space between the edge and the search field
            GUILayout.Space(3f);

            // Create Open Saves Path Content
            GUIContent openSavesFolderContent = EditorGUIUtility.IconContent("d_FolderFavorite Icon");
            openSavesFolderContent.tooltip = "Open the Saves Folder in File Explorer";

            // Draw a button to open the saves folder
            if (GUILayout.Button(openSavesFolderContent, _toolButtonStyle)) SavesFolderOpener.OpenSavesFolder();

            // Create toggle button content
            SanctuaryEditorProcessor.ToggleFilterData(_toolButtonStyle);

            // Add some space between the buttons and the search field
            GUILayout.Space(3f);

            // Create a style for the search field
            var searchField = new GUIStyle(EditorStyles.toolbarSearchField)
            {
                // Set fixed height to match other toolbar elements
                fixedHeight = EditorGUIUtility.singleLineHeight
            };

            // Draw a search field with a toolbar style
            searchString = EditorGUILayout.TextField(searchString, searchField);

            // End the horizontal layout
            EditorGUILayout.EndHorizontal();

            // Re-enable GUI
            GUI.enabled = true;
        }

        private void LayoutGUI(ShardStore data)
        {
            // Start a horizontal layout that expands to the height of the window
            EditorGUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));

            // Get the height of the header to account for it in the layout
            float header = EditorGUIUtility.singleLineHeight;

            // Space for the header and any additional spacing
            float gap = 25f;

            // Define the spacing between the chunks and data sections
            float spacing = 3f;

            // Calculate the height for the data section, accounting for the header and spacing
            float height = dataSectionRect.height - (header + gap + spacing);

            // Calculate the y position for the data section, accounting for the header and spacing
            float yPosition = header + spacing;

            // If filtering data is enabled, draw the shards and data sections side by side with a draggable splitter, otherwise, draw the data section in a single vertical layout
            if (FilterData)
            {
                // Start the area for the shards section
                var shardsRect = SaveSlotDrawerHelper.StartLocationArea(HorizontalLayout, dataSplit, yPosition, height);

                // Render the shards GUI
                ShardsGUI(data);

                // End the area for the shards section
                GUILayout.EndArea();

                // Calculate the size for the draggable splitter based on the width of the shards section and its y position
                var size = new Vector2(shardsRect.width, shardsRect.y);

                // Create a draggable splitter at the right edge of the shards and locations section for the data section
                SaveSlotDrawerHelper.CreateDataSplitter(this, HorizontalLayout, dataSectionRect, size, minDataSplit, spacing, height, ref dataSplit, ref resizingData);

                // Start a vertical layout for the data section that expands to fill the remaining width
                EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));

                // Create an area for the data section
                SaveSlotDrawerHelper.StartDataArea(HorizontalLayout, dataSectionRect, dataSplit, yPosition, shardsRect.width, height, spacing);

                // Render the data GUI
                DataGUI(data);

                // End the area for the data section
                GUILayout.EndArea();

                // End the vertical layout for the data section
                EditorGUILayout.EndVertical();
            }
            else
            {
                // If filtering data is disabled, draw the shards and data sections in a single vertical layout
                EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                
                // Create an area for the data section
                SaveSlotDrawerHelper.StartDataArea(dataSectionRect, header + spacing, height);

                // Render the data GUI
                DataGUI(data);
                
                // End the area for the data section
                GUILayout.EndArea();

                // End the vertical layout for the data section
                EditorGUILayout.EndVertical();
            }

            // End the horizontal layout
            EditorGUILayout.EndHorizontal();
        }

        private void ChunksGUI(ShardStore data)
        {
            // Display the header for the chunks section
            Header("Chunks / Locations");

            // Set up a scroll view for the chunks list
            _shardsScrollPos = EditorGUILayout.BeginScrollView(_shardsScrollPos);

            // Iterate through each chunk ID in the save data
            foreach (var shard in data)
            {
                // Get the chunk ID and name for display
                var id = shard.Identifier.ToString();

                // Set the first chunk as the current chunk if none is selected
                _currentShards ??= id;

                // Try to get the chunk name from the cache
                if (!_chunkNames.TryGetValue(id, out var chunkName))
                {
                    // Try to get the asset path from the chunk ID (GUID)
                    chunkName = AssetDatabase.GUIDToAssetPath(id);

                    // If the path is empty, it means the asset was deleted or moved, so just use the chunk ID
                    if (string.IsNullOrEmpty(chunkName)) chunkName = id;

                    // Cache the chunk name for future use
                    _chunkNames.Add(id, chunkName);
                }

                // Add an arrow to indicate whether the chunk is expanded or collapsed
                string showingLocations = id == _currentShards && showNestedLocations ? "▼ " : "▶ ";

                // Create a list item for each chunk, if clicked, set it as the current chunk
                if (ListItem(id, showingLocations + chunkName, _currentShards))
                {
                    // Set the clicked chunk as the current chunk
                    _currentShards = id;

                    // Reset the current location when the chunk changes
                    _currentLocation = null;

                    // Toggle the display of nested locations when a chunk is clicked
                    showNestedLocations = !showNestedLocations;
                }

                //// If the current chunk is selected, display its locations in a nested list
                //if (id == _currentChunk && showNestedLocations) LocationsGUI(data, id);
            }

            // End the scroll view
            EditorGUILayout.EndScrollView();
        }

        private void ShardsGUI(ShardStore data)
        {
            // Scroll the locations list based on arrow key input
            ScrollLocations();

            // Draw the shards list
            DrawShardsList(data);
        }

        private void DrawShards(ShardStore data)
        {
            // Display the header for the chunks section
            Header("Shards");

            // Set up a scroll view for the chunks list
            _shardsScrollPos = EditorGUILayout.BeginScrollView(_shardsScrollPos);

            // Iterate through each shard in the save data
            foreach (var shard in data)
            {
                // Get the chunk ID and name for display
                var id = shard.Identifier.ToString();

                // Set the first location as the current location if none is selected
                _currentLocation ??= id;

                // Get a readable name for the location
                var name = !string.IsNullOrEmpty(shard.Name) ? ShowLocation ? $"{shard.Name}: {id}" : shard.Name : id;

                // Filter locations based on the search string
                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(searchString) && !name.ToLower().Contains(searchString.ToLower())) continue;

                // Start a horizontal layout for the location list item
                EditorGUILayout.BeginHorizontal();

                // Add an arrow to indicate the current location
                string addDot = id == _currentLocation ? "  ● " : "  ";

                // Create a list item for each location in the chunk, if clicked, set it as the current location
                if (ListItem(id, addDot + name, _currentLocation)) _currentLocation = id;

                // End the horizontal layout for the location list item
                EditorGUILayout.EndHorizontal();
            }

            // End the scroll view
            EditorGUILayout.EndScrollView();
        }

        private void DrawShardsList(ShardStore data)
        {
            // If the shards list is null, create it
            if (shardsList == null) CreateShardsList(data);

            // Set up a scroll view for the chunks list
            _shardsScrollPos = EditorGUILayout.BeginScrollView(_shardsScrollPos);

            // Draw the shards list
            shardsList?.DoLayoutList();

            // Remove a space after the list to remove the unnecessary empty space at the bottom of the list that was for the buttons
            GUILayout.Space(-EditorGUIUtility.singleLineHeight);

            // End the scroll view
            EditorGUILayout.EndScrollView();
        }

        private void CreateShardsList(ShardStore data)
        {
            // If the store is null, return early to avoid null reference exceptions
            var shards = new List<IDataShard>();

            // Populate the shards list with the shards from the selected store
            foreach (var shard in data) shards.Add(shard);

            // Define a method to filter identifiers based on the search string
            bool Filtered(string name) => !string.IsNullOrEmpty(searchString) && !name.ToLower().Contains(searchString.ToLower());

            // Create a list of identifiers for the shards, filtering out any that don't match the search string
            shardsList = new ReorderableList(shards, typeof(IDataShard), draggable: false, displayHeader: true, displayAddButton: false, displayRemoveButton: false)
            {
                // Define how the header of the list should be drawn
                drawHeaderCallback = rect => EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight), "Shards"),

                // Dynamically calculate the height of each element based on its properties
                elementHeightCallback = index =>
                {
                    // Get the shard at the current index
                    var shard = shards[index];

                    // Get the identifier for the shard
                    var id = shard.Identifier.ToString();

                    // Get the name of the shard, defaulting to the identifier if no name is set
                    var name = !string.IsNullOrEmpty(shard.Name) ? ShowLocation ? $"{shard.Name}: {id}" : shard.Name : id;

                    // Skip shard names that do not match the search string, if a search string is provided
                    if (Filtered(name)) return 0f;

                    // Return the height of a single line for the element
                    return EditorGUIUtility.singleLineHeight;
                },

                // Define how each element in the list should be drawn
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    // Check if the index is valid and the identifiers list is not null
                    if (_identifiers != null && index >= 0 && index < _identifiers.Count)
                    {
                        // Get the shard at the current index
                        var shard = shards[index];

                        // Get the identifier for the shard
                        var id = shard.Identifier.ToString();

                        // Set the first location as the current location if none is selected
                        _currentLocation ??= id;

                        // Get the name of the shard, defaulting to the identifier if no name is set
                        var name = !string.IsNullOrEmpty(shard.Name) ? ShowLocation ? $"{shard.Name}: {id}" : shard.Name : id;

                        // Skip shard names that do not match the search string, if a search string is provided
                        if (Filtered(name)) return;

                        // Start a horizontal layout for the location list item
                        EditorGUILayout.BeginHorizontal();

                        // Add an arrow to indicate the current location
                        string addDot = id == _currentLocation ? "  ● " : "  ";

                        // Buffer space between the edge and the list item element
                        float centerSpacing = 1.45f;

                        // Calculate the rectangle for the list item element
                        var elementRect = new Rect(rect.x, rect.y + centerSpacing, rect.width, EditorGUIUtility.singleLineHeight);

                        // Create a list item for each location in the chunk, if clicked, set it as the current location
                        if (ReorderableListItem(elementRect, id, addDot + name, _currentLocation)) _currentLocation = id;

                        // End the horizontal layout for the location list item
                        EditorGUILayout.EndHorizontal();
                    }
                }
            };
        }

        private void ScrollLocations()
        {
            // Check if there is a current location selected
            if (!string.IsNullOrEmpty(_currentLocation))
            {
                // Check for arrow key presses to navigate through the locations list
                if (EventInputs.KeyPress(EventType.KeyDown, KeyCode.UpArrow))
                {
                    // Get the index of the current location in the data
                    var currentIndex = _identifiers.FindIndex(s => s.ToString() == _currentLocation);

                    // Calculate the previous index in the list, wrapping around to the end if necessary
                    var nextIndex = (currentIndex - 1 + _identifiers.Count) % _identifiers.Count;

                    // If the current index is greater than 0, select the previous location and loop back to the last location if at the start of the list
                    _currentLocation = _identifiers[nextIndex].ToString();

                    // Ensure the selected location is visible in the scroll view by calculating the appropriate scroll position
                    var scrollPosition = Mathf.Max(0, nextIndex * EditorGUIUtility.singleLineHeight);

                    // Scroll the locations list to ensure the selected location is visible
                    _shardsScrollPos = new Vector2(_shardsScrollPos.x, scrollPosition);

                    // Repaint the window to reflect the change in selection
                    Repaint();
                }
                else if (EventInputs.KeyPress(EventType.KeyDown, KeyCode.DownArrow))
                {
                    // Get the index of the current location in the data
                    var currentIndex = _identifiers.FindIndex(s => s.ToString() == _currentLocation);

                    // Calculate the next index in the list, wrapping around to the start if necessary
                    var nextIndex = (currentIndex + 1) % _identifiers.Count;

                    // If the current index is less than the last index, select the next location and loop back to the first location if at the end of the list
                    _currentLocation = _identifiers[nextIndex].ToString();

                    // Ensure the selected location is visible in the scroll view by calculating the appropriate scroll position
                    var scrollPosition = Mathf.Max(0, nextIndex * EditorGUIUtility.singleLineHeight);

                    // Scroll the locations list to ensure the selected location is visible
                    _shardsScrollPos = new Vector2(_shardsScrollPos.x, scrollPosition);

                    // Repaint the window to reflect the change in selection
                    Repaint();
                }
            }
        }

        private void DataGUI(ShardStore data)
        {
            // Display the header for the data section
            Header(FilterData ? "Data: " + _currentLocation?.ToString() : "Data: All Locations");

            // Set up a scroll view for the data display areas
            _dataScrollPos = EditorGUILayout.BeginScrollView(_dataScrollPos);

            // If filtering data is enabled, only display the data for the currently selected location
            var formatted = FilterData ? FilteredData(data) : RawData(data, searchString);

            // Disable editing of the text area to prevent focusing the text area and modifying the data
            EditorGUI.BeginDisabledGroup(true);

            // Display the formatted data in a text area
            EditorGUILayout.TextArea(formatted, GUILayout.ExpandHeight(true));

            // Re-enable GUI after displaying the text area
            EditorGUI.EndDisabledGroup();

            // End the scroll view
            EditorGUILayout.EndScrollView();
        }

        private string FilteredData(ShardStore data)
        {
            // Only display data if a location is selected
            if (!string.IsNullOrEmpty(_currentLocation) && SerializableGuid.TryParse(_currentLocation, out var key))
            {
                // Try to get the data for the current location
                if (data.TryGet(key, out var value))
                {
#if PERSISTENCE_HAS_NEWTONSOFT
                    // Configure the JsonSerializerSettings for formatting and type handling
                    Newtonsoft.Json.JsonSerializerSettings settings = new()
                    {
                        TypeNameHandling = Newtonsoft.Json.TypeNameHandling.Auto,
                        Formatting = Newtonsoft.Json.Formatting.Indented,
                        NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore
                    };

                    // Convert the data to a formatted JSON string for display
                    return Newtonsoft.Json.JsonConvert.SerializeObject(value, settings);
#else
                    // Convert the data to a string for display
                    return JsonUtility.ToJson(value, true);
#endif
                }
            }

            // If no location is selected or the data for the current location is not found, return an empty string
            return string.Empty;
        }

        private static string RawData(ShardStore data, string searchString)
        {
            // If filtering data is disabled, display all data entries in the ShardStore
            var values = new List<IDataShard>();

            // Get an enumerator for the data to iterate through all entries in the ShardStore
            foreach (var shard in data)
            {
                // Get the identifier for the shard and convert it to a string for display
                var location = shard.Name + " - " + shard.Identifier.ToString();

                // Skip shard names that do not match the search string, if a search string is provided
                if (!string.IsNullOrEmpty(location) && !string.IsNullOrEmpty(searchString) && !location.ToLower().Contains(searchString.ToLower())) continue;

                // Add the shard to the list of values to be displayed if it matches the search criteria
                values.Add(shard);
            }

#if PERSISTENCE_HAS_NEWTONSOFT
            // Configure the JsonSerializerSettings for formatting and type handling
            Newtonsoft.Json.JsonSerializerSettings settings = new()
            {
                TypeNameHandling = Newtonsoft.Json.TypeNameHandling.Auto,
                Formatting = Newtonsoft.Json.Formatting.Indented,
                NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore
            };

            // Convert the data to a formatted JSON string for display
            return Newtonsoft.Json.JsonConvert.SerializeObject(values, settings);
#else
            // Convert the data to a string for display
            return JsonUtility.ToJson(values, true);
#endif
        }

        #endregion

        #region Save Store Tracker

        private void DrawTrackingHeader()
        {
            // Start a horizontal layout for save file features
            EditorGUILayout.BeginHorizontal();

            // Add some space between the edge and the search field
            GUILayout.Space(3f);

            // Create Open Saves Path Content
            GUIContent openSavesFolderContent = EditorGUIUtility.IconContent("d_FolderFavorite Icon");
            openSavesFolderContent.tooltip = "Open the Saves Folder in File Explorer";

            // Draw a button to open the saves folder
            if (GUILayout.Button(openSavesFolderContent, _toolButtonStyle)) SavesFolderOpener.OpenSavesFolder();

            // Add some space between the buttons and the search field
            GUILayout.Space(3f);

            // Disable GUI if there are no saves
            GUI.enabled = HasSaves;

            // Create a style for the search field
            var searchField = new GUIStyle(EditorStyles.toolbarSearchField)
            {
                // Set fixed height to match other toolbar elements
                fixedHeight = EditorGUIUtility.singleLineHeight
            };

            // Draw a search field with a toolbar style
            searchString = EditorGUILayout.TextField(searchString, searchField);

            // Create Update Tracking Content
            var updateContent = EditorGUIUtility.IconContent("d_Refresh");
            updateContent.tooltip = "Collect and register all MonoBehaviour classes by the type ISaveableBehaviour";

            // Draw a button to collect and register all MonoBehaviour classes by the type ISaveableBehaviour
            if (GUILayout.Button(updateContent, _miniButtonStyle, GUILayout.Width(20f))) RefreshTrackedBehaviours();

            // End the horizontal layout
            EditorGUILayout.EndHorizontal();

            // Re-enable GUI
            GUI.enabled = true;
        }

        private void StoreTrackerGUI()
        {
            // Disable GUI if there are no registered save stores
            if (!ValidateRegistry()) return;

            // Add some space between the label and the list of save stores
            if (!HorizontalLayout) GUILayout.Space(3f);

            // Draw the list of registered save stores in a reorderable list format
            DrawTrackerList();
        }

        private bool ValidateRegistry()
        {
            // If the registered stores dictionary is empty, display a message indicating that there are no save stores registered
            if (Registry == null || Registry.Count == 0)
            {
                // Display a message indicating that there are no save stores registered
                GUILayout.Box("No save stores registered with the Sanctuary system.\nOnce created, they'll appear in this window.", _emptyStateStyle);

                // Clear the current manager foldouts to reset the state of the manager list
                foldouts.Clear();

                // Return early to avoid displaying an empty list
                return false;
            }

            // If the manager foldouts dictionary is empty, initialize it with the registered managers
            if (foldouts.Count != Registry.Count)
            {
                // Clear the manager foldouts dictionary to avoid stale data
                foldouts.Clear();

                // Iterate through the registered stores to initialize the manager foldouts
                foreach (var kvp in Registry)
                {
                    // Get the save manager from the registered stores
                    var id = kvp.Key;

                    // Initialize the foldout state for the manager to false (collapsed)
                    if (id.Manager != null) foldouts[id.Manager] = false;
                }
            }

            // Return true to indicate that the registry is valid and can be displayed
            return true;
        }

        private void DrawTrackerList()
        {
            // Get the height of the header to account for it in the layout
            float header = EditorGUIUtility.singleLineHeight;

            // Space for the header and any additional spacing
            float gap = 25f;

            // Define the spacing between the chunks and data sections
            float spacing = 3f;

            // Calculate the height for the data section, accounting for the header and spacing
            float height = dataSectionRect.height - (header + gap + spacing);

            // Create an area for the tracker section
            SaveSlotDrawerHelper.StartTrackerArea(dataSectionRect, header + spacing, height);

            // Start a scroll view to display the list of save stores
            _storeScrollPos = EditorGUILayout.BeginScrollView(_storeScrollPos);

            /// If the tracker list is null, create a new tracker list to display the registered save stores
            if (trackerList == null) CreateTrackerList();

            // Draw the tracker list, which displays the registered save stores in a reorderable list format
            trackerList?.DoLayoutList();

            // Remove a space after the list to remove the unnecessary empty space at the bottom of the list that was for the buttons
            GUILayout.Space(-EditorGUIUtility.singleLineHeight);

            // End the scroll view
            EditorGUILayout.EndScrollView();

            // End the area for the tracker section
            GUILayout.EndArea();
        }

        private void CreateTrackerList()
        {
            // Get the list of identifiers from the registry keys and convert it to a list
            var identifiers = Registry.Keys.ToList();

            // Define a method to filter identifiers based on the search string
            bool Filtered(string name) => !string.IsNullOrEmpty(searchString) && !name.ToLower().Contains(searchString.ToLower());

            // Create a ReorderableList for the identifiers property
            trackerList = new ReorderableList(identifiers, typeof(SaveManagerIdentifier), draggable: false, displayHeader: true, displayAddButton: false, displayRemoveButton: false)
            {
                // Define how the header of the list should be drawn
                drawHeaderCallback = rect => EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight), "Tracked Sources"),

                // Dynamically calculate the height of each element based on its properties
                elementHeightCallback = index =>
                {
                    // Get the identifier at the current index
                    var id = identifiers.ElementAt(index);

                    // Get the corresponding identifier object from the registry
                    var manager = id.Manager;

                    // If the manager is null, return a single line height for the element
                    if (manager == null) return EditorGUIUtility.singleLineHeight;

                    // Get the store associated with the identifier from the registry
                    var store = Registry[id];

                    // Get the sources associated with the identifier
                    var sourceCount = 0;

                    // Iterate through the sources of the identifier to count how many match the search criteria
                    foreach (var source in id.Sources)
                    {
                        // Create a string that combines the source object's name (if it exists) and the type of the save store for display
                        string sourceName = source != null ? source.name : store.GetType().Name;

                        // Skip source names that do not match the search string, if a search string is provided
                        if (Filtered(sourceName)) continue;

                        // Increment the count of valid sources that match the search criteria
                        sourceCount++;
                    }

                    // Determine if the identifier is folded (collapsed) in the UI, which will set the height to a single line
                    bool unfolded = foldouts[manager];

                    // Get the count of sources associated with the identifier
                    int validSourceCount = Mathf.Max(1, sourceCount);

                    // Calculate the height offset for the property fields, which will be used to position the fields below the foldout
                    float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

                    // If the identifier is closed and has no sources, return a single line height for the element
                    return height * (unfolded ? validSourceCount + 1 : 1);
                },

                // Define how each element in the list should be drawn
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    // Get the identifier at the current index
                    var id = identifiers.ElementAt(index);

                    // Get the corresponding identifier object from the registry
                    var manager = id.Manager;

                    // If the manager is null, return early to avoid drawing the element
                    if (manager == null) return;

                    // Adjust the rect for better spacing
                    rect.y += 2;

                    // Calculate the indent for the foldout properties, which will be used to offset the property fields when the identifier is folded
                    int indent = 20;

                    // Calculate the width for the property fields, accounting for the indent and some additional spacing
                    float width = rect.width - indent - 3f;

                    // Calculate the height offset for the property fields, which will be used to position the fields below the foldout
                    float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

                    #region Identifier Properties

                    // Get the store associated with the identifier from the registry
                    var store = Registry[id];

                    // Get the sources associated with the identifier
                    var sources = id.Sources;

                    // Create a string that combines the manager's name and its type for display (May sort by scene name as well, if needed)
                    string trackerItemName = store.Name + " (" + manager.GetType().Name + ")" + " | " + id.ToString();

                    // Get the rects for each property field, offsetting them based on the foldout state and spacing
                    var idRect = new Rect(rect.x + indent, rect.y, width, EditorGUIUtility.singleLineHeight);

                    // Draw the properties
                    EditorGUI.LabelField(idRect, trackerItemName);

                    #endregion

                    #region Foldout Properties

                    // Adjust this value for the width of the buttons
                    int buttonWidth = 25;

                    // Create a rect for the foldout, positioned to the left of the property fields
                    var foldoutRect = new Rect(rect.x, rect.y, buttonWidth, EditorGUIUtility.singleLineHeight);

                    // Draw a foldout for the identifier properties, allowing the user to expand or collapse the identifier details
                    foldouts[manager] = EditorGUI.Foldout(foldoutRect, foldouts[manager], string.Empty);

                    // Draw the foldout properties if the identifier is unfolded
                    if (foldouts[manager])
                    {
                        // If there are no sources associated with the save store, display a message indicating that there are no sources for the current save store
                        if (sources.Count == 0)
                        {
                            // Get the rect for the source property, offsetting it based on the foldout state and spacing
                            var sourceRect = new Rect(rect.x + indent, rect.y + height, width, EditorGUIUtility.singleLineHeight);

                            // Display a message indicating that there are no sources for the current save store
                            EditorGUI.LabelField(sourceRect, "Source: N/A | Type: " + store.GetType().Name);
                        }
                        else
                        {
                            // Initialize an index variable to keep track of the current save store being displayed
                            int elementIndex = 0, positionIndex = 0;

                            // Iterate through the sources of the save store and display them
                            foreach (var source in sources)
                            {
                                // Create a string that combines the source object's name (if it exists) and the type of the save store for display
                                string sourceName = source != null ? source.name : store.GetType().Name;

                                // If the store name doesn't match the search string, skip displaying it
                                if (Filtered(sourceName))
                                {
                                    // Increment the index for the next save store
                                    elementIndex++;

                                    // Skip displaying this save store since it doesn't match the search criteria
                                    continue;
                                }

                                // Calculate the y position for the source property, offsetting it based on the foldout state and spacing
                                var sourceHeight = rect.y + ((positionIndex + 1) * height);

                                // Get the rect for the source label, offsetting it based on the foldout state and spacing
                                var elementRect = new Rect(rect.x + indent, sourceHeight, EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);

                                // Draw a label for the element index, which indicates the position of the source in the list
                                EditorGUI.LabelField(elementRect, "Element " + elementIndex);

                                // Get the rect for the source property, offsetting it based on the foldout state and spacing
                                var sourceRect = new Rect(rect.x + indent + EditorGUIUtility.labelWidth, sourceHeight, width - EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);

                                // Display the source object of the save store
                                EditorGUI.ObjectField(sourceRect, source, typeof(UnityEngine.Object), true);

                                // Increment the index for the next element in the list
                                elementIndex++;

                                // Increment the index for the next save store
                                positionIndex++;
                            }
                        }
                    }

                    #endregion
                }
            };
        }

        // Remember to add a method to clear dead references
        private static void RefreshTrackedBehaviours()
        {
            // Collect and register all MonoBehaviour classes by the type ISaveableBehaviour
            var (inactiveObjects, sortMode) = (FindObjectsInactive.Include, FindObjectsSortMode.None);
            var saveables = FindObjectsByType<MonoBehaviour>(inactiveObjects, sortMode).OfType<ISaveableBehaviour>();

            // Register each saveable behaviour with the Sanctuary system
            foreach (var saveable in saveables.ToArray()) saveable.Register();
        }

        #endregion

        #region Save Slot Options

        // This is where I'll handle the configuration setting and possibly any migrations needed

        #endregion

        #region Save Slot Operations

        // Create a new save (To be implemented: Add support for custom paths)
        public void Create()
        {
            //// Open create new save window
            //CreateSaveDataWindow.Show(saveManagers);

            // Log that the Create method was called and that this operation is not yet implemented
            Debug.LogError("Create called. This operation is not yet implemented.");
        }

        private async void Save(SaveManager manager, string id, ShardStore store)
        {
            if (manager == null) return;
            await manager.SaveAsync(id, store);
            Refresh();
        }

        private async void Load(SaveManager manager, string id)
        {
            if (manager == null) return;
            await manager.LoadAsync(id);
            Repaint();
        }

        private async void Delete(SaveManager manager, string id)
        {
            if (manager == null) return;
            await manager.DeleteAsync(id);
            Refresh();
        }

        // Delete all saves in the default path (To be implemented: Add support for custom paths)
        public async void DeleteAll()
        {
            Debug.LogError("DeleteAll called. This operation is not yet implemented.");
        }

        #endregion

        #region Slot Helper Methods

        private bool TryGetSlotInfo(string slotName, out SaveManager manager, out ShardStore store)
        {
            var key = Registry.FirstOrDefault(kvp => kvp.Key.Matches(slotName)).Key;
            manager = key != null ? key.Manager : null;
            store = manager != null ? Registry[key].Store : null;
            return manager != null && store != null;
        }

        private async TaskType RetrieveSaveSlotInformation()
        {
            // Load the selected header for the selected slot
            _selectedHeader = await GetCurrentHeader(_selectedSlotId, DefaultPath);

            // Load the selected shard store for the selected slot
            _selectedStore = await LoadCurrentShardStore(_selectedSlotId, DefaultPath);

            // Get the identifiers for the selected shard store
            _identifiers = _selectedStore?.Select(s => s.Identifier).ToList() ?? new List<SerializableGuid>();

            // Clear the shards list 
            shardsList = null;

            // Clear the current shards and location when the slot changes
            _currentShards = null;
            _currentLocation = null;
        }

        private async ShardStoreTask LoadCurrentShardStore(string slotName, string path, string extension = DefaultExtension)
        {
            return await new SaveManagerBuilder()
                .WithSerializer(new UnityJsonSerializer(true))
                .WithLayout(new SingleFileSaveLayout(new FileStorage(path, extension)))
                .Build().LoadAsStoreAsync(slotName);
        }

        private async SaveSlotHeaderTask GetCurrentHeader(string slotName, string path, string extension = DefaultExtension)
        {
            var storage = new FileStorage(path, extension);
            var layout = new SingleFileSaveLayout(storage);
            var browser = new SaveSlotBrowser(storage, layout);
            return await browser.ReadHeaderAsync(slotName);
        }

        private async SaveSlotInfoListTask RefreshSlots(string path, string extension = DefaultExtension)
        {
            var storage = new FileStorage(path, extension);
            var layout = new SingleFileSaveLayout(storage);
            var browser = new SaveSlotBrowser(storage, layout);
            var slots = new List<SaveSlotInfo>();
            await browser.PopulateAsync(slots);
            return slots;
        }

        #endregion

        #region GUI Helper Methods

        private void Header(string label) => GUILayout.Box(label, _headerStyle);

        private void HorizontalLine() => EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        private void SectionToolbar(float width = -1) => _selectedSectionIndex = Tabs(sectionNames, _selectedSectionIndex, ref searchString, width);

        private bool Foldout(string label, bool foldout)
        {
            // Add an arrow to indicate whether the foldout is expanded or collapsed
            var updateArrow = foldout ? "▼ " : "▶ ";

            // Create a button for the list item
            var clicked = GUILayout.Button(updateArrow + label, _listItemStyle);

            // Highlight the foldout label if it is expanded
            if (foldout) EditorGUI.DrawRect(GUILayoutUtility.GetLastRect(), new Color(1, 1, 1, 0.2f));

            // Return true if the foldout state has changed (i.e., the user clicked on it)
            return clicked != foldout;
        }

        private bool ListItem<T>(T id, string label, T activeId)
        {
            // Create a button for the list item
            var clicked = GUILayout.Button(label, _listItemStyle);

            // Highlight the active item
            if (id.Equals(activeId)) EditorGUI.DrawRect(GUILayoutUtility.GetLastRect(), new Color(1, 1, 1, 0.2f));

            // Return true if the item was clicked and is not already active
            return clicked;
        }

        private bool ReorderableListItem<T>(Rect elementRect, T id, string label, T activeId)
        {
            // Create a button for the list item
            var clicked = GUI.Button(elementRect, label, _listItemStyle);

            // Highlight the active item
            if (id.Equals(activeId)) EditorGUI.DrawRect(elementRect, new Color(1, 1, 1, 0.2f));

            // Return true if the item was clicked and is not already active
            return clicked;
        }

        public static int Tabs(string[] options, int selected, ref string searchString, float width = -1)
        {
            // Define the colors for the tabs
            const float DarkGray = 0.5f;
            const float LightGray = 1f;

            // Store the current background color to restore it later
            var storeColor = GUI.backgroundColor;

            // Define the highlight and background colors for the tabs
            var highlightCol = new Color(LightGray, LightGray, LightGray);
            var bgCol = new Color(DarkGray, DarkGray, DarkGray);

            // Create a button style based on the default button style, but with modified padding
            var buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.padding.bottom = 3;

            // Start a horizontal layout for the tabs, overriding the width if specified
            if (width > 0) GUILayout.BeginHorizontal(GUILayout.Width(width));
            else GUILayout.BeginHorizontal();

            // Interate through the options and create a button for each one
            for (int i = 0; i < options.Length; ++i)
            {
                // Set the background color for the tab based on whether it's selected or not
                GUI.backgroundColor = i == selected ? bgCol : highlightCol;

                // Create a button for the tab, and if it's clicked, set it as the selected tab
                if (GUILayout.Button(options[i], buttonStyle))
                {
                    // Set the selected tab index to the clicked tab
                    selected = i;

                    // Clear the search string when a new tab is selected to avoid filtering the list based on the previous tab's search
                    searchString = string.Empty;
                }
            }

            // End the horizontal layout for the tabs
            GUILayout.EndHorizontal();

            // Restore the background color
            GUI.backgroundColor = storeColor;

            // Return the selected tab index
            return selected;
        }

        private void GetStyles()
        {
            // Get the empty state style
            _emptyStateStyle ??= new GUIStyle(EditorStyles.wordWrappedLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                stretchWidth = true,
                stretchHeight = true
            };

            // Get the section style
            _sectionStyle ??= new GUIStyle(EditorStyles.objectFieldThumb)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(5, 5, 5, 5),
            };

            // Get the header style
            _headerStyle ??= new GUIStyle(GUI.skin.label)
            {
                fixedHeight = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing
            };

            // Get the list item style
            _listItemStyle ??= new GUIStyle(GUI.skin.button)
            {
                fixedHeight = EditorGUIUtility.singleLineHeight,
                margin = new RectOffset(0, 0, 0, 0),
                alignment = TextAnchor.MiddleLeft,
                stretchWidth = true,
            };

            // Get the button style for the text buttons
            _toolButtonStyle ??= new GUIStyle(EditorStyles.miniButton)
            {
                padding = new RectOffset(1, 1, 1, 1),
                fixedHeight = EditorGUIUtility.singleLineHeight,
                fixedWidth = 20
            };

            // Get the content style for the save slot button
            _saveSlotStyle ??= new GUIStyle(EditorStyles.miniButton)
            {
                padding = new RectOffset(10, 10, 10, 10),
                fixedHeight = (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * 3,
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold
            };

            // Get the content style for the expanded save slot button
            _expandedSaveSlotStyle ??= new GUIStyle(EditorStyles.miniButton)
            {
                padding = new RectOffset(10, 10, 10, 10),
                fixedHeight = (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * 5,
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold
            };

            // Create mini button style
            _miniButtonStyle ??= new GUIStyle(EditorStyles.miniButton)
            {
                padding = new RectOffset(1, 1, 1, 1),
                fixedHeight = EditorGUIUtility.singleLineHeight
            };
        }

        private void ClearStyles()
        {
            // Clear all cached styles
            _emptyStateStyle = null;
            _sectionStyle = null;
            _headerStyle = null;
            _listItemStyle = null;
            _toolButtonStyle = null;
            _saveSlotStyle = null;
            _expandedSaveSlotStyle = null;
            _miniButtonStyle = null;
        }

        #endregion
    }

    public static class SaveSlotDrawerHelper
    {
        /// <summary>
        /// Begins the action area for the editor layout.
        /// </summary>
        /// <param name="horizontal">Whether to arrange the action area horizontally.</param>
        /// <param name="position">The available editor window area.</param>
        /// <param name="minSplit">The minimum split values for the layout.</param>
        /// <param name="split">The split values defining the action area.</param>
        /// <param name="rect">Returns the rectangle used for the action area.</param>
        public static void StartActionArea(bool horizontal, Rect position, Vector2 split, float padding = 3f)
        {
            // Define the margin to leave on the sides of the action section
            float margin = -3f;

            // Get the rect for the right side of the window
            var horizontalRect = new Rect(margin, margin, split.x + padding, position.height + (padding * 2));
            var verticalRect = new Rect(margin, margin, position.width + (padding * 2), split.y + padding);

            // Draw a rect for the actions section
            GUILayout.BeginArea(horizontal ? horizontalRect : verticalRect, EditorStyles.objectFieldThumb);
        }

        /// <summary>
        /// Begins the layout area for the data section based on the split orientation.
        /// </summary>
        /// <param name="horizontal">Whether the data section is arranged horizontally to the right of the split.</param>
        /// <param name="position">The available area in which to place the data section.</param>
        /// <param name="minSplit">The minimum split position.</param>
        /// <param name="maxSplit">The maximum split position.</param>
        /// <param name="rect">On return, the rectangle occupied by the data section.</param>
        public static void StartLayoutTabArea(ref Rect rect, bool horizontal, Rect position, Vector2 minSplit, Vector2 maxSplit, float padding = 3f)
        {
            // Calculate the starting position for the right section
            float startPos = horizontal ? Mathf.Max(minSplit.x, maxSplit.x) : Mathf.Max(minSplit.y, maxSplit.y);

            // Define the rect for the right section
            var horizontalRect = new Rect(startPos, padding, (position.width - startPos - 1), position.height - (padding * 2));
            var verticalRect = new Rect(padding, startPos, position.width - (padding * 3), (position.height - startPos - 1));

            // Determine which rect to use based on the layout orientation
            rect = horizontal ? horizontalRect : verticalRect;

            // Begin the area for the right section
            GUILayout.BeginArea(rect);
        }

        /// <summary>
        /// Handles draggable layout splitter adjustments and updates the active split position.
        /// </summary>
        /// <param name="window">The editor window to repaint while the splitter is being resized.</param>
        /// <param name="horizontal">Whether the horizontal layout orientation is used.</param>
        /// <param name="windowRect">The editor window area used to calculate splitter bounds.</param>
        /// <param name="mousePosition">The current mouse position used for splitter interaction.</param>
        /// <param name="minDataSplit">The minimum data section dimensions.</param>
        /// <param name="minSectionSplit">The minimum layout section dimensions.</param>
        /// <param name="split">The current split position, updated within the permitted bounds.</param>
        /// <param name="resizing">Whether the layout splitter is currently being resized.</param>
        public static void CreateSectionSplit(this EditorWindow window, bool horizontal, Rect windowRect, Vector2 mousePosition, Vector2 minDataSplit, Vector2 minSectionSplit, ref Vector2 split, ref bool resizing)
        {
            // Define the thickness of the splitter handle (width for vertical, height for horizontal)
            var thickness = 7.5f;

            // Calculate the spacing for the splitter based on the layout orientation
            var spacing = horizontal ? split.x - 2f : split.y - 2f;

            // Determine which splitter rect to use based on the layout orientation
            var splitterRect = horizontal ? new Rect(spacing, 0, thickness, windowRect.height) : new Rect(0, spacing, windowRect.width, thickness);

            // Draw the splitter rect
            EditorGUIUtility.AddCursorRect(splitterRect, horizontal ? MouseCursor.ResizeHorizontal : MouseCursor.ResizeVertical);

            // Start resizing on mouse down
            if (EventInputs.MouseLeft(EventType.MouseDown) && splitterRect.Contains(mousePosition)) resizing = true;

            // Calculate the maximum split position, combining both horizontal and vertical constraints based on the window size and minimum section/data split sizes
            var maxSplit = new Vector2(windowRect.width - minSectionSplit.x - minDataSplit.x, windowRect.height - minSectionSplit.y - minDataSplit.y);

            // Clamp the split position
            if (horizontal) split.x = Mathf.Clamp(split.x, minSectionSplit.x, maxSplit.x);
            else split.y = Mathf.Clamp(split.y, minSectionSplit.y, maxSplit.y);

            // Handle resizing
            if (resizing)
            {
                // Handle mouse drag events
                if (Event.current.type == EventType.MouseDrag)
                {
                    // Update the split position based on the mouse position
                    if (horizontal) split.x = Mathf.Clamp(mousePosition.x, minSectionSplit.x, maxSplit.x);
                    else split.y = Mathf.Clamp(mousePosition.y, minSectionSplit.y, maxSplit.y);

                    // Repaint the window to reflect the changes
                    window.Repaint();
                }

                // Stop resizing on mouse up
                if (Event.current.type == EventType.MouseUp) resizing = false;
            }
        }

        /// <summary>
        /// Begins a layout area for location data beneath the header.
        /// </summary>
        /// <param name="horizontal">Whether the layout uses the horizontal split dimension.</param>
        /// <param name="split">The width and height values used to calculate the layout area.</param>
        /// <param name="height">The height of the layout area.</param>
        /// <param name="padding">The padding applied to the layout area.</param>
        public static Rect StartLocationArea(bool horizontal, Vector2 split, float y, float height, float padding = 3f)
        {
            // Get the rect for the location area
            var locationRect = new Rect(padding, y, (horizontal ? split.x : split.y) - padding, height);

            // Create an area for the location area
            GUILayout.BeginArea(locationRect, EditorStyles.objectFieldThumb);

            // Return the rect for the location area so that it can be used for further layout calculations
            return locationRect;
        }

        /// <summary>
        /// Begins the layout area for the data section.
        /// </summary>
        /// <param name="horizontal">Whether the layout is horizontal.</param>
        /// <param name="rect">The available layout rectangle.</param>
        /// <param name="split">The position that divides the layout areas.</param>
        /// <param name="y">The vertical position of the data area.</param>
        /// <param name="width">The width reserved for the adjoining layout.</param>
        /// <param name="height">The height of the data area.</param>
        /// <param name="padding">The padding applied to the data area.</param>
        public static void StartDataArea(bool horizontal, Rect rect, Vector2 split, float y, float width, float height, float padding = 3f)
        {
            // Get the rect for the data section
            var dataRect = new Rect((horizontal ? split.x : split.y) + padding, y, rect.width - width - (padding * 3), height);

            // Create an area for the data section
            GUILayout.BeginArea(dataRect, EditorStyles.objectFieldThumb);
        }

        /// <summary>
        /// Begins a padded data area within the specified rectangle.
        /// </summary>
        /// <param name="rect">The rectangle that provides the width for the data area.</param>
        /// <param name="y">The vertical position of the data area.</param>
        /// <param name="height">The height of the data area.</param>
        /// <param name="padding">The horizontal padding applied to each side of the data area.</param>
        public static void StartDataArea(Rect rect, float y, float height, float padding = 3f) => GUILayout.BeginArea(new(padding, y, rect.width - (padding * 2), height), EditorStyles.objectFieldThumb);

        /// <summary>
        /// Creates and manages a draggable data splitter for an editor window.
        /// </summary>
        /// <param name="window">The editor window to repaint while resizing.</param>
        /// <param name="horizontal">Whether the splitter resizes horizontally.</param>
        /// <param name="rect">The area that contains the split position.</param>
        /// <param name="size">The width and height used to position the splitter.</param>
        /// <param name="minSplit">The minimum allowed horizontal and vertical split positions.</param>
        /// <param name="spacing">The spacing used when calculating the split clamp.</param>
        /// <param name="height">The height of the splitter.</param>
        /// <param name="split">The horizontal and vertical split positions.</param>
        /// <param name="resizing">Whether resizing is currently active.</param>
        public static void CreateDataSplitter(this EditorWindow window, bool horizontal, Rect rect, Vector2 size, Vector2 minSplit, float spacing, float height, ref Vector2 split, ref bool resizing)
        {
            // Add a draggable splitter at the right edge of the chunks and locations section for the data section
            var dataSplitterRect = new Rect(size.x - 2f, size.y, 50f, height);

            // Draw the splitter rect
            EditorGUIUtility.AddCursorRect(dataSplitterRect, MouseCursor.ResizeHorizontal);

            // Start resizing on mouse down in the splitter rect
            if (EventInputs.MouseLeft(EventType.MouseDown) && dataSplitterRect.Contains(Event.current.mousePosition)) resizing = true;

            // Calculate the clamp for the split position
            float horizontalClamp = rect.width < minSplit.x * 2f ? rect.width - spacing : rect.width - minSplit.x;
            float verticalClamp = rect.width < minSplit.y * 2f ? rect.width - spacing : rect.width - minSplit.y;
            float dataClamp = horizontal ? horizontalClamp : verticalClamp;

            // Clamp the split position
            if (horizontal) split.x = Mathf.Clamp(split.x, minSplit.x, dataClamp);
            else split.y = Mathf.Clamp(split.y, minSplit.y, dataClamp);

            // Handle resizing
            if (resizing)
            {
                // Handle mouse drag events
                if (Event.current.type == EventType.MouseDrag)
                {
                    // Update the split position based on the mouse position
                    if (horizontal) split.x = Mathf.Clamp(Event.current.mousePosition.x, minSplit.x, dataClamp);
                    else split.y = Mathf.Clamp(Event.current.mousePosition.x, minSplit.y, dataClamp);

                    // Repaint the window to reflect the changes
                    window.Repaint();
                }

                // Stop resizing on mouse up
                if (Event.current.type == EventType.MouseUp) resizing = false;
            }
        }

        /// <summary>
        /// Begins the area for tracker data.
        /// </summary>
        /// <param name="rect">The rectangle that defines the available layout area.</param>
        /// <param name="y">The vertical position of the tracker area.</param>
        /// <param name="height">The height of the tracker area.</param>
        /// <param name="padding">The horizontal padding for the tracker area.</param>
        public static void StartTrackerArea(Rect rect, float y, float height, float padding = 3f) => GUILayout.BeginArea(new(padding, y, rect.width - (padding * 2), height), EditorStyles.objectFieldThumb);

        /// <summary>
        /// Compiles identifying, modification, and file size information for a save slot.
        /// </summary>
        /// <param name="name">The save slot identifier.</param>
        /// <param name="lastWrite">The date and time when the save slot was last modified.</param>
        /// <param name="fileSize">The size of the save slot file in bytes.</param>
        /// <returns>A newline-separated string containing the save slot identifier, last modified date and time, and readable
        /// file size.</returns>
        public static string CompileSlotInfo(string name, DateTime lastWrite, long fileSize, int keyCount)
        {
            // Extract the relevant information from the save slot
            string sourceName = "ID: " + name;
            string lastModified = "Last Modified: " + lastWrite.ToLocalTime().ToString("g");
            string size = "File Size: " + Sanctuary.Extensions.StringExtensions.GetReadableFileSize(fileSize);
            string keys = "Key Count: " + keyCount;

            // Combine the info into a string
            return $"{sourceName}\n{lastModified}\n{size} | {keys}";
        }

        /// <summary>
        /// Compiles formatted information about a save slot.
        /// </summary>
        /// <param name="name">The name of the save slot.</param>
        /// <param name="id">The identifier of the save slot.</param>
        /// <param name="creation">The creation time of the save slot.</param>
        /// <param name="lastWrite">The last save time of the save slot.</param>
        /// <param name="totalPlayTime">The total play time, in seconds.</param>
        /// <param name="fileSize">The save file size, in bytes.</param>
        /// <param name="schemaVersion">The save slot schema version.</param>
        /// <returns>A newline-separated string containing the save slot name, identifier, creation time, last save time, play time, file size, and schema version.</returns>
        public static string CompileAllInfo(string name, DateTime creation, DateTime lastWrite, double totalPlayTime, long fileSize, int keyCount, int schemaVersion)
        {
            // Extract the relevant information from the save slot
            string sourceName = "ID: " + name;
            // string startedAt = "Started At: " + creation.ToLocalTime().ToString("g");
            string lastModified = "Last Modified: " + lastWrite.ToLocalTime().ToString("g");
            // string playTime = "Total Play Time: " + TimeSpan.FromSeconds(totalPlayTime).ToString(@"hh\:mm\:ss");
            string size = "File Size: " + Sanctuary.Extensions.StringExtensions.GetReadableFileSize(fileSize);
            string keys = "Key Count: " + keyCount;
            string version = "Schema Version: " + schemaVersion;

            // Combine the info into a string
            return $"{sourceName} | {version} \n{lastModified}\n{size} | {keys}";
        }
    }

    public static class SavesFolderOpener
    {
        private const string MenuPath = "Tools/Sanctuary/";
        private const string ShortcutKey = "#_s";
        private const string DefaultFolderName = "Save_Data";

        [MenuItem(MenuPath + "Open Saves Folder " + ShortcutKey)]
        public static void OpenSavesFolder()
        {
            // Get the path to the saves folder
            string folderPath = Path.Combine(Application.persistentDataPath, DefaultFolderName);

            // Open the saves folder if it exists, otherwise log a warning
            if (Directory.Exists(folderPath))
            {
                // Open the folder in the file explorer
                System.Diagnostics.Process.Start(folderPath);
            }
            else
            {
                // Log a warning if the folder doesn't exist
                Debug.LogWarning($"[Sanctuary]: The saves folder doesn't exist yet. Creating the folder now at: {folderPath} and opening it.");

                // Create the saves folder
                Directory.CreateDirectory(folderPath);

                // Open the newly created folder
                System.Diagnostics.Process.Start(folderPath);
            }
        }

        [MenuItem(MenuPath + "Open Saves Folder " + ShortcutKey, true)]
        public static bool CanOpenSavesFolder() => !Application.isPlaying;
    }
}