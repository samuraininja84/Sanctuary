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
    }
}
