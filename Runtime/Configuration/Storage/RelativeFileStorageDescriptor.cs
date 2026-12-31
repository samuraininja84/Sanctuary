using System;
using UnityEngine;
using Sanctuary.Core;
using Sanctuary.Storage;

namespace Sanctuary.Configuration.Storage
{
    /// <summary>
    /// Provides a file storage descriptor rooted in Unity's persistent data path.
    /// </summary>
    /// <remarks>
    /// Use this descriptor when you want to store files in a location that is guaranteed to be writable and persistent across application sessions.
    /// </remarks>
    [Serializable]
    public sealed class RelativeFileStorageDescriptor : IStorageDescriptor
    {
        [Tooltip("Empty - Goes Directly To Application.persistentDataPath")]
        [SerializeField] private string subdirectory = "Save_Data";

        [Tooltip("Appended to every key. Saves land at <root>/<key>.<extension>.")]
        [SerializeField] private string fileExtension = "sav";

        [Tooltip("Every listing deletes the .tmp and stale .bak files crashed writes left behind. Needs Safe Concurrency.")]
        [SerializeField] private bool deleteLeftoversWhenListing;

        [Tooltip("Reads every written file back and compares it before it replaces the old save. One more read per file.")]
        [SerializeField] private bool verifyWrites;

        /// <inheritdoc />
        public IStorage Create() => new FileStorage(System.IO.Path.Combine(Application.persistentDataPath, subdirectory), fileExtension, deleteLeftoversWhenListing, verifyWrites);
    }
}