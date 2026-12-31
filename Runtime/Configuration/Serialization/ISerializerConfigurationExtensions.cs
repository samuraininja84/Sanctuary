using System;
using System.Threading;
using System.Collections.Generic;
using Sanctuary.Tracking;
using IDataShard = Sanctuary.Core.IDataShard;
using SerializableGuid = Sanctuary.Core.SerializableGuid;
using System.Linq;

#if PERSISTENCE_HAS_UNITASK
using TaskType = Cysharp.Threading.Tasks.UniTask;
using BoolTask = Cysharp.Threading.Tasks.UniTask<bool>;
using ShardStoreTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.ShardStore>;
using MetadataTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.Core.SlotMetadata>;
#else
using TaskType = System.Threading.Tasks.Task;
using BoolTask = System.Threading.Tasks.Task<bool>;
using ShardStoreTask = System.Threading.Tasks.Task<Sanctuary.ShardStore>;
using MetadataTask = System.Threading.Tasks.Task<Sanctuary.Core.SlotMetadata>;
#endif

namespace Sanctuary.Configuration.Serialization
{
    public static class ISerializerConfigurationExtensions
    {
        #region Save Management

        public static async TaskType SaveAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            await configuration.Manager.SaveAsync(configuration.Name, configuration.Store, configuration.Options, token);
            SaveableTracking.OnSaveCompleted.Invoke();
        }

        public static async TaskType SaveAsync(this ISerializerConfiguration configuration, SaveOptions options, CancellationToken token = default)
        {
            await configuration.Manager.SaveAsync(configuration.Name, configuration.Store, options, token);
            SaveableTracking.OnSaveCompleted.Invoke();
        }

        public static async TaskType LoadAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            await configuration.Manager.LoadAsync(configuration.Name, token);
            SaveableTracking.OnLoadCompleted.Invoke();
        }

        public static async ShardStoreTask LoadAsShardStoreAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            var shardStore = (await configuration.Manager.LoadAsync(configuration.Name, token)).AsShardStore();
            SaveableTracking.OnLoadCompleted.Invoke();
            return shardStore;
        }

        public static async MetadataTask ReadMetadataAsync(this ISerializerConfiguration configuration, string version = null, CancellationToken token = default)
        {
            var metadata = await configuration.Manager.ReadMetadataAsync(configuration.Name, version, configuration.VerifyWrites, token);
            SaveableTracking.OnLoadCompleted.Invoke();
            return metadata;
        }

        public static async TaskType DeleteAsync(this ISerializerConfiguration configuration, CancellationToken token = default)
        {
            await configuration.Manager.DeleteAsync(configuration.Name, token);
            SaveableTracking.OnDeleteCompleted.Invoke();
        }

        public static async BoolTask ExistsAsync(this ISerializerConfiguration configuration, CancellationToken token = default) => await configuration.Manager.ExistsAsync(configuration.Name, token);

        #endregion

        #region Source Management

        public static ISerializerConfiguration AddSource(this ISerializerConfiguration configuration, ISaveableBehaviour source)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be added to this ISerializerConfiguration
            if (configuration.Sources == null) throw new InvalidOperationException("Cannot add a source to a ISerializerConfiguration that was created without a source list.");

            // Add the source to the list of sources associated with this ISerializerConfiguration
            configuration.Sources.Add(source);

            // If there is at least one source in the configuration, register it with the SaveManager to ensure that it is tracked for saving and loading
            if (configuration.Sources.Count > 0) configuration.Register();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration AddSources(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> sources)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be added to this ISerializerConfiguration
            if (configuration.Sources == null) throw new InvalidOperationException("Cannot add sources to a ISerializerConfiguration that was created without a source list.");

            // Add the sources to the list of sources associated with this ISerializerConfiguration
            foreach (var source in sources) configuration.Sources.Add(source);

            // If there is at least one source in the configuration, register it with the SaveManager to ensure that it is tracked for saving and loading
            if (configuration.Sources.Count > 0) configuration.Register();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveSource(this ISerializerConfiguration configuration, ISaveableBehaviour source)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be removed from this ISerializerConfiguration
            if (configuration.Sources == null) throw new InvalidOperationException("Cannot remove a source from a ISerializerConfiguration that was created without a source list.");

            // Remove the source list of sources associated with this ISerializerConfiguration
            configuration.Sources.Remove(source);

            // Check if there are no sources left in the configuration, and if so, unregister it 
            if (configuration.Sources.Count == 0) configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration RemoveSources(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> sources)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be removed from this ISerializerConfiguration
            if (configuration.Sources == null) throw new InvalidOperationException("Cannot remove sources from a ISerializerConfiguration that was created without a source list.");

            // Remove the sources list of sources associated with this ISerializerConfiguration
            foreach (var source in sources) configuration.Sources.Remove(source);

            // Check if there are no sources left in the configuration, and if so, unregister it 
            if (configuration.Sources.Count == 0) configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration ReplaceSources(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> sources)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be replaced in this ISerializerConfiguration
            if (configuration.Sources == null) throw new InvalidOperationException("Cannot replace sources in a ISerializerConfiguration that was created without a source list.");

            // Clear the existing sources and add the new sources to the list of sources associated with this ISerializerConfiguration
            configuration.Sources.Clear();

            // Add the new sources to the list of sources associated with this ISerializerConfiguration
            foreach (var source in sources) configuration.Sources.Add(source);

            // Check if there are no sources left in the configuration, and if so, unregister it, otherwise register it to ensure that it is tracked for saving and loading 
            if (configuration.Sources.Count == 0) configuration.Unregister();
            else configuration.Register();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static ISerializerConfiguration ClearSources(this ISerializerConfiguration configuration)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be cleared from this ISerializerConfiguration
            if (configuration.Sources == null) throw new InvalidOperationException("Cannot clear sources from a ISerializerConfiguration that was created without a source list.");

            // Clear the list of sources associated with this ISerializerConfiguration
            configuration.Sources.Clear();

            // When there are no sources left in the configuration, unregister it 
            configuration.Unregister();

            // Return the current instance to allow for method chaining
            return configuration;
        }

        public static bool Contains(this ISerializerConfiguration configuration, ISaveableBehaviour source) => configuration.Sources != null && configuration.Sources.Contains(source);

        public static bool ContainsAny(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> sources)
        {
            if (configuration.Sources == null || configuration.Sources.Count == 0) return false;
            if (sources == null || !sources.Any()) return false;
            foreach (var source in sources) if (configuration.Sources.Contains(source)) return true;
            return false;
        }

        public static bool ContainsAll(this ISerializerConfiguration configuration, IEnumerable<ISaveableBehaviour> sources)
        {
            if (configuration.Sources == null || configuration.Sources.Count == 0) return false;
            if (sources == null || !sources.Any()) return false;
            foreach (var source in sources) if (!configuration.Sources.Contains(source)) return false;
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