using Sanctuary.Core;
using UnityEngine;

namespace Sanctuary.Serialization
{
    /// <summary>
    /// Provides a Unity JSON serializer descriptor.
    /// </summary>
    public sealed class UnityJsonSerializerDescriptor : ISerializerDescriptor
    {
        [Tooltip("Pretty print the JSON for easier debugging. Increases file size.")]
        [SerializeField] private bool prettyPrint;
       
        /// <inheritdoc />
        public ISerializer Create() => new UnityJsonSerializer(prettyPrint);
    }
}
