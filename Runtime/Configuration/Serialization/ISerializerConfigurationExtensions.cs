using System;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using Sanctuary.Core;
using Sanctuary.Tracking;
using IDataShard = Sanctuary.Core.IDataShard;
using SerializableGuid = Sanctuary.Core.SerializableGuid;
#if PERSISTENCE_HAS_UNITASK
using TaskType = Cysharp.Threading.Tasks.UniTask;
using BoolTask = Cysharp.Threading.Tasks.UniTask<bool>;
using ShardStoreTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.ShardStore>;
using MetadataTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.Core.SlotMetadata>;
using ShardListTask = Cysharp.Threading.Tasks.UniTask<System.Collections.Generic.IReadOnlyList<Sanctuary.Core.IDataShard>>;
#else
using TaskType = System.Threading.Tasks.Task;
using BoolTask = System.Threading.Tasks.Task<bool>;
using ShardStoreTask = System.Threading.Tasks.Task<Sanctuary.ShardStore>;
using MetadataTask = System.Threading.Tasks.Task<Sanctuary.Core.SlotMetadata>;
using ShardListTask = System.Threading.Tasks.Task<System.Collections.Generic.IReadOnlyList<Sanctuary.Core.IDataShard>>;
#endif

namespace Sanctuary.Configuration.Serialization
{
    public static class ISerializerConfigurationExtensions
    {
        #region Save Management

        public static async TaskType SaveAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            // Validate the ISerializerConfiguration before attempting to save
            if (configuration.TryValidate(out var manager, out var name, out var store))
            {
                // Run the OnBeforeSave method on each listener to prepare the data for saving
                foreach (var listener in configuration.Listeners) listener.OnBeforeSave(configuration);

                // Save the current state of the store listener using the save manager with the specified slot name and options
                await manager.SaveAsync(name, store, configuration.Options, token);

                // Invoke the OnSaveCompleted event to notify subscribers that a save operation has completed
                SaveableTracking.OnSaveCompleted.Invoke();
            }
        }

        public static async TaskType SaveAsync(this ISerializerConfiguration configuration, SaveOptions options, CancellationToken token = default)
        {
            // Validate the ISerializerConfiguration before attempting to save
            if (configuration.TryValidate(out var manager, out var name, out var store))
            {
                // Run the OnBeforeSave method on each listener to prepare the data for saving
                foreach (var listener in configuration.Listeners) listener.OnBeforeSave(configuration);

                // Save the current state of the store listener using the save manager with the specified slot name and options
                await manager.SaveAsync(name, store, options, token);

                // Invoke the OnSaveCompleted event to notify subscribers that a save operation has completed
                SaveableTracking.OnSaveCompleted.Invoke();
            }
        }

        public static async ShardListTask LoadAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            // Validate the ISerializerConfiguration before attempting to load
            if (configuration.TryValidate(out var manager, out var name))
            {
                // Load the current state of the store listener using the save manager with the specified slot name
                var shards = await manager.LoadAsync(name, token);

                // Replace the current shards in the configuration with the loaded shards to ensure that the latest data is available
                configuration.ReplaceShards(shards);

                // Run the OnAfterLoad method on each listener to process the data after loading
                foreach (var listener in configuration.Listeners) listener.OnAfterLoad(configuration);

                // Invoke the OnLoadCompleted event to notify subscribers that a load operation has completed
                SaveableTracking.OnLoadCompleted.Invoke();

                // Return the loaded shards to the caller
                return shards;
            }

            // If validation fails, return an empty list of shards to indicate that the load operation could not be completed
            return new List<IDataShard>();
        }

        public static async ShardStoreTask LoadAsStoreAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            // Validate the ISerializerConfiguration before attempting to load
            if (configuration.TryValidate(out var manager, out var name))
            {
                // Load the current state of the store listener using the save manager with the specified slot name and return it as a ShardStore
                var shardStore = (await manager.LoadAsync(name, token)).AsShardStore();

                // Replace the current shards in the configuration with the loaded shards to ensure that the latest data is available
                configuration.ReplaceShards(shardStore);

                // Run the OnAfterLoad method on each listener to process the data after loading
                foreach (var listener in configuration.Listeners) listener.OnAfterLoad(configuration);

                // Invoke the OnLoadCompleted event to notify subscribers that a load operation has completed
                SaveableTracking.OnLoadCompleted.Invoke();

                // Return the loaded ShardStore to the caller
                return shardStore;
            }

            // If validation fails, return an empty ShardStore to indicate that the load operation could not be completed
            return new ShardStore();
        }

        public static async MetadataTask ReadMetadataAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            // Validate the ISerializerConfiguration before attempting to read metadata
            if (configuration.TryValidate(out var manager, out var name))
            {
                // Read the metadata for the specified slot name and version using the save manager with the specified verification settings
                var metadata = await manager.ReadMetadataAsync(name, configuration.Version, configuration.VerifyWrites, token);

                // Update the metadata in the configuration with the read metadata to ensure that the latest information is available
                configuration.SetMetadata(metadata.ConvertToBytes());

                // Return the read metadata to the caller to allow for further processing or validation
                return metadata;
            }

            // If validation fails, return default SlotMetadata to indicate that the read operation could not be completed
            return default;
        }

        public static async MetadataTask ReadMetadataAsync(this ISerializerConfiguration configuration, string version, CancellationToken token = default)
        {
            // Validate the ISerializerConfiguration before attempting to read metadata
            if (configuration.TryValidate(out var manager, out var name))
            {
                // Read the metadata for the specified slot name and version using the save manager with the specified verification settings
                var metadata = await manager.ReadMetadataAsync(name, version, configuration.VerifyWrites, token);

                // Update the metadata in the configuration with the read metadata to ensure that the latest information is available
                configuration.SetMetadata(metadata.ConvertToBytes());

                // Return the read metadata to the caller to allow for further processing or validation
                return metadata;
            }

            // If validation fails, return default SlotMetadata to indicate that the read operation could not be completed
            return default;
        }

        public static async TaskType DeleteAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            // Validate the ISerializerConfiguration before attempting to delete
            if (configuration.TryValidate(out var manager, out var name))
            {
                // Delete the save slot using the save manager with the specified slot name
                await manager.DeleteAsync(name, token);

                // Clear the current shards in the configuration to ensure that no stale data remains after deletion
                configuration.ClearShards();

                // Run the OnDeleteCompleted method on each listener to process any necessary cleanup after deletion
                foreach (var listener in configuration.Listeners) listener.OnDeleteCompleted(configuration);

                // Invoke the OnDeleteCompleted event to notify subscribers that a delete operation has completed
                SaveableTracking.OnDeleteCompleted.Invoke();
            }
        }

        public static async BoolTask ExistsAsync(this ISerializerConfiguration configuration, CancellationToken token = default) => await configuration.Manager.ExistsAsync(configuration.Name, token);

        private static bool TryValidate(this ISerializerConfiguration configuration, out SaveManager manager, out string name)
        {
            // If the configuration is null, throw an exception to indicate that a null configuration cannot be validated
            if (configuration == null) throw new ArgumentNullException(nameof(configuration), "Cannot validate a null ISerializerConfiguration.");

            // Validate that the ISerializerConfiguration has a valid SaveManager and ShardStore instance
            manager = configuration.Manager ?? throw new InvalidOperationException("Cannot validate a ISerializerConfiguration with a null SaveManager. Ensure that the ISerializerConfiguration has a valid SaveManager instance.");
            name = configuration.Name ?? throw new InvalidOperationException("Cannot validate a ISerializerConfiguration with a null or empty slot name. Ensure that the ISerializerConfiguration has a valid slot name.");

            // If both the SaveManager and ShardStore are valid, return true
            return true;
        }

        private static bool TryValidate(this ISerializerConfiguration configuration, out SaveManager manager, out string name, out ShardStore store)
        {
            // If the configuration is null, throw an exception to indicate that a null configuration cannot be validated
            if (configuration == null) throw new ArgumentNullException(nameof(configuration), "Cannot validate a null ISerializerConfiguration.");

            // Validate that the ISerializerConfiguration has a valid SaveManager and ShardStore instance
            manager = configuration.Manager ?? throw new InvalidOperationException("Cannot validate a ISerializerConfiguration with a null SaveManager. Ensure that the ISerializerConfiguration has a valid SaveManager instance.");
            name = configuration.Name ?? throw new InvalidOperationException("Cannot validate a ISerializerConfiguration with a null or empty slot name. Ensure that the ISerializerConfiguration has a valid slot name.");
            store = configuration.Store ?? throw new InvalidOperationException("Cannot validate a ISerializerConfiguration with a null ShardStore. Ensure that the ISerializerConfiguration has a valid ShardStore instance.");

            // If both the SaveManager and ShardStore are valid, return true
            return true;
        }

        #endregion

        #region Listener Management

        public static ISerializerConfiguration AddListener(this ISerializerConfiguration configuration, ISaveableBehaviour listener)
        {
            // If the listener list is null, throw an exception to indicate that listeners cannot be added to this ISerializerConfiguration
            if (configuration.Listeners == null) throw new InvalidOperationException("Cannot add a listener to a ISerializerConfiguration that was created without a listener list.");

            // Add the listener to the list of listeners associated with this ISerializerConfiguration
            configuration.Listeners.Add(listener);

            // Remove any null listeners from the list to ensure that the configuration only contains valid listeners
            configuration.Listeners.RemoveWhere(s => s == null);

            // If there is at least one listener in the configuration, register it with the SaveManager to ensure that it is tracked for saving and loading
            if (configuration.Listeners.Count > 0) configuration.Register();
            else configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration AddListeners(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> listeners)
        {
            // If the listener list is null, throw an exception to indicate that listeners cannot be added to this ISerializerConfiguration
            if (configuration.Listeners == null) throw new InvalidOperationException("Cannot add listeners to a ISerializerConfiguration that was created without a listener list.");

            // Add the listeners to the list of listeners associated with this ISerializerConfiguration
            foreach (var listener in listeners) configuration.Listeners.Add(listener);

            // Remove any null listeners from the list to ensure that the configuration only contains valid listeners
            configuration.Listeners.RemoveWhere(s => s == null);

            // If there is at least one listener in the configuration, register it with the SaveManager to ensure that it is tracked for saving and loading
            if (configuration.Listeners.Count > 0) configuration.Register();
            else configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveListener(this ISerializerConfiguration configuration, ISaveableBehaviour listener)
        {
            // If the listener list is null, throw an exception to indicate that listeners cannot be removed from this ISerializerConfiguration
            if (configuration.Listeners == null) throw new InvalidOperationException("Cannot remove a listener from a ISerializerConfiguration that was created without a listener list.");

            // Remove the listener list of listeners associated with this ISerializerConfiguration
            configuration.Listeners.Remove(listener);

            // Remove any null listeners from the list to ensure that the configuration only contains valid listeners
            configuration.Listeners.RemoveWhere(s => s == null);

            // Check if there are no listeners left in the configuration, and if so, unregister it 
            if (configuration.Listeners.Count == 0) configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveListener(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> listeners)
        {
            // If the listener list is null, throw an exception to indicate that listeners cannot be removed from this ISerializerConfiguration
            if (configuration.Listeners == null) throw new InvalidOperationException("Cannot remove listeners from a ISerializerConfiguration that was created without a listener list.");

            // Remove the listeners list of listeners associated with this ISerializerConfiguration
            foreach (var listener in listeners) configuration.Listeners.Remove(listener);

            // Remove any null listeners from the list to ensure that the configuration only contains valid listeners
            configuration.Listeners.RemoveWhere(s => s == null);

            // Check if there are no listeners left in the configuration, and if so, unregister it 
            if (configuration.Listeners.Count == 0) configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration ReplaceListeners(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> listeners)
        {
            // If the listener list is null, throw an exception to indicate that listeners cannot be replaced in this ISerializerConfiguration
            if (configuration.Listeners == null) throw new InvalidOperationException("Cannot replace listeners in a ISerializerConfiguration that was created without a listener list.");

            // Clear the existing listeners and add the new listeners to the list of listeners associated with this ISerializerConfiguration
            configuration.Listeners.Clear();

            // Add the new listeners to the list of listeners associated with this ISerializerConfiguration
            foreach (var listener in listeners) configuration.Listeners.Add(listener);

            // Remove any null listeners from the list to ensure that the configuration only contains valid listeners
            configuration.Listeners.RemoveWhere(s => s == null);

            // Check if there are no listeners left in the configuration, and if so, unregister it, otherwise register it to ensure that it is tracked for saving and loading 
            if (configuration.Listeners.Count == 0) configuration.Unregister();
            else configuration.Register();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveMissingListeners(this ISerializerConfiguration configuration)
        {
            // If the listener list is null, throw an exception to indicate that null listeners cannot be removed from this ISerializerConfiguration
            if (configuration.Listeners == null) throw new InvalidOperationException("Cannot remove null listeners from a ISerializerConfiguration that was created without a listener list.");

            // Remove any null listeners from the list to ensure that the configuration only contains valid listeners
            configuration.Listeners.RemoveWhere(s => s == null);

            // Check if there are no listeners left in the configuration, and if so, unregister it 
            if (configuration.Listeners.Count == 0) configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration ClearListeners(this ISerializerConfiguration configuration)
        {
            // If the listener list is null, throw an exception to indicate that listeners cannot be cleared from this ISerializerConfiguration
            if (configuration.Listeners == null) throw new InvalidOperationException("Cannot clear listeners from a ISerializerConfiguration that was created without a listener list.");

            // Clear the list of listeners associated with this ISerializerConfiguration
            configuration.Listeners.Clear();

            // When there are no listeners left in the configuration, unregister it 
            configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static bool Contains(this ISerializerConfiguration configuration, ISaveableBehaviour listener) => configuration.Listeners != null && configuration.Listeners.Contains(listener);

        public static bool ContainsAny(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> listeners)
        {
            if (configuration.Listeners == null || configuration.Listeners.Count == 0) return false;
            if (listeners == null || !listeners.Any()) return false;
            foreach (var listener in listeners) if (configuration.Listeners.Contains(listener)) return true;
            return false;
        }

        public static bool ContainsAll(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> listeners)
        {
            if (configuration.Listeners == null || configuration.Listeners.Count == 0) return false;
            if (listeners == null || !listeners.Any()) return false;
            foreach (var listener in listeners) if (!configuration.Listeners.Contains(listener)) return false;
            return true;
        }

        #endregion

        #region Shard Management

        public static ISerializerConfiguration AddShard(this ISerializerConfiguration configuration, IDataShard shard)
        {
            // If the shard is null, throw an exception to indicate that a null shard cannot be added
            if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot add a null shard to the ShardStore.");

            // Add the shard to the underlying ShardStore associated with this ISerializerConfiguration
            configuration.Store.Add(shard);

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration AddShards(this ISerializerConfiguration configuration, IEnumerable<IDataShard> shards)
        {
            // If the shards collection is null, throw an exception to indicate that a null collection cannot be added
            if (shards == null) throw new ArgumentNullException(nameof(shards), "Cannot add a null collection of shards to the ShardStore.");

            // Add each shard in the collection to the underlying ShardStore associated with this ISerializerConfiguration
            foreach (var shard in shards)
            {
                // If the shard is null, throw an exception to indicate that a null shard cannot be added
                if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot add a null shard to the ShardStore.");

                //  Add the shard to the underlying ShardStore associated with this ISerializerConfiguration
                configuration.Store.Add(shard);
            }

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveShard(this ISerializerConfiguration configuration, IDataShard shard)
        {
            // If the shard is null, throw an exception to indicate that a null shard cannot be removed
            if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot remove a null shard ShardStore.");

            // Remove the shard underlying ShardStore associated with this ISerializerConfiguration
            configuration.Store.Remove(shard);

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveShards(this ISerializerConfiguration configuration, IEnumerable<IDataShard> shards)
        {
            // If the shards collection is null, throw an exception to indicate that a null collection cannot be removed
            if (shards == null) throw new ArgumentNullException(nameof(shards), "Cannot remove a null collection of shards ShardStore.");

            // Remove each shard in the collection underlying ShardStore associated with this ISerializerConfiguration
            foreach (var shard in shards)
            {
                // If the shard is null, throw an exception to indicate that a null shard cannot be removed
                if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot remove a null shard ShardStore.");

                // Remove the shard underlying ShardStore associated with this ISerializerConfiguration
                configuration.Store.Remove(shard);
            }

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveShard(this ISerializerConfiguration configuration, SerializableGuid guid)
        {
            // If the shard is null, throw an exception to indicate that a null shard cannot be removed
            if (guid == null) throw new ArgumentNullException(nameof(guid), "Cannot remove a null shard ShardStore.");

            // Remove the shard underlying ShardStore associated with this ISerializerConfiguration
            configuration.Store.Remove(guid);

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveShards(this ISerializerConfiguration configuration, IEnumerable<SerializableGuid> guids)
        {
            // If the guids collection is null, throw an exception to indicate that a null collection cannot be removed
            if (guids == null) throw new ArgumentNullException(nameof(guids), "Cannot remove a null collection of shards ShardStore.");

            // Remove each shard in the collection underlying ShardStore associated with this ISerializerConfiguration
            foreach (var guid in guids)
            {
                // If the guid is null, throw an exception to indicate that a null shard cannot be removed
                if (guid == null) throw new ArgumentNullException(nameof(guid), "Cannot remove a null shard ShardStore.");

                // Remove the shard underlying ShardStore associated with this ISerializerConfiguration
                configuration.Store.Remove(guid);
            }

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration ReplaceShards(this ISerializerConfiguration configuration, ShardStore store)
        {
            // If the store is null, throw an exception to indicate that a null store cannot be replaced
            if (store == null) throw new ArgumentNullException(nameof(store), "Cannot replace with a null ShardStore.");

            // Clear all existing shards underlying ShardStore associated with this ISerializerConfiguration
            configuration.Store.Clear();

            // Add the new shard to the underlying ShardStore associated with this ISerializerConfiguration
            configuration.Store.Add(store);

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration ReplaceShards(this ISerializerConfiguration configuration, IEnumerable<IDataShard> shards)
        {
            // If the shards collection is null, throw an exception to indicate that a null collection cannot be replaced
            if (shards == null) throw new ArgumentNullException(nameof(shards), "Cannot replace with a null collection of shards in the ShardStore.");

            // Clear all existing shards underlying ShardStore associated with this ISerializerConfiguration
            configuration.Store.Clear();

            // Add each shard in the new collection to the underlying ShardStore associated with this ISerializerConfiguration
            foreach (var shard in shards)
            {
                // If the shard is null, throw an exception to indicate that a null shard cannot be added
                if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot add a null shard to the ShardStore.");

                // Add the shard to the underlying ShardStore associated with this ISerializerConfiguration
                configuration.Store.Add(shard);
            }

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration ClearShards(this ISerializerConfiguration configuration)
        {
            // Clear all shards underlying ShardStore associated with this ISerializerConfiguration
            configuration.Store.Clear();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static bool Contains(this ISerializerConfiguration configuration, SerializableGuid guid) => configuration.Store.Contains(guid);

        public static bool TryGet(this ISerializerConfiguration configuration, SerializableGuid guid, out IDataShard shard) => configuration.Store.TryGet(guid, out shard);

        public static bool TryGet<T>(this ISerializerConfiguration configuration, SerializableGuid guid, out T shard) where T : class, IDataShard => configuration.Store.TryGet(guid, out shard);

        #endregion

        #region Metadata Management

        public static byte[] ConvertToBytes(this SlotMetadata metadata)
        {
            var bytes = new byte[metadata.Data.Length];
            for (int i = 0; i < metadata.Data.Length; i++) bytes[i] = metadata.Data[i];
            return bytes;
        }

        public static ISerializerConfiguration WithMetadata(this ISerializerConfiguration configuration, byte[] metadata)
        {
            // Create a new SaveOptions instance with the provided metadata
            configuration.SetMetadata(metadata);

            // Return a new ISerializerConfiguration instance with the updated SaveOptions
            return configuration;
        }

        public static ISerializerConfiguration WithKeepPreviousAs(this ISerializerConfiguration configuration, string previousName)
        {
            // Create a new SaveOptions instance with the provided previous name
            configuration.SetKeepPreviousAs(previousName);

            // Return a new ISerializerConfiguration instance with the updated SaveOptions
            return configuration;
        }

        #endregion
    }
}