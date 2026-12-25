using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Storage;
using Sanctuary.Serialization;
using Sanctuary.Editor.Attributes;
using Sanctuary.Editor.Extensions;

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

        private Dictionary<SaveManagerIdentifier, ShardStoreSource> Registry => SaveManagement.registry;

        [NonSerialized] private readonly SemaphoreSlim refreshLock = new(1, 1);

        #region Save Management Variables

        // Registered saves
        [NonSerialized] private ShardStore _selectedShard;
        [NonSerialized] private SaveSlotHeader _selectedHeader;
        [NonSerialized] private List<SaveSlotInfo> _slots;
        [NonSerialized] private List<SerializableGuid> _identifiers;

        // Registered stores
        [NonSerialized] private readonly Dictionary<SaveManager, bool> managerFoldouts = new();

        // Data caches
        [NonSerialized] private readonly Dictionary<string, string> _chunkNames = new();

        #endregion

        #region GUI Variables

        // Reorderable list for the store tracker section
        private ReorderableList trackerList;

        // Search string for filtering locations
        private string searchString = string.Empty;

        // Save slot data
        private Vector2 _slotsScrollPos = Vector2.zero;
        private bool showingSaveSlotOptions;
        private string selectedSlotId;

        // Current selections
        private string _currentChunk;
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

        private GUIStyle _sectionStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _listItemStyle;
        private GUIStyle _toolButtonStyle;
        private GUIStyle _saveSlotStyle;
        private GUIStyle _miniButtonStyle;

        #endregion

        #region Pointer Properties

        private bool HorizontalLayout => Screen.width > Screen.height;
        private bool HasSaves => _slots != null && _slots.Count > 0;
        private bool ShowLocation => SanctuaryEditorProcessor.showLocationWhenNamed;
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
        public static void ClearCache() => SaveManagement.ClearRegistry();

        private void OnEnable()
        {
            // Subscribe to the OnSaveCompleted and OnDeleteCompleted events to refresh the save slots when a save or delete operation is completed
            SaveManagement.OnSaveCompleted += Refresh;
            SaveManagement.OnDeleteCompleted += Refresh;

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
            SaveManagement.OnSaveCompleted -= Refresh;
            SaveManagement.OnDeleteCompleted -= Refresh;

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

                // If the currently selected slot is no longer in the refreshed list, clear the selection
                if (_slots == null || !_slots.Any(s => s.Slot == selectedSlotId))
                {
                    selectedSlotId = null;
                    _selectedShard = null;
                    _identifiers = null;
                    _currentChunk = null;
                    _currentLocation = null;
                }
                else
                {
                    // If the selected slot is still valid, reload its shard store
                    _selectedShard = await LoadCurrentShardStore(selectedSlotId, DefaultPath);
                    _identifiers = _selectedShard?.Select(s => s.Identifier).ToList() ?? new List<SerializableGuid>();

                    // Clear the current chunk and location when the slot changes
                    _currentChunk = null;
                    _currentLocation = null;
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
                    // Get the slot ID for the current save slot
                    string slotID = info.Slot;

                    // Draw the save slot button for the current save slot
                    DrawSaveSlot(info, slotID);

                    // If this save slot is selected, draw the save slot options
                    if (selectedSlotId == slotID)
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

        private static void DrawDynamicToolbar()
        {
            // Begin the horizontal toolbar layout
            GUILayout.BeginHorizontal(EditorStyles.toolbar);

            // Add some space at the start of the toolbar
            GUILayout.FlexibleSpace();

            // Invoke the registered toolbar button method
            OnDrawToolbar.Invoke();

            // Add some space at the end of the toolbar
            GUILayout.Space(4);

            // End the horizontal toolbar layout
            GUILayout.EndHorizontal();
        }

        #region Save Slot Methods

        private async void DrawSaveSlot(SaveSlotInfo info, string id)
        {
            // Combine the info into a string
            string combinedInfo = SaveSlotDrawerHelper.CompileSlotInfo(info.Slot, info.ModifiedUtc, info.TotalBytes, info.KeyCount);

            // Draw the button
            if (GUILayout.Button(combinedInfo, _saveSlotStyle))
            {
                // Toggle the save slot options
                if (selectedSlotId == id)
                {
                    // Toggle the save slot options if selecting the same slot
                    showingSaveSlotOptions = !showingSaveSlotOptions;
                }
                else
                {
                    // Set the current save slot ID to this slot's ID
                    selectedSlotId = id;

                    // Show the save slot options when selecting a new slot
                    showingSaveSlotOptions = true;

                    // Scroll to the top of the shards scroll view when selecting a new slot
                    _shardsScrollPos.y = 0f;
                }

                // Load the selected shard store for the selected slot
                _selectedShard = await LoadCurrentShardStore(selectedSlotId, DefaultPath);

                // Get the identifiers for the selected shard store
                _identifiers = _selectedShard?.Select(s => s.Identifier).ToList() ?? new List<SerializableGuid>();

                // Clear the current chunk and location when the slot changes
                _currentChunk = null;
                _currentLocation = null;
            }
        }

        // Need to decide if I need the extra information or not
        private void DrawSaveSlot(SaveSlotHeader header, SaveSlotInfo info)
        {          
            // Combine the info into a string
            string combinedInfo = SaveSlotDrawerHelper.CompileAllInfo(info.Slot, header.WrittenUtc, info.ModifiedUtc, 0, info.TotalBytes, info.KeyCount, header.FormatVersion);

            // Draw the button
            if (GUILayout.Button(combinedInfo, _saveSlotStyle))
            {
                // Toggle the save slot options
                if (selectedSlotId == info.Slot)
                {
                    // Toggle the save slot options if selecting the same slot
                    showingSaveSlotOptions = !showingSaveSlotOptions;
                }
                else
                {
                    // Set the current save slot ID to this slot's ID
                    selectedSlotId = info.Slot;

                    // Show the save slot options when selecting a new slot
                    showingSaveSlotOptions = true;
                }
            }
        }

        private async void DrawSaveSlotOptions(SaveManager manager, string id, ShardStore store)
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

        #endregion

        #region Helper Methods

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

        private bool TryGetSlotInfo(string slotName, out SaveManager manager, out ShardStore store)
        {
            var key = Registry.FirstOrDefault(kvp => kvp.Key.Matches(slotName)).Key;
            manager = key != null ? key.Manager : null;
            store = manager != null ? Registry[key].Store : null;
            return manager != null && store != null;
        }

        private async Task<ShardStore> LoadCurrentShardStore(string slotName, string path, string extension = DefaultExtension)
        {
            return await new SaveManagerBuilder()
            .WithSerializer(new UnityJsonSerializer(true))
            .WithLayout(new SingleFileSaveLayout(new FileStorage(path, extension)))
            .Build().LoadAsStoreAsync(slotName);
        }

        private async Task<List<SaveSlotInfo>> RefreshSlots(string path, string extension = DefaultExtension)
        {
            var storage = new FileStorage(path, extension);
            var layout = new SingleFileSaveLayout(storage);
            var browser = new SaveSlotBrowser(storage, layout);
            var slots = new List<SaveSlotInfo>();
            await browser.PopulateAsync(slots);
            return slots;
        }

        #endregion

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
                // Define a style for the empty state message
                var emptyStateStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    stretchHeight = true
                };

                // Display a message when no saves are found
                GUILayout.Box("No existing save managers found.\nOnce created, they'll appear in this window.", emptyStateStyle);
            }
            else
            {
                // Reset the current chunk and location if the selected save changes
                if (EditorGUI.EndChangeCheck())
                {
                    // Clear cached formatted data when switching saves
                    _currentChunk = null;

                    // Reset the current location when the chunk changes
                    _currentLocation = null;
                }

                //// Get the composite save data
                // SaveData composite = ISaveDataExtensions.Combine(new SaveData(), saveManagers.Select(s => s.Data));

                // Determine the save data to display based on filtering
                //ISaveData data = null; // FilterFiles ? currentManager.Data : composite;

                // Get the save data for the selected slot
                ShardStore data = _selectedShard;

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

            // Start the area for the shards section
            var shardsRect = SaveSlotDrawerHelper.StartLocationArea(HorizontalLayout, dataSplit, yPosition, height);

            // Render the shards GUI
            ShardsGUI(data);

            // End the area for the shards section
            GUILayout.EndArea();

            // Create a draggable splitter at the right edge of the shards and locations section for the data section
            SaveSlotDrawerHelper.CreateDataSplitter(this, HorizontalLayout, dataSectionRect, new Vector2(shardsRect.width, shardsRect.y), minDataSplit, spacing, height, ref dataSplit, ref resizingData);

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
                _currentChunk ??= id;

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
                string showingLocations = id == _currentChunk && showNestedLocations ? "▼ " : "▶ ";

                // Create a list item for each chunk, if clicked, set it as the current chunk
                if (ListItem(id, showingLocations + chunkName, _currentChunk))
                {
                    // Set the clicked chunk as the current chunk
                    _currentChunk = id;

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

            // Display the header for the chunks section
            Header("Shards");

            // Set up a scroll view for the chunks list
            _shardsScrollPos = EditorGUILayout.BeginScrollView(_shardsScrollPos);

            // Iterate through each chunk ID in the save data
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

        private void DataGUI(ShardStore data)
        {
            // Display the header for the data section
            Header("Data: " + _currentLocation?.ToString());

            // Set up a scroll view for the data display areas
            _dataScrollPos = EditorGUILayout.BeginScrollView(_dataScrollPos);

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
                    var formatted = Newtonsoft.Json.JsonConvert.SerializeObject(value, settings);
#else
                    // Convert the data to a string for display
                    var formatted = JsonUtility.ToJson(value, true);
#endif

                    // Disable editing of the text area to prevent focusing the text area and modifying the data
                    EditorGUI.BeginDisabledGroup(true);

                    // Display the formatted data in a text area
                    EditorGUILayout.TextArea(formatted, GUILayout.ExpandHeight(true));

                    // Re-enable GUI after displaying the text area
                    EditorGUI.EndDisabledGroup();
                }
            }

            // End the scroll view
            EditorGUILayout.EndScrollView();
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

            // End the horizontal layout
            EditorGUILayout.EndHorizontal();

            // Re-enable GUI
            GUI.enabled = true;
        }

        private void StoreTrackerGUI()
        {
            // If the registered stores dictionary is empty, display a message indicating that there are no save stores registered
            if (Registry == null || Registry.Count == 0)
            {
                // Define a style for the empty state message, which is centered and stretches to fill the available height and width of the window
                var emptyStateStyle = new GUIStyle(EditorStyles.wordWrappedLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    stretchHeight = true
                };

                // Display a message indicating that there are no save stores registered
                GUILayout.Box("No save stores registered with the Sanctuary system.\nOnce created, they'll appear in this window.", emptyStateStyle);

                // Clear the current manager foldouts to reset the state of the manager list
                managerFoldouts.Clear();

                // Return early to avoid displaying an empty list
                return;
            }

            // Add some space between the label and the list of save stores
            if (!HorizontalLayout) GUILayout.Space(3f);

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

            // If the manager foldouts dictionary is empty, initialize it with the registered managers
            if (managerFoldouts.Count != Registry.Count)
            {
                // Clear the manager foldouts dictionary to avoid stale data
                managerFoldouts.Clear();

                // Iterate through the registered stores to initialize the manager foldouts
                foreach (var kvp in Registry)
                {
                    // Get the save manager from the registered stores
                    var id = kvp.Key;

                    // Initialize the foldout state for the manager to false (collapsed)
                    if (id.Manager != null) managerFoldouts[id.Manager] = false;
                }
            }

            // Start a scroll view to display the list of save stores
            _storeScrollPos = EditorGUILayout.BeginScrollView(_storeScrollPos);

            // Display the list of save stores here
            foreach (var kvp in Registry)
            {
                // Get the save store and its associated manager from the dictionary
                var id = kvp.Key;
                var store = kvp.Value;

                // Display the name of the manager associated with the save store
                if (id.Manager != null)
                {
                    // Get the manager associated with the save store
                    var manager = id.Manager;

                    // Get the sources associated with the save store
                    var sources = id.Sources;

                    // Create a string that combines the manager's name and its type for display (May sort by scene name as well, if needed)
                    string managerName = store.Name + " (" + manager.GetType().Name + ")" + " | " + "Source Count: " + sources.Count;

                    // Draw a foldout for the list of save stores associated with the current manager
                    managerFoldouts[manager] = Foldout(managerName, managerFoldouts[manager]);

                    // Indent the foldout for better readability
                    EditorGUI.indentLevel++;

                    // If the foldout is expanded and there are save stores associated with the manager, display the list of save stores
                    if (managerFoldouts[manager])
                    {
                        // Initialize an index variable to keep track of the current save store being displayed
                        int index = 0;

                        // Iterate through the sources of the save store and display them
                        foreach (var source in sources)
                        {
                            // Create a string that combines the source object's name (if it exists) and the type of the save store for display
                            string sourceName = source != null ? source.name : store.GetType().Name;

                            // If the store name doesn't match the search string, skip displaying it
                            if (!string.IsNullOrEmpty(searchString) && !sourceName.ToLower().Contains(searchString.ToLower()))
                            {
                                // Increment the index for the next save store
                                index++;

                                // Skip displaying this save store since it doesn't match the search criteria
                                continue;
                            }

                            // Begin a horizontal layout for the save store list item
                            EditorGUILayout.BeginHorizontal();

                            // Draw a label for the index
                            EditorGUILayout.LabelField("Element " + index, GUILayout.Width(EditorGUIUtility.labelWidth));

                            // Display the source object of the save store if it exists, otherwise display "N/A" and the type of the save store
                            if (source != null) EditorGUILayout.ObjectField(source, typeof(UnityEngine.Object), true);
                            else EditorGUILayout.LabelField("Source: N/A | Type: " + store.GetType().Name);

                            // End the horizontal layout for the save store list item
                            EditorGUILayout.EndHorizontal();

                            // Increment the index for the next save store
                            index++;
                        }
                    }

                    // Reset the indent level after displaying the list of save stores
                    EditorGUI.indentLevel--;
                }

                // Add a space between the list of save stores for each manager
                EditorGUILayout.Separator();
            }

            // End the scroll view
            EditorGUILayout.EndScrollView();

            // End the area for the tracker section
            GUILayout.EndArea();
        }

        #endregion

        #region Save Slot Options

        // This is where I'll handle the configuration setting and possibly any migrations needed

        #endregion

        #region GUI Helper Methods

        private void Header(string label) => GUILayout.Box(label, _headerStyle);

        private void HorizontalLine() => EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        private void SectionToolbar(float width = -1) => _selectedSectionIndex = Tabs(sectionNames, _selectedSectionIndex, ref searchString, width);

        private void CreateTrackerList(Dictionary<SaveManagerIdentifier, ShardStoreSource> registry)
        {
            // Return early if the handle is null
            if (registry == null || !registry.Any()) return;

            //// Create a serialized object for the AreaHandle
            //SerializedObject serializedObject = new(registry);

            //// Update the serialized object to reflect the current state of the AreaHandle
            //serializedObject.Update();

            //// Find the connections property in the serialized object
            //SerializedProperty connectionsProperty = serializedObject.FindProperty(nameof(AreaHandle.connections));

            //// Define a method to filter connections based on the search string
            //bool Filtered(Connection connection) => !string.IsNullOrEmpty(searchString) && !connection.connectionName.ToLower().Contains(searchString.ToLower());

            //// Create a ReorderableList for the connections property, temporarily disabling the add and remove buttons because the seem to be causing issues with the serialized object and the connections list not updating correctly
            //trackerList = new ReorderableList(serializedObject, connectionsProperty, true, true, displayAddButton: true, displayRemoveButton: true)
            //{
            //    // Define how the header of the list should be drawn
            //    drawHeaderCallback = rect => EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight), "Connections"),

            //    // Define what happens when the add button is clicked
            //    onAddCallback = (ReorderableList l) =>
            //    {
            //        // Apply the modified properties to the serialized object
            //        serializedObject.ApplyModifiedProperties();

            //        // Refresh the editor window to reflect the changes in the connections list
            //        Refresh();
            //    },

            //    // Define what happens when the remove button is clicked
            //    onRemoveCallback = (ReorderableList l) =>
            //    {
            //        //// Record the removal of the selected connection for undo functionality
            //        //Undo.RecordObject(handle, "Removed Connection At Index " + l.index);

            //        // Mark the serialized object as dirty to ensure changes are saved
            //        serializedObject.SetIsDifferentCacheDirty();

            //        // Apply the modified properties to the serialized object
            //        serializedObject.ApplyModifiedProperties();

            //        // Refresh the editor window to reflect the changes in the connections list
            //        Refresh();
            //    },

            //    // Define what happens when the list is reordered
            //    onReorderCallback = (ReorderableList l) =>
            //    {
            //        //// Record the reordering of the connections list for undo functionality
            //        //Undo.RecordObject(handle, "Reordered Connections");

            //        // Mark the serialized object as dirty to ensure changes are saved
            //        serializedObject.SetIsDifferentCacheDirty();

            //        // Apply the modified properties to the serialized object
            //        serializedObject.ApplyModifiedProperties();

            //        // Refresh the editor window to reflect the changes in the connections list
            //        Refresh();
            //    },

            //    // Dynamically calculate the height of each element based on its properties
            //    elementHeightCallback = (int index) =>
            //    {
            //        // Get the connection at the current index
            //        var connection = handle.connections[index];

            //        // Check if the connection is null, if so, skip to the next connection
            //        if (connection == null) return EditorGUIUtility.singleLineHeight;

            //        // Skip connections that do not match the search string, if a search string is provided
            //        if (Filtered(connection)) return EditorGUIUtility.singleLineHeight + 5;

            //        // Check if the connection is closed
            //        bool connectionClosed = connection.Closed();

            //        // Check if the connection has a destination or an endpoint
            //        bool hasDestination = connection.HasDestination();
            //        bool hasEndpoint = connection.HasEndpoint();

            //        // Determine if the connection has either a destination or an endpoint
            //        bool hasEither = hasDestination || hasEndpoint;

            //        // Determine if the connection is folded (collapsed) in the UI, which will set the height to a single line
            //        bool unfolded = foldouts[Connections.IndexOf(connection)];

            //        // If the connection is closed and has no destination or endpoint, draw a smaller height
            //        return EditorGUIUtility.singleLineHeight * (unfolded ? connectionClosed ? hasEither ? 7 : 4 : 5 : 1) + (unfolded ? 12 : 5);
            //    },

            //    // Define how each element in the list should be drawn
            //    drawElementCallback = (rect, index, isActive, isFocused) =>
            //    {
            //        // Get the connection at the current index
            //        var connection = handle.connections[index];

            //        // Check if the connection is null, if so, skip to the next connection
            //        if (connection == null) return;

            //        // Skip connections that do not match the search string, if a search string is provided
            //        if (Filtered(connection))
            //        {
            //            // Draw a label indicating that the connection is filtered out
            //            EditorGUI.LabelField(rect, $"Connection '{connection.connectionName}' filtered out by search.");

            //            // Add a space for better UI spacing
            //            return;
            //        }

            //        // Get the element at the current index
            //        var element = new SerializedObject(connection);

            //        #region Connection Properties

            //        // Adjust the rect for better spacing
            //        rect.y += 2;

            //        // Adjust this value for more or less spacing
            //        int spacing = 2;

            //        // Adjust this value for the width of the buttons
            //        int buttonWidth = 25;

            //        // Calculate the indent for the foldout properties, which will be used to offset the property fields when the connection is folded
            //        int indent = 20;

            //        // Calculate the width for the property fields, leaving space for buttons and arrow icon
            //        float width = rect.width - buttonWidth - indent - spacing;

            //        // Get the serialized property for the current connection at the specified index
            //        var current = connectionsList.serializedProperty.GetArrayElementAtIndex(index);

            //        // Check if the current property is null, if so, skip to the next connection
            //        if (current == null) return;

            //        // Get the properties of the Connection object
            //        var type = element.FindProperty(nameof(Connection.connectionType));
            //        var destination = element.FindProperty(nameof(Connection.destination));
            //        var transitionIn = element.FindProperty(nameof(Connection.transitionIn));
            //        var transitionOut = element.FindProperty(nameof(Connection.transitionOut));

            //        #endregion

            //        #region Element Header

            //        // Create a separate width for the property fields, leaving space for three buttons on the right side of the element, which will be used for connection actions
            //        var elementWidth = rect.width - indent - ((buttonWidth - spacing) * 3.5f);

            //        // Get the rects for each property field, offsetting them based on the foldout state and spacing
            //        var elementRect = new Rect(rect.x + indent, rect.y, elementWidth, EditorGUIUtility.singleLineHeight);

            //        // Check if the connection is valid before allowing us to load the scene
            //        if (!connection.IsValid) GUI.contentColor = InvalidColor;

            //        // Draw the properties
            //        EditorGUI.PropertyField(elementRect, current);

            //        // Reset the color if the connection was marked it invalid
            //        if (!connection.IsValid) GUI.contentColor = Color.white;

            //        #endregion

            //        #region Element Buttons

            //        // Create a style for the mini buttons used for connection actions
            //        var buttonStyle = new GUIStyle(EditorStyles.miniButton)
            //        {
            //            // Set the padding for the button
            //            padding = new RectOffset(0, 0, 1, 1),

            //            // Set fixed height and width for the button
            //            fixedHeight = EditorGUIUtility.singleLineHeight,
            //            fixedWidth = buttonWidth
            //        };

            //        // Create a style for the select button based on the mini button style
            //        var selectStyle = new GUIStyle(buttonStyle) { padding = new RectOffset(0, 2, 0, 2) };

            //        // Create GUIContent for the select button
            //        var selectContent = new GUIContent(_selectContent)
            //        {
            //            tooltip = "Select the connection object"
            //        };

            //        // Calculate the rect for the select button, positioned to the right of the property fields
            //        var selectRect = new Rect(rect.x + indent + elementWidth + spacing, rect.y, buttonWidth, EditorGUIUtility.singleLineHeight);

            //        // Add a button to select the connection object
            //        if (GUI.Button(selectRect, selectContent, selectStyle)) Selection.activeObject = connection;

            //        // Create GUIContent for the load area button
            //        var loadContent = new GUIContent(EditorGUIUtility.FindTexture(ToImagePath("LoadArea")), $"Load the area for {connection.connectionName}");

            //        // Check if the connection is valid before allowing us to load the scene
            //        if (!connection.IsValid) GUI.contentColor = InvalidColor;

            //        // Calculate the rect for the load area button, positioned to the right of the select button
            //        var loadRect = new Rect(rect.x + indent + elementWidth + spacing + buttonWidth + spacing, rect.y, buttonWidth, EditorGUIUtility.singleLineHeight);

            //        // Draw a load area button to test loading the area for the impassable handle
            //        if (GUI.Button(loadRect, loadContent, buttonStyle)) LoadArea(handle, connection);

            //        // Reset the color if the connection was marked it invalid
            //        if (!connection.IsValid) GUI.contentColor = Color.white;

            //        // Get the icon and tooltip for the load destination button
            //        var loadDestinationContent = new GUIContent(EditorGUIUtility.FindTexture(ToImagePath("LoadDestination")), $"Load the destination area for this {connection.connectionName}");

            //        // Check if the connection is valid before allowing us to load the scene
            //        if (!connection.IsValid) GUI.contentColor = InvalidColor;

            //        // Calculate the rect for the load destination button, positioned to the right of the load area button
            //        var loadDestinationRect = new Rect(rect.x + indent + elementWidth + spacing + (buttonWidth + spacing) * 2, rect.y, buttonWidth, EditorGUIUtility.singleLineHeight);

            //        // Add a button to load the destination when clicked
            //        if (GUI.Button(loadDestinationRect, loadDestinationContent, buttonStyle)) LoadDestination(connection);

            //        // Reset the color if the connection was marked it invalid
            //        if (!connection.IsValid) GUI.contentColor = Color.white;

            //        #endregion

            //        #region Connection Foldout

            //        // Check if the connection is closed
            //        bool connectionClosed = connection.Closed();

            //        // Determine if the connection is folded (collapsed) in the UI, which will set the height to a single line
            //        int foldoutIndex = Connections.IndexOf(connection);

            //        // Create a rect for the foldout, positioned to the left of the property fields
            //        var foldoutRect = new Rect(rect.x, rect.y, buttonWidth, EditorGUIUtility.singleLineHeight);

            //        // Draw a foldout for the connection properties, allowing the user to expand or collapse the connection details
            //        foldouts[foldoutIndex] = EditorGUI.Foldout(foldoutRect, foldouts[foldoutIndex], string.Empty);

            //        // Draw the foldout properties if the connection is unfolded
            //        if (foldouts[foldoutIndex])
            //        {
            //            // Create rects for the connection type, transition in, transition out, and destination properties, positioned below the foldout
            //            var typeRect = new Rect(rect.x + indent, rect.y + EditorGUIUtility.singleLineHeight + spacing, width, EditorGUIUtility.singleLineHeight);
            //            var destinationRect = typeRect.AddY(EditorGUIUtility.singleLineHeight + spacing);
            //            var transitionInRect = destinationRect.AddY(connectionClosed ? 0 : EditorGUIUtility.singleLineHeight + spacing);
            //            var transitionOutRect = transitionInRect.AddY(EditorGUIUtility.singleLineHeight + spacing);

            //            // Draw the connection type, transition in, and transition out properties
            //            EditorGUI.PropertyField(typeRect, type);
            //            EditorGUI.PropertyField(transitionInRect, transitionIn);
            //            EditorGUI.PropertyField(transitionOutRect, transitionOut);

            //            // If the connection is closed, do not allow editing of the destination and endpoint properties
            //            if (!connectionClosed) EditorGUI.PropertyField(destinationRect, destination);

            //            #region Connection Action Buttons

            //            // Create rects for the buttons, positioned to the right of the property fields
            //            var buttonRect = new Rect(rect.x + indent + width + spacing, rect.y + EditorGUIUtility.singleLineHeight + spacing, buttonWidth, EditorGUIUtility.singleLineHeight);

            //            // Draw a button to select the destination area for the connection, which will highlight the area in the World Traveler window
            //            if (GUI.Button(buttonRect, _selectContent, selectStyle)) SelectAreaHandle(AreaHandles.IndexOf(connection.destination.Area));

            //            // Move the buttonRect down for the next button
            //            buttonRect.y += EditorGUIUtility.singleLineHeight + spacing;

            //            // Display buttons to set a two-way connection
            //            var refreshContent = new GUIContent(EditorGUIUtility.FindTexture(ToImagePath("Sync")))
            //            {
            //                tooltip = "Set Two-Way Connection"
            //            };

            //            // Draw a button to set the connection to a two-way connection, which will sync the endpoint link
            //            if (GUI.Button(buttonRect, refreshContent, buttonStyle))
            //            {
            //                // Sync the endpoint link to set the connection to a two-way connection
            //                connection.SyncEndpointLink();

            //                // Apply the modified properties to the serialized object
            //                element.ApplyModifiedProperties();
            //            }

            //            // Move the buttonRect down for the next button
            //            buttonRect.y += EditorGUIUtility.singleLineHeight + spacing;

            //            // Get the GUIContent for the close button and set its tooltip
            //            var closeSingleContent = new GUIContent(EditorGUIUtility.FindTexture(ToImagePath("OneWay")))
            //            {
            //                tooltip = "Set Endpoint to Closed"
            //            };

            //            // Draw a button to set the endpoint to closed, which will set the connection type to closed 
            //            if (GUI.Button(buttonRect, closeSingleContent, buttonStyle))
            //            {
            //                // Get the endpoint connection for the current connection
            //                var endpointConnection = connection.GetEndpoint();

            //                // Set the connection type to closed, which will prevent the connection from being used
            //                endpointConnection.SetConnectionType(ConnectionType.Closed);

            //                // Apply the modified properties to the serialized object for the endpoint connection
            //                var endpointElement = new SerializedObject(endpointConnection);

            //                // Apply the modified properties to the serialized object
            //                endpointElement.ApplyModifiedProperties();
            //            }

            //            // Move the buttonRect down for the next button
            //            buttonRect.y += EditorGUIUtility.singleLineHeight + spacing;

            //            // Get the GUIContent for the refresh button and set its tooltip
            //            var refreshSingleContent = new GUIContent(EditorGUIUtility.FindTexture(ToImagePath("Refresh")))
            //            {
            //                tooltip = "Refresh Connection"
            //            };

            //            // Draw a button to refresh the connection, which will update the destination and endpoint properties
            //            if (GUI.Button(buttonRect, refreshSingleContent, buttonStyle))
            //            {
            //                // Refresh the connection to update the destination and endpoint properties
            //                connection.Refresh();

            //                // Apply the modified properties to the serialized object
            //                element.ApplyModifiedProperties();
            //            }

            //            // If the connection is closed but still has a destination or endpoint, display a warning message
            //            if (connectionClosed && (connection.HasDestination() || connection.HasEndpoint()))
            //            {
            //                // Create strings to determine if the connection has a destination or endpoint for the warning message
            //                string hasDestination = connection.HasDestination() ? "has a destination" : string.Empty;
            //                string hasEndpoint = connection.HasEndpoint() ? "has a endpoint" : string.Empty;
            //                string and = (connection.HasDestination() && connection.HasEndpoint()) ? " and " : string.Empty;
            //                string isPlural = (connection.HasDestination() && connection.HasEndpoint()) ? "them" : "it";

            //                // Create a rect for the warning message, positioned below the property fields and buttons
            //                var warningRect = new Rect(rect.x + indent, rect.y + (EditorGUIUtility.singleLineHeight + spacing) * 4, width, EditorGUIUtility.singleLineHeight * 2);

            //                // Display a warning message if the connection is closed
            //                EditorGUI.HelpBox(warningRect, $"This connection is closed but {hasDestination}{and}{hasEndpoint}.\nPlease clear {isPlural} to avoid issues with unwanted loading.", MessageType.Warning);

            //                // Create a rect for the clear button, positioned below the warning message
            //                var clearButtonRect = new Rect(rect.x + indent, warningRect.y + warningRect.height + spacing, width, EditorGUIUtility.singleLineHeight);

            //                // Display a button to clear the destination
            //                if (GUI.Button(clearButtonRect, "Clear Destination"))
            //                {
            //                    // Clear the destination in the connection
            //                    connection.destination = ConnectionReference.None;

            //                    // Refresh the connection to update the destination and endpoint properties
            //                    connection.Refresh();

            //                    // Apply the modified properties to the serialized object
            //                    element.ApplyModifiedProperties();
            //                }
            //            }

            //            #endregion
            //        }

            //        #endregion

            //        // Apply the modified properties to the serialized object
            //        element.ApplyModifiedProperties();
            //    }
            //};

            //// Apply the modified properties to the serialized object
            //serializedObject.ApplyModifiedProperties();
        }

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
                fixedHeight = 32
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
                fixedHeight = (EditorGUIUtility.singleLineHeight + 3) * 3,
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
            _sectionStyle = null;
            _headerStyle = null;
            _listItemStyle = null;
            _toolButtonStyle = null;
            _saveSlotStyle = null;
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
        public static void StartTrackerArea(Rect rect, float y, float height, float padding = 3f)
        {
            // Get the rect for the data section
            var trackerRect = new Rect(padding, y, rect.width - (padding * 2), height);

            // Create an area for the data section
            GUILayout.BeginArea(trackerRect, EditorStyles.objectFieldThumb);
        }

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
            string startedAt = "Started At: " + creation.ToString("g");
            string lastModified = "Last Modified: " + lastWrite.ToLocalTime().ToString("g");
            string playTime = "Total Play Time: " + TimeSpan.FromSeconds(totalPlayTime).ToString(@"hh\:mm\:ss");
            string size = "File Size: " + Sanctuary.Extensions.StringExtensions.GetReadableFileSize(fileSize);
            string keys = "Key Count: " + keyCount;
            string version = "Schema Version: " + schemaVersion;

            // Combine the info into a string
            return $"{sourceName}\n{startedAt}\n{lastModified}\n{playTime}\n{size} | {keys}\n{version}";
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