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
        public static readonly HashSet<ISerializerConfiguration> registry = new();

        // Events for registry changes
        public static Action<ISerializerConfiguration> OnConfigRegistered = delegate { };
        public static Action<ISerializerConfiguration> OnConfigUnregistered = delegate { };
        public static Action OnRegistryCleared = delegate { };

        // Events for save, load, and delete operations
        public static Action OnSaveCompleted = delegate { };
        public static Action OnLoadCompleted = delegate { };
        public static Action OnDeleteCompleted = delegate { };

        public static void Register(ISerializerConfiguration configuration)
        {
            // If the identifier is not already registered in the newRegistry, add it and invoke the OnConfigRegistered event
            if (!registry.Contains(configuration))
            {
                registry.Add(configuration);
                OnConfigRegistered.Invoke(configuration);
            }
        }

        public static void Unregister(ISerializerConfiguration configuration)
        {
            // If the identifier is registered in the newRegistry, remove it and invoke the OnStoreUnregistered event
            if (registry.Contains(configuration))
            {
                registry.Remove(configuration);
                OnConfigUnregistered.Invoke(configuration);
            }
        }

        public static bool TryGetConfiguration(SaveIdentifier identifier, out ISerializerConfiguration configuration) => TryGetConfiguration(identifier.signature, identifier.identifierType, out configuration);

        public static bool TryGetConfiguration(string signature, SaveIdentifier.IdentifierType identifierType, out ISerializerConfiguration configuration)
        {
            configuration = registry.FirstOrDefault(value => value.Identifier.signature == signature && value.Identifier.identifierType == identifierType);
            return configuration != null;
        }

        public static bool TryGetConfiguration(string slotName, out ISerializerConfiguration configuration)
        {
            configuration = registry.FirstOrDefault(value => value.Identifier.Matches(slotName));
            return configuration != null;
        }

        public static void RemoveFromAll(this ISaveableBehaviour behaviour)
        {
            // Iterate through all registered configurations and remove the specified behaviour from each configuration
            foreach (var configuration in registry) configuration.RemoveSource(behaviour);
        }

        public static void RemoveAllMissingSources()
        {
            // Remove any configurations from the registry that are null or have been destroyed, and invoke the OnConfigUnregistered event for each removed configuration
            foreach (var configuration in registry) configuration.RemoveMissingSources();
        }

        public static void ClearRegistry()
        {
            registry.Clear();
            OnRegistryCleared.Invoke();
        }
    }
}
