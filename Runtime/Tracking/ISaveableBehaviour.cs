using Sanctuary.Configuration.Serialization;

namespace Sanctuary.Tracking
{
    public interface ISaveableBehaviour
    {
        /// <summary>
        /// Gets the name associated with this object.
        /// </summary>
        /// <remarks>Returns the configuration name when available; otherwise, returns the runtime type name.</remarks>
        public virtual string Name => Configuration?.Name ?? GetType().Name;

        /// <summary>
        /// Gets or sets the configuration associated with this save manager.
        /// </summary>
        public abstract ISerializerConfiguration Configuration { get; }

        /// <summary>
        /// Registers the save handler.
        /// </summary>
        public void Register();

        /// <summary>
        /// Unregisters the save handler.
        /// </summary>
        public void Unregister();

        /// <summary>
        /// Called before the data is saved to the memory. 
        /// This method can be used to perform any necessary pre-processing or validation of the data before it is saved.
        /// </summary>
        /// <param name="manager">The save manager that provides context or state required for the save operation. Cannot be null.</param>
        public void OnBeforeSave(SaveManager manager);

        /// <summary>
        /// Called after the data is loaded from the memory. 
        /// This method can be used to perform any necessary post-processing or validation of the data after it is loaded.
        /// </summary>
        /// <param name="manager">The save manager that provides context or state required for the load operation. Cannot be null.</param>
        public void OnAfterLoad(SaveManager manager);
    }
}
