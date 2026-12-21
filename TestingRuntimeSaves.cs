using System;
using System.Threading.Tasks;
using UnityEngine;
using Sanctuary;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Storage;
using Sanctuary.Serialization;
using Sanctuary.Samples.Provider;

public class TestingRuntimeSaves : MonoBehaviour
{
    public const string TestFolderName = "Save_Data_Tests";
    public const string TestRegistryFile = "test";
    public const string TestExtension = ".sav";
    public static string DefaultPath => System.IO.Path.Combine(Application.persistentDataPath, TestFolderName);

    [Range(0, 100)]
    public int SlotID = 0;

    public SaveManager CreateUnitySaveManager(string path) => new SaveManagerBuilder()
        .WithSerializer(new UnityJsonSerializer(true))
        .WithLayout(new SingleFileSaveLayout(new FileStorage(path, TestExtension)))
        .Build();

    [ContextMenu("Test Save Providers")]
    public async void TestProviders() => await TestSerialization(SlotID);

    public async Task TestSerialization(int slotId)
    {
        if (SaveProvider.ConfigureAs(CreateUnitySaveManager(DefaultPath), SaveScope.Global))
        {
            var manager = SaveProvider.Global;

            var store = new ShardStore();
            var playerId = Guid.NewGuid();
            store.Add(new PlayerShard(playerId) { level = 3, health = 87.5f });

            // Save the store to a slot
            var slotName = $"slot-{slotId}";

            await manager.SaveAsync(slotName, store);

            var loaded = await manager.LoadAsStoreAsync(slotName);
            loaded.TryGet<PlayerShard>(playerId, out var player);

            Debug.Log($"Loaded PlayerShard: Level={player.level}, Health={player.health}");

            //// Delete the save slot after testing
            //await manager.DeleteAsync(slotName);
        }   
    }

    [ContextMenu("Test Multiple Serialization")]
    public async void TestMultipleSerialization()
    {
        if (SaveProvider.ConfigureAs(CreateUnitySaveManager(DefaultPath), SaveScope.Global))
        {
            var store = new ShardStore();
            var playerId = Guid.NewGuid();
            store.Add(new PlayerShard(playerId) { level = 3, health = 87.5f });

            var registry = new System.Collections.Generic.Dictionary<SaveScope, ShardStore>
            {
                { SaveScope.Global, store },
                { SaveScope.Absolute, new ShardStore() }
            };

            SaveProvider.Registry = registry;

            await SaveProvider.SaveAllStores(registry);
            await SaveProvider.LoadAllStores(registry);

            var loaded = SaveProvider.GetStore(SaveScope.Global);
            loaded.TryGet<PlayerShard>(playerId, out var player);

            Debug.Log($"Loaded PlayerShard: Level={player.level}, Health={player.health}");
        }

        if (SaveProvider.ConfigureAs(CreateUnitySaveManager(DefaultPath), SaveScope.Absolute))
        {
            var store = new ShardStore();
            var playerId = Guid.NewGuid();
            store.Add(new PlayerShard(playerId) { level = 3, health = 87.5f });

            var registry = new System.Collections.Generic.Dictionary<SaveScope, ShardStore>
            {
                { SaveScope.Absolute, store }
            };

            SaveProvider.Registry = registry;

            await SaveProvider.SaveAllStores(registry);
            await SaveProvider.LoadAllStores(registry);

            var loaded = SaveProvider.GetStore(SaveScope.Absolute);
            loaded.TryGet<PlayerShard>(playerId, out var player);

            Debug.Log($"Loaded PlayerShard: Level={player.level}, Health={player.health}");
        }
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
