using UnityEngine;
using UnityEditor;
using Sanctuary.Samples.Provider;
using Sanctuary.Editor.Attributes;

namespace Sanctuary.Editor.Core
{
    /// <summary>
    /// The SanctuaryEditorProcessor class handles loading and saving save data when entering and exiting Play Mode in the Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class SanctuaryEditorProcessor
    {
        // Load and save options
        public static bool loadOnEnter = false;

        // Display options
        public static bool showLocationWhenNamed = false;

        // File filtering
        public static bool filterFiles = false;

        // The scope for saving and loading data in the editor, allowing users to specify whether to save/load globally, per scene, or temporarily.
        public static bool saveToGlobal = true;
        public static bool saveToTemporary = false;

        /// <summary>
        /// Determines if all save types (global, scene, and temporary) are enabled for saving and loading in the editor. 
        /// </summary>
        public static bool SaveToAll => saveToGlobal && saveToTemporary;

        /// <summary>
        /// The menu path for accessing Sanctuary's preferences in Unity's Preferences window.
        /// </summary>
        public const string preferencesMenuPath = "Preferences/Sanctuary";

        /// <summary>
        /// The EditorPrefs key for saving the <see cref="loadOnEnter"/> preference.
        /// </summary>
        public const string loadOnEnterKey = "Sanctuary_LoadOnEnterPlayMode";

        /// <summary>
        /// The EditorPrefs key for saving the <see cref="saveOnExit"/> preference.
        /// </summary>
        public const string saveOnExitKey = "Sanctuary_SaveOnExitPlayMode";

        /// <summary>
        /// The EditorPrefs key for saving the show location when named preference.
        /// </summary>
        public const string showLocationKey = "Sanctuary_ShowLocationWhenNamed";

        /// <summary>
        /// The EditorPrefs key for saving the filter files preference.
        /// </summary>
        public const string filterFilesKey = "Sanctuary_FilterFiles";

        /// <summary>
        /// The EditorPrefs key for saving the save to global preference.
        /// </summary>
        public const string saveToGlobalKey = "Sanctuary_SaveToGlobal";

        /// <summary>
        /// The EditorPrefs key for saving the save to temporary preference.
        /// </summary>
        public const string saveToTemporaryKey = "Sanctuary_SaveToTemporary";

        static SanctuaryEditorProcessor()
        {
            // Subscribe to play mode state changes
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            // If there is no key for loadOnEnter, set it to false
            if (!EditorPrefs.HasKey(loadOnEnterKey)) EditorPrefs.SetBool(loadOnEnterKey, false);

            // Load the loadOnEnter preference from EditorPrefs
            loadOnEnter = EditorPrefs.GetBool(loadOnEnterKey);

            // If there is no key for saveOnExit, set it to true
            if (!EditorPrefs.HasKey(saveOnExitKey)) EditorPrefs.SetBool(saveOnExitKey, true);

            // Load the saveOnExit preference from EditorPrefs
            SaveProvider.saveOnExit = EditorPrefs.GetBool(saveOnExitKey);

            // If there is no key for showLocationWhenNamed, set it to false
            if (!EditorPrefs.HasKey(showLocationKey)) EditorPrefs.SetBool(showLocationKey, false);

            // Load the showLocationWhenNamed preference from EditorPrefs
            showLocationWhenNamed = EditorPrefs.GetBool(showLocationKey);

            // If there is no key for filterFiles, set it to false
            if (!EditorPrefs.HasKey(filterFilesKey)) EditorPrefs.SetBool(filterFilesKey, false);

            // Load the filterFiles preference from EditorPrefs
            filterFiles = EditorPrefs.GetBool(filterFilesKey);

            // If there is no key for saveToGlobal, set it to true
            if (!EditorPrefs.HasKey(saveToGlobalKey)) EditorPrefs.SetBool(saveToGlobalKey, true);

            // Load the saveToGlobal preference from EditorPrefs
            saveToGlobal = EditorPrefs.GetBool(saveToGlobalKey);

            // If there is no key for saveToTemporary, set it to false
            if (!EditorPrefs.HasKey(saveToTemporaryKey)) EditorPrefs.SetBool(saveToTemporaryKey, false);

            // Load the saveToTemporary preference from EditorPrefs
            saveToTemporary = EditorPrefs.GetBool(saveToTemporaryKey);  
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            // Handle different play mode state changes
            switch (state)
            {
                // When entering play mode
                case PlayModeStateChange.EnteredPlayMode:
                    break;
                // When exiting play mode clean up the cache
                case PlayModeStateChange.ExitingPlayMode:
                    SaveProvider.ClearAllControllers();
                    SanctuaryEditor.ClearCache();
                    break;
            }
        }

        [SanctuaryToolbarButton]
        private static void LoadButton()
        {
            // Create Open Saves Path Content
            GUIContent loadContent = EditorGUIUtility.IconContent("Import");
            loadContent.tooltip = loadOnEnter ? "Disable Load on Enter Play Mode" : "Enable Load on Enter Play Mode";

            // Change GUI color based on loadOnEnter state
            GUI.contentColor = loadOnEnter ? Color.green : Color.red;

            // Draw a button to load all existing save data from disk
            if (GUILayout.Button(loadContent, EditorStyles.toolbarButton))
            {
                // Switch the loadOnEnter state
                loadOnEnter = !loadOnEnter;

                // Set the EditorPrefs value for loadOnEnter
                EditorPrefs.SetBool(loadOnEnterKey, loadOnEnter);
            }

            // Reset GUI color
            GUI.contentColor = Color.white;
        }

        [SanctuaryToolbarButton]
        private static void SaveButton()
        {
            // Create Open Saves Path Content
            GUIContent saveContent = EditorGUIUtility.IconContent("d_SaveAs");
            saveContent.tooltip = SaveProvider.saveOnExit ? "Disable Save on Exit Play Mode" : "Enable Save on Exit Play Mode";

            // Change GUI color based on saveOnExit state
            GUI.contentColor = SaveProvider.saveOnExit ? Color.green : Color.red;

            // Draw a button to save all save data to disk
            if (GUILayout.Button(saveContent, EditorStyles.toolbarButton))
            {
                // Switch the saveOnExit state
                SaveProvider.saveOnExit = !SaveProvider.saveOnExit;

                // Set the EditorPrefs value for saveOnExit
                EditorPrefs.SetBool(saveOnExitKey, SaveProvider.saveOnExit);
            }

            // Reset GUI color
            GUI.contentColor = Color.white;
        }

        [SanctuaryToolbarButton]
        private static void ToggleShowLocation()
        {
            // Create toggle button content
            GUIContent toggleContent = EditorGUIUtility.IconContent("d_FilterByType");
            toggleContent.tooltip = showLocationWhenNamed ? "Showing location names. Click to hide." : "Hiding location names. Click to show.";

            // Set content color based on toggle state
            GUI.contentColor = showLocationWhenNamed ? Color.green : Color.red;

            // Draw the toggle button
            if (GUILayout.Button(toggleContent, EditorStyles.toolbarButton))
            {
                // Toggle the showLocationWhenNamed state
                showLocationWhenNamed = !showLocationWhenNamed;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(showLocationKey, showLocationWhenNamed);
            }

            // Reset content color
            GUI.contentColor = Color.white;
        }

        [SanctuaryToolbarButton]
        private static void OpenPreferences()
        {
            // Create Open Preferences Content
            GUIContent preferencesContent = EditorGUIUtility.IconContent("d_SettingsIcon");
            preferencesContent.tooltip = "Open Sanctuary Preferences";

            // Draw a button to open the Sanctuary preferences
            if (GUILayout.Button(preferencesContent, EditorStyles.toolbarButton))
            {
                // Open the Sanctuary preferences in Unity's Preferences window
                SettingsService.OpenUserPreferences(preferencesMenuPath);
            }
        }

        [SanctuaryToolbarButton]
        private static void SetSaveType()
        {
            // Create Open Saves Path Content
            GUIContent openPathContent = EditorGUIUtility.IconContent("CustomTool");
            openPathContent.tooltip = "Set Save Type for Editor Saving and Loading";

            // Draw a button to create a context menu for selecting save types
            if (GUILayout.Button(openPathContent, EditorStyles.toolbarButton))
            {
                // Create a new GenericMenu
                GenericMenu menu = new GenericMenu();

                // Add menu items for each save type option
                menu.AddItem(new GUIContent("Save to Global"), saveToGlobal, () => { saveToGlobal = !saveToGlobal; });
                menu.AddItem(new GUIContent("Save to Temporary"), saveToTemporary, () => { saveToTemporary = !saveToTemporary; });

                // Add a separator before the "Save to All" option
                menu.AddSeparator("");

                // Add a menu item for saving to all, which toggles all save types at once
                menu.AddItem(new GUIContent("Save to All"), SaveToAll, () =>
                {
                    bool newValue = !SaveToAll;
                    saveToGlobal = newValue;
                    saveToTemporary = newValue;
                });

                // Show the context menu
                menu.ShowAsContext();
            }
        }
    }
}