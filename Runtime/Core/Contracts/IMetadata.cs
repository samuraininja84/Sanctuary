using System;

namespace Sanctuary.Core
{
    /// <summary>
    /// Provides metadata serialization and deserialization.
    /// </summary>
    public interface IMetadata
    {
        public IMetadata FromBytes(ReadOnlyMemory<byte> bytes);

        public ReadOnlyMemory<byte> ToBytes();
    }
}
