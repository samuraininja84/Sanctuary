using System;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary.Tracking;
using Sanctuary.Attributes;
using Sanctuary.Serialization;
using Sanctuary.Configuration.Layout;
using Sanctuary.Configuration.Storage;

namespace Sanctuary.Configuration.Serialization
{
    [CreateAssetMenu(fileName = "New SerializerConfiguration", menuName = "Sanctuary/New Serializer Configuration")]
    public sealed class SerializerConfiguration : ScriptableObject, ISerializerConfiguration
    {
        public string currentSlotName = "default";
        [SerializeReference, SubclassPicker] internal ISaveLayoutDescriptor Layout;
        [SerializeReference, SubclassPicker] internal IStorageDescriptor Storage;
        [SerializeReference, SubclassPicker] internal ISerializerDescriptor Serializer;
        [SerializeReference, SubclassPicker] internal IMigrationRegistryDescriptor Migrations;
        public string previousName = null;
        public ReadOnlyMemory<byte> metadata = ReadOnlyMemory<byte>.Empty;
        public HashSet<ISaveableBehaviour> sources = new();

        public string Name => currentSlotName;
        public SaveManager Manager { get; }
        public ShardStore Store { get; }
        public SaveOptions Options => Options.WithMetadata(metadata).WithKeepPreviousAs(previousName);
        public HashSet<ISaveableBehaviour> Sources => sources;

        public SerializerConfiguration(string name, SaveManager manager, ShardStore store, ReadOnlyMemory<byte> metadata, string previousName)
        {
            currentSlotName = name ?? throw new ArgumentNullException(nameof(name), "Name cannot be null.");
            Manager = manager ?? throw new ArgumentNullException(nameof(manager), "SaveManager cannot be null.");
            Store = store ?? throw new ArgumentNullException(nameof(store), "ShardStore cannot be null.");
            this.metadata = metadata;
            this.previousName = previousName;
            sources = new();
        }

        public void SetMetadata(ReadOnlyMemory<byte> metadata) => this.metadata = metadata;

        public void SetKeepPreviousAs(string previousName) => this.previousName = previousName;
    }
}