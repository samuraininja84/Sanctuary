using System;
using UnityEngine;
using UnityEditor;
using Sanctuary.Editor.Extensions;
using System.Threading.Tasks;

namespace Sanctuary.Editor.Core
{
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
        /// Begins a configuration area with the specified layout and editor field style.
        /// </summary>
        /// <param name="rect">The rectangle that defines the available width for the configuration area.</param>
        /// <param name="y">The vertical position of the configuration area.</param>
        /// <param name="height">The height of the configuration area.</param>
        /// <param name="padding">The horizontal padding applied inside the configuration area.</param>
        public static void StartConfigurationArea(Rect rect, float y, float height, float padding = 3f) => GUILayout.BeginArea(new(padding, y, rect.width - (padding * 2), height), EditorStyles.objectFieldThumb);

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
        public static string CompileAllInfo(SaveSlotInfo info, SaveSlotHeader header)
        {
            // Extract the relevant information from the save slot
            string sourceName = "ID: " + info.Slot;
            string startedAt = "Started At: " + header.WrittenUtc.ToLocalTime().ToString("g");
            string lastModified = "Last Modified: " + info.ModifiedUtc.ToLocalTime().ToString("g");
            string playTime = "Total Play Time: " + "N/A";
            string size = "File Size: " + Sanctuary.Extensions.StringExtensions.GetReadableFileSize(info.TotalBytes);
            string keys = "Key Count: " + info.KeyCount;
            string version = "Schema Version: " + header.FormatVersion;

            // Combine the info into a string
            return $"{sourceName} | {version} \n{startedAt}\n{playTime}\n{lastModified}\n{size} | {keys}";
        }
    }
}