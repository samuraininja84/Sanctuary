using System;
using System.Linq;
using System.Collections.Generic;

namespace Sanctuary.Tracking
{
    public static class SaveableTracking
    {
        public const string DefaultFolder = "Save_Data";
        public static string DefaultPath => System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, DefaultFolder);

        // Registry to hold the mapping between SaveManager instances and their corresponding ShardStoreSource instances
        public static readonly Dictionary<SaveManagerIdentifier, ShardStoreSource> registry = new();

        // Events for registry changes
        public static Action<SaveManagerIdentifier, ShardStoreSource> OnStoreRegistered = delegate { };
        public static Action<SaveManagerIdentifier> OnStoreUnregistered = delegate { };
        public static Action OnRegistryCleared = delegate { };

        // Events for save, load, and delete operations
        public static Action OnSaveCompleted = delegate { };
        public static Action OnLoadCompleted = delegate { };
        public static Action OnDeleteCompleted = delegate { };

        // #if UNITY_EDITOR

        // static SaveableTracking() => UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += OnSceneOpened;

        // private static void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, UnityEditor.SceneManagement.OpenSceneMode mode)
        // {
            //// Clear any dead references from the registry before registering new saveable behaviours
            // ClearDeadReferences();

            //// Find all ISaveableBehaviour instances in the scene and register them
            // var saveables = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<ISaveableBehaviour>(true));

            //// Register each saveable behaviour with the Sanctuary system
            // foreach (var saveable in saveables.ToArray()) saveable.Register();
        // }

        // #endif

        public static void Register(SaveManagerIdentifier identifier, ShardStoreSource source)
        {
            if (!registry.ContainsKey(identifier)) registry.Add(identifier, source);
            OnStoreRegistered.Invoke(identifier, source);
        }

        public static void Unregister(SaveManagerIdentifier identifier)
        {
            if (registry.ContainsKey(identifier)) registry.Remove(identifier);
            OnStoreUnregistered.Invoke(identifier);
        }

        public static void ClearDeadReferences()
        {
            static bool Dead(SaveManagerIdentifier id) => id.Sources == null || id.Sources.Count == 0;
            var deadReferences = registry.Where(kvp => Dead(kvp.Key)).Select(kvp => kvp.Key).ToList();
            foreach (var identifier in deadReferences) Unregister(identifier);
        }

        public static void ClearRegistry()
        {
            registry.Clear();
            OnRegistryCleared.Invoke();
        }
    }
}
