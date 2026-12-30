using System;
using System.Collections.Generic;
using Sanctuary.Tracking;

namespace Sanctuary.Configuration.Serialization
{
    public interface ISerializerConfiguration
    {
        public string Name { get; }
        public string Version { get; }
        public bool VerifyWrites { get; }
        public SaveManager Manager { get; }
        public ShardStore Store { get; }
        public SaveOptions Options { get; }
        public HashSet<ISaveableBehaviour> Sources { get; }

        public void SetSlotName(string name);

        public void SetVersion(string version);

        public void SetVerifyWrites(bool verifyWrites);

        public void SetMetadata(byte[] metadata);

        public void SetKeepPreviousAs(string previousName);

        /// <summary>
        /// Registers the current configuration with the SaveManager, allowing it to track associated sources and manage resources.
        /// </summary>
        public void Register();

        /// <summary>
        /// Unregisters the current configuration from the SaveManager, clearing any associated sources and releasing resources.
        /// </summary>
        public void Unregister();

        /// <summary>
        /// Creates a new SaveManager instance based on the current configuration.
        /// </summary>
        /// <returns>A new SaveManager instance.</returns>
        public SaveManager Create();

        /// <summary>
        /// Releases resources used by the object.
        /// </summary>
        public void Dispose();
    }
}