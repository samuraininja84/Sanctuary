#if PERSISTENCE_HAS_NEWTONSOFT
using UnityEngine;
using Sanctuary.Core;
using Newtonsoft.Json;

namespace Sanctuary.Serialization.Newtonsoft
{
    public sealed class NewtonsoftJsonSerializerDescriptor : ISerializerDescriptor
    {
        [SerializeField] private JsonSerializerSettings settings = NewtonsoftJsonSerializer.CreateDefaultSettings();

        public ISerializer Create() => new NewtonsoftJsonSerializer(settings);
    }
}
#endif
