using System;
using System.Linq;
using System.Collections.Generic;
using Sanctuary.Configuration.Serialization;

namespace Sanctuary.Tracking
{
    public static class SaveableTracking
    {
        public const string DefaultSlotIdentifier = "slot";
        public const string DefaultExtension = ".sav";
        public const string DefaultFolder = "Save_Data";
        public static string DefaultPath => System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, DefaultFolder);

        // Registry to hold the mapping between SaveManager instances and their corresponding ShardStoreSource instances
        public static readonly Dictionary<SaveManagerIdentifier, ShardStoreSource> registry = new();
        public static readonly HashSet<ISerializerConfiguration> newRegistry = new();

        // Events for registry changes
        public static Action<SaveManagerIdentifier, ShardStoreSource> OnStoreRegistered = delegate { };
        public static Action<SaveManagerIdentifier> OnStoreUnregistered = delegate { };
        public static Action<ISerializerConfiguration> OnConfigRegistered = delegate { };
        public static Action<ISerializerConfiguration> OnConfigUnregistered = delegate { };
        public static Action OnRegistryCleared = delegate { };

        // Events for save, load, and delete operations
        public static Action OnSaveCompleted = delegate { };
        public static Action OnLoadCompleted = delegate { };
        public static Action OnDeleteCompleted = delegate { };

        public static void Register(SaveManagerIdentifier identifier, ShardStoreSource source)
        {
            if (!registry.ContainsKey(identifier))
            {
                registry.Add(identifier, source);
                OnStoreRegistered.Invoke(identifier, source);
            }
        }

        public static void Unregister(SaveManagerIdentifier identifier)
        {
            // If the identifier is registered in the newRegistry, remove it and invoke the OnStoreUnregistered event
            if (registry.ContainsKey(identifier))
            {
                registry.Remove(identifier);
                OnStoreUnregistered.Invoke(identifier);
            }
        }

        public static void Register(ISerializerConfiguration configuration)
        {
            // If the identifier is not already registered in the newRegistry, add it and invoke the OnConfigRegistered event
            if (!newRegistry.Contains(configuration))
            {
                newRegistry.Add(configuration);
                OnConfigRegistered.Invoke(configuration);
            }
        }

        public static void Unregister(ISerializerConfiguration configuration)
        {
            // If the identifier is registered in the newRegistry, remove it and invoke the OnStoreUnregistered event
            if (newRegistry.Contains(configuration))
            {
                newRegistry.Remove(configuration);
                OnConfigUnregistered.Invoke(configuration);
            }
        }

        public static void ClearDeadReferences()
        {
            static bool Dead(SaveManagerIdentifier id) => id.Sources == null || id.Sources.Count == 0;
            var deadReferences = registry.Where(kvp => Dead(kvp.Key)).Select(kvp => kvp.Key).ToList();
            foreach (var identifier in deadReferences) Unregister(identifier);
        }

        public static void ClearRegistry()
        {
            registry.Clear();
            OnRegistryCleared.Invoke();
        }
    }
}
