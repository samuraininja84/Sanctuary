namespace Sanctuary.Serialization
{
    /// <summary>
    /// Defines the logical groups used to organize shard store data.
    /// Will probably use this inside the DataShards class to determine which group a shard belongs to, and then use that to determine which store to save it in.
    /// </summary>
    public enum ShardStoreGroup
        {
            Assets,
            Prefabs
        }
}
