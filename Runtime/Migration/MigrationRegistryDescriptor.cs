using System;
using UnityEngine;
using Sanctuary.Core;
using Sanctuary.Attributes;

namespace Sanctuary
{
    [Serializable]
    public sealed class MigrationRegistryDescriptor : IMigrationRegistryDescriptor
    {
        [SerializeReference, SubclassPicker] IShardMigration[] migrationSteps;

        private readonly MigrationRegistryBuilder _builder = new();

        /// <inheritdoc/>
        public MigrationRegistry Create()
        {
            // Iterate over the migration steps and add them to the builder
            foreach (var migrationStep in migrationSteps) _builder.Add(migrationStep);

            // Validate the registry and return it
            return _builder.Build();
        }
    }
}
