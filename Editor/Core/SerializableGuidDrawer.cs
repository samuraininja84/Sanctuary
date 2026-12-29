using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Sanctuary.Core;
using System.Linq;

namespace Sanctuary.Editor.Core
{
	[CustomPropertyDrawer(typeof(SerializableGuid))]
	public class SerializableGuidDrawer : PropertyDrawer
	{
        private static readonly string[] GuidParts = { "head", "tail" };
        private const string RegenerateSymbol = "\u21BA";
        private const string CopySymbol = "\U0001f4cb";
        private const float ButtonWidth = 20f;
        private const float Gap = 3f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Begin drawing the property field for the SerializableGuid, including a label and buttons for regenerating and copying the GUID.
            EditorGUI.BeginProperty(position, label, property);

            // Draw the label for the GUID
            EditorGUI.LabelField(position, label);

            // Move position to the right of the label
            position.x += EditorGUIUtility.labelWidth;

            // Adjust width to account for the label with space for a button
            position.width -= EditorGUIUtility.labelWidth + ButtonWidth + Gap;

            // Retrieve the current value of the SerializableGuid from the serialized property.
            var guid = (SerializableGuid)property.boxedValue;

            // Convert the GUID to a string for display purposes.
            bool isEmpty = guid == default;

            // Ensure the property has the expected structure
            if (!isEmpty)
            {
                // Disable the GUI to prevent editing
                EditorGUI.BeginDisabledGroup(true);

                // Draw the GUID string in a selectable label
                EditorGUI.SelectableLabel(position, guid.ToString(), EditorStyles.textField);

                // Enable the GUI again
                EditorGUI.EndDisabledGroup();
            }
            else
            {
                // If the GUID is not initialized, display a warning message
                EditorGUI.SelectableLabel(position, "GUID Not Initialized");
            }

            // Create an context menu icon for the button
            var contextMenu = EditorGUIUtility.IconContent("d_Settings");
            contextMenu.tooltip = "Click to manage the GUID (Copy, Paste, Reset, Regenerate)";

            // Draw a button to the right of the property field that regenerates the GUID when clicked.
            if (DrawButtonToTheRight(ref position, contextMenu)) ShowContextMenu(property);

            // Show a context menu when the user right-clicks on the property field, providing options to copy, paste, or reset the GUID.
            EditorGUI.EndProperty();
        }

        // Reused scratch content — never GUIContent.none: mutating the shared global
        // sentinel would be visible to any other IMGUI code observing it mid-frame.
        private static readonly GUIContent SharedContent = new();

        private static bool DrawButtonToTheRight(ref Rect rect, string text, string tooltip)
        {
            SharedContent.text = text;
            SharedContent.tooltip = tooltip;
            var buttonWidth = GUI.skin.button.CalcSize(SharedContent).x;
            var subRect = new Rect(rect.xMax - buttonWidth, rect.y, buttonWidth, rect.height);
            rect.width -= buttonWidth;
            return GUI.Button(subRect, SharedContent);
        }

        private static bool DrawButtonToTheRight(ref Rect rect, GUIContent content)
        {
            // Create an button style for the context menu
            var buttonStyle = new GUIStyle(EditorStyles.miniButton) {
                padding = new RectOffset(1, 1, 1, 1),
                fixedHeight = EditorGUIUtility.singleLineHeight,
                fixedWidth = ButtonWidth
            };
            var buttonWidth = GUI.skin.button.CalcSize(content).x;
            var subRect = new Rect(rect.xMax + Gap, rect.y, buttonWidth, rect.height);
            rect.width -= EditorGUIUtility.labelWidth + buttonWidth + Gap;
            return GUI.Button(subRect, content, buttonStyle);
        }

        /// <summary>
        /// Displays a context menu with options for managing the GUID associated with the specified serialized property.
        /// </summary>
        /// <remarks>
        /// The context menu provides options to copy, reset, or regenerate the GUID associated with the given property. 
        /// Selecting an option will invoke the corresponding action.
        /// </remarks>
        /// <param name="property">The serialized property for which the context menu is displayed. This property must represent a valid GUID.</param>
        private void ShowContextMenu(SerializedProperty property)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Copy GUID"), false, () => CopyGuid(property));
            menu.AddItem(new GUIContent("Paste GUID"), false, () => PasteGuid(property));
            menu.AddItem(new GUIContent("Reset GUID"), false, () => ResetGuid(property));
            menu.AddItem(new GUIContent("Regenerate GUID"), false, () => RegenerateGuid(property));
            // menu.AddItem(new GUIContent("GUID From Object"), false, () => GUIDFromObject(property));
            menu.ShowAsContext();
        }

        /// <summary>
        /// Copies the GUID associated with the specified serialized property to the system clipboard.
        /// </summary>
        /// <remarks>
        /// This method constructs a GUID string from the parts of the specified serialized property and copies it to the system clipboard. 
        /// If any of the GUID parts are null, the method does not perform any operation. Additionally, the copied GUID is logged to the console for reference.
        /// </remarks>
        /// <param name="property">The serialized property containing the GUID parts to be copied. The property must contain valid GUID parts.</param>
        private void CopyGuid(SerializedProperty property)
        {
            // Ensure the GUID parts are not null before copying
            if (GetGuidParts(property).Any(x => x == null)) return;

            // Build the GUID string from the parts and copy it to the clipboard
            string guid = ((SerializableGuid)property.boxedValue).ToString();

            // Copy the GUID to the clipboard
            EditorGUIUtility.systemCopyBuffer = guid;

            // Log the copied GUID to the console
            Debug.Log($"GUID copied to clipboard: {guid}");
        }

        /// <summary>
        /// Pastes a GUID from the clipboard into the specified serialized property.
        /// </summary>
        /// <remarks>
        /// This method retrieves a GUID string from the system clipboard, validates its format, and splits it into parts to assign to the serialized property. 
        /// The GUID must be a 32-character hexadecimal string (containing digits and uppercase letters A-F). 
        /// If the clipboard does not contain a valid GUID, the method logs a warning and does not modify the property. 
        /// Ensure that the serialized property is properly structured to store GUID values before calling this method. 
        /// The method applies changes to the serialized object after successfully pasting the GUID.
        /// </remarks>
        /// <param name="property">The serialized property representing the GUID. The property must consist of multiple parts that can store
        /// the GUID values.</param>
        private void PasteGuid(SerializedProperty property)
        {
            // Ensure the GUID parts are not null before pasting
            if (GetGuidParts(property).Any(x => x == null)) return;

            // Get the GUID string from the clipboard
            string guid = EditorGUIUtility.systemCopyBuffer;

            // Validate the GUID format
            if (guid.Length != 32 || !guid.All(c => char.IsDigit(c) || (c >= 'A' && c <= 'F')))
            {
                // Log as warning for the GUID format
                Debug.LogWarning("Invalid GUID format in clipboard. Please copy a valid GUID.");

                // Return early as this GUID cannot be used
                return;
            }

            // Split the GUID into parts and assign them to the serialized property
            SerializedProperty[] guidParts = GetGuidParts(property);

            // Iterate over all of the GUID parts
            for (int i = 0; i < GuidParts.Length; i++) guidParts[i].ulongValue = Convert.ToUInt64(guid.Substring(i * 16, 16), 16);

            // Apply the changes to the serialized object
            property.serializedObject.ApplyModifiedProperties();

            // Log the pasted GUID to the console
            Debug.Log($"GUID pasted from clipboard: {guid}");
        }

        /// <summary>
        /// Resets the GUID associated with the specified serialized property.
        /// </summary>
        /// <remarks>
        /// This method displays a confirmation dialog to the user before resetting the GUID. 
        /// If the user confirms, all parts of the GUID are set to zero, and the changes are applied to the serialized object. 
        /// A log message is written to the console upon successful reset.
        /// </remarks>
        /// <param name="property">The <see cref="SerializedProperty"/> representing the GUID to reset.  This property must contain valid GUID
        /// parts for the operation to succeed.</param>
        private void ResetGuid(SerializedProperty property)
        {
            // Create a confirmation dialog before resetting the GUID
            const string warning = "Are you sure you want to reset the GUID?";

            // Ask the user if they want to erase the GUID
            if (!EditorUtility.DisplayDialog("Reset GUID", warning, "Yes", "No")) return;

            // Reset each part of the GUID to zero
            foreach (var part in GetGuidParts(property)) part.ulongValue = 0;

            // Apply the changes to the serialized object
            property.serializedObject.ApplyModifiedProperties();

            // Log the reset action to the console
            Debug.Log("GUID has been reset.");
        }

        /// <summary>
        /// Regenerates the GUID associated with the specified serialized property.
        /// </summary>
        /// <remarks>
        /// This method prompts the user with a confirmation dialog before regenerating the GUID.
        /// If the user confirms, a new GUID is generated, and its parts are assigned to the corresponding fields of the serialized property. 
        /// Changes are applied to the serialized object, and a log message is written to the console indicating the successful regeneration.
        /// </remarks>
        /// <param name="property">The serialized property whose GUID will be regenerated. This property must represent a GUID split into parts.</param>
        private void RegenerateGuid(SerializedProperty property)
        {
            // Create a confirmation dialog before regenerating the GUID
            const string warning = "Are you sure you want to regenerate the GUID?";

            // Check if the GUID is empty (all parts are zero)
            bool isEmpty = GetGuidParts(property).All(x => x != null && x.ulongValue == 0);

            // Ask the user if they want to regenerate the GUID, unless it is empty (in which case we skip the confirmation)
            if (!EditorUtility.DisplayDialog("Regenerate GUID", warning, "Yes", "No") && !isEmpty) return;

            // Generate a new GUID and update the serialized property parts
            byte[] bytes = Guid.NewGuid().ToByteArray();

            // Get the GUID parts
            SerializedProperty[] guidParts = GetGuidParts(property);

            // Iterate over all of the GUID parts
            for (int i = 0; i < GuidParts.Length; i++) guidParts[i].ulongValue = BitConverter.ToUInt64(bytes, i * 8);

            // Apply the changes to the serialized object
            property.serializedObject.ApplyModifiedProperties();

            // Log the regeneration action to the console
            Debug.Log("GUID has been regenerated.");
        }

        private static SerializedProperty[] GetGuidParts(SerializedProperty property)
        {
            // Intialize am array to hold the GUID parts
            var values = new SerializedProperty[GuidParts.Length];

            // Iterate over the property to find the GUID parts
            for (int i = 0; i < GuidParts.Length; i++) values[i] = property.FindPropertyRelative(GuidParts[i]);

            // Return the GUID parts
            return values;
        }
    }
}