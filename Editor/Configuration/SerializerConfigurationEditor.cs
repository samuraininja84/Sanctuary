using Sanctuary.Configuration.Serialization;
using Sanctuary.Core;
using System;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Sanctuary.Editor.Configuration.Serialization
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(SerializerConfiguration))]
    public class SerializerConfigurationEditor : UnityEditor.Editor
    {
        private SerializerConfiguration config;

        // The SerializedObject and SerializedProperty instances are used to manage the serialized state of the configuration fields in the editor window.
        [NonSerialized] private SerializedProperty script;
        [NonSerialized] private SerializedProperty _nameProperty;
        [NonSerialized] private SerializedProperty _storageProperty;
        [NonSerialized] private SerializedProperty _layoutProperty;
        [NonSerialized] private SerializedProperty _serializerProperty;
        [NonSerialized] private SerializedProperty _migrationProperty;
        [NonSerialized] private SerializedProperty _previousNameProperty;
        [NonSerialized] private SerializedProperty _versionNameProperty;
        [NonSerialized] private SerializedProperty _verifyWritesProperty;
        [NonSerialized] private SerializedProperty _sourcesProperty;
        [NonSerialized] private SerializedProperty _metadataProperty;
        [NonSerialized] private byte[] _metadata;
        [NonSerialized] private bool storesFoldout = true;
        [NonSerialized] private bool metadataFoldout = true;
        private ReorderableList sourcesList;

        private void OnEnable()
        {
            // Get the target SerializerConfiguration instance
            config = (SerializerConfiguration)target;

            // Find the serialized property for the script field
            script = serializedObject.FindProperty("m_Script");

            // Find the serialized properties for the configuration fields
            _nameProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.currentSlotName));
            _storageProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.storage));
            _layoutProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.layout));
            _serializerProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.serializer));
            _migrationProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.migrations));

            // Find the serialized properties for the save options fields
            _previousNameProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.previousName));
            _versionNameProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.version));
            _verifyWritesProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.verifyWrites));
            _metadataProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.metadata));

            // Find the serialized property for the sources field
            _sourcesProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.sources));

            // Create the reorderable list for the sources field
            CreateSourcesList();
        }

        public override void OnInspectorGUI()
        {
            // Start the change check
            EditorGUI.BeginChangeCheck();

            // Update the serialized object
            serializedObject.Update();

            // Display the script field for the SerializerConfiguration component and disable the script field
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.PropertyField(script);
            EditorGUI.EndDisabledGroup();

            // Display the configuration fields in the inspector
            DrawConfigurationFields();

            // Add some space between the configuration fields and the shard store count field
            EditorGUILayout.Space();

            // Display the shard store count field in the inspector
            DrawStoresInformation();

            // Add some space between the shard store count field and the save options fields
            EditorGUILayout.Space();

            // Display the save options fields in the inspector
            DrawSaveOptionFields();

            // Add some space between the save options fields and the sources list
            EditorGUILayout.Space();

            // Display the sources list in the inspector
            DrawSources();

            // Add some space between the sources list and the registration buttons
            DrawRegistrationButtons();

            // End the change check
            if (EditorGUI.EndChangeCheck())
            {
                // Apply the modified properties to the serialized object
                serializedObject.ApplyModifiedProperties();
            }
        }

        private void DrawConfigurationFields()
        {
            // Display the configuration fields in the inspector
            EditorGUILayout.LabelField("Save Manager Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_nameProperty);
            EditorGUILayout.PropertyField(_layoutProperty);
            EditorGUILayout.PropertyField(_storageProperty);
            EditorGUILayout.PropertyField(_serializerProperty);
            EditorGUILayout.PropertyField(_migrationProperty);

            // Add some space between the configuration fields and the validation button
            EditorGUILayout.Space();

            // Draw a label for the validation button section
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);

            // Draw a button to validate the configuration and display the result in the console
            if (GUILayout.Button("Validate"))
            {
                try
                {
                    bool isValid = config.Validate();
                    Debug.Log($"SerializerConfiguration is valid: {isValid}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"SerializerConfiguration validation failed: {ex.Message}");
                }
            }
        }

        private void DrawStoresInformation()
        {
            // Draw a count for the number of shards in the configuration's store
            storesFoldout = EditorGUILayout.Foldout(storesFoldout, "Shard Store Count:" + (config.Store?.Count ?? 0));
            if (storesFoldout)
            {
                // Draw a button to clear the shard store in the configuration
                if (GUILayout.Button("Clear Shard Store")) config.Store?.Clear();
            }
        }

        private void DrawSaveOptionFields()
        {
            // Display the save options fields in the inspector
            EditorGUILayout.LabelField("Save Options Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_previousNameProperty);
            EditorGUILayout.PropertyField(_versionNameProperty);
            EditorGUILayout.PropertyField(_verifyWritesProperty);

            // Add some space between the save options fields and the metadata field
            EditorGUILayout.Space();

            // Draw the metadata field in the inspector
            if (_metadata != null && _metadata.Length > 0)
            {
                // Display the metadata field in the inspector with a foldout to show/hide the metadata content
                metadataFoldout = EditorGUILayout.Foldout(metadataFoldout, "Metadata");
                if (metadataFoldout)
                {
                    // Display the metadata content in a disabled text area to prevent editing
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.TextArea(FormatMetadata(_metadata));
                    EditorGUI.EndDisabledGroup();
                }
            }
            else
            {
                // Display a label indicating that there is no metadata available
                EditorGUILayout.LabelField("Metadata", EditorStyles.boldLabel);

                // Display a help box if there is no metadata available
                EditorGUILayout.HelpBox("No metadata available.", MessageType.Info);
            }

            // Draw a button to try to read the metadata from the SaveManager
            if (GUILayout.Button("Try Read Metadata")) ReadMetadata();
        }

        private void DrawSources()
        {
            // Draw a label for the sources list section in the inspector
            EditorGUILayout.LabelField("Tracked Sources", EditorStyles.boldLabel);

            // If the sources list is null, create it to ensure it can be displayed in the inspector
            if (sourcesList == null) CreateSourcesList();

            // Display the sources list in the inspector
            sourcesList.DoLayoutList();
        }

        private void DrawRegistrationButtons()
        {
            // Draw a label for the registration buttons section
            EditorGUILayout.LabelField("Configuration Registration", EditorStyles.boldLabel);

            // Draw a button to register the configuration with the SaveManager
            if (GUILayout.Button("Register")) config.Register();

            // Draw a button to unregister the configuration from the SaveManager
            if (GUILayout.Button("Unregister")) config.Unregister();
        }

        private void CreateSourcesList()
        {
            // Create a reorderable list for the sources field in the inspector
            sourcesList = new ReorderableList(serializedObject, _sourcesProperty, draggable: false, displayHeader: true, displayAddButton: false, displayRemoveButton: false)
            {
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Sources"),
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    SerializedProperty element = _sourcesProperty.GetArrayElementAtIndex(index);
                    EditorGUI.PropertyField(rect, element);
                }
            };
        }

        public async void ReadMetadata()
        {
            try
            {
                // Define a local function to update the _metadataProperty with the given metadata byte array
                void UpdateMetadataProperty(byte[] metadata)
                {
                    _metadataProperty.arraySize = metadata.Length;
                    for (int i = 0; i < metadata.Length; i++) _metadataProperty.GetArrayElementAtIndex(i).intValue = metadata[i];
                }

                // Read the metadata from the SaveManager and update the _metadataProperty with the result
                if (ConvertToMemory(await config.ReadMetadataAsync(), out _metadata)) UpdateMetadataProperty(_metadata);
                else UpdateMetadataProperty(Array.Empty<byte>());
            }
            catch (Exception ex)
            {
                // Log an error message if reading the metadata fails
                Debug.LogError($"Failed to read metadata: {ex.Message}");
            }
            finally
            {
                // Apply the modified properties to the serialized object to ensure the changes are reflected in the inspector
                serializedObject.ApplyModifiedProperties();
            }
        }

        private bool ConvertToMemory(SlotMetadata metadata, out byte[] memory)
        {
            // If the metadata is null or its data is null, return an empty byte array
            if (metadata.Data == null || metadata.Data == null)
            {
                memory = Array.Empty<byte>();
                return false;
            }

            // Convert the metadata data to a formatted string for display
            var bytes = new byte[metadata.Data.Length];
            for (int i = 0; i < metadata.Data.Length; i++) bytes[i] = metadata.Data[i];

            // Return the metadata data as a byte[]
            memory = bytes;
            return true;
        }

        private string FormatMetadata(byte[] metadata)
        {
            // Convert the metadata data to a UTF-8 string for display
            var value = System.Text.Encoding.UTF8.GetString(metadata);

#if PERSISTENCE_HAS_NEWTONSOFT
            // Convert the data to a formatted JSON string for display
            return Newtonsoft.Json.Linq.JToken.Parse(value).ToString(Newtonsoft.Json.Formatting.Indented);
#else
            // Convert the data to a string for display
            return value;
#endif
        }
    }
}
