using UnityEngine;

#if PERSISTENCE_HAS_INIT_ARGS
using Sisus.Init;
#endif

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

#if PERSISTENCE_HAS_INIT_ARGS
    public abstract class SaveableBehaviour<TArgument> : MonoBehaviour<TArgument>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2> : MonoBehaviour<TArgument1, TArgument2>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3> : MonoBehaviour<TArgument1, TArgument2, TArgument3>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3, TArgument4> : MonoBehaviour<TArgument1, TArgument2, TArgument3, TArgument4>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5> : MonoBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6> : MonoBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7> : MonoBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7, TArgument8> : MonoBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7, TArgument8>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7, TArgument8, TArgument9> : MonoBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7, TArgument8, TArgument9>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }

    public abstract class SaveableBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7, TArgument8, TArgument9, TArgument10> : MonoBehaviour<TArgument1, TArgument2, TArgument3, TArgument4, TArgument5, TArgument6, TArgument7, TArgument8, TArgument9, TArgument10>, ISaveableBehaviour
    {
        public abstract SaveManagerIdentifier Identifier { get; set; }
        public abstract ShardStoreSource Source { get; set; }
        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }
        public abstract void Register();
        public abstract void Unregister();
    }
#endif
}
