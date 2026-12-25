using System;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Serialization;
using Sanctuary.Storage;

public class TestTracker : MonoBehaviour
{
    [Header("Save Management Settings")]
    [Range(0, 100)]
    public int slotIndex = 42;
    [Range(1, 100)]
    public int iterations = 50;

    [Header("Tracked Objects")]
    public List<GameObject> sourceObjects = new();

    private SaveManagerIdentifier identifier;
    private ShardStoreSource storeSource;
    private SaveManager Manager => identifier.Manager;

    public const string DefaultFolder = "Save_Data";
    public const string DefaultSlotIdentifier = "slot";
    public static string DefaultPath => System.IO.Path.Combine(Application.persistentDataPath, DefaultFolder);

    private void OnValidate() => UpdateSource();

    private void OnDestroy() => Dispose();

    private void UpdateSource()
    {
        // Create a list of tracked objects from the source objects and add this TestTracker instance to the list
        var trackedObjects = new List<UnityEngine.Object>(sourceObjects) { this };

        // Create a save manager for the default path
        if (!identifier.Initialized) identifier = SaveManagerIdentifier.Create(CreateUnitySaveManager(DefaultPath), DefaultSlotIdentifier, SaveManagerIdentifier.IdentifierType.Prefix, trackedObjects);
        else identifier.ReplaceSources(trackedObjects);

        // Unregister the current manager and store source from the SaveManagement registry
        SaveManagement.Unregister(identifier);

        // Create a test shard with some sample data
        var shards = new List<PlayerShard>();

        // Create a list of sample names for the test shards
        var names = new List<string> { "Alice", "Bob", "Charlie", "Diana", "Eve", "Frank", "Grace", "Heidi", "Ivan", "Judy" };

        // Helper function to shift the name index based on the iteration count and the number of names available so the names are randomized and not repeated in a predictable pattern
        static int NameShift(int index, int count) => UnityEngine.Random.Range(index, index + count) % count;

        // Update the shard data with random values for level and health for a specified number of iterations
        for (int i = 0; i < iterations; i++) shards.Add(new PlayerShard(Guid.NewGuid(), names[NameShift(i, names.Count)])
        {
            level = UnityEngine.Random.Range(1, 100),
            health = UnityEngine.Random.Range(5, 100)
        });

        // Create a store source for the test slot
        storeSource = ShardStoreSource.Create(DefaultSlotIdentifier + "-" + slotIndex).AddShards(shards);

        // Update the registry with the new store source for the manager
        SaveManagement.Register(identifier, storeSource);
    }

    [Sirenix.OdinInspector.Title("Save Management")]
    [Sirenix.OdinInspector.Button("Initialize")]
    public void Initialize() => UpdateSource();

    [Sirenix.OdinInspector.Button("Dispose")]
    private void Dispose() => SaveManagement.Unregister(identifier);

    [Sirenix.OdinInspector.Button("Clear All")]
    private void Clear() => SaveManagement.ClearRegistry();

    [Sirenix.OdinInspector.Title("Save / Load / Delete")]
    [Sirenix.OdinInspector.Button("Save")]
    private async void Save()
    {
        // Update the store source with the current source objects and a test shard
        UpdateSource();

        // Save the current state of the store source using the save manager
        if (Manager != null) await Manager.SaveAsync(storeSource);
    }

    [Sirenix.OdinInspector.Button("Load")]
    private async void Load()
    {
        if (Manager != null) await Manager.LoadAsync(storeSource);
    }

    [Sirenix.OdinInspector.Button("Delete")]
    private async void Delete()
    {
        if (Manager != null) await Manager.DeleteAsync(storeSource);
    }

    public SaveManager CreateUnitySaveManager(string path) => new SaveManagerBuilder()
        .WithSerializer(new UnityJsonSerializer(true))
        .WithLayout(new SingleFileSaveLayout(new FileStorage(path, ".sav")))
        .Build();

    [Serializable]
    [ShardSchema(1)]
    public class PlayerShard : IDataShard
    {
        [SerializeField] private string name = "PlayerShard";
        [SerializeField] private SerializableGuid id;
        [SerializeField] public int level;
        [SerializeField] public float health;

        [NonSerialized] private bool _dirty = true;

        public PlayerShard() { }
        public PlayerShard(Guid guid, string name) => (id, this.name) = (guid, name);

        public SerializableGuid Identifier => id;
        public string Name => name;
        public bool IsDirty => _dirty;
        public void ClearDirty() => _dirty = false;
        public void MarkDirty() => _dirty = true;
    }
}
