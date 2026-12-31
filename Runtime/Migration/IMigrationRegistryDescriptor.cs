namespace Sanctuary
{
    public interface IMigrationRegistryDescriptor
    {
        /// <summary>
        /// Returns a <see cref="MigrationRegistry"/> that describes the migrations for this descriptor.
        /// </summary>
        MigrationRegistry Create();
    }
}
