using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary.Layout;
using Sanctuary.Storage;
using Sanctuary.Tracking;
using Sanctuary.Serialization;

namespace Sanctuary.Samples.Provider
{
    public static class SaveProvider
    {
        /// <summary>
        /// A flag indicating whether to automatically save before the save provider is destroyed.
        /// </summary>
        public static bool saveOnExit = false;

        /// <summary>
        /// The absolute SaveProvider instance.
        /// </summary>
        private static SaveManagerIdentifier absolute;

        /// <summary>
        /// The global SaveProvider instance.
        /// </summary>
        private static SaveManagerIdentifier global;

        /// <summary>
        /// The scene SaveProvider instance.
        /// </summary>
        private static SaveManagerIdentifier scene;
        
        /// <summary>
        /// Gets the absolute save manager.
        /// </summary>
        public static SaveManager Absolute
        {
            get
            {
                // Return existing absolute instance if available
                if (absolute != null) return absolute.Manager;

                // Create the absolute SaveManager here
                ConfigureAs(SaveScope.Absolute, CreateUnitySingleSaveManager(SaveableTracking.DefaultPath));

                // Return the newly created absolute instance
                return absolute.Manager;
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
                if (global != null) return global.Manager;

                // Create the global SaveManager here
                ConfigureAs(SaveScope.Global, CreateUnitySingleSaveManager(SaveableTracking.DefaultPath));

                // Return the newly created global instance
                return global.Manager;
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
                if (scene != null) return scene.Manager;

                // Get the scene save path by combining the default save path with the "Scenes" folder
                var scenePath = System.IO.Path.Combine(SaveableTracking.DefaultPath, "Scenes");

                // Create the scene SaveManager here
                ConfigureAs(SaveScope.Scene, CreateUnitySingleSaveManager(scenePath));

                // Return the newly created scene instance
                return scene.Manager;
            }
        }

        /// <summary>
        /// Stores shard stores grouped by save manager.
        /// </summary>
        public static Dictionary<SaveScope, ShardStoreSource> Registry = new();

        /// <summary>
        /// Configures a save manager for the specified save scope.
        /// </summary>
        /// <param name="manager">The save manager to configure.</param>
        /// <param name="scope">The scope for the save manager.</param>
        /// <returns><see langword="true"/> when the save manager is already configured or is successfully configured for the scope; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when <paramref name="manager"/> is <see langword="null"/>.</exception>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown when <paramref name="scope"/> is not a supported save scope.</exception>
        public static bool ConfigureAs(this SaveScope scope, SaveManager manager)
        {
            // If the source is null, throw an exception
            if (manager == null) throw new System.ArgumentNullException(nameof(manager), "Source SaveManager cannot be null.");

            // Get the existing SaveManager for the specified underlying scope (Absolute, Global, or Scene) to prevent an infinite loop when configuring the same SaveManager for the same scope multiple times.
            var existingManager = scope.ByUnderlyingScope();

            // If the existing manager is the same as the source, log a warning and return false
            if (existingManager.Manager == manager)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.ConfigureAs: The provided SaveManager is already configured as {scope}.");
                return false;
            }

            // If there is already a SaveManager for the specified scope, log a warning and return false
            if (existingManager.Initialized)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.ConfigureAs: Another SaveManager is already configured as {scope}. Configuration aborted.");
                return false;
            }

            // Configure the SaveManager based on the provided scope
            switch (scope)
            {
                case SaveScope.Absolute:
                    absolute = SaveManagerIdentifier.Create(manager, SaveScope.Absolute.ByScopeName(), SaveManagerIdentifier.IdentifierType.Exact);
                    return true;
                case SaveScope.Global:
                    global = SaveManagerIdentifier.Create(manager, SaveableTracking.DefaultSlotIdentifier, SaveManagerIdentifier.IdentifierType.Prefix);
                    return true;
                case SaveScope.Scene:
                    scene = SaveManagerIdentifier.Create(manager, SaveScope.Scene.ByScopeName(), SaveManagerIdentifier.IdentifierType.Contains);
                    return true;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}");
            }
        }

        /// <summary>
        /// Configures a save manager for the specified save scope and source.
        /// </summary>
        /// <param name="scope">The underlying save scope to configure.</param>
        /// <param name="source">The shard store source used by the save manager.</param>
        /// <returns><see langword="true"/> when the save scope is configured successfully; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="scope"/> is not a supported save scope.</exception>
        public static bool ConfigureAs(this SaveScope scope, ShardStoreSource source)
        {
            // Get the existing SaveManager for the specified underlying scope (Absolute, Global, or Scene) to prevent an infinite loop when configuring the same SaveManager for the same scope multiple times.
            var existingManager = scope.ByUnderlyingScope();

            // If there is already a SaveManager for the specified scope, log a warning and return false
            if (existingManager.Initialized)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.ConfigureAs: Another SaveManager is already configured as {scope}. Configuration aborted.");
                return false;
            }

            switch (scope)
            {
                case SaveScope.Absolute:
                    return ConfigureAs(SaveScope.Absolute, CreateUnitySingleSaveManager(SaveableTracking.DefaultPath), source);
                case SaveScope.Global:
                    return ConfigureAs(SaveScope.Global, CreateUnitySingleSaveManager(SaveableTracking.DefaultPath), source);
                case SaveScope.Scene:
                    var scenePath = System.IO.Path.Combine(SaveableTracking.DefaultPath, "Scenes");
                    return ConfigureAs(SaveScope.Scene, CreateUnitySingleSaveManager(scenePath), source);
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}");
            }
        }

        /// <summary>
        /// Configures the save manager for the specified save scope and registers the shard store source.
        /// </summary>
        /// <param name="scope">The save scope to configure.</param>
        /// <param name="manager">The save manager to configure for the scope.</param>
        /// <param name="source">The shard store source to register for the scope.</param>
        /// <returns><see langword="true"/> if the scope is configured successfully; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="System.ArgumentNullException"><paramref name="manager"/> is <see langword="null"/>.</exception>
        public static bool ConfigureAs(this SaveScope scope, SaveManager manager, ShardStoreSource source)
        {
            // If the source is null, throw an exception
            if (manager == null) throw new System.ArgumentNullException(nameof(manager), "Source SaveManager cannot be null.");

            // Configure the SaveManager for the specified scope
            var configured = ConfigureAs(scope, manager);

            // If configuration was successful, register the shard store source for the scope
            if (configured) scope.Register(source);

            // Return whether the configuration was successful
            return configured;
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

        /// <summary>
        /// Gets the save manager associated with the specified save scope.
        /// </summary>
        /// <param name="scope">The save scope.</param>
        /// <returns>The save manager for the specified scope.</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">scope is not a supported save scope.</exception>
        public static SaveManagerIdentifier ByUnderlyingScope(this SaveScope scope) => scope switch
        {
            // Get the SaveManager for the specified scope
            SaveScope.Absolute => absolute,
            SaveScope.Global => global,
            SaveScope.Scene => scene,

            // Should never happen due to enum constraints but throw an exception if an unsupported scope is provided
            _ => throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}")
        };

        /// <summary>
        /// Converts a save scope to its corresponding string name.
        /// </summary>
        /// <remarks>The "Scene" scope may require a scene-specific qualifier when multiple scenes are
        /// used.</remarks>
        /// <param name="scope">The save scope to convert.</param>
        /// <returns>The name of the save scope.</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">The save scope is not supported.</exception>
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
        public static void ClearByScope(this SaveScope scope)
        {
            switch (scope)
            {
                case SaveScope.Absolute:
                    SaveableTracking.Unregister(absolute);
                    break;
                case SaveScope.Global:
                    SaveableTracking.Unregister(global);
                    break;
                case SaveScope.Scene:
                    SaveableTracking.Unregister(scene);
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(scope), $"Unsupported Save Scope: {scope}");
            }
        }

        /// <summary>
        /// Adds or replaces the shard store associated with the specified save scope.
        /// </summary>
        /// <param name="scope">The save scope that identifies the shard store.</param>
        /// <param name="source">The shard store to associate with the save scope.</param>
        public static void Register(this SaveScope scope, ShardStoreSource source)
        {
            // If a store already exists for the specified scope, replace it; otherwise, add the new store to the registry
            if (HasStore(scope)) Registry[scope] = source;
            else Registry.Add(scope, source);

            // Register the shard store with the SaveableTracking system for tracking and management
            SaveableTracking.Register(ByUnderlyingScope(scope), source);
        }

        /// <summary>
        /// Removes the saved store associated with the specified save scope.
        /// </summary>
        /// <param name="scope">The save scope whose store is removed.</param>
        public static void Unregister(this SaveScope scope)
        {
            // Remove the shard store from the SaveableTracking system for tracking and
            SaveableTracking.Unregister(ByUnderlyingScope(scope));

            // Remove the shard store from the registry if it exists for the specified scope
            if (Registry.ContainsKey(scope)) Registry.Remove(scope);
        }

        /// <summary>
        /// Gets the shard store registered for the specified save scope.
        /// </summary>
        /// <param name="scope">The save scope whose shard store is requested.</param>
        /// <returns>The shard store for <paramref name="scope" />, or <see langword="null" /> if no store is registered.</returns>
        public static ShardStore GetStore(this SaveScope scope)
        {
            if (Registry.TryGetValue(scope, out var source)) return source.Store;
            else
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.GetStore: No store found for scope {scope}. Returning null.");
                return null;
            }
        }

        /// <summary>
        /// Determines whether a store exists for the specified save scope.
        /// </summary>
        /// <param name="scope">The save scope to locate.</param>
        /// <returns><see langword="true"/> if a store exists for the specified scope; otherwise, <see langword="false"/>.</returns>
        public static bool HasStore(this SaveScope scope) => Registry.ContainsKey(scope);

        /// <summary>
        /// Saves the store associated with the specified scope.
        /// </summary>
        /// <param name="scope">The scope whose store to save.</param>
        /// <returns>A task that represents the asynchronous save operation.</returns>
        public static async Task SaveStore(this SaveScope scope)
        {
            // If the registry is null or empty, log a warning and return
            if (Registry == null || Registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.SaveStore: No stores to save. The registry is empty or null.");
                return;
            }

            // Get the SaveManager for the specified scope
            var manager = scope.ByScope();

            // If the manager is null, log a warning and return
            if (manager == null)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.SaveStore: No SaveManager configured for scope {scope}. Cannot save store.");
                return;
            }

            // If there is no store for the specified scope, log a warning and return
            if (!HasStore(scope))
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.SaveStore: No store found for scope {scope}. Cannot save store.");
                return;
            }

            // Save the shard store to the corresponding save slot
            await manager.SaveAsync(scope.ByScopeName(), GetStore(scope));
        }

        /// <summary>
        /// Loads a shard store for the specified save scope.
        /// </summary>
        /// <remarks>Updates the store registry with the loaded store when loading succeeds.</remarks>
        /// <param name="scope">The save scope identifying the store and save manager to use.</param>
        /// <returns>The loaded shard store, or null when the registry is empty or no save manager is configured.</returns>
        public static async Task<ShardStore> LoadStore(this SaveScope scope)
        {
            // If the registry is null or empty, log a warning and return
            if (Registry == null || Registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.LoadAllStores: No stores to load. The registry is empty or null.");
                return null;
            }

            // Get the SaveManager for the specified scope
            var manager = scope.ByScope();

            // If the manager is null, log a warning and return null
            if (manager == null)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.LoadStore: No SaveManager configured for scope {scope}. Cannot load store.");
                return null;
            }

            // Load the shard store from the corresponding save slot
            var loaded = await manager.LoadAsStoreAsync(scope.ByScopeName());

            // Update the registry with the loaded store
            Registry[scope].ReplaceShards(loaded);

            // Return the loaded store
            return loaded;
        }

        /// <summary>
        /// Deletes the save store for the specified save scope.
        /// </summary>
        /// <remarks>No store is deleted when the registry is empty or no save manager is configured for the scope.</remarks>
        /// <param name="scope">The save scope whose store will be deleted.</param>
        /// <returns>A task that represents the asynchronous delete operation.</returns>
        public static async Task DeleteStore(this SaveScope scope)
        {
            // If the registry is null or empty, log a warning and return
            if (Registry == null || Registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.DeleteStore: No stores to delete. The registry is empty or null.");
                return;
            }

            // Get the SaveManager for the specified scope
            var manager = scope.ByScope();

            // If the manager is null, log a warning and return
            if (manager == null)
            {
                Debug.LogWarning($"[Sanctuary]: SaveProvider.DeleteStore: No SaveManager configured for scope {scope}. Cannot delete store.");
                return;
            }

            // Delete the shard store from the corresponding save slot
            await manager.DeleteAsync(scope.ByScopeName());

            // Remove the store from the registry after deletion
            Unregister(scope);
        }

        /// <summary>
        /// Saves all shard stores in the specified registry.
        /// </summary>
        /// <param name="registry">The registry containing shard stores grouped by save scope.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">A save scope is not supported.</exception>
        public static async Task SaveAllStores()
        {
            // If the registry is null or empty, log a warning and return
            if (Registry == null || Registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.SaveAllStores: No stores to save. The registry is empty or null.");
                return;
            }

            foreach (var kvp in Registry)
            {
                // Get the SaveManager for the current scope
                var manager = kvp.Key.ByScope();

                // If the manager for the scope is null
                if (manager == null)
                {
                    Debug.LogWarning($"[Sanctuary]: SaveProvider.SaveAllStores: No SaveManager configured for scope {kvp.Key}. Skipping save operation.");
                    continue;
                }

                // Save the shard store to the corresponding save slot
                await manager.SaveAsync(kvp.Value);
            }
        }

        /// <summary>
        /// Loads all shard stores in the specified save registry.
        /// </summary>
        /// <remarks>Logs a warning when the registry is empty or a save scope has no configured save
        /// manager.</remarks>
        /// <param name="registry">The save registry containing shard stores and their save scopes.</param>
        public static async Task LoadAllStores()
        {
            // If the registry is null or empty, log a warning and return
            if (Registry == null || Registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.LoadAllStores: No stores to load. The registry is empty or null.");
                return;
            }

            // Iterate through each save scope and its corresponding shard store in the registry
            foreach (var kvp in Registry)
            {
                // Get the SaveManager for the current scope
                var manager = kvp.Key.ByScope();

                // If the manager for the scope is null
                if (manager == null)
                {
                    Debug.LogWarning($"[Sanctuary]: SaveProvider.LoadAllStores: No SaveManager configured for scope {kvp.Key}. Skipping load operation.");
                    continue;
                }

                // Load the shard store from the corresponding save slot
                var loaded = await manager.LoadAsStoreAsync(kvp.Key.ByScopeName());

                // Update the registry with the loaded store
                Registry[kvp.Key].ReplaceShards(loaded);
            }
        }

        /// <summary>
        /// Deletes all shard stores in the specified save scope registry.
        /// </summary>
        /// <param name="registry">The save scope registry containing the shard stores to delete.</param>
        public static async Task DeleteAllStores()
        {
            // If the registry is null or empty, log a warning and return
            if (Registry == null || Registry.Count == 0)
            {
                Debug.LogWarning("[Sanctuary]: SaveProvider.ClearAllStores: No stores to clear. The registry is empty or null.");
                return;
            }

            foreach (var kvp in Registry)
            {
                // Get the SaveManager for the current scope
                var manager = kvp.Key.ByScope();

                // If the manager for the scope is null
                if (manager == null)
                {
                    Debug.LogWarning($"[Sanctuary]: SaveProvider.ClearAllStores: No SaveManager configured for scope {kvp.Key}. Skipping clear operation.");
                    continue;
                }

                // Clear the shard store from the corresponding save slot
                await manager.DeleteAsync(kvp.Key.ByScopeName());

                // Remove the store from the registry after deletion
                Unregister(kvp.Key);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Reset absolute instance
            if (absolute.Initialized) SaveableTracking.Unregister(absolute);

            // Reset global instance
            if (global.Initialized) SaveableTracking.Unregister(global);

            // Reset scene instance
            if (scene.Initialized) SaveableTracking.Unregister(scene);

            // Reset the registry
            Registry.Clear();
        }

        /// <summary>
        /// Creates a save manager that stores data in a single Unity JSON file.
        /// </summary>
        /// <param name="path">The directory or file system path used for saved data.</param>
        /// <param name="extension">The file extension used for saved data.</param>
        /// <returns>A save manager configured with a Unity JSON serializer and a single-file save layout.</returns>
        private static SaveManager CreateUnitySingleSaveManager(string path, string extension = SaveableTracking.DefaultExtension) => new SaveManagerBuilder()
            .WithSerializer(new UnityJsonSerializer(true))
            .WithLayout(new SingleFileSaveLayout(new FileStorage(path, extension)))
            .Build();
    }
}