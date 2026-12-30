using System;
using UnityEngine;
using Unity.Collections;
using UnityEditor;
using UnityEditorInternal;
using Sanctuary.Configuration.Serialization;

namespace Sanctuary.Editor.Configuration.Serialization
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(SerializerConfiguration))]
    public class SerializerConfigurationEditor : UnityEditor.Editor
    {
        // The SerializedObject and SerializedProperty instances are used to manage the serialized state of the configuration fields in the editor window.
        [NonSerialized] private SerializedProperty script;
        [NonSerialized] private SerializedProperty _nameProperty;
        [NonSerialized] private SerializedProperty _storageProperty;
        [NonSerialized] private SerializedProperty _layoutProperty;
        [NonSerialized] private SerializedProperty _serializerProperty;
        [NonSerialized] private SerializedProperty _migrationProperty;
        [NonSerialized] private SerializedProperty _previousNameProperty;
        [NonSerialized] private SerializedProperty _metadataProperty;
        [NonSerialized] private SerializedProperty _sourcesProperty;
        private ReorderableList sourcesList;

        private void OnEnable()
        {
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
            _metadataProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.metadata));

            // Find the serialized property for the sources field
            _sourcesProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.sources));

            // Create the reorderable list for the sources field
            CreateSourcesList();
        }

        public override void OnInspectorGUI()
        {
            // Update the serialized object to reflect any changes made in the editor
            if (sourcesList == null) CreateSourcesList();

            // Start the change check
            EditorGUI.BeginChangeCheck();

            // Update the serialized object
            serializedObject.Update();

            // Display the script field for the SerializerConfiguration component and disable the script field
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.PropertyField(script);
            EditorGUI.EndDisabledGroup();

            // Display the configuration fields in the inspector
            EditorGUILayout.LabelField("Save Manager Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_nameProperty);
            EditorGUILayout.PropertyField(_layoutProperty);
            EditorGUILayout.PropertyField(_storageProperty);
            EditorGUILayout.PropertyField(_serializerProperty);
            EditorGUILayout.PropertyField(_migrationProperty);

            // Add some space between the configuration fields and the save options fields
            EditorGUILayout.Space();

            // Display the save options fields in the inspector
            EditorGUILayout.LabelField("Save Options Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_previousNameProperty);

            // Draw the metadata field in the inspector
            if (ConvertToMemory(out var memory))
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Metadata", EditorStyles.boldLabel);
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.TextArea(FormatMetadata(memory));
                EditorGUI.EndDisabledGroup();
                EditorGUILayout.EndHorizontal();
            }

            // Add some space between the save options fields and the sources list
            EditorGUILayout.Space();

            // Display the sources list in the inspector
            EditorGUILayout.LabelField("Tracked Sources", EditorStyles.boldLabel);
            sourcesList.DoLayoutList();

            // End the change check
            if (EditorGUI.EndChangeCheck())
            {
                // Apply the modified properties to the serialized object
                serializedObject.ApplyModifiedProperties();
            }
        }

        private void CreateSourcesList()
        {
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

        private bool ConvertToMemory(out ReadOnlyMemory<byte> memory)
        {
            // If the metadata property is null or empty, return an empty ReadOnlyMemory<byte>
            if (_metadataProperty == null || _metadataProperty.arraySize == 0)
            {
                memory = ReadOnlyMemory<byte>.Empty;
                return false;
            }

            // Convert the metadata data to a formatted string for display
            var bytes = new byte[_metadataProperty.arraySize];

            // Loop through the metadata property and convert each element to a byte
            for (int i = 0; i < _metadataProperty.arraySize; i++) bytes[i] = (byte)_metadataProperty.GetArrayElementAtIndex(i).intValue;

            // Return the metadata data as a ReadOnlyMemory<byte>
            memory = new ReadOnlyMemory<byte>(bytes);
            return true;
        }

        private string FormatMetadata(ReadOnlyMemory<byte> metadata)
        {
            // Convert the metadata data to a UTF-8 string for display
            var value = System.Text.Encoding.UTF8.GetString(metadata.Span);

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
