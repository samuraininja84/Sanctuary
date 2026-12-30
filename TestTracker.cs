using System;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Storage;
using Sanctuary.Tracking;
using Sanctuary.Serialization;
using Sanctuary.Configuration.Serialization;

public class TestTracker : SaveableBehaviour
{
    [Header("Save Management Settings")]
    public SerializerConfiguration configuration;
    [Range(0, 100)]
    public int slotIndex = 42;
    [Range(1, 100)]
    public int iterations = 50;

    [Header("Tracked Objects")]
    public List<GameObject> sourceObjects = new();

    [Header("Current Save State")]
    public List<PlayerShard> currentShards = new();
    private readonly ShardStore store = new();

    public override SaveManagerIdentifier Identifier { get; set; }
    public override ShardStoreSource Source { get; set; }
    private SaveManager Manager => Identifier.Manager;

    [Sirenix.OdinInspector.Title("Save Management")]
    [Sirenix.OdinInspector.Button("Register")]
    public override void Register()
    {
        // Create a list of tracked objects from the source objects and add this TestTracker instance to the list
        var trackedObjects = new List<UnityEngine.Object>(sourceObjects) { this };

        // Get the default path and slot identifier for saving
        var defaultPath = SaveableTracking.DefaultPath;
        var defaultSlotIdentifier = SaveableTracking.DefaultSlotIdentifier;

        // Create a save manager for the default path
        if (!Identifier.Initialized) Identifier = SaveManagerIdentifier.Create(CreateUnitySaveManager(defaultPath), defaultSlotIdentifier, SaveManagerIdentifier.IdentifierType.Prefix, trackedObjects);
        else Identifier.ReplaceSources(trackedObjects);

        // Unregister the current manager and store source from the SaveableTracking registry
        SaveableTracking.Unregister(Identifier);

        // Create a store source for the test slot
        Source = ShardStoreSource.Create(defaultSlotIdentifier + "-" + slotIndex, store.Replace(currentShards), PlaytimeMetadata.New.ToBytes());

        // Update the registry with the new store source for the manager
        SaveableTracking.Register(Identifier, Source);

        // If a SerializerConfiguration is assigned, add this TestTracker instance as a source to the configuration
        if (configuration != null)
        {
            configuration.SetSlotName(defaultSlotIdentifier + "-" + slotIndex);
            configuration.AddSource(this);
            configuration.Register();
        }
    }

    [Sirenix.OdinInspector.Button("Unregister")]
    public override void Unregister()
    {
        // Unregister the current manager and store source from the SaveableTracking registry
        SaveableTracking.Unregister(Identifier);

        // If a SerializerConfiguration is assigned, remove this TestTracker instance as a source from the configuration
        if (configuration != null)
        {
            configuration.RemoveSource(this);
            configuration.Unregister();
        }
    }

    public override void OnBeforeSave(SaveManager manager)
    {
        // Remove the current shards from the configuration before saving to ensure that the latest data is saved
        if (configuration != null && currentShards != null && currentShards.Count > 0) configuration.RemoveShards(currentShards);

        // Create a test shard with some sample data
        currentShards = new List<PlayerShard>();

        // Create a list of sample names for the test shards
        var names = new List<string> { "Alice", "Bob", "Charlie", "Diana", "Eve", "Frank", "Grace", "Heidi", "Ivan", "Judy" };

        // Helper function to shift the name index based on the iteration count and the number of names available so the names are randomized and not repeated in a predictable pattern
        static int Shift(int index, int count) => UnityEngine.Random.Range(index, index + count) % count;

        // Update the shard data with random values for level and health for a specified number of iterations
        for (int i = 0; i < iterations; i++) currentShards.Add(new PlayerShard(Guid.NewGuid(), names[Shift(i, names.Count)])
        {
            level = UnityEngine.Random.Range(1, 100),
            health = UnityEngine.Random.Range(5, 100)
        });

        // Add the current shards to the configuration after saving to ensure that the latest data is tracked
        if (configuration != null && currentShards != null && currentShards.Count > 0) configuration.AddShards(currentShards);
    }

    public override async void OnAfterLoad(SaveManager manager)
    {
        // Check if the Manager is null before proceeding with the load operation
        if (manager == null) return;

        // Update the current shards list with the latest data from the store source after loading
        var store = await manager.LoadAsShardStoreAsync(Source);

        // Clear the current shards list and populate it with the loaded shards from the store
        currentShards.Clear();

        // Iterate through the loaded shards and add them to the current shards list
        foreach (var shard in store)
        {
            // If the shard is of type PlayerShard, add it to the current shards list
            if (shard is PlayerShard playerShard) currentShards.Add(playerShard);
        }
    }

    [Sirenix.OdinInspector.Button("Clear All")]
    private void Clear() => SaveableTracking.ClearRegistry();

    [Sirenix.OdinInspector.Title("Save / Load / Delete")]
    [Sirenix.OdinInspector.Button("Save")]
    private async void Save()
    {
        // Run the OnBeforeSave method to prepare the data for saving
        OnBeforeSave(Manager);

        // Register the current state of the store source with the save management system before saving
        Register();

        // Save the current state of the store source using the save manager
        if (Manager != null) await Manager.SaveAsync(Source);
    }

    [Sirenix.OdinInspector.Button("Load")]
    private async void Load() => OnAfterLoad(Manager);

    [Sirenix.OdinInspector.Button("Delete")]
    private async void Delete()
    {
        if (Manager != null) await Manager.DeleteAsync(Source);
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
