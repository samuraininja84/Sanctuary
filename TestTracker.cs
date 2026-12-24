using System;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Storage;
using Sanctuary.Serialization;
using Object = UnityEngine.Object;

public class TestTracker : MonoBehaviour
{
    public List<GameObject> sourceObjects = new();

    private SaveManager manager;
    private ShardStoreSource storeSource;

    public const string DefaultFolder = "Save_Data";
    public static string DefaultPath => System.IO.Path.Combine(Application.persistentDataPath, DefaultFolder);

    [ContextMenu("Sanctuary/Initialize")]
    public void Initialize()
    {
        // Create a save manager for the default path
        manager = CreateUnitySaveManager(DefaultPath);

        // Create a list of tracked objects from the source objects and add this TestTracker instance to the list
        var trackedObjects = new List<Object>(sourceObjects) { this };

        // Create a test shard with some sample data
        var shard = new PlayerShard(Guid.NewGuid()) { level = 3, health = 87.5f };

        // Create a store source for the test slot
        storeSource = ShardStoreSource.Create("TestSlot", trackedObjects).AddShard(shard);

        // Register the manager and store source with the SaveManagement registry
        Register();
    }

    [ContextMenu("Sanctuary/Dispose")]
    private void Dispose() => Unregister();

    [ContextMenu("Sanctuary/Clear All")]
    private void Clear() => SaveManagement.ClearRegistry();

    [ContextMenu("Sanctuary/Save")]
    private async void Save() => await manager.SaveAsync(storeSource);

    [ContextMenu("Sanctuary/Load")]
    private async void Load() => await manager.LoadAsync(storeSource);

    [ContextMenu("Sanctuary/Delete")]
    private async void Delete() => await manager.DeleteAsync(storeSource);

    public void Register() => SaveManagement.Register(manager, storeSource);

    public void Unregister() => SaveManagement.Unregister(manager);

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
