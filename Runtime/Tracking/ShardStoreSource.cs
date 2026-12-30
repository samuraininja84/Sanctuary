using System;
using System.Threading;
using System.Collections.Generic;
using IDataShard = Sanctuary.Core.IDataShard;
using SerializableGuid = Sanctuary.Core.SerializableGuid;
#if PERSISTENCE_HAS_UNITASK
using TaskType = Cysharp.Threading.Tasks.UniTask;
using BoolTask = Cysharp.Threading.Tasks.UniTask<bool>;
using ShardStoreTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.ShardStore>;
#else
using TaskType = System.Threading.Tasks.Task;
using BoolTask = System.Threading.Tasks.Task<bool>;
using ShardStoreTask = System.Threading.Tasks.Task<Sanctuary.ShardStore>;
#endif

namespace Sanctuary.Tracking
{
    /// <summary>
    /// Combines a name and a ShardStore to create a unique identifier for saving and loading data.
    /// </summary>
    public readonly struct ShardStoreSource : IComparable<ShardStoreSource>, IEquatable<ShardStoreSource>
    {
        private readonly string _name;
        private readonly ShardStore _store;
        private readonly SaveOptions _options;

        /// <summary>
        /// The name to be used to identify the slot to save to.
        /// </summary>
        public string Name => _name;

        /// <summary>
        /// The store that contains the shards to be saved or loaded.
        /// </summary>
        public ShardStore Store => _store;

        /// <summary>
        /// The options to be used when saving or loading the store source.
        /// </summary>
        public SaveOptions Options => _options;

        #region Factory Methods

        public static ShardStoreSource Create(string name) => new(name, null);
        public static ShardStoreSource Create(string name, ShardStore store) => new(name, store);
        public static ShardStoreSource Create(string name, ReadOnlyMemory<byte> metadata) => new(name, null, metadata);
        public static ShardStoreSource Create(string name, string previousName) => new(name, null, previousName);
        public static ShardStoreSource Create(string name, ShardStore store, SaveOptions options) => new(name, store, options);
        public static ShardStoreSource Create(string name, ShardStore store, ReadOnlyMemory<byte> metadata) => new(name, store, metadata);
        public static ShardStoreSource Create(string name, ShardStore store, string previousName) => new(name, store, previousName);

        #endregion

        #region Constructors

        private ShardStoreSource(string name, ShardStore store)
        {
            _name = name;
            _store = store ?? new ShardStore();
            _options = SaveOptions.Default;
        }

        private ShardStoreSource(string name, ShardStore store, SaveOptions options)
        {
            _name = name;
            _store = store ?? new ShardStore();
            _options = options;
        }

        private ShardStoreSource(string name, ShardStore store, ReadOnlyMemory<byte> metadata)
        {
            _name = name;
            _store = store ?? new ShardStore();
            _options = new SaveOptions(metadata);
        }

        private ShardStoreSource(string name, ShardStore store, string previousName)
        {
            _name = name;
            _store = store ?? new ShardStore();
            _options = SaveOptions.Default.WithKeepPreviousAs(previousName);
        }

        #endregion

        #region Shard Management

        public ShardStoreSource AddShard(IDataShard shard)
        {
            // If the shard is null, throw an exception to indicate that a null shard cannot be added
            if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot add a null shard to the ShardStore.");

            // Add the shard to the underlying ShardStore associated with this ShardStoreSource
            _store.Add(shard);

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource AddShards(IEnumerable<IDataShard> shards)
        {
            // If the shards collection is null, throw an exception to indicate that a null collection cannot be added
            if (shards == null) throw new ArgumentNullException(nameof(shards), "Cannot add a null collection of shards to the ShardStore.");

            // Add each shard in the collection to the underlying ShardStore associated with this ShardStoreSource
            foreach (var shard in shards)
            {
                // If the shard is null, throw an exception to indicate that a null shard cannot be added
                if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot add a null shard to the ShardStore.");

                //  Add the shard to the underlying ShardStore associated with this ShardStoreSource
                _store.Add(shard);
            }

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource RemoveShard(IDataShard shard)
        {
            // If the shard is null, throw an exception to indicate that a null shard cannot be removed
            if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot remove a null shard from the ShardStore.");

            // Remove the shard from the underlying ShardStore associated with this ShardStoreSource
            _store.Remove(shard);

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource RemoveShards(IEnumerable<IDataShard> shards)
        {
            // If the shards collection is null, throw an exception to indicate that a null collection cannot be removed
            if (shards == null) throw new ArgumentNullException(nameof(shards), "Cannot remove a null collection of shards from the ShardStore.");

            // Remove each shard in the collection from the underlying ShardStore associated with this ShardStoreSource
            foreach (var shard in shards)
            {
                // If the shard is null, throw an exception to indicate that a null shard cannot be removed
                if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot remove a null shard from the ShardStore.");

                // Remove the shard from the underlying ShardStore associated with this ShardStoreSource
                _store.Remove(shard);
            }

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource RemoveShard(SerializableGuid guid)
        {
            // If the shard is null, throw an exception to indicate that a null shard cannot be removed
            if (guid == null) throw new ArgumentNullException(nameof(guid), "Cannot remove a null shard from the ShardStore.");

            // Remove the shard from the underlying ShardStore associated with this ShardStoreSource
            _store.Remove(guid);

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource RemoveShards(IEnumerable<SerializableGuid> guids)
        {
            // If the guids collection is null, throw an exception to indicate that a null collection cannot be removed
            if (guids == null) throw new ArgumentNullException(nameof(guids), "Cannot remove a null collection of shards from the ShardStore.");

            // Remove each shard in the collection from the underlying ShardStore associated with this ShardStoreSource
            foreach (var guid in guids)
            {
                // If the guid is null, throw an exception to indicate that a null shard cannot be removed
                if (guid == null) throw new ArgumentNullException(nameof(guid), "Cannot remove a null shard from the ShardStore.");

                // Remove the shard from the underlying ShardStore associated with this ShardStoreSource
                _store.Remove(guid);
            }

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource ReplaceShards(ShardStore store)
        {
            // If the store is null, throw an exception to indicate that a null store cannot be replaced
            if (store == null) throw new ArgumentNullException(nameof(store), "Cannot replace with a null ShardStore.");

            // Clear all existing shards from the underlying ShardStore associated with this ShardStoreSource
            _store.Clear();

            // Add the new shard to the underlying ShardStore associated with this ShardStoreSource
            _store.Add(store);

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource ReplaceShards(IEnumerable<IDataShard> shards)
        {
            // If the shards collection is null, throw an exception to indicate that a null collection cannot be replaced
            if (shards == null) throw new ArgumentNullException(nameof(shards), "Cannot replace with a null collection of shards in the ShardStore.");

            // Clear all existing shards from the underlying ShardStore associated with this ShardStoreSource
            _store.Clear();

            // Add each shard in the new collection to the underlying ShardStore associated with this ShardStoreSource
            foreach (var shard in shards)
            {
                // If the shard is null, throw an exception to indicate that a null shard cannot be added
                if (shard == null) throw new ArgumentNullException(nameof(shard), "Cannot add a null shard to the ShardStore.");

                // Add the shard to the underlying ShardStore associated with this ShardStoreSource
                _store.Add(shard);
            }

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource ClearShards()
        {
            // Clear all shards from the underlying ShardStore associated with this ShardStoreSource
            _store.Clear();

            // Return the current instance to allow for method chaining
            return this;
        }

        public bool Contains(SerializableGuid guid) => _store.Contains(guid);

        public bool TryGet(SerializableGuid guid, out IDataShard shard) => _store.TryGet(guid, out shard);

        public bool TryGet<T>(SerializableGuid guid, out T shard) where T : class, IDataShard => _store.TryGet(guid, out shard);

        #endregion

        #region Metadata Management

        public ShardStoreSource WithMetadata(ReadOnlyMemory<byte> metadata)
        {
            // Create a new SaveOptions instance with the provided metadata
            var newOptions = _options.WithMetadata(metadata);

            // Return a new ShardStoreSource instance with the updated SaveOptions
            return new ShardStoreSource(_name, _store, newOptions);
        }

        public ShardStoreSource WithKeepPreviousAs(string previousName)
        {
            // Create a new SaveOptions instance with the provided previous name
            var newOptions = _options.WithKeepPreviousAs(previousName);

            // Return a new ShardStoreSource instance with the updated SaveOptions
            return new ShardStoreSource(_name, _store, newOptions);
        }

        #endregion

        #region Overrides and Operators

        public int CompareTo(ShardStoreSource other) => GetHashCode().CompareTo(other.GetHashCode());

        public (string name, ShardStore store) Deconstruct() => (_name, _store);

        public override bool Equals(object obj) => obj is ShardStoreSource other && Equals(other);

        public bool Equals(ShardStoreSource other)
        {
            if (other._name != _name) return false;
            if (!other._store.Equals(_store)) return false;
            return true;
        }

        public override int GetHashCode() => HashCode.Combine(_name, _store);

        public static bool operator ==(ShardStoreSource left, ShardStoreSource right) => left.Equals(right);

        public static bool operator !=(ShardStoreSource left, ShardStoreSource right) => !left.Equals(right);

        public override string ToString() => $"ShardStoreSource(Name: {_name}, Store: {_store})";

        #endregion
    }

    public static class ShardStoreSourceExtensions
    {
        public static async TaskType SaveAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            await manager.SaveAsync(source.Name, source.Store, source.Options, token);
            SaveableTracking.OnSaveCompleted.Invoke();
        }

        public static async TaskType SaveAsync(this SaveManager manager, ShardStoreSource source, SaveOptions options, CancellationToken token = default)
        {
            await manager.SaveAsync(source.Name, source.Store, options, token);
            SaveableTracking.OnSaveCompleted.Invoke();
        }

        public static async TaskType LoadAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            await manager.LoadAsync(source.Name, token);
            SaveableTracking.OnLoadCompleted.Invoke();
        }

        public static async ShardStoreTask LoadAsShardStoreAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            var shardStore = (await manager.LoadAsync(source.Name, token)).AsShardStore();
            SaveableTracking.OnLoadCompleted.Invoke();
            return shardStore;
        }

        public static async TaskType ReadMetadataAsync(this SaveManager manager, ShardStoreSource source, string version, bool verify, CancellationToken token = default)
        {
            await manager.ReadMetadataAsync(source.Name, version, verify, token);
            SaveableTracking.OnLoadCompleted.Invoke();
        }

        public static async TaskType DeleteAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            await manager.DeleteAsync(source.Name, token);
            SaveableTracking.OnDeleteCompleted.Invoke();
        }

        public static async BoolTask ExistsAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default) => await manager.ExistsAsync(source.Name, token);
    }
}