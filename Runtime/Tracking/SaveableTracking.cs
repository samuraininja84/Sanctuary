using System;
using System.Collections.Generic;

namespace Sanctuary.Tracking
{
    public static class SaveableTracking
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
    }
}
