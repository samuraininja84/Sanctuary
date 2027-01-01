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

    [Header("Current Save State")]
    public List<PlayerShard> currentShards = new();

    public override ISerializerConfiguration Configuration => configuration;

    [Sirenix.OdinInspector.Title("Save Management")]
    [Sirenix.OdinInspector.Button("Register")]
    public override void Register() => Configuration?.AddListener(this);

    [Sirenix.OdinInspector.Button("Unregister")]
    public override void Unregister() => Configuration?.RemoveListener(this);

    public override void OnBeforeSave(ISerializerConfiguration configuration)
    {
        // Check if the configuration is null before proceeding with the save operation
        if (configuration == null) return;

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

    public override async void OnAfterLoad(ISerializerConfiguration configuration)
    {
        // Check if the configuration is null before proceeding with the load operation
        if (configuration == null) return;

        // Clear the current shards list and populate it with the loaded shards from the store
        currentShards.Clear();

        // Iterate through the loaded shards and add them to the current shards list
        foreach (var shard in configuration.Store)
        {
            // If the shard is of type PlayerShard, add it to the current shards list
            if (shard is PlayerShard playerShard) currentShards.Add(playerShard);
        }
    }

    public override async void OnDeleteCompleted(ISerializerConfiguration configuration)
    {
        // Check if the configuration is null before proceeding with the delete operation
        if (configuration == null) return;

        // Clear the current shards list after the delete operation is completed
        currentShards.Clear();
    }

    [Sirenix.OdinInspector.Button("Clear All")]
    private void Clear() => SaveableTracking.ClearRegistry();

    [Sirenix.OdinInspector.Title("Save / Load / Delete")]
    [Sirenix.OdinInspector.Button("Save")]
    private async void Save()
    {
        // Set the slot name for the configuration based on the default slot identifier and the specified slot index to ensure that the load operation retrieves the correct data
        Configuration?.SetSlotName(SaveableTracking.DefaultSlotIdentifier + "-" + slotIndex);

        // Save the current state of the store source using the save manager
        if (Configuration != null && Configuration.Initialized) await Configuration.SaveAsync();
    }

    [Sirenix.OdinInspector.Button("Load")]
    private async void Load()
    {
        // Set the slot name for the configuration based on the default slot identifier and the specified slot index to ensure that the load operation retrieves the correct data
        Configuration?.SetSlotName(SaveableTracking.DefaultSlotIdentifier + "-" + slotIndex);

        // Load the current state of the store source using the save manager
        if (Configuration != null && Configuration.Initialized) await Configuration.LoadAsync();
    }

    [Sirenix.OdinInspector.Button("Delete")]
    private async void Delete()
    {
        if (Configuration != null && Configuration.Initialized) await Configuration.DeleteAsync();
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
