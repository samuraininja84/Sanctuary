using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using Sanctuary.Samples.Provider;

namespace Sanctuary.Editor.Core
{
    /// <summary>
    /// A settings provider for Sanctuary preferences, allowing users to configure load and save options in the Unity Editor.
    /// </summary>
    public class SanctuaryPreferencesProvider : SettingsProvider
    {
        // private static List<string> evaluatedAssemblies = new();
        // private static bool foldoutOpen = true;

        public SanctuaryPreferencesProvider(string path, SettingsScope scopes = SettingsScope.User) : base(path, scopes) { }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            // Call the base method
            base.OnActivate(searchContext, rootElement);

            //// Initialize the list of evaluated assemblies
            //evaluatedAssemblies = CompletionExtensions.GetEvaluatedAssemblies().Select(assembly => assembly.GetName().Name).ToList();
        }

        public override void OnGUI(string searchContext)
        {
            // Draw the default settings provider GUI
            base.OnGUI(searchContext);

            // Draw a label for the preferences description
            GUILayout.Label("Configure preferences for loading and saving save data in Play Mode.", EditorStyles.wordWrappedLabel);

            // Add a space for better layout
            GUILayout.Space(10);

            // Display the title and description for the Sanctuary Preferences
            GUILayout.Label("Sanctuary Preferences", EditorStyles.boldLabel);

            // Load on Enter Play Mode toggle
            bool newLoadOnEnter = EditorGUILayout.Toggle("Load on Enter Play Mode", SanctuaryEditorProcessor.loadOnEnter, GUILayout.ExpandWidth(true));

            // Check if the value has changed
            if (newLoadOnEnter != SanctuaryEditorProcessor.loadOnEnter)
            {
                // Update the static field in SanctuaryEditorProcessor
                SanctuaryEditorProcessor.loadOnEnter = newLoadOnEnter;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(SanctuaryEditorProcessor.loadOnEnterKey, newLoadOnEnter);
            }

            // Save on Exit Play Mode toggle
            bool newSaveOnExit = EditorGUILayout.Toggle("Save on Exit Play Mode", SaveProvider.saveOnExit, GUILayout.ExpandWidth(true));

            // Check if the value has changed
            if (newSaveOnExit != SaveProvider.saveOnExit)
            {
                // Update the static field in SanctuaryEditorProcessor
                SaveProvider.saveOnExit = newSaveOnExit;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(SanctuaryEditorProcessor.saveOnExitKey, newSaveOnExit);
            }

            // Show Location When Named toggle
            bool newShowLocation = EditorGUILayout.Toggle("Show Location When Named", SanctuaryEditorProcessor.showLocationWhenNamed, GUILayout.ExpandWidth(true));

            // Check if the value has changed
            if (newShowLocation != SanctuaryEditorProcessor.showLocationWhenNamed)
            {
                // Update the static field in SanctuaryEditor
                SanctuaryEditorProcessor.showLocationWhenNamed = newShowLocation;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(SanctuaryEditorProcessor.showLocationKey, newShowLocation);
            }

            // Filter Files toggle
            bool newFilterFiles = EditorGUILayout.Toggle("Filter Files", SanctuaryEditorProcessor.filterFiles, GUILayout.ExpandWidth(true));

            // Check if the value has changed
            if (newFilterFiles != SanctuaryEditorProcessor.filterFiles)
            {
                // Update the static field in SanctuaryEditorProcessor
                SanctuaryEditorProcessor.filterFiles = newFilterFiles;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(SanctuaryEditorProcessor.filterFilesKey, newFilterFiles);
            }

            // Save to Global toggle
            bool newSaveToGlobal = EditorGUILayout.Toggle("Save to Global", SanctuaryEditorProcessor.saveToGlobal, GUILayout.ExpandWidth(true));

            // Check if the value has changed
            if (newSaveToGlobal != SanctuaryEditorProcessor.saveToGlobal) 
            {
                // Update the static field in SanctuaryEditorProcessor
                SanctuaryEditorProcessor.saveToGlobal = newSaveToGlobal;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(SanctuaryEditorProcessor.saveToGlobalKey, newSaveToGlobal);
            }

            // Save to Temporary toggle
            bool newSaveToTemporary = EditorGUILayout.Toggle("Save to Temporary", SanctuaryEditorProcessor.saveToTemporary, GUILayout.ExpandWidth(true));

            // Check if the value has changed
            if (newSaveToTemporary != SanctuaryEditorProcessor.saveToTemporary)
            {
                // Update the static field in SanctuaryEditorProcessor
                SanctuaryEditorProcessor.saveToTemporary = newSaveToTemporary;

                // Save the new value to EditorPrefs
                EditorPrefs.SetBool(SanctuaryEditorProcessor.saveToTemporaryKey, newSaveToTemporary);
            }

            //// Create a foldout for the evaluated assemblies list
            //if (foldoutOpen = EditorGUILayout.Foldout(foldoutOpen, "Evaluated Assemblies"))
            //{
            //    // Indent the following GUI elements
            //    EditorGUI.indentLevel++;

            //    // Disable the GUI
            //    GUI.enabled = false;

            //    // Display each evaluated assembly
            //    foreach (string assembly in evaluatedAssemblies) EditorGUILayout.TextField(assembly);

            //    // Re-enable the GUI
            //    GUI.enabled = true;

            //    // Decrease the indent level
            //    EditorGUI.indentLevel--;
            //}

            //// Check if there are no evaluated assemblies
            //if (evaluatedAssemblies.Count == 0) EditorGUILayout.HelpBox("No assemblies have been evaluated yet. Enter Play Mode to evaluate assemblies with CompletionEvaluationAttribute.", MessageType.Info);

            //// Add some space before the refresh button
            //GUILayout.Space(5);

            //// Draw a label for the refresh button
            //GUILayout.Label("Evaluated Assemblies Actions", EditorStyles.boldLabel);

            //// Draw a button to refresh the list of evaluated assemblies
            //if (GUILayout.Button("Refresh Evaluated Assemblies", EditorStyles.miniButton)) evaluatedAssemblies = CompletionExtensions.GetEvaluatedAssemblies().Select(assembly => assembly.GetName().Name).ToList();
        }

        /// <summary>
        /// Creates a new instance of the <see cref="SanctuaryPreferencesProvider"/> for user settings.
        /// </summary>
        /// <returns>A <see cref="SettingsProvider"/> configured for the user scope, allowing access to the <see cref="SanctuaryEditorProcessor"/> preferences.</returns>
        [SettingsProvider]
        public static SettingsProvider CreateProvider() => new SanctuaryPreferencesProvider(SanctuaryEditorProcessor.preferencesMenuPath, SettingsScope.User);
    }
}