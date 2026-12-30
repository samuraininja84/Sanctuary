using System;
using System.Collections.Generic;
using Sanctuary.Tracking;

namespace Sanctuary.Configuration.Serialization
{
    public interface ISerializerConfiguration
    {
        public string Name { get; }
        public SaveManager Manager { get; }
        public ShardStore Store { get; }
        public SaveOptions Options { get; }
        public HashSet<ISaveableBehaviour> Sources { get; }

        public void SetMetadata(ReadOnlyMemory<byte> metadata);

        public void SetKeepPreviousAs(string previousName);
    }
}