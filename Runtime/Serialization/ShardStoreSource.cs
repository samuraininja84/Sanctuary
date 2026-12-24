using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor.Graphs;
using Object = UnityEngine.Object;

namespace Sanctuary.Serialization
{
    /// <summary>
    /// Identifies a shard slot within a shard store.
    /// </summary>
    public readonly struct ShardStoreSource : IComparable<ShardStoreSource>, IEquatable<ShardStoreSource>
    {
        private readonly string _name;
        // May not actually need this if the store tracker can handle the source objects.
        private readonly Object _source;
        private readonly ShardStore _store;

        /// <summary>
        /// The name to be used to identify the slot to save to.
        /// </summary>
        public string Name => _name;

        /// <summary>
        /// The source object that this store is associated with. 
        /// Can be null if the store is not associated with a specific object.
        /// </summary>
        public Object Source => _source;

        /// <summary>
        /// The source object that this store is associated with. 
        /// Can be null if the store is not associated with a specific object.
        /// </summary>
        public string SourceName => _source != null ? _source.name : _name;

        /// <summary>
        /// The store that contains the shards to be saved or loaded.
        /// </summary>
        public ShardStore Store => _store;

        public static ShardStoreSource Create(string name, ShardStore store) => new(name, null, store);
        public static ShardStoreSource Create(string name, Object source, ShardStore store) => new(name, source, store);

        private ShardStoreSource(string name, Object source, ShardStore store)
        {
            _name = name;
            _source = source;
            _store = store;
        }

        public int CompareTo(ShardStoreSource other) => GetHashCode().CompareTo(other.GetHashCode());

        public override bool Equals(object obj) => obj is ShardStoreSource other && Equals(other);

        public bool Equals(ShardStoreSource other)
        {
            if (other._name != _name) return false;
            if (other._source != _source) return false;
            if (!other._store.Equals(_store)) return false;
            return true;
        }

        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            hashCode.Add(_name);
            hashCode.Add(_source);
            hashCode.Add(_store);
            return hashCode.ToHashCode();
        }

        public (string name, ShardStore store) Deconstruct() => (_name, _store);

        public override string ToString() => $"ShardStoreSource(Name: {_name}, Source: {_source}, Store: {_store})";
    }

    public static class ShardStoreSourceExtensions
    {
        public static async Task SaveAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default) => await manager.SaveAsync(source.Name, source.Store, token);

        public static async Task LoadAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default) => await manager.LoadAsync(source.Name, token);

        public static async Task<ShardStore> LoadAsShardStoreAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default) => (await manager.LoadAsync(source.Name, token)).AsShardStore();

        public static async Task DeleteAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default) => await manager.DeleteAsync(source.Name, token);

        public static async Task<bool> ExistsAsync(this SaveManager manager, ShardStoreSource source, CancellationToken token = default) => await manager.ExistsAsync(source.Name, token);
    }
}
