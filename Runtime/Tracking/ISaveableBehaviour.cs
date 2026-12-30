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
        public void OnBeforeSave();

        /// <summary>
        /// Called after the data is loaded from the memory. 
        /// This method can be used to perform any necessary post-processing or validation of the data after it is loaded.
        /// </summary>
        public void OnAfterLoad();
    }
}
