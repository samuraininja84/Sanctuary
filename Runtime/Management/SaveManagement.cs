using System;
using System.Collections.Generic;
using Sanctuary.Core;
using Sanctuary.Layout;
using Sanctuary.Tracking;
using Sanctuary.Serialization;

namespace Sanctuary
{
    /// <summary>
    /// Provides factory methods for creating save manager and slot browser pairs.
    /// </summary>
    /// <remarks>Only includes methods for creating pairs with the default layouts. Custom layouts can be used by creating the manager and browser separately.</remarks>
    public static class SaveManagement
    {
        // Registry to hold the mapping between SaveManager instances and their corresponding ShardStoreSource instances
        public static readonly Dictionary<SaveManagerIdentifier, ShardStoreSource> registry = new();

        // Events for registry changes
        public static Action<SaveManagerIdentifier, ShardStoreSource> OnStoreRegistered = delegate { };
        public static Action<SaveManagerIdentifier> OnStoreUnregistered = delegate { };
        public static Action OnRegistryCleared = delegate { };

        // Events for save, load, and delete operations
        public static Action OnSaveCompleted = delegate { };
        public static Action OnLoadCompleted = delegate { };
        public static Action OnDeleteCompleted = delegate { };

        public static void Register(SaveManagerIdentifier identifier, ShardStoreSource source)
        {
            if (!registry.ContainsKey(identifier)) registry.Add(identifier, source);
            OnStoreRegistered.Invoke(identifier, source);
        }

        public static void Unregister(SaveManagerIdentifier identifier)
        {
            if (registry.ContainsKey(identifier)) registry.Remove(identifier);
            OnStoreUnregistered.Invoke(identifier);
        }

        public static void ClearRegistry()
        {
            registry.Clear();
            OnRegistryCleared.Invoke();
        }

        #region Single-File Management Pair

        public static (SaveManager manager, SaveSlotBrowser browser) CreateSingleManagementPair(ISerializer serializer, IStorage storage)
        {
            var layout = new SingleFileSaveLayout(storage);
            var manager = new SaveManagerBuilder().WithSerializer(serializer).WithLayout(layout).Build();
            var browser = new SaveSlotBrowserBuilder().WithStorage(storage).WithMapper(layout).Build();
            return (manager, browser);
        }

        public static (SaveManager manager, SaveSlotBrowser browser) CreateSingleManagementPair(ISerializer serializer, IStorage storage, MigrationRegistry migrations)
        {
            var layout = new SingleFileSaveLayout(storage);
            var manager = new SaveManagerBuilder().WithSerializer(serializer).WithLayout(layout).WithMigrations(migrations).Build();
            var browser = new SaveSlotBrowserBuilder().WithStorage(storage).WithMapper(layout).Build();
            return (manager, browser);
        }

        public static (SaveManager manager, SaveSlotBrowser browser) CreateSingleManagementPair(ISerializer serializer, IStorage storage, MigrationRegistryBuilder migrations)
        {
            var layout = new SingleFileSaveLayout(storage);
            var manager = new SaveManagerBuilder().WithSerializer(serializer).WithLayout(layout).WithMigrations(migrations).Build();
            var browser = new SaveSlotBrowserBuilder().WithStorage(storage).WithMapper(layout).Build();
            return (manager, browser);
        }

        #endregion

        #region Multi-File Management Pair

        public static (SaveManager manager, SaveSlotBrowser browser) CreateMultiManagementPair(ISerializer serializer, IStorage storage)
        {
            var layout = new MultiFileSaveLayout(storage);
            var manager = new SaveManagerBuilder().WithSerializer(serializer).WithLayout(layout).Build();
            var browser = new SaveSlotBrowserBuilder().WithStorage(storage).WithMapper(layout).Build();
            return (manager, browser);
        }

        public static (SaveManager manager, SaveSlotBrowser browser) CreateMultiManagementPair(ISerializer serializer, IStorage storage, MigrationRegistry migrations)
        {
            var layout = new MultiFileSaveLayout(storage);
            var manager = new SaveManagerBuilder().WithSerializer(serializer).WithLayout(layout).WithMigrations(migrations).Build();
            var browser = new SaveSlotBrowserBuilder().WithStorage(storage).WithMapper(layout).Build();
            return (manager, browser);
        }

        public static (SaveManager manager, SaveSlotBrowser browser) CreateMultiManagementPair(ISerializer serializer, IStorage storage, MigrationRegistryBuilder migrations)
        {
            var layout = new MultiFileSaveLayout(storage);
            var manager = new SaveManagerBuilder().WithSerializer(serializer).WithLayout(layout).WithMigrations(migrations).Build();
            var browser = new SaveSlotBrowserBuilder().WithStorage(storage).WithMapper(layout).Build();
            return (manager, browser);
        }

        #endregion
    }
}
