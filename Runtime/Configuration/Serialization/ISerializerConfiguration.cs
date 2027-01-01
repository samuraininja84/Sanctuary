using System.Collections.Generic;
using Sanctuary.Tracking;

namespace Sanctuary.Configuration.Serialization
{
    public interface ISerializerConfiguration
    {
        /// <summary>
        /// Gets the source object associated with this configuration, typically a ScriptableObject or MonoBehaviour instance.
        /// </summary>
        /// <remarks>Can be null, only used for tracking purposes.</remarks>
        UnityEngine.Object Source { get; } 

        SaveIdentifier Identifier { get; }
        string Name { get; }
        string Version { get; }
        bool VerifyWrites { get; }
        SaveManager Manager { get; }
        ShardStore Store { get; }
        SaveOptions Options { get; }
        HashSet<ISaveableBehaviour> Listeners { get; }
        bool Initialized { get; }

        /// <summary>
        /// Initializes the instance.
        /// </summary>
        void Initialize();

        /// <summary>
        /// Registers the current configuration with the SaveManager, allowing it to track associated sources and manage resources.
        /// </summary>
        void Register();

        /// <summary>
        /// Unregisters the current configuration from the SaveManager, clearing any associated sources and releasing resources.
        /// </summary>
        void Unregister();

        /// <summary>
        /// Determines whether the object is valid.
        /// </summary>
        /// <returns>true if the object is valid; otherwise, false.</returns>
        bool Validate();

        /// <summary>
        /// Creates a new SaveManager instance based on the current configuration.
        /// </summary>
        /// <returns>A new SaveManager instance.</returns>
        SaveManager Create();

        ISerializerConfiguration SetSignature(string signature);

        ISerializerConfiguration SetIdentifierType(SaveIdentifier.IdentifierType identifierType);

        ISerializerConfiguration SetSlotName(string name);

        ISerializerConfiguration SetVersion(string version);

        ISerializerConfiguration SetVerifyWrites(bool verifyWrites);

        ISerializerConfiguration SetMetadata(byte[] metadata);

        ISerializerConfiguration SetKeepPreviousAs(string previousName);

        /// <summary>
        /// Releases resources used by the object.
        /// </summary>
        void Dispose();
    }
}