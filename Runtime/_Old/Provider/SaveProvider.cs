using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary.Serialization;
using Sanctuary.Layout;
using Sanctuary.Storage;

namespace Sanctuary.Samples.Provider
{
    public static class SaveProvider
    {
        private const string k_absoluteSaveProviderName = "SaveProvider [Absolute]";
        private const string k_globalSaveProviderName = "SaveProvider [Global]";
        private static string DefaultSavePath => Application.persistentDataPath + "/Saves";
        private const string DefaultExtension = ".sav";

        /// <summary>
        /// A flag indicating whether to automatically save before the save provider is destroyed.
        /// </summary>
        public static bool saveOnExit = false;

        /// <summary>
        /// The absolute SaveProvider instance.
        /// </summary>
        private static SaveManager absolute;

        /// <summary>
        /// The global SaveProvider instance.
        /// </summary>
        private static SaveManager global;

        /// <summary>
        /// The scene SaveProvider instance.
        /// </summary>
        private static SaveManager scene;
        
        /// <summary>
        /// Gets the absolute save manager.
        /// </summary>
        public static SaveManager Absolute
        {
            get
            {
                // Return existing absolute instance if available
                if (absolute != null) return absolute;

                // Create the absolute SaveManager here
                ConfigureAs(CreateUnitySingleSaveManager(DefaultSavePath, DefaultExtension), SaveScope.Absolute);

                // Return the newly created absolute instance
                return absolute;
            }
        }

        /// <summary>
        /// Gets the global save manager.
        /// </summary>
        /// <remarks>Creates the global save manager when it has not already been initialized.</remarks>
        public static SaveManager Global
        {
            get
            {
                // Return existing global instance if available
                if (global != null) return global;

                // Create the global SaveManager here
                ConfigureAs(CreateUnitySingleSaveManager(DefaultSavePath, DefaultExtension), SaveScope.Global);

                // Return the newly created global instance
                return global;
            }
        }

        /// <summary>
        /// Gets the scene-scoped save manager.
        /// </summary>
        /// <remarks>Creates the scene-scoped save manager when it has not already been initialized.</remarks>
        public static SaveManager Scene
        {
            get
            {
                // Return existing scene instance if available
                if (scene != null) return scene;

                // Get the scene save path by combining the default save path with the "Scenes" folder
                var scenePath = System.IO.Path.Combine(DefaultSavePath, "Scenes");

                // Create the scene SaveManager here
                ConfigureAs(CreateUnitySingleSaveManager(scenePath, DefaultExtension), SaveScope.Scene);

                // Return the newly created scene instance
                return scene;
            }
        }

        /// <summary>
        /// Stores shard stores grouped by save manager.
        /// </summary>
        public static Dictionary<SaveScope, ShardStore> Registry = new();

        /// <summary>
        /// Configures a save manager for the specified save scope.
        /// </summary>
        /// <param name="source">The save manager to configure.</param>
        /// <param name="scope">The scope for the save manager.</param>
        /// <returns><see langword="true"/> when the save manager is already configured or is successfully configured for the scope; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown when <paramref name="scope"/> is not a supported save scope.</exception>
        public static bool ConfigureAs(SaveManager source, SaveScope scope)
        {
            // If the source is null, throw an exception
            if (source == null) throw new System.ArgumentNullException(nameof(source), "Source SaveManager cannot be null.");

            // Get the existing SaveManager for the specified underlying scope (Absolute, Global, or Scene) to prevent an infinite loop when configuring the same SaveManager for the same scope multiple times.
            var existingManager = scope.ByUnderlyingScope();

            // If the existing manager is the same as the source, log a warning and return true
            if (existingManager == source)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.ConfigureAs: The provided SaveManager is already configured as {scope}.");
                return true;
            }

            // If there is already a SaveManager for the specified scope, log a warning and return false
            if (existingManager != null)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.ConfigureAs: Another SaveManager is already configured as {scope}. Configuration aborted.");
                return false;
            }

#if UNITY_EDITOR

            // Register the controller in the editor for debugging purposes
            RegisterManager(source);

#endif

            // Configure the SaveManager based on the provided scope
            switch (scope)
            {
                case SaveScope.Absolute:
                    absolute = source;
                    return true;
                case SaveScope.Global:
                    global = source;
                    return true;
                case SaveScope.Scene:
                    scene = source;
                    return true;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}");
            }
        }

        /// <summary>
        /// Gets the appropriate SaveManager based on the provided SaveScope.
        /// </summary>
        /// <param name="scope">The scope to get the SaveManager for.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown if an unsupported SaveScope is provided.</exception>
        /// <returns>A SaveManager corresponding to the provided scope.</returns>
        public static SaveManager ByScope(this SaveScope scope) => scope switch
        {
            // Get the SaveManager for the specified scope
            SaveScope.Absolute => Absolute,
            SaveScope.Global => Global,
            SaveScope.Scene => Scene,

            // Should never happen due to enum constraints but throw an exception if an unsupported scope is provided
            _ => throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}")
        };

        private static SaveManager ByUnderlyingScope(this SaveScope scope) => scope switch
        {
            // Get the SaveManager for the specified scope
            SaveScope.Absolute => Absolute,
            SaveScope.Global => Global,
            SaveScope.Scene => Scene,

            // Should never happen due to enum constraints but throw an exception if an unsupported scope is provided
            _ => throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}")
        };

        public static ShardStore GetStore(this SaveScope scope) => Registry.TryGetValue(scope, out var store) ? store : null;
        
        public static async Task<ShardStore> GetStoreAsync(this SaveScope scope)
        {                
            // Get the SaveManager for the current scope
            var manager = scope.ByUnderlyingScope();

            // If the manager for the scope is null
            if (manager == null)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.LoadAllStores: No SaveManager configured for scope {scope}. Skipping load operation.");
                return null;
            }

            // Load the shard store from the corresponding save slot
            var loadedStore = await manager.LoadAsStoreAsync(scope.ByScopeName());

            // Update the registry with the loaded store
            Registry[scope] = loadedStore;

            // Return the loaded store
            return Registry.TryGetValue(scope, out var store) ? store : null;
        }

        public static string ByScopeName(this SaveScope scope) => scope switch
        {
            SaveScope.Absolute => "Absolute",
            SaveScope.Global => "Global",
            SaveScope.Scene => "Scene", // Will need to be unique per scene if multiple scenes are used, consider using active scene name or active build index
            _ => throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}")
        };

        /// <summary>
        /// Clears the SaveManager instance for the specified SaveScope.
        /// </summary>
        /// <param name="scope">The scope to clear the SaveManager for.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown if an unsupported SaveScope is provided.</exception>
        public static void ClearByScope(SaveScope scope)
        {
#if UNITY_EDITOR

            // Remove the controller from the list of existing controllers in the editor for debugging purposes
            UnregisterManager(scope.ByScope());

#endif

            switch (scope)
            {
                case SaveScope.Absolute:
                    absolute = null;
                    break;
                case SaveScope.Global:
                    global = null;
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}");
            }
        }

        /// <summary>
        /// Adds or replaces the shard store associated with the specified save scope.
        /// </summary>
        /// <param name="scope">The save scope that identifies the shard store.</param>
        /// <param name="store">The shard store to associate with the save scope.</param>
        public static void AddStore(SaveScope scope, ShardStore store)
        {
            if (Registry.ContainsKey(scope)) Registry[scope] = store;
            else Registry.Add(scope, store);
        }

        /// <summary>
        /// Saves all shard stores in the specified registry.
        /// </summary>
        /// <param name="registry">The registry containing shard stores grouped by save scope.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">A save scope is not supported.</exception>
        public static async Task SaveAllStores(this Dictionary<SaveScope, ShardStore> registry)
        {
            // If the registry is null or empty, log a warning and return
            if (registry == null || registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.SaveAllStores: No stores to save. The registry is empty or null.");
                return;
            }

            foreach (var kvp in registry)
            {
                // Get the SaveManager for the current scope
                var manager = kvp.Key.ByUnderlyingScope();

                // If the manager for the scope is null
                if (manager == null)
                {
                    Debug.LogWarning($"[Sanctuary]: SaveProvider.SaveAllStores: No SaveManager configured for scope {kvp.Key}. Skipping save operation.");
                    continue;
                }

                // Save the shard store to the corresponding save slot
                await manager.SaveAsync(kvp.Key.ByScopeName(), kvp.Value);
            }
        }

        /// <summary>
        /// Loads all shard stores in the specified save registry.
        /// </summary>
        /// <remarks>Logs a warning when the registry is empty or a save scope has no configured save
        /// manager.</remarks>
        /// <param name="registry">The save registry containing shard stores and their save scopes.</param>
        public static async Task LoadAllStores(this Dictionary<SaveScope, ShardStore> registry)
        {
            // If the registry is null or empty, log a warning and return
            if (registry == null || registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.LoadAllStores: No stores to load. The registry is empty or null.");
                return;
            }

            foreach (var kvp in registry)
            {
                // Get the SaveManager for the current scope
                var manager = kvp.Key.ByUnderlyingScope();

                // If the manager for the scope is null
                if (manager == null)
                {
                    Debug.LogWarning($"[Sanctuary]: SaveProvider.LoadAllStores: No SaveManager configured for scope {kvp.Key}. Skipping load operation.");
                    continue;
                }

                // Load the shard store from the corresponding save slot
                var loadedStore = await manager.LoadAsStoreAsync(kvp.Key.ByScopeName());

                // Update the registry with the loaded store
                registry[kvp.Key] = loadedStore;
            }
        }

        /// <summary>
        /// Deletes all shard stores in the specified save scope registry.
        /// </summary>
        /// <param name="registry">The save scope registry containing the shard stores to delete.</param>
        public static async Task DeleteAllStores(this Dictionary<SaveScope, ShardStore> registry)
        {
            // If the registry is null or empty, log a warning and return
            if (registry == null || registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.ClearAllStores: No stores to clear. The registry is empty or null.");
                return;
            }

            foreach (var kvp in registry)
            {
                // Get the SaveManager for the current scope
                var manager = kvp.Key.ByUnderlyingScope();

                // If the manager for the scope is null
                if (manager == null)
                {
                    Debug.LogWarning($"[Sanctuary]: SaveProvider.ClearAllStores: No SaveManager configured for scope {kvp.Key}. Skipping clear operation.");
                    continue;
                }

                // Clear the shard store from the corresponding save slot
                await manager.DeleteAsync(kvp.Key.ByScopeName());
            }
        }

        /// <summary>
        /// Removes the saved store associated with the specified save scope.
        /// </summary>
        /// <param name="scope">The save scope whose store is removed.</param>
        public static void RemoveStore(SaveScope scope)
        {
            if (Registry.ContainsKey(scope)) Registry.Remove(scope);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Reset absolute instance
            absolute = null;

            // Reset global instance
            global = null;

            // Reset scene instance
            scene = null;

            // Reset the registry
            Registry.Clear();

#if UNITY_EDITOR

            // Remove dead references from the existing controllers list
            ExistingManagers.RemoveAll(reference => !reference.TryGetTarget(out _));

#endif
        }

#if UNITY_EDITOR

        /// <summary>
        /// A list of existing Save Managers, used for debugging purposes.
        /// </summary>
        public static readonly List<System.WeakReference<SaveManager>> ExistingManagers = new();

        /// <summary>
        /// Registers a Save Manager in the editor for debugging purposes.
        /// </summary>
        /// <remarks>This method adds the manager to the list of existing managers and sorts the list to keep the most recently added managers at the top.</remarks>
        /// <param name="manager">The Save Manager to register.</param>
        public static void RegisterManager(SaveManager manager)
        {
            // If the controller is null, do nothing
            if (manager == null) return;

            // Add the controller to the list of existing controllers
            ExistingManagers.Add(new System.WeakReference<SaveManager>(manager));
        }

        /// <summary>
        /// Unregisters a Save Manager from the editor for debugging purposes.
        /// </summary>
        /// <param name="manager">The Save Manager to unregister.</param>
        public static void UnregisterManager(SaveManager manager)
        {
            // If the controller is null, do nothing
            if (manager == null) return;

            // Remove the controller from the list of existing controllers
            ExistingManagers.RemoveAll(reference => reference.TryGetTarget(out var target) && target == manager);
        }

        /// <summary>
        /// Clears all registered Save Managers from the editor for debugging purposes.
        /// </summary>
        public static void ClearAllControllers() => ExistingManagers.Clear();
#endif

        /// <summary>
        /// Creates a save manager that stores data in a single Unity JSON file.
        /// </summary>
        /// <param name="path">The directory or file system path used for saved data.</param>
        /// <param name="extension">The file extension used for saved data.</param>
        /// <returns>A save manager configured with a Unity JSON serializer and a single-file save layout.</returns>
        private static SaveManager CreateUnitySingleSaveManager(string path, string extension = DefaultExtension) => new SaveManagerBuilder()
            .WithSerializer(new UnityJsonSerializer(true))
            .WithLayout(new SingleFileSaveLayout(new FileStorage(path, extension)))
            .Build();
    }
}