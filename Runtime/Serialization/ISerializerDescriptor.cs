using Sanctuary.Core;

namespace Sanctuary.Serialization
{
    /// <summary>
    /// Defines a descriptor for creating serializer instances.
    /// </summary>
    /// <remarks>Each call creates a new serializer instance.</remarks>
    public interface ISerializerDescriptor
    {
        /// <summary>
        /// Builds a serializer from the configured values. 
        /// Never returns the same instance twice.
        /// </summary>
        /// <returns>A new serializer instance.</returns>
        ISerializer Create();
    }
}
