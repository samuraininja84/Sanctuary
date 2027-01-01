using UnityEngine;
using Sanctuary.Configuration.Serialization;
#if PERSISTENCE_HAS_INIT_ARGS
using Sisus.Init;
#endif

namespace Sanctuary.Tracking
{
    public abstract class SaveableBehaviour : MonoBehaviour, ISaveableBehaviour
    {
        /// <summary>
        /// Gets the name of the object. 
        /// This is used for identification purposes in the save management system.
        /// </summary>
        public virtual string Name => name;

        /// <summary>
        /// Gets or sets the configuration associated with this save manager.
        /// </summary>
        public abstract ISerializerConfiguration Configuration { get; }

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
        /// Handles registration of the implementation with the runtime when the script instance is being loaded.
        /// </summary>
        protected virtual void Awake() => Register();

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the implementation from the runtime.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

#if PERSISTENCE_HAS_INIT_ARGS
    public abstract class SaveableBehaviour<T1Argument> : MonoBehaviour<T1Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument> : MonoBehaviour<T1Argument, T2Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument, T4Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument, T4Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument, T8Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument, T8Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument, T8Argument, T9Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument, T8Argument, T9Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }

    public abstract class SaveableBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument, T8Argument, T9Argument, T10Argument> : MonoBehaviour<T1Argument, T2Argument, T3Argument, T4Argument, T5Argument, T6Argument, T7Argument, T8Argument, T9Argument, T10Argument>, ISaveableBehaviour
    {
        public abstract ISerializerConfiguration Configuration { get; }

        protected virtual void OnValidate()
        {
            if (SaveableBehaviourSettings.AllowOnValidateSetUp) Register();
        }

        /// <summary>
        /// Unregisters the object from tracking.
        /// </summary>
        protected virtual void OnDestroy() => Unregister();

        /// <summary>
        /// Handles registration of the implementation with the runtime when the script instance is being reset.
        /// </summary>
        protected override void OnReset() => Register();

        /// <summary>
        /// Registers the implementation with the runtime.
        /// </summary>
        public virtual void Register() => Configuration?.AddListener(this);

        /// <summary>
        /// Unregisters the saveable tracked by this configuration.
        /// </summary>
        public virtual void Unregister() => Configuration?.RemoveListener(this);

        /// <inheritdoc />
        public virtual void OnBeforeSave(ISerializerConfiguration configuration) { }

        /// <inheritdoc />
        public abstract void OnAfterLoad(ISerializerConfiguration configuration);

        /// <inheritdoc />
        public abstract void OnDeleteCompleted(ISerializerConfiguration configuration);
    }
#endif
}