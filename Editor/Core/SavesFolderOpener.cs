using System.IO;
using UnityEngine;
using UnityEditor;
#if PERSISTENCE_HAS_UNITASK
#else
using TaskType = System.Threading.Tasks.Task;
using ShardStoreTask = System.Threading.Tasks.Task<Sanctuary.ShardStore>;
using SaveSlotHeaderTask = System.Threading.Tasks.Task<Sanctuary.SaveSlotHeader>;
using SaveSlotInfoListTask = System.Threading.Tasks.Task<System.Collections.Generic.List<Sanctuary.SaveSlotInfo>>;
#endif

namespace Sanctuary.Editor.Core
{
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