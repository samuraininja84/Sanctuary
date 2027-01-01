using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using Sanctuary.Core;
using Sanctuary.Tracking;
using Sanctuary.Attributes;
using Sanctuary.Serialization;
using Sanctuary.Editor.Attributes;
using Sanctuary.Editor.Extensions;
using Sanctuary.Configuration.Layout;
using Sanctuary.Configuration.Storage;
using Sanctuary.Configuration.Serialization;
#if PERSISTENCE_HAS_UNITASK
using TaskType = Cysharp.Threading.Tasks.UniTask;
using ShardStoreTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.ShardStore>;
using SaveSlotHeaderTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.SaveSlotHeader>;
using MetadataTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.Core.SlotMetadata>;
using SaveSlotInfoListTask = Cysharp.Threading.Tasks.UniTask<System.Collections.Generic.List<Sanctuary.SaveSlotInfo>>;
#else
using TaskType = System.Threading.Tasks.Task;
using ShardStoreTask = System.Threading.Tasks.Task<Sanctuary.ShardStore>;
using SaveSlotHeaderTask = System.Threading.Tasks.Task<Sanctuary.SaveSlotHeader>;
using MetadataTask = System.Threading.Tasks.Task<Sanctuary.Core.SlotMetadata>;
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

        private HashSet<ISerializerConfiguration> Registry => SaveableTracking.registry;

        #region Save Management Variables

        // Registered saves
        [NonSerialized] private ShardStore _selectedStore;
        [NonSerialized] private SaveSlotHeader _selectedHeader;
        [NonSerialized] private SlotMetadata _selectedMetadata;
        [NonSerialized] private List<SaveSlotInfo> _slots;
        [NonSerialized] private List<SerializableGuid> _identifiers;

        // Data caches
        [NonSerialized] private readonly Dictionary<string, string> _chunkNames = new();

        // Reorderable list for the store tracker section
        [NonSerialized] private ReorderableList trackerList, shardsList = null;
        [NonSerialized] private readonly Dictionary<SaveManager, bool> foldouts = new();

        [NonSerialized] private readonly SemaphoreSlim refreshLock = new(1, 1);

        // Toolbar event
        private static event Action OnDrawToolbar = delegate { };

        // Tabs for the two main sections
        private static readonly string[] sectionNames = new string[] { 
            "Data Viewer", 
            "Store Tracker", 
            "Configuration" 
        };

        private static readonly string[] dataNames = new string[] {
            "Shard Data",
            "Metadata"
        };

        #endregion

        #region Save Management Configuration

        // The SerializedObject and SerializedProperty instances are used to manage the serialized state of the configuration fields in the editor window.
        [NonSerialized] private SerializedObject _serialized;
        [NonSerialized] private SerializedProperty _storageProperty;
        [NonSerialized] private SerializedProperty _layoutProperty;
        [NonSerialized] private SerializedProperty _serializerProperty;
        [NonSerialized] private SerializedProperty _migrationProperty;

        // Survives domain reloads and editor restarts through the layout file.
        // Only the configuration lives here — see the NonSerialized block for why the rest must not.
        [SerializeReference, SubclassPicker] private IStorageDescriptor _storage;
        [SerializeReference, SubclassPicker] private ISaveLayoutDescriptor _layout;
        [SerializeReference, SubclassPicker] private ISerializerDescriptor _serializer;
        [SerializeReference, SubclassPicker] private IMigrationRegistryDescriptor _migrations;
        [NonSerialized] private ISaveLayout _activeLayout;
        [NonSerialized] private SaveSlotBrowser _browser;
        [NonSerialized] private SaveManager _manager;

        #endregion

        #region GUI Variables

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
        private int _selectedDataIndex;

        // Scroll positions for the two main data viewing sections
        private Vector2 _shardsScrollPos;
        private Vector2 _dataScrollPos;

        // Scroll position for the store tracker section
        private Vector2 _trackerScrollPos;

        // Scroll position for the configuration section
        private Vector2 _configScrollPos;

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

        #endregion

        [MenuItem(MenuPath + "Editor")]
        private static void Open()
        {
            // Get or create the Sanctuary Editor window
            SanctuaryEditor window = GetWindow<SanctuaryEditor>("Sanctuary");

            // Find the icon texture
            Texture icon = EditorGUIUtility.FindTexture("Assets/Plugins/Sanctuary/Editor/EditorRelisteners/SanctuaryWindow.png");

            // Set the window icon
            window.titleContent = new GUIContent("Sanctuary", icon);
        }

        [MenuItem(MenuPath + "Clear Cache")]
        public static void ClearCache() => SaveableTracking.ClearRegistry();

        private void OnEnable()
        {
            // Initialize the SerializedObject for this editor window to manage the serialized state of the configuration fields
            _serialized = new SerializedObject(this);

            // Find the serialized properties for the configuration fields
            _storageProperty = _serialized.FindProperty(nameof(_storage));
            _layoutProperty = _serialized.FindProperty(nameof(_layout));
            _serializerProperty = _serialized.FindProperty(nameof(_serializer));
            _migrationProperty = _serialized.FindProperty(nameof(_migrations));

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

        private void OnGUI()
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
                // Create a SaveSlotBrowser instance to interact with the save slots
                _browser = CreateBrowser();

                // Create a SaveManager instance to manage the save slots
                _manager = CreateManager();

                // Refresh the list of save slots from the default path
                _slots = await RefreshSlots(_browser);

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

                // Repaint the window when it gains focus
                Repaint();
            }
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
                        if (TryGetConfig(slotID, out var configuration))
                        {
                            // Set the slot name for the configuration based on the selected save slot ID to ensure that the save/load/delete operations are performed on the correct save slot
                            configuration.SetSlotName(slotID);

                            // Draw the save slot options for the selected save slot
                            DrawSaveSlotOptions(configuration);
                        }
                        else
                        {
                            // Show the help box indicating that the save slot could not be found
                            EditorGUILayout.HelpBox($"A configuration for '{slotID}' could not be found in the registry.\nPlease register the configuration in the registry.", MessageType.Warning);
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
            string combinedInfo = SaveSlotDrawerHelper.CompileAllInfo(info, header);

            // Draw the button
            if (GUILayout.Button(combinedInfo, _expandedSaveSlotStyle)) await HandleSelection(info);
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

            // Disable GUI if there are no existing saves
            EditorGUI.BeginDisabledGroup(HasSaves);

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
            EditorGUI.EndDisabledGroup();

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

        private void DrawSaveSlotOptions(ISerializerConfiguration configuration)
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
            if (GUILayout.Button(overwriteContent, _miniButtonStyle)) Save(configuration);

            // Draw a mini button to load this save
            if (GUILayout.Button(loadContent, _miniButtonStyle)) Load(configuration);

            // Draw a mini button to delete this save
            if (GUILayout.Button(deleteContent, _miniButtonStyle)) Delete(configuration);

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

            // Draw the configuration header for the configuration section
            DrawConfigurationHeader();

            // Add a space between the label and the list of save stores
            EditorGUILayout.Separator();

            // Draw the config options here
            ConfigurationGUI();

            // Push the section toolbar to the bottom of the section
            GUILayout.FlexibleSpace();

            // Add some space between the edge and the search field
            EditorGUILayout.BeginHorizontal();

            // Add some space between the edge and the search field
            GUILayout.Space(3f);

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
            // Set up a scroll view for the data display areas
            _dataScrollPos = EditorGUILayout.BeginScrollView(_dataScrollPos);

            // Render the data or metadata GUI based on the selected index
            switch (_selectedDataIndex)
            {
                case 0: // Render the data for the selected save slot, either filtered or raw based on the FilterData setting
                    Header(FilterData ? "Data: " + _currentLocation?.ToString() : "Data: All Locations");
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.TextArea(FilterData ? FilteredData(data) : RawData(data, searchString), GUILayout.ExpandHeight(true));
                    EditorGUI.EndDisabledGroup();
                    break;
                case 1: // Render the metadata GUI for the selected save slot
                    MetadataGUI(_selectedMetadata);
                    break;
            }

            // End the scroll view
            EditorGUILayout.EndScrollView();

            // Draw the data toolbar for switching between data and metadata views
            DataToolbar();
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

        private void MetadataGUI(SlotMetadata metadata)
        {
            // Display the header for the metadata section
            Header("Metadata");

            // Display a message based on the state of the metadata
            switch (metadata.State)
            {
                case SlotMetadataState.None:
                    EditorGUILayout.HelpBox("No metadata found for this save slot.", MessageType.Info);
                    break;
                case SlotMetadataState.Unverified:
                    EditorGUILayout.HelpBox("Metadata is unverified. Please verify the metadata to ensure its integrity.", MessageType.Warning);
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.TextArea(FormatMetadata(metadata), GUILayout.ExpandHeight(true));
                    EditorGUI.EndDisabledGroup();
                    break;
                case SlotMetadataState.Stale:
                    EditorGUILayout.HelpBox("Metadata is stale. Please refresh the metadata to ensure it is up-to-date.", MessageType.Warning);
                    break;
                case SlotMetadataState.Matches:
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.TextArea(FormatMetadata(metadata), GUILayout.ExpandHeight(true));
                    EditorGUI.EndDisabledGroup();
                    break;
            }
        }

        private string FormatMetadata(SlotMetadata metadata)
        {
            // Convert the metadata data to a UTF-8 string for display
            var value = Encoding.UTF8.GetString(metadata.Data.AsReadOnlySpan());

#if PERSISTENCE_HAS_NEWTONSOFT
            // Convert the data to a formatted JSON string for display
            return Newtonsoft.Json.Linq.JToken.Parse(value).ToString(Newtonsoft.Json.Formatting.Indented);
#else
            // Convert the data to a string for display
            return value;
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

            // Create clear tracking content
            var clearContent = EditorGUIUtility.IconContent("d_Grid.EraserTool");
            clearContent.tooltip = "Clear all registered save stores from the Sanctuary system";

            // Draw a button to clear all registered save stores from the Sanctuary system
            if (GUILayout.Button(clearContent, _miniButtonStyle, GUILayout.Width(20f))) SaveableTracking.ClearRegistry();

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
                foreach (var value in Registry)
                {
                    // Get the save manager from the registered stores
                    var manager = value.Manager;

                    // Initialize the foldout state for the manager to false (collapsed)
                    if (manager != null) foldouts[manager] = false;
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
            _trackerScrollPos = EditorGUILayout.BeginScrollView(_trackerScrollPos);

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
            // Get the list of configurations from the registry and convert it to a list
            var configurations = Registry.ToList();

            // Define a method to filter identifiers based on the search string
            bool Filtered(string name) => !string.IsNullOrEmpty(searchString) && !name.ToLower().Contains(searchString.ToLower());

            // Create a ReorderableList for the configurations property
            trackerList = new ReorderableList(configurations, typeof(ISerializerConfiguration), draggable: false, displayHeader: true, displayAddButton: false, displayRemoveButton: false)
            {
                // Define how the header of the list should be drawn
                drawHeaderCallback = rect => EditorGUI.LabelField(new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight), "Tracked Configurations"),

                // Dynamically calculate the height of each element based on its properties
                elementHeightCallback = index =>
                {
                    // Get the configuration at the current index
                    var config = configurations.ElementAt(index);

                    // Get the corresponding manager object from the configuration
                    var manager = config.Manager;

                    // If the manager is null, return a single line height for the element
                    if (manager == null) return 0;

                    // If the store is null, return early to avoid drawing the element
                    if (!Registry.TryGetValue(config, out var store)) return 0;

                    // Get the listeners associated with the identifier
                    var listenerCount = 0;

                    // Iterate through the listeners of the configuration to count how many match the search criteria
                    foreach (var listener in config.Listeners)
                    {
                        // Create a string that combines the listener object's name (if it exists) and the type of the save store for display
                        string name = listener != null ? listener.Name : store.GetType().Name;

                        // Skip listener names that do not match the search string, if a search string is provided
                        if (Filtered(name)) continue;

                        // Increment the count of valid listeners that match the search criteria
                        listenerCount++;
                    }

                    // Determine if the identifier is folded (collapsed) in the UI, which will set the height to a single line
                    bool unfolded = foldouts[manager];

                    // Get the count of listeners associated with the identifier
                    int validListenerCount = Mathf.Max(1, listenerCount);

                    // Calculate the height offset for the property fields, which will be used to position the fields below the foldout
                    float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

                    // If the identifier is closed and has no listeners, return a single line height for the element
                    return height * (unfolded ? validListenerCount + 1 : 1);
                },

                // Define how each element in the list should be drawn
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    // Get the identifier at the current index
                    var id = configurations.ElementAt(index);

                    // Get the corresponding identifier object from the registry
                    var manager = id.Manager;

                    // If the manager is null, return early to avoid drawing the element
                    if (manager == null) return;

                    // If the store is null, return early to avoid drawing the element
                    if (!Registry.Contains(id)) return;

                    #region Rect and Layout Calculations

                    // Adjust the rect for better spacing
                    rect.y += 2;

                    // Calculate the height offset for the property fields, which will be used to position the fields below the foldout
                    float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

                    // Calculate the indent for the foldout properties, which will be used to offset the property fields when the identifier is folded
                    int indent = 20;

                    // Define the spacing between the foldout and the property fields, which will be used to position the fields below the foldout
                    float spacing = 3f;

                    // Initialize a button width for the select content and foldout properties, which will be used to position the buttons and foldout in the UI
                    int buttonWidth = 25;

                    // Calculate the width for the property fields, accounting for the indent and some additional spacing
                    float width = rect.width - indent - spacing;

                    // Check if the identifier has a source, which will determine the configuration display and interaction in the UI
                    var hasSource = id.Source != null;

                    // If the identifier has a source, reduce the width of the property fields to account for the select button, which will be displayed next to the identifier properties
                    var foldoutWidth = hasSource ? width - buttonWidth : width;

                    #endregion

                    #region Identifier Properties

                    // Create a string that combines the manager's name and its type for display (May sort by scene name as well, if needed)
                    string trackerItemName = id.Name + " (" + manager.GetType().Name + ")" + " | " + id.ToString();

                    // Get the rects for each property field, offsetting them based on the foldout state and spacing
                    var idRect = new Rect(rect.x + indent, rect.y, foldoutWidth, EditorGUIUtility.singleLineHeight);

                    // Draw the properties
                    EditorGUI.LabelField(idRect, trackerItemName);

                    // Check if the identifier has a source, which will determine whether to display the select button for the Configuration object
                    if (hasSource)
                    {
                        // Get the rect for the select button, offsetting it based on the foldout state and spacing
                        var selectRect = new Rect(rect.x + (rect.width - buttonWidth), rect.y, buttonWidth, EditorGUIUtility.singleLineHeight);

                        // Draw the select button for the Configuration object, allowing the user to select the configuration associated with the identifier
                        if (DrawSelectButton(selectRect, id.Source, "Select the Configuration object", _miniButtonStyle)) Selection.activeObject = id.Source;
                    }

                    #endregion

                    #region Foldout Properties

                    // Create a rect for the foldout, positioned to the left of the property fields
                    var foldoutRect = new Rect(rect.x, rect.y, foldoutWidth, EditorGUIUtility.singleLineHeight);

                    // Draw a foldout for the identifier properties, allowing the user to expand or collapse the identifier details
                    foldouts[manager] = EditorGUI.Foldout(foldoutRect, foldouts[manager], string.Empty);

                    // Draw the foldout properties if the identifier is unfolded
                    if (foldouts[manager])
                    {
                        // Get the listeners associated with the identifier
                        var listeners = id.Listeners;

                        // If there are no listeners associated with the save store, display a message indicating that there are no listeners for the current save store
                        if (listeners.Count == 0)
                        {
                            // Get the rect for the listener property, offsetting it based on the foldout state and spacing
                            var listenerRect = new Rect(rect.x + indent, rect.y + height, width, EditorGUIUtility.singleLineHeight);

                            // Display a message indicating that there are no listeners for the current save store
                            EditorGUI.LabelField(listenerRect, "Listener: N/A | Type: " + id.GetType().Name);
                        }
                        else
                        {
                            // Initialize an index variable to keep track of the current save store being displayed
                            int elementIndex = 0, positionIndex = 0;

                            // Iterate through the listeners of the save store and display them
                            foreach (var listener in listeners)
                            {
                                // Create a string that combines the listener object's name (if it exists) and the type of the save store for display
                                string listenerName = listener != null ? listener.Name : id.GetType().Name;

                                // If the store name doesn't match the search string, skip displaying it
                                if (Filtered(listenerName))
                                {
                                    // Increment the index for the next save store
                                    elementIndex++;

                                    // Skip displaying this save store since it doesn't match the search criteria
                                    continue;
                                }

                                // Calculate the y position for the listener property, offsetting it based on the foldout state and spacing
                                var listenerHeight = rect.y + ((positionIndex + 1) * height);

                                // Get the rect for the listener label, offsetting it based on the foldout state and spacing
                                var elementRect = new Rect(rect.x + indent, listenerHeight, EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);

                                // Draw a label for the element index, which indicates the position of the listener in the list
                                EditorGUI.LabelField(elementRect, "Element " + elementIndex);

                                // Get the rect for the listener property, offsetting it based on the foldout state and spacing
                                var listenerRect = new Rect(rect.x + indent + EditorGUIUtility.labelWidth, listenerHeight, width - EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);

                                // Draw the listener property field, allowing the user to view and interact with the listener object of the save store
                                if (listener is UnityEngine.Object listenerObj)
                                {
                                    // Adjust the width of the listener property field to account for the select button, which will be displayed next to the listener property
                                    listenerRect.width -= buttonWidth;

                                    // Display the listener object of the save store
                                    EditorGUI.BeginDisabledGroup(true);
                                    EditorGUI.ObjectField(listenerRect, listenerObj, typeof(UnityEngine.Object), true);
                                    EditorGUI.EndDisabledGroup();

                                    // Leave space for the select button if the listener is a UnityEngine.Object, which will allow the user to select the listener object in the Unity Editor
                                    var selectRect = new Rect(rect.x + (rect.width - buttonWidth), listenerHeight, buttonWidth, EditorGUIUtility.singleLineHeight);

                                    // Draw the select button for the Listener object, allowing the user to select the listener object in the Unity Editor
                                    if (DrawSelectButton(selectRect, listenerObj, "Select the Listener object", _miniButtonStyle)) Selection.activeObject = listenerObj;
                                }
                                else
                                {
                                    // Display the listener name of the save store if it is not a UnityEngine.Object
                                    EditorGUI.LabelField(listenerRect, listenerName);
                                }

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

        private static void RefreshTrackedBehaviours()
        {
            // Create a list to hold all saveable behaviours found in the loaded scenes
            var saveables = new List<ISaveableBehaviour>();

            // Iterate through all loaded scenes to find and register saveable behaviours
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                // Get all root objects in the current scene
                var rootObjs = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects();

                // Collect all saveable behaviours from the root objects in the scene, including inactive ones
                foreach (var root in rootObjs) saveables.AddRange(root.GetComponentsInChildren<ISaveableBehaviour>(false));

                // Register each saveable behaviour with the Sanctuary system
                foreach (var saveable in saveables.ToArray()) saveable.Register();
            }

            //// Collect and register all MonoBehaviour classes by the type ISaveableBehaviour
            //var (inactiveObjects, sortMode) = (FindObjectsInactive.Include, FindObjectsSortMode.None);
            //var saveables = FindObjectsByType<MonoBehaviour>(inactiveObjects, sortMode).OfType<ISaveableBehaviour>();

            //// Register each saveable behaviour with the Sanctuary system
            //foreach (var saveable in saveables.ToArray()) saveable.Register();

            // Remove all missing listeners from the Sanctuary system to ensure that only valid listeners are tracked
            SaveableTracking.RemoveAllMissing();
        }

        #endregion

        #region Save Slot Configuration

        private void DrawConfigurationHeader()
        {
            // Add some space between the edge and the search field
            GUILayout.Space(3f);

            // Add some space between the edge and the search field
            EditorGUILayout.BeginHorizontal();

            // Draw the config section header
            GUILayout.Box(sectionNames[2], _sectionStyle);

            // End the horizontal layout for the config section header
            EditorGUILayout.EndHorizontal();
        }
        
        // To Do: Add Import Support for changing storage, layout, or serializer types without losing existing saves
        private void ConfigurationGUI()
        {
            // Get the height of the header to account for it in the layout
            float header = EditorGUIUtility.singleLineHeight * 1.5f;

            // Space for the header and any additional spacing
            float gap = 25f;

            // Define the spacing between the chunks and data sections
            float spacing = 3f;

            // Calculate the width for the data section, accounting for the spacing on both sides
            float width = dataSectionRect.width - (spacing * 6);

            // Calculate the height for the data section, accounting for the header and spacing
            float height = dataSectionRect.height - (header + gap + spacing);

            // Calculate the y position for the data section, accounting for the header and spacing
            float y = spacing;

            // Update the serialized object to reflect any changes made in the inspector before drawing the configuration options
            _serialized.Update();

            // Start an area for the configuration section to display the configuration options for the save slot
            SaveSlotDrawerHelper.StartConfigurationArea(dataSectionRect, header + (spacing * 2), height - spacing);

            // Start a scroll view for the configuration options to allow scrolling if the content exceeds the available space
            _configScrollPos = EditorGUILayout.BeginScrollView(_configScrollPos);

            // Draw the configuration options for the save slot
            EditorGUILayout.BeginVertical();

            // Draw the layout property field for the save slot configuration
            y = DrawProperty(_layoutProperty, y, width, 5f, 2f);

            // Draw the storage property field for the save slot configuration
            y = DrawProperty(_storageProperty, y, width, 5f, 2f);

            // Draw the serializer property field for the save slot configuration
            y = DrawProperty(_serializerProperty, y, width, 5f, 2f);

            // Disable the migration property field
            EditorGUI.BeginDisabledGroup(true);

            // Draw the migration property field for the save slot configuration
            y = DrawProperty(_migrationProperty, y, width, 5f, 2f);

            // Re-enable the migration property field
            EditorGUI.EndDisabledGroup();

            // End the vertical layout for the configuration options
            EditorGUILayout.EndVertical();

            // End the scroll view for the configuration options
            EditorGUILayout.EndScrollView();

            // End the area for the configuration section
            GUILayout.EndArea();

            // Apply any modified properties to the serialized object to ensure changes are saved
            _serialized.ApplyModifiedProperties();
        }

        #endregion

        #region Save Slot Operations

        public void Create() => CreateSaveDataWindow.Show(Registry, _slots.Select(slot => slot.Slot).ToHashSet());

        private async void Save(ISerializerConfiguration configuration)
        {
            if (configuration == null) return;
            await configuration.SaveAsync();
            Refresh();
        }

        private async void Load(ISerializerConfiguration configuration)
        {
            if (configuration == null) return;
            await configuration.LoadAsync();
            Repaint();
        }

        private async void Delete(ISerializerConfiguration configuration)
        {
            if (configuration == null) return;
            await configuration.DeleteAsync();
            Refresh();
        }

        public async void DeleteAll()
        {
            // Get the list of slot names from the current slots to iterate through for deletion
            var slotNames = _slots.Select(slot => slot.Slot).ToList();

            // Iterate through each slot name and attempt to retrieve its configuration for deletion
            foreach (var slotName in slotNames)
            {
                // Attempt to retrieve the configuration for the current slot name from the registry
                if (TryGetConfig(slotName, out var configuration))
                {
                    // Set the slot name for the configuration to ensure the correct slot is targeted for deletion
                    configuration.SetSlotName(slotName);

                    // Delete the save slot asynchronously and await its completion to ensure proper deletion before proceeding to the next slot
                    await configuration.DeleteAsync();
                }
            }

            // Refresh the list of slots after deleting all save slots to ensure the UI reflects the changes
            Refresh();
        }

        #endregion

        #region Slot Helper Methods

        private bool TryGetConfig(string slotName, out ISerializerConfiguration configuration)
        {
            configuration = Registry.FirstOrDefault(value => value.Identifier.Matches(slotName));
            return configuration != null;
        }

        private async TaskType RetrieveSaveSlotInformation()
        {
            // If the browser or manager is null, return early to avoid attempting to retrieve save slot information
            if (_browser == null || _manager == null) return;

            // Load the selected header for the selected slot
            _selectedHeader = await GetCurrentHeader(_browser, _selectedSlotId);

            // Load the selected metadata for the selected slot
            _selectedMetadata = await GetCurrentMetadata(_browser, _selectedSlotId, null, true);

            // Load the selected shard store for the selected slot
            _selectedStore = await LoadCurrentShardStore(_manager, _selectedSlotId);

            // Get the identifiers for the selected shard store
            _identifiers = _selectedStore?.Select(s => s.Identifier).ToList() ?? new List<SerializableGuid>();

            // Clear the shards list 
            shardsList = null;

            // Clear the current shards and location when the slot changes
            _currentShards = null;
            _currentLocation = null;
        }

        private SaveSlotBrowser CreateBrowser()
        {
            // Create a SaveSlotBrowser instance if it doesn't already exist, using the configured storage and layout
            if (_storage == null || _layout == null)
            {
                Debug.LogError("Storage or Layout is not set. Please ensure both are configured before creating the SaveSlotBrowser.");
                return null;
            }

            // Use a try-catch block to handle any exceptions that may occur during the creation of the SaveSlotBrowser
            try
            {
                // Create the storage and layout instances using the configured storage and layout
                var builtStorage = _storage.Create();
                _activeLayout = _layout.Create(builtStorage);

                // Try to create the active layout and handle any exceptions that may occur during the creation process
                try
                {
                    _activeLayout = _layout.Create(builtStorage);
                }
                catch
                {
                    builtStorage.Dispose();
                    throw;
                }

                // Check if the active layout implements the ISlotKeyMapper interface, which is required for mapping slot keys to storage locations
                if (_activeLayout is not ISlotKeyMapper mapper)
                {
                    Debug.LogError("The selected layout does not implement ISlotKeyMapper. Please select a layout that implements this interface.");
                    return null;
                }

                // Create a SaveSlotBrowser instance using the built storage and the slot key mapper
                var browser = new SaveSlotBrowser(builtStorage, mapper);
                if (!browser.CanList)
                {
                    Debug.LogError($"{builtStorage.GetType().Name} cannot enumerate its keys, so its slots cannot be listed: it does not implement IListableStorage.");
                    return null;
                }

                // Return the created SaveSlotBrowser instance
                return browser;
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning("SaveSlotBrowser creation was canceled by the user.");
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to create SaveSlotBrowser: {ex.Message}");
                return null;
            }
            finally
            {
                Repaint();
            }
        }

        private SaveManager CreateManager()
        {
            // Create a SaveManager instance using the configured serializer, storage, and layout
            if (_serializer == null || _storage == null || _layout == null)
            {
                Debug.LogError("Serializer, Storage, or Layout is not set. Please ensure all are configured before creating the SaveManager.");
                return null;
            }

            // Use a try-catch block to handle any exceptions that may occur during the creation of the SaveManager
            try
            {
                // Create the storage instance using the configured storage
                var builtStorage = _storage.Create();

                // Try to create the active layout and handle any exceptions that may occur during the creation process
                try
                {
                    var builtLayout = _layout.Create(builtStorage);
                    if (_activeLayout != builtLayout) _activeLayout = builtLayout;
                }
                catch
                {
                    builtStorage.Dispose();
                    throw;
                }

                // Create the serializer instance using the configured serializer
                var builtSerializer = _serializer.Create();

                // Create the migration registry instance using the configured migrations
                var builtMigrations = _migrations?.Create();

                // Create a SaveManager instance using the built serializer, storage, and layout
                return new SaveManagerBuilder()
                    .WithLayout(_activeLayout)
                    .WithSerializer(builtSerializer)
                    .WithMigrations(builtMigrations)
                    .Build();
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning("SaveManager creation was canceled by the user.");
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to create SaveManager: {ex.Message}");
                return null;
            }
            finally
            {
                Repaint();
            }
        }

        private async ShardStoreTask LoadCurrentShardStore(SaveManager manager, string slotName) => await manager.LoadAsStoreAsync(slotName);

        private async SaveSlotHeaderTask GetCurrentHeader(SaveSlotBrowser browser, string slotName) => await browser.ReadHeaderAsync(slotName);

        private async MetadataTask GetCurrentMetadata(SaveSlotBrowser browser, string slotName, string version, bool verify) => await browser.ReadMetadataAsync(slotName, version, verify);

        private async SaveSlotInfoListTask RefreshSlots(SaveSlotBrowser browser)
        {
            var slots = new List<SaveSlotInfo>();
            await browser.PopulateAsync(slots);
            slots.Sort(ByRecencyThenName);
            return slots;
        }

        // Newest first, because "which save is current" is the question a viewer exists to answer; name breaks ties so the order is stable when nothing reports a time.
        private static readonly Comparison<SaveSlotInfo> ByRecencyThenName = static (left, right) =>
        {
            var byTime = right.ModifiedUtcTicks.CompareTo(left.ModifiedUtcTicks);
            return byTime != 0 ? byTime : string.CompareOrdinal(left.Slot, right.Slot);
        };

        #endregion

        #region GUI Helper Methods

        private void Header(string label) => GUILayout.Box(label, _headerStyle);

        private void HorizontalLine() => EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        private void SectionToolbar(float width = -1) => _selectedSectionIndex = SectionTabs(sectionNames, _selectedSectionIndex, ref searchString, width);

        private void DataToolbar(float width = -1) => _selectedDataIndex = DataTabs(dataNames, _selectedDataIndex, _selectedMetadata.State, ref searchString, width);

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

        private static bool DrawSelectButton(Rect rect, UnityEngine.Object obj, string tooltip, GUIStyle style)
        {
            // Get the texture for the select button from the Unity Editor's built-in resources, using a custom method to convert the icon name to a path
            var selectContent = new GUIContent(EditorGUIUtility.FindTexture(ToImagePath("Select")), tooltip);

            // Create a style for the select button based on the mini button style
            var selectStyle = new GUIStyle(style) { padding = new RectOffset(0, 2, 0, 2) };

            // Create a button for selecting the object
            var clicked = GUI.Button(rect, selectContent, selectStyle);

            // If the button was clicked and the object is not null, select the object in the Unity Editor
            if (clicked && obj != null) Selection.activeObject = obj;

            // Return true if the button was clicked
            return clicked;
        }

        private static int SectionTabs(string[] options, int selected, ref string searchString, float width = -1)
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

        private static int DataTabs(string[] options, int selected, SlotMetadataState state, ref string searchString, float width = -1)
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
            var buttonStyle = GUI.skin.FindStyle("Badge");
            buttonStyle.alignment = TextAnchor.UpperLeft;

            // Start a horizontal layout for the tabs, overriding the width if specified
            if (width > 0) GUILayout.BeginHorizontal(GUILayout.Width(width));
            else GUILayout.BeginHorizontal();

            // Interate through the options and create a button for each one
            for (int i = 0; i < options.Length; ++i)
            {
                // Set the background color for the tab based on whether it's selected or not
                GUI.backgroundColor = i == selected ? bgCol : highlightCol;

                // Determine if the current tab is the "Metadata" tab, which will be used to conditionally display a checkmark on the tab label
                bool isMetadataTab = options[i].Equals(dataNames[1], StringComparison.OrdinalIgnoreCase);

                // If the current tab is the "Metadata" tab and the current slot has metadata, add a checkmark to the tab label
                string addCheckmark = isMetadataTab && state != SlotMetadataState.None ? " ✔" : string.Empty;

                // Create a button for the tab, and if it's clicked, set it as the selected tab
                if (GUILayout.Button(options[i] + addCheckmark, buttonStyle))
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

        private static float DrawProperty(SerializedProperty property, float y, float width, float padding, float spacing)
        {
            // If the property is null, return the current y position without making any changes
            if (property == null) return y;

            // Get the height of the property field to determine how much vertical space it will occupy in the layout
            var height = EditorGUI.GetPropertyHeight(property, true);

            // Draw the property field at the specified position, with the specified width and height, and apply the specified padding to the left and right sides of the field
            EditorGUI.PropertyField(new Rect(padding, y, width, height), property);

            // Return the new y position after drawing the property field, accounting for its height and the specified spacing
            return y + height + spacing;
        }

        private static string ToImagePath(string iconName) => IconPathExtensions.ToImagePath(iconName);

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
}