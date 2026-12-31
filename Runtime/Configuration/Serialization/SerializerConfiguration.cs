using System;
using System.Collections.Generic;
using UnityEngine;
using Sanctuary.Core;
using Sanctuary.Tracking;
using Sanctuary.Attributes;
using Sanctuary.Serialization;
using Sanctuary.Configuration.Layout;
using Sanctuary.Configuration.Storage;

namespace Sanctuary.Configuration.Serialization
{
    [CreateAssetMenu(fileName = "New SerializerConfiguration", menuName = "Sanctuary/New Serializer Configuration")]
    public sealed class SerializerConfiguration : ScriptableObject, ISerializerConfiguration, IDisposable, IEquatable<SerializerConfiguration>
    {
        public string signature = "slot";
        public SaveIdentifier.IdentifierType identifierType = SaveIdentifier.IdentifierType.Prefix;
        public string currentSlotName = "default";
        [SerializeReference, SubclassPicker] internal ISaveLayoutDescriptor layout;
        [SerializeReference, SubclassPicker] internal IStorageDescriptor storage;
        [SerializeReference, SubclassPicker] internal ISerializerDescriptor serializer;
        [SerializeReference, SubclassPicker] internal IMigrationRegistryDescriptor migrations;
        public string previousName = null;
        public string version = null;
        public bool verifyWrites = true;
        public byte[] metadata = Array.Empty<byte>();
        public HashSet<ISaveableBehaviour> sources = new();

        private ISaveLayout activeLayout;
        private SaveManager activeManager;
        private ShardStore activeStore;

        public SaveIdentifier Identifier => SaveIdentifier.Create(signature, identifierType);
        public string Name => currentSlotName;
        public string Version => version;
        public bool VerifyWrites => verifyWrites;
        public SaveManager Manager
        {
            get
            {
                activeManager ??= Create();
                return activeManager;
            }
        }
        public ShardStore Store
        {
            get
            {
                activeStore ??= new ShardStore();
                return activeStore;
            }
        }
        public SaveOptions Options => Options.WithMetadata(metadata).WithKeepPreviousAs(previousName);
        public HashSet<ISaveableBehaviour> Sources => sources;
        public bool Initialized => activeManager != null && activeStore != null;

        public SerializerConfiguration() : this("default", null, null, Array.Empty<byte>(), null) { }

        public SerializerConfiguration(string name, SaveManager manager, ShardStore store, byte[] metadata, string previousName)
        {
            currentSlotName = name ?? throw new ArgumentNullException(nameof(name), "Name cannot be null.");
            activeManager = manager;
            activeStore = store ?? new ShardStore();
            this.metadata = metadata;
            this.previousName = previousName;
            sources = new();
        }

        public void Initialize()
        {
            if (Initialized) return;
            activeManager ??= Create();
            activeStore ??= new ShardStore();
        }

        /// <inheritdoc />
        public void Register() => SaveableTracking.Register(this);

        /// <inheritdoc />
        public void Unregister() => SaveableTracking.Unregister(this);

        public bool Validate()
        {
            if (string.IsNullOrWhiteSpace(currentSlotName)) throw new InvalidOperationException("Current slot name cannot be null or whitespace.");
            if (layout == null) throw new InvalidOperationException("Layout descriptor cannot be null.");
            if (storage == null) throw new InvalidOperationException("Storage descriptor cannot be null.");
            if (serializer == null) throw new InvalidOperationException("Serializer descriptor cannot be null.");
            return true;
        }

        /// <inheritdoc />
        public SaveManager Create()
        {
            // Create a SaveManager instance using the configured serializer, storage, and layout
            if (!Validate()) throw new InvalidOperationException("SerializerConfiguration is not valid. Please ensure all required fields are set.");

            // Use a try-catch block to handle any exceptions that may occur during the creation of the SaveManager
            try
            {
                // Create the storage instance using the configured storage
                var builtStorage = storage.Create();

                // Try to create the active layout and handle any exceptions that may occur during the creation process
                try
                {
                    var builtLayout = layout.Create(builtStorage);
                    if (activeLayout != builtLayout) activeLayout = builtLayout;
                }
                catch
                {
                    builtStorage.Dispose();
                    throw;
                }

                // Create the serializer instance using the configured serializer
                var builtSerializer = serializer.Create();

                // Create a SaveManagerBuilder instance and configure it with the built layout and serializer
                var builder = new SaveManagerBuilder().WithLayout(activeLayout).WithSerializer(builtSerializer);

                // If migrations are provided, create the migration registry instance and add it to the builder
                if (migrations != null)
                {
                    // Create the migration registry instance using the configured migrations
                    var builtMigrations = migrations?.Create();

                    // If migrations are provided, add them to the builder
                    if (builtMigrations != null) builder.WithMigrations(builtMigrations);
                }

                // Create a SaveManager instance using the built serializer, storage, and layout
                return builder.Build();
            }
            catch (OperationCanceledException)
            {
                Debug.LogWarning("SaveManager creation was canceled by the user.");
                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to create SaveManager: {ex.Message}");
                return null;
            }
            finally
            {
                // Register the current configuration with the SaveManager for tracking purposes
                Register();
            }
        }

        public ISerializerConfiguration SetSignature(string signature)
        {
            this.signature = signature ?? throw new ArgumentNullException(nameof(signature), "Signature cannot be null.");
            return this;
        }

        public ISerializerConfiguration SetIdentifierType(SaveIdentifier.IdentifierType type)
        {
            this.identifierType = type;
            return this;
        }

        public ISerializerConfiguration SetSlotName(string name)
        {
            currentSlotName = name ?? throw new ArgumentNullException(nameof(name), "Name cannot be null.");
            return this;
        }

        public ISerializerConfiguration SetVersion(string version)
        {
            this.version = version;
            return this;
        }

        public ISerializerConfiguration SetVerifyWrites(bool verifyWrites)
        {
            this.verifyWrites = verifyWrites;
            return this;
        }

        public ISerializerConfiguration SetMetadata(byte[] metadata)
        {
            this.metadata = metadata;
            return this;
        }

        public ISerializerConfiguration SetKeepPreviousAs(string previousName)
        {
            this.previousName = previousName;
            return this;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            // If the configuration is not initialized, there is nothing to dispose of
            if (!Initialized) return;

            // Dispose the active layout if it exists
            activeLayout?.Dispose();
            activeLayout = null;

            // Dispose of the active manager if it exists
            activeManager?.Dispose();
            activeManager = null;

            // Dispose of the active store if it exists
            activeStore?.Dispose();
            activeStore = null;

            // Clear the sources set
            sources.Clear();
        }

        public bool Equals(SerializerConfiguration other) => other.Identifier.Equals(Identifier);
    }
}