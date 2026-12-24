using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Object = UnityEngine.Object;
using IDataShard = Sanctuary.Core.IDataShard;
using SerializableGuid = Sanctuary.Core.SerializableGuid;

namespace Sanctuary.Serialization
{
    /// <summary>
    /// Identifies a shard slot within a shard store.
    /// </summary>
    public readonly struct ShardStoreSource : IComparable<ShardStoreSource>, IEquatable<ShardStoreSource>
    {
        private readonly string _name;
        private readonly ShardStore _store;
        private readonly HashSet<Object> _sources;

        /// <summary>
        /// The name to be used to identify the slot to save to.
        /// </summary>
        public string Name => _name;

        /// <summary>
        /// The store that contains the shards to be saved or loaded.
        /// </summary>
        public ShardStore Store => _store;

        /// <summary>
        /// The source objects that this store is associated with. 
        /// Can be null if the store is not associated with a specific object.
        /// </summary>
        public HashSet<Object> Sources => _sources;

        #region Factory Methods

        public static ShardStoreSource Create(string name) => new(name);
        public static ShardStoreSource Create(string name, Object source) => new(name, source);
        public static ShardStoreSource Create(string name, IEnumerable<Object> sources) => new(name, sources);
        public static ShardStoreSource Create(string name, ShardStore store) => new(name, store);
        public static ShardStoreSource Create(string name, ShardStore store, Object source) => new(name, store, source);
        public static ShardStoreSource Create(string name, ShardStore store, IEnumerable<Object> sources) => new(name, store, sources);

        #endregion

        #region Constructors

        private ShardStoreSource(string name)
        {
            _name = name;
            _store = new ShardStore();
            _sources = new();
        }

        private ShardStoreSource(string name, Object source)
        {
            _name = name;
            _store = new ShardStore();
            _sources = source != null ? source.ToHashset() : new();
        }

        public ShardStoreSource(string name, IEnumerable<Object> sources)
        {
            _name = name;
            _store = new ShardStore();
            _sources = sources != null ? sources.ToHashset() : new();
        }

        private ShardStoreSource(string name, ShardStore store)
        {
            _name = name;
            _store = store ?? new ShardStore();
            _sources = new();
        }

        private ShardStoreSource(string name, ShardStore store, Object source)
        {
            _name = name;
            _store = store ?? new ShardStore();
            _sources = source != null ? source.ToHashset() : new();
        }

        private ShardStoreSource(string name, ShardStore store, IEnumerable<Object> sources)
        {
            _name = name;
            _store = store ?? new ShardStore();
            _sources = sources != null ? sources.ToHashset() : new();
        }

        #endregion

        #region Source Management

        public ShardStoreSource AddSource(Object source)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be added to this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot add a source to a ShardStoreSource that was created without a source list.");

            // Add the source to the list of sources associated with this ShardStoreSource
            _sources.Add(source);

            // Return the current instance to allow for method chaining
            return this;
        }

        public ShardStoreSource RemoveSource(Object source)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be removed from this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot remove a source from a ShardStoreSource that was created without a source list.");

            // Remove the source from the list of sources associated with this ShardStoreSource
            _sources.Remove(source);

            // Return the current instance to allow for method chaining
            return this;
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

        public bool Contains(SerializableGuid guid) => _store.Contains(guid);

        public bool TryGet(SerializableGuid guid, out IDataShard shard) => _store.TryGet(guid, out shard);

        public bool TryGet<T>(SerializableGuid guid, out T shard) where T : class, IDataShard => _store.TryGet(guid, out shard);

        #endregion

        #region Overrides and Operators

        public int CompareTo(ShardStoreSource other) => GetHashCode().CompareTo(other.GetHashCode());

        public (string name, ShardStore store, HashSet<Object> sources) Deconstruct() => (_name, _store, _sources);

        public override bool Equals(object obj) => obj is ShardStoreSource other && Equals(other);

        public bool Equals(ShardStoreSource other)
        {
            if (other._name != _name) return false;
            if (other._sources != _sources) return false;
            if (!other._store.Equals(_store)) return false;
            return true;
        }

        public override int GetHashCode() => HashCode.Combine(_name, _sources, _store);

        public static bool operator ==(ShardStoreSource left, ShardStoreSource right) => left.Equals(right);

        public static bool operator !=(ShardStoreSource left, ShardStoreSource right) => !left.Equals(right);

        public override string ToString() => $"ShardStoreSource(Name: {_name}, Sources: {_sources}, Store: {_store})";

        #endregion
    }

    public static class ShardStoreSourceExtensions
    {
        public static HashSet<Object> ToHashset(this Object obj) => obj != null ? new HashSet<Object> { obj } : new();

        public static HashSet<Object> ToHashset(this IEnumerable<Object> objects) => objects != null ? new HashSet<Object>(objects) : new();

        public static async Task SaveAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            await manager.SaveAsync(source.Name, source.Store, token);
            SaveManagement.OnSaveCompleted.Invoke();
        }

        public static async Task LoadAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            await manager.LoadAsync(source.Name, token);
            SaveManagement.OnLoadCompleted.Invoke();
        }

        public static async Task<ShardStore> LoadAsShardStoreAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            var shardStore = (await manager.LoadAsync(source.Name, token)).AsShardStore();
            SaveManagement.OnLoadCompleted.Invoke();
            return shardStore;
        }

        public static async Task DeleteAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default)
        {
            await manager.DeleteAsync(source.Name, token);
            SaveManagement.OnDeleteCompleted.Invoke();
        }

        public static async Task<bool> ExistsAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default) => await manager.ExistsAsync(source.Name, token);
    }
}