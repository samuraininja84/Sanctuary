using System;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Storage;
using Sanctuary.Tracking;
using Sanctuary.Serialization;

public class TestTracker : SaveableBehaviour
{
    [Header("Save Management Settings")]
    [Range(0, 100)]
    public int slotIndex = 42;
    [Range(1, 100)]
    public int iterations = 50;

    [Header("Tracked Objects")]
    public List<GameObject> sourceObjects = new();

    public override SaveManagerIdentifier Identifier { get; set; }
    public override ShardStoreSource Source { get; set; }
    private SaveManager Manager => Identifier.Manager;

    public const string DefaultFolder = "Save_Data";
    public const string DefaultSlotIdentifier = "slot";
    public static string DefaultPath => System.IO.Path.Combine(Application.persistentDataPath, DefaultFolder);

    [Sirenix.OdinInspector.Title("Save Management")]
    [Sirenix.OdinInspector.Button("Register")]
    public override void Register()
    {
        // Create a list of tracked objects from the source objects and add this TestTracker instance to the list
        var trackedObjects = new List<UnityEngine.Object>(sourceObjects) { this };

        // Create a save manager for the default path
        if (!Identifier.Initialized) Identifier = SaveManagerIdentifier.Create(CreateUnitySaveManager(DefaultPath), DefaultSlotIdentifier, SaveManagerIdentifier.IdentifierType.Prefix, trackedObjects);
        else Identifier.ReplaceSources(trackedObjects);

        // Unregister the current manager and store source from the SaveableTracking registry
        SaveableTracking.Unregister(Identifier);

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
        Source = ShardStoreSource.Create(DefaultSlotIdentifier + "-" + slotIndex).AddShards(shards);

        // Update the registry with the new store source for the manager
        SaveableTracking.Register(Identifier, Source);
    }

    [Sirenix.OdinInspector.Button("Unregister")]
    public override void Unregister() => SaveableTracking.Unregister(Identifier);

    [Sirenix.OdinInspector.Button("Clear All")]
    private void Clear() => SaveableTracking.ClearRegistry();

    [Sirenix.OdinInspector.Title("Save / Load / Delete")]
    [Sirenix.OdinInspector.Button("Save")]
    private async void Save()
    {
        // Register the current state of the store source with the save management system before saving
        Register();

        // Save the current state of the store source using the save manager
        if (Manager != null)
        {
            // Create a new PlaytimeMetadata instance with the current UTC ticks for creation and modification times
            var metadata = PlaytimeMetadata.New.ToBytes();

            // Save the current state of the store source along with the metadata using the save manager
            await Manager.SaveAsync(Source, metadata);
        }
    }

    [Sirenix.OdinInspector.Button("Load")]
    private async void Load()
    {
        // Register the current state of the store source with the save management system before loading
        if (Manager != null) await Manager.LoadAsync(Source);
    }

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

    public readonly struct PlaytimeMetadata : IMetadata
    {
        public readonly long CreationUtcTicks;
        public readonly long ModifiedUtcTicks;

        public static PlaytimeMetadata New => new(DateTime.UtcNow.Ticks, DateTime.UtcNow.Ticks);

        public static PlaytimeMetadata Create(long creationUtcTicks, long modifiedUtcTicks) => new(creationUtcTicks, modifiedUtcTicks);

        public static PlaytimeMetadata Create(ReadOnlyMemory<byte> bytes) => JsonUtility.FromJson<PlaytimeMetadata>(System.Text.Encoding.UTF8.GetString(bytes.ToArray()));

        private PlaytimeMetadata(long creationUtcTicks, long modifiedUtcTicks)
        {
            CreationUtcTicks = creationUtcTicks;
            ModifiedUtcTicks = modifiedUtcTicks;
        }

        public IMetadata FromBytes(ReadOnlyMemory<byte> bytes) => JsonUtility.FromJson<IMetadata>(System.Text.Encoding.UTF8.GetString(bytes.ToArray()));

        public ReadOnlyMemory<byte> ToBytes() => System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(this));
    }
}
