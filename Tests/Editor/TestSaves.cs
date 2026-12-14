using System;
using System.Threading.Tasks;
using UnityEngine;
using NUnit.Framework;
using Saesentsessis.Persistence;
using Saesentsessis.Persistence.Core;
using Saesentsessis.Persistence.Layout;
using Saesentsessis.Persistence.Storage;
using Saesentsessis.Persistence.Serialization;
using Saesentsessis.Persistence.Serialization.Newtonsoft;

namespace Sanctuary.Tests
{
    public class TestSaves
    {
        public const string TestFolderName = "Save_Data_Tests";
        public const string TestRegistryFile = "test";
        public const string TestExtension = ".sav";
        public const int BenchmarkIterations = 100;
        public static string DefaultPath => System.IO.Path.Combine(Application.persistentDataPath, TestFolderName);

        [Test]
        public async Task TestSerialization()
        {
            var manager = CreateUnitySaveManager(DefaultPath);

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
        public async Task TestDeterministicSerialization()
        {
            var manager = CreateUnitySaveManager(DefaultPath);

            var store = new ShardStore();
            var playerId = SerializableGuidExtensions.Compute("player-1");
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
            var manager = CreateUnitySaveManager(DefaultPath);

            var store = new ShardStore();
            var ids = new Guid[BenchmarkIterations];
            for (int i = 0; i < BenchmarkIterations; i++)
            {
                ids[i] = Guid.NewGuid();
                store.Add(new PlayerShard(ids[i]) { level = i, health = 100.0f * i });
            }

            await manager.SaveAsync($"slot-1", store);
            Debug.Log($"Saved {BenchmarkIterations} PlayerShard instances to slot-1.\n");
            var loaded = await manager.LoadAsStoreAsync($"slot-1");

            for (int i = 0; i < BenchmarkIterations; i++) 
            { 
                loaded.TryGet<PlayerShard>(ids[i], out var player);
                Debug.Log($"Loaded PlayerShard: Level={player?.level}, Health={player?.health} | Completed iteration {i + 1}/{BenchmarkIterations}");
            }

            await manager.DeleteAsync($"slot-1");
        }

        [Test]
        public async Task TestBulkDeterministicSerialization()
        {
            var manager = CreateUnitySaveManager(DefaultPath);

            var store = new ShardStore();
            var ids = new SerializableGuid[BenchmarkIterations];
            for (int i = 0; i < BenchmarkIterations; i++)
            {
                ids[i] = SerializableGuidExtensions.Compute($"player-{i}");
                store.Add(new PlayerShard(ids[i]) { level = i, health = 100.0f * i });
            }

            await manager.SaveAsync($"slot-1", store);
            Debug.Log($"Saved {BenchmarkIterations} PlayerShard instances to slot-1.\n");
            var loaded = await manager.LoadAsStoreAsync($"slot-1");

            for (int i = 0; i < BenchmarkIterations; i++)
            {
                loaded.TryGet<PlayerShard>(ids[i], out var player);
                Debug.Log($"Loaded PlayerShard: Level={player?.level}, Health={player?.health} | Completed iteration {i + 1}/{BenchmarkIterations}");
            }

            await manager.DeleteAsync($"slot-1");
        }

        public SaveManager CreateUnitySaveManager(string path) => new SaveManagerBuilder()
            .WithSerializer(new UnityJsonSerializer(true))
            .WithLayout(new SingleFileSaveLayout(new FileStorage(path, TestExtension)))
            .Build();

#if PERSISTENCE_HAS_NEWTONSOFT

        [Test]
        public async Task TestNewtonsoftSerialization()
        {
            var manager = CreateNewtonsoftSaveManager(DefaultPath);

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
        public async Task TestDeterministicNewtonsoftSerialization()
        {
            var manager = CreateNewtonsoftSaveManager(DefaultPath);
            var store = new ShardStore();
            var playerId = SerializableGuidExtensions.Compute("player-1");
            store.Add(new PlayerShard(playerId) { level = 3, health = 87.5f });
            await manager.SaveAsync("slot-1", store);
            var loaded = await manager.LoadAsStoreAsync("slot-1");
            loaded.TryGet<PlayerShard>(playerId, out var player);
            Debug.Log($"Loaded PlayerShard: Level={player.level}, Health={player.health}");
            // Delete the save slot after testing
            await manager.DeleteAsync("slot-1");
        }

        [Test]
        public async Task TestBulkNewtonsoftSerialization()
        {
            var manager = CreateNewtonsoftSaveManager(DefaultPath);

            var store = new ShardStore();
            var ids = new Guid[BenchmarkIterations];
            for (int i = 0; i < BenchmarkIterations; i++)
            {
                ids[i] = Guid.NewGuid();
                store.Add(new PlayerShard(ids[i]) { level = i, health = 100.0f * i });
            }

            await manager.SaveAsync($"slot-1", store);
            Debug.Log($"Saved {BenchmarkIterations} PlayerShard instances to slot-1.\n");
            var loaded = await manager.LoadAsStoreAsync($"slot-1");

            for (int i = 0; i < BenchmarkIterations; i++)
            {
                loaded.TryGet<PlayerShard>(ids[i], out var player);
                Debug.Log($"Loaded PlayerShard: Level={player?.level}, Health={player?.health} | Completed iteration {i + 1}/{BenchmarkIterations}");
            }

            await manager.DeleteAsync($"slot-1");
        }

        [Test]
        public async Task TestBulkDeterministicNewtonsoftSerialization()
        {
            var manager = CreateNewtonsoftSaveManager(DefaultPath);
            var store = new ShardStore();
            var ids = new SerializableGuid[BenchmarkIterations];
            for (int i = 0; i < BenchmarkIterations; i++)
            {
                ids[i] = SerializableGuidExtensions.Compute($"player-{i}");
                store.Add(new PlayerShard(ids[i]) { level = i, health = 100.0f * i });
            }
            await manager.SaveAsync($"slot-1", store);
            Debug.Log($"Saved {BenchmarkIterations} PlayerShard instances to slot-1.\n");
            var loaded = await manager.LoadAsStoreAsync($"slot-1");
            for (int i = 0; i < BenchmarkIterations; i++)
            {
                loaded.TryGet<PlayerShard>(ids[i], out var player);
                Debug.Log($"Loaded PlayerShard: Level={player?.level}, Health={player?.health} | Completed iteration {i + 1}/{BenchmarkIterations}");
            }
            await manager.DeleteAsync($"slot-1");
        }

        public SaveManager CreateNewtonsoftSaveManager(string path) => new SaveManagerBuilder()
            .WithSerializer(new NewtonsoftJsonSerializer(CreateNewtonsoftSettings()))
            .WithLayout(new SingleFileSaveLayout(new FileStorage(path, TestExtension)))
            .Build();

        private Newtonsoft.Json.JsonSerializerSettings CreateNewtonsoftSettings()
        {
            return new()
            {
                TypeNameHandling = Newtonsoft.Json.TypeNameHandling.Auto,
                Formatting = Newtonsoft.Json.Formatting.Indented,
                NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore
            };
        }

#endif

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