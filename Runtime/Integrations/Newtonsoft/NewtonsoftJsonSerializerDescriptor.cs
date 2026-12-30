#if PERSISTENCE_HAS_NEWTONSOFT
using UnityEngine;
using Sanctuary.Core;
using Newtonsoft.Json;

namespace Sanctuary.Serialization.Newtonsoft
{
    [System.Serializable]
    public sealed class NewtonsoftJsonSerializerDescriptor : ISerializerDescriptor
    {
        [SerializeField] private Formatting formatting = Formatting.Indented;
        [SerializeField] private TypeNameHandling typeNameHandling = TypeNameHandling.Auto;
        [SerializeField] private DateParseHandling dateParseHandling = DateParseHandling.None;
        [SerializeField] private NullValueHandling nullValueHandling = NullValueHandling.Ignore;
        [SerializeField] private ObjectCreationHandling creationHandling = ObjectCreationHandling.Replace;
        [SerializeField] private bool useDefaultSettings = true;

        private JsonSerializerSettings CompiledSettings => new()
        {
            ObjectCreationHandling = creationHandling,
            DateParseHandling = dateParseHandling,
            TypeNameHandling = typeNameHandling,
            Formatting = formatting,
            NullValueHandling = nullValueHandling
        };

        public ISerializer Create() => new NewtonsoftJsonSerializer(useDefaultSettings ? NewtonsoftJsonSerializer.CreateDefaultSettings() : CompiledSettings);
    }
}
#endif
