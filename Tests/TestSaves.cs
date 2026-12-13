using NUnit.Framework;
using Saesentsessis.Persistence;
using Saesentsessis.Persistence.Core;
using Saesentsessis.Persistence.Layout;
using Saesentsessis.Persistence.Serialization;
using Saesentsessis.Persistence.Storage;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

namespace Sanctuary.Tests
{
    public class TestSaves
    {
        public const string TestFolderName = "Save_Data_Tests";
        public const string TestRegistryFile = "test";
        public const string TestExtension = ".sav";
        public const int BenchmarkIterations = 100;

        [Test]
        public async Task TestSerialization()
        {
            var path = System.IO.Path.Combine(Application.persistentDataPath, TestFolderName);
            var storage = new FileStorage(path, TestExtension); // Application.persistentDataPath
            var layout = new SingleFileSaveLayout(storage);     // one checksummed file per slot
            var manager = new SaveManager(new UnityJsonSerializer(), layout);

            var store = new ShardStore();
            var playerId = Guid.NewGuid();
            store.Add(new PlayerShard(playerId) { level = 3, health = 87.5f });

            await manager.SaveAsync("slot-1", store);

            var loaded = await manager.LoadAsStoreAsync("slot-1");
            loaded.TryGet<PlayerShard>(playerId, out var player);

            Debug.Log($"Loaded PlayerShard: Level={player.level}, Health={player.health}");

            // Delete the save slot after testing
            await manager.DeleteAsync("slot-1");
        }

        [Test]
        public async Task TestBulkSerialization()
        {
            var path = System.IO.Path.Combine(Application.persistentDataPath, TestFolderName);
            var storage = new FileStorage(path, TestExtension); // Application.persistentDataPath
            var layout = new SingleFileSaveLayout(storage);     // one checksummed file per slot
            var manager = new SaveManager(new UnityJsonSerializer(), layout);

            var ids = new Guid[BenchmarkIterations];

            var store = new ShardStore();

            for (int i = 0; i < BenchmarkIterations; i++)
            {
                var playerId = Guid.NewGuid();
                ids[i] = playerId;
                store.Add(new PlayerShard(playerId) { level = i, health = 100.0f * i });
                Debug.Log($"Prepared PlayerShard for slot-1: Level={i}, Health={100.0f * i}");
            }

            await manager.SaveAsync($"slot-1", store);
            Debug.Log($"Saved {BenchmarkIterations} PlayerShard instances to slot-1.");
            var loaded = await manager.LoadAsStoreAsync($"slot-1");

            for (int i = 0; i < BenchmarkIterations; i++) 
            { 
                loaded.TryGet<PlayerShard>(ids[i], out var player);
                Debug.Log($"Loaded PlayerShard from slot-1: Level={player?.level}, Health={player?.health} | Completed iteration {i + 1}/{BenchmarkIterations}");
            }

            await manager.DeleteAsync($"slot-1");
        }

        [Serializable]
        [ShardSchema(1)]
        public class PlayerShard : IDataShard
        {
            [SerializeField] private SerializableGuid id;
            [SerializeField] public int level;
            [SerializeField] public float health;

            [NonSerialized] private bool _dirty = true;

            public PlayerShard() { }
            public PlayerShard(Guid guid) => id = guid;

            public SerializableGuid Identifier => id;
            public bool IsDirty => _dirty;
            public void ClearDirty() => _dirty = false;
            public void MarkDirty() => _dirty = true;
        }
    }
}