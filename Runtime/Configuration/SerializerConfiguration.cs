using System;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary.Tracking;

namespace Sanctuary.Configuration.Serialization
{
    [CreateAssetMenu(fileName = "New SerializerConfiguration", menuName = "Sanctuary/New Serializer Configuration")]
    public sealed class SerializerConfiguration : ScriptableObject, ISerializerConfiguration
    {
        public string slotName = "default";
        public ReadOnlyMemory<byte> metadata = ReadOnlyMemory<byte>.Empty;
        public string previousName = null;
        public HashSet<ISaveableBehaviour> sources = new();

        public string Name => slotName;
        public SaveManager Manager { get; }
        public ShardStore Store { get; }
        public SaveOptions Options => Options.WithMetadata(metadata).WithKeepPreviousAs(previousName);
        public HashSet<ISaveableBehaviour> Sources => sources;

        public SerializerConfiguration(string name, SaveManager manager, ShardStore store, ReadOnlyMemory<byte> metadata, string previousName)
        {
            slotName = name ?? throw new ArgumentNullException(nameof(name), "Name cannot be null.");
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