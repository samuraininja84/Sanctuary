namespace Sanctuary.Tracking
{
    public interface ISaveableBehaviour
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
