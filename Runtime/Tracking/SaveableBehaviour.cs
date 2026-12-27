using UnityEngine;

namespace Sanctuary.Tracking
{
    public abstract class SaveableBehaviour : MonoBehaviour, ISaveableBehaviour
    {
        /// <summary>
        /// Gets or sets the identifier associated with this save manager.
        /// </summary>
        public abstract SaveManagerIdentifier Identifier { get; set; }

        /// <summary>
        /// Gets or sets the shard store source.
        /// </summary>
        public abstract ShardStoreSource Source { get; set; }

        /// <summary>
        /// This method is called when the script is loaded or a value is changed in the inspector (Called in the editor only).
        /// </summary>
        /// <remarks>Used to update the source objects and register them with the save management system.</remarks>
        protected virtual void OnValidate()
        {
            // If the setting to allow OnValidate setup is enabled, call the Register method to register the implementation for this instance.
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public abstract void Register();

        /// <summary>
        /// Unregisters the implementation from the runtime.
        /// </summary>
        public abstract void Unregister();
    }
}
