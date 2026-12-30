using System.Threading;
using System.Collections.Generic;
using Sanctuary.Core;
#if PERSISTENCE_HAS_UNITASK
using LoadResultTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.LoadResult>;
using ShardStoreTask = Cysharp.Threading.Tasks.UniTask<Sanctuary.ShardStore>;
#else
using LoadResultTask = System.Threading.Tasks.Task<Sanctuary.LoadResult>;
using ShardStoreTask = System.Threading.Tasks.Task<Sanctuary.ShardStore>;
#endif

namespace Sanctuary
{
    public static class ShardStoreExtensions
    {
        /// <summary>
        /// Adds a collection of data shards to the shard store.
        /// </summary>
        /// <remarks>Supports method chaining.</remarks>
        /// <param name="store">The shard store to modify.</param>
        /// <param name="shards">The data shards to add.</param>
        /// <returns>The modified shard store.</returns>
        public static ShardStore Add(this ShardStore store, IEnumerable<IDataShard> shards)
        {
            // Add each shard from the provided collection to the ShardStore
            foreach (var shard in shards) store.Add(shard);

            // Return the modified ShardStore to allow for method chaining
            return store;
        }

        /// <summary>
        /// Replaces the contents of a shard store.
        /// </summary>
        /// <param name="store">The shard store to modify.</param>
        /// <param name="shards">The shards to add to the shard store.</param>
        /// <returns>The modified shard store.</returns>
        public static ShardStore Replace(this ShardStore store, IEnumerable<IDataShard> shards)
        {
            // Clear the existing shards in the ShardStore
            store.Clear();

            // Add each shard from the provided collection to the ShardStore
            foreach (var shard in shards) store.Add(shard);

            // Return the modified ShardStore to allow for method chaining
            return store;
        }

        /// <summary>
        /// Creates a shard store for the data shard.
        /// </summary>
        /// <param name="self">The data shard used to create the shard store.</param>
        /// <returns>A shard store for the data shard.</returns>
        public static ShardStore AsShardStore(this IDataShard self) => new(self);

        /// <summary>
        /// Wraps a flat shard list in a queryable <see cref="ShardStore"/>. If the list
        /// already is a ShardStore it is returned as-is, so this is safe to call on a
        /// SaveManager load result without a redundant copy.
        /// </summary>
        public static ShardStore AsShardStore(this IReadOnlyList<IDataShard> self) => self as ShardStore ?? new ShardStore(self);

        /// <summary>
        /// Loads a slot and returns the shards as a queryable <see cref="ShardStore"/>
        /// instead of a bare list. Convenience over <c>LoadAsync(...).AsShardStore()</c>.
        /// </summary>
        /// <remarks>
        /// Unlike wrapping the list yourself, the manager then knows the store holds the slot's save, so
        /// the first save of it writes only dirty shards instead of all of them.
        /// </remarks>
        public static async ShardStoreTask LoadAsStoreAsync(this SaveManager manager, string slot, CancellationToken cancellation = default)
        {
            var shards = await manager.LoadAsync(slot, cancellation);
            var store = shards.AsShardStore();
            manager.TransferOrigin(slot, shards, store);
            return store;
        }

        /// <summary>
        /// <see cref="SaveManager.TryLoadAsync"/> with <see cref="LoadResult.Shards"/> already a
        /// <see cref="ShardStore"/> when the save was loaded: <see cref="AsShardStore"/> returns it as it is.
        /// </summary>
        /// <remarks>As with <see cref="LoadAsStoreAsync"/>, the first save of the store writes only dirty shards.</remarks>
        public static async LoadResultTask TryLoadAsStoreAsync(this SaveManager manager, string slot, CancellationToken cancellation = default)
        {
            LoadResult result = await manager.TryLoadAsync(slot, cancellation);
            if (result.IsLoaded == false) return result;

            ShardStore store = result.Shards.AsShardStore();
            manager.TransferOrigin(slot, result.Shards, store);
            return result.WithShards(store);
        }
    }
}
