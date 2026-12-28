using UnityEngine;
using UnityEditor;
using Sanctuary.Samples.Provider;
using Sanctuary.Editor.Attributes;
using Sanctuary.Editor.Extensions;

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
        public static bool filterData = false;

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
        /// The EditorPrefs key for saving the filter data preference.
        /// </summary>
        public const string filterDataKey = "Sanctuary_FilterData";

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

            // If there is no key for filterData, set it to false
            if (!EditorPrefs.HasKey(filterDataKey)) EditorPrefs.SetBool(filterDataKey, false);

            // Load the filterData preference from EditorPrefs
            filterData = EditorPrefs.GetBool(filterDataKey);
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

        public static bool ToggleFilterData(GUIStyle style)
        {
            // Create toggle button content
            GUIContent toggleContent = (filterData ? "ToggleOn" : "ToggleOff").ToGUIContent();
            toggleContent.tooltip = filterData ? "Filtering data enabled. Click to disable." : "Filtering data disabled. Click to enable.";

            // Draw the toggle button
            if (GUILayout.Button(toggleContent, style))
            {
                // Toggle the filterData state
                filterData = !filterData;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(filterDataKey, filterData);
            }

            // Return the current state of filterData
            return filterData;
        }
    }
}