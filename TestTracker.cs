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
    [Range(0, 100)]
    public int slotIndex = 42;
    public List<GameObject> sourceObjects = new();

    private SaveManagerIdentifier identifier;
    private ShardStoreSource storeSource;
    private SaveManager Manager => identifier.Manager;

    public const string DefaultFolder = "Save_Data";
    public const string DefaultSlotIdentifier = "slot";
    public static string DefaultPath => System.IO.Path.Combine(Application.persistentDataPath, DefaultFolder);

    [Sirenix.OdinInspector.Title("Save Management")]
    [Sirenix.OdinInspector.Button("Initialize")]
    public void Initialize()
    {
        // Create a save manager for the default path
        identifier = SaveManagerIdentifier.Prefix(CreateUnitySaveManager(DefaultPath), DefaultSlotIdentifier);

        // Update the store source with the current source objects and a test shard
        UpdateSource();
    }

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
        await Manager?.SaveAsync(storeSource);
    }

    [Sirenix.OdinInspector.Button("Load")]
    private async void Load() => await Manager?.LoadAsync(storeSource);

    [Sirenix.OdinInspector.Button("Delete")]
    private async void Delete() => await Manager?.DeleteAsync(storeSource);

    private void UpdateSource()
    {
        // Create a list of tracked objects from the source objects and add this TestTracker instance to the list
        var trackedObjects = new List<UnityEngine.Object>(sourceObjects) { this };

        // Create a test shard with some sample data
        var shard = new PlayerShard(Guid.NewGuid()) { level = 3, health = 87.5f };

        // Unregister the current manager and store source from the SaveManagement registry
        if (identifier != null) SaveManagement.Unregister(identifier);

        // Create a store source for the test slot
        storeSource = ShardStoreSource.Create(DefaultSlotIdentifier + "-" + slotIndex, trackedObjects).AddShard(shard);

        // Update the registry with the new store source for the manager
        SaveManagement.Register(identifier, storeSource);
    }

    public SaveManager CreateUnitySaveManager(string path) => new SaveManagerBuilder()
        .WithSerializer(new UnityJsonSerializer(true))
        .WithLayout(new SingleFileSaveLayout(new FileStorage(path, ".sav")))
        .Build();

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
