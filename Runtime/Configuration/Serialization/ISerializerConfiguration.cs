using System;
using System.Collections.Generic;
using Sanctuary.Tracking;

namespace Sanctuary.Configuration.Serialization
{
    public interface ISerializerConfiguration
    {
        public SaveIdentifier Identifier { get; }
        public string Name { get; }
        public string Version { get; }
        public bool VerifyWrites { get; }
        public SaveManager Manager { get; }
        public ShardStore Store { get; }
        public SaveOptions Options { get; }
        public HashSet<ISaveableBehaviour> Sources { get; }
        public bool Initialized { get; }

        /// <summary>
        /// Initializes the instance.
        /// </summary>
        public void Initialize();

        /// <summary>
        /// Registers the current configuration with the SaveManager, allowing it to track associated sources and manage resources.
        /// </summary>
        public void Register();

        /// <summary>
        /// Unregisters the current configuration from the SaveManager, clearing any associated sources and releasing resources.
        /// </summary>
        public void Unregister();

        /// <summary>
        /// Determines whether the object is valid.
        /// </summary>
        /// <returns>true if the object is valid; otherwise, false.</returns>
        public bool Validate();

        /// <summary>
        /// Creates a new SaveManager instance based on the current configuration.
        /// </summary>
        /// <returns>A new SaveManager instance.</returns>
        public SaveManager Create();

        public ISerializerConfiguration SetSignature(string signature);

        public ISerializerConfiguration SetIdentifierType(SaveIdentifier.IdentifierType identifierType);

        public ISerializerConfiguration SetSlotName(string name);

        public ISerializerConfiguration SetVersion(string version);

        public ISerializerConfiguration SetVerifyWrites(bool verifyWrites);

        public ISerializerConfiguration SetMetadata(byte[] metadata);

        public ISerializerConfiguration SetKeepPreviousAs(string previousName);

        /// <summary>
        /// Releases resources used by the object.
        /// </summary>
        public void Dispose();
    }
}