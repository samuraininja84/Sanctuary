using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using Sanctuary.Core;
using Sanctuary.Tracking;
using Sanctuary.Configuration.Serialization;

namespace Sanctuary.Editor.Configuration.Serialization
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(SerializerConfiguration))]
    public class SerializerConfigurationEditor : UnityEditor.Editor
    {
        private SerializerConfiguration config;

        // The SerializedObject and SerializedProperty instances are used to manage the serialized state of the configuration fields in the editor window.
        [NonSerialized] private SerializedProperty script;
        [NonSerialized] private SerializedProperty _signatureProperty;
        [NonSerialized] private SerializedProperty _identifierTypeProperty;
        [NonSerialized] private SerializedProperty _nameProperty;
        [NonSerialized] private SerializedProperty _storageProperty;
        [NonSerialized] private SerializedProperty _layoutProperty;
        [NonSerialized] private SerializedProperty _serializerProperty;
        [NonSerialized] private SerializedProperty _migrationProperty;
        [NonSerialized] private SerializedProperty _previousNameProperty;
        [NonSerialized] private SerializedProperty _versionNameProperty;
        [NonSerialized] private SerializedProperty _verifyWritesProperty;
        [NonSerialized] private SerializedProperty _metadataProperty;
        [NonSerialized] private bool metadataFoldout = true;
        [NonSerialized] private bool listenerFoldout = true;
        [NonSerialized] private byte[] _metadata;
        private ReorderableList listenerList;

        private void OnEnable()
        {
            // Get the target SerializerConfiguration instance
            config = (SerializerConfiguration)target;

            // Find the serialized property for the script field
            script = serializedObject.FindProperty("m_Script");

            // Find the serialized properties for the configuration fields
            _signatureProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.signature));
            _identifierTypeProperty = serializedObject.FindProperty(nameof(SerializerConfiguration.identifierType));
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

            // Create the reorderable list for the listeners field
            CreateListenerList();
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

            // Display the identifier fields in the inspector
            DrawIndentifierFields();

            // Add some space between the identifier fields and the configuration fields
            EditorGUILayout.Space();

            // Display the configuration fields in the inspector
            DrawConfigurationFields();

            // Add some space between the shard store count field and the save options fields
            EditorGUILayout.Space();

            // Display the save options fields in the inspector
            DrawSaveOptionFields();

            // Add some space between the save options fields and the metadata field
            EditorGUILayout.Space();

            // Display the shard store count field in the inspector
            DrawStoresInformation();

            // Add some space between the shard store count field and the metadata field
            EditorGUILayout.Space();

            // Display the metadata field in the inspector
            DrawMetadata();

            // Add some space between the metadata field and the listeners list in the inspector
            EditorGUILayout.Space();

            // Display the listeners list in the inspector
            DrawListeners();

            // Display the save manager setup buttons in the inspector
            DrawSaveManagerSetupButtons();

            // Add some space between the save manager setup buttons and the registration buttons
            EditorGUILayout.Space();

            // Display the registration buttons in the inspector
            DrawRegistrationButtons();

            // End the change check
            if (EditorGUI.EndChangeCheck())
            {
                // Apply the modified properties to the serialized object
                serializedObject.ApplyModifiedProperties();
            }
        }

        private void DrawIndentifierFields()
        {
            // Display the identifier fields in the inspector
            EditorGUILayout.LabelField("Identifier Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_signatureProperty);
            EditorGUILayout.PropertyField(_identifierTypeProperty);
        }

        private void DrawConfigurationFields()
        {
            // Display the configuration fields in the inspector
            var storedColor = GUI.color;
            GUI.color = config.Initialized ? Color.green : Color.red;
            EditorGUILayout.LabelField("Save Manager Settings", EditorStyles.boldLabel);
            GUI.color = storedColor;
            EditorGUILayout.PropertyField(_nameProperty);
            EditorGUILayout.PropertyField(_layoutProperty);
            EditorGUILayout.PropertyField(_storageProperty);
            EditorGUILayout.PropertyField(_serializerProperty);
            EditorGUILayout.PropertyField(_migrationProperty);
        }

        private void DrawSaveOptionFields()
        {
            // Display the save options fields in the inspector
            EditorGUILayout.LabelField("Save Options Settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_previousNameProperty);
            EditorGUILayout.PropertyField(_versionNameProperty);
            EditorGUILayout.PropertyField(_verifyWritesProperty);
        }

        private void DrawStoresInformation()
        {
            // Draw a label for the shard store information section in the inspector
            EditorGUILayout.LabelField("Shard Store Information", EditorStyles.boldLabel);

            // Draw a count for the number of shards in the configuration's store
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Shard Store Count: " + (config.Store?.Count ?? 0), GUILayout.Width(EditorGUIUtility.labelWidth));
            if (GUILayout.Button("Clear Shards")) config.Store?.Clear();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawMetadata()
        {
            // Display a label indicating that there is no metadata available
            EditorGUILayout.LabelField("Metadata", EditorStyles.boldLabel);

            // Draw the metadata field in the inspector
            if (_metadata != null && _metadata.Length > 0)
            {
                // Remove some space between the metadata label and the foldout for the metadata content
                EditorGUILayout.Space(-20);

                // Display the metadata field in the inspector with a foldout to show/hide the metadata content
                metadataFoldout = EditorGUILayout.Foldout(metadataFoldout, string.Empty);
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
                // Display a help box if there is no metadata available
                EditorGUILayout.HelpBox("No metadata available.", MessageType.Info);
            }

            // Draw a button to try to read the metadata from the SaveManager
            if (GUILayout.Button("Try Read Metadata")) ReadMetadata();
        }

        private void DrawListeners()
        {
            // Draw a label for the listeners list section in the inspector
            EditorGUILayout.LabelField("Tracked Listeners: " + (config.Listeners != null ? config.Listeners.Count : 0), EditorStyles.boldLabel);

            // If the listeners list is null, create it to ensure it can be displayed in the inspector
            if (TryResizeListenerList()) CreateListenerList();

            // Remove some space between the listeners label and the foldout for the listeners list
            EditorGUILayout.Space(-20);

            // Create a foldout for the listeners list to show/hide the listeners list in the inspector
            listenerFoldout = EditorGUILayout.Foldout(listenerFoldout, string.Empty);

            // Display the listeners list in the inspector
            if (listenerFoldout)
            {
                // Display the listeners list in the inspector using the ReorderableList's DoLayoutList method to ensure it is displayed correctly
                listenerList.DoLayoutList();

                // Remove some space between the save manager setup buttons and the registration buttons
                EditorGUILayout.Space(-10);
            }

            // Draw a button to clear missing listeners from the configuration's listeners list and display the result in the console
            if (GUILayout.Button("Clear Missing Listeners"))
            {
                try
                {
                    config.RemoveMissingListeners();
                    Debug.Log("Missing listeners cleared successfully.");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to clear missing listeners: {ex.Message}");
                }
            }

            // Draw a button to clear the listeners list and display the result in the console
            if (GUILayout.Button("Clear All Listeners"))
            {
                try
                {
                    config.ClearListeners();
                    Debug.Log("Sources cleared successfully.");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to clear listeners: {ex.Message}");
                }
            }

            // Add some space between the save manager setup buttons and the registration buttons
            EditorGUILayout.Space();
        }

        private void DrawSaveManagerSetupButtons()
        {
            // Draw a label for the registration buttons section
            EditorGUILayout.LabelField("Save Manager Setup", EditorStyles.boldLabel);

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

            // Draw a button to intialialize the configuration and display the result in the console
            if (GUILayout.Button("Initialize"))
            {
                try
                {
                    config.Initialize();
                    Debug.Log("SerializerConfiguration initialized successfully.");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"SerializerConfiguration initialization failed: {ex.Message}");
                }
            }

            // Draw a button to dispose the configuration and display the result in the console
            if (GUILayout.Button("Dispose"))
            {
                try
                {
                    config.Dispose();
                    Debug.Log("SerializerConfiguration disposed successfully.");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"SerializerConfiguration disposal failed: {ex.Message}");
                }
            }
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

        private bool TryResizeListenerList()
        {
            // If the listeners list is null, return true to indicate that resizing is needed
            if (listenerList == null) return true;

            // If the configuration's listeners list is null or its count does not match the listeners list count, return true to indicate that resizing is needed
            if (config.Listeners != null && listenerList.count != config.Listeners.Count) return true;

            // Return false to indicate that the listeners list does not need to be resized
            return false;
        }

        private void CreateListenerList()
        {
            // Update the listeners list with the current listeners from the configuration to ensure it reflects the latest state
            var listeners = new List<ISaveableBehaviour>();

            // If the configuration's listeners list is not null, add each listener to the listeners list to ensure it reflects the latest state
            if (config.Listeners != null) foreach (var listener in config.Listeners) if (listener != null) listeners.Add(listener);

            // Create a reorderable list for the listeners field in the inspector
            listenerList = new ReorderableList(listeners, typeof(ISaveableBehaviour), draggable: false, displayHeader: true, displayAddButton: false, displayRemoveButton: false)
            {
                drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Sources"),
                elementHeightCallback = index => EditorGUIUtility.singleLineHeight,
                drawElementCallback = (rect, index, isActive, isFocused) =>
                {
                    // Get the serialized property for the current listener element in the list
                    if (listeners[index] is UnityEngine.Object element)
                    {
                        // Draw the listener element in the inspector as a disabled object field to prevent editing
                        EditorGUI.BeginDisabledGroup(true);
                        var elementRect = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
                        EditorGUI.ObjectField(elementRect, element, typeof(UnityEngine.Object), true);
                        EditorGUI.EndDisabledGroup();
                    }
                    else
                    {
                        // If the listener element is not a UnityEngine.Object, write its name in the inspector as a label field
                        EditorGUI.LabelField(rect, listeners[index].Name);
                    }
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
