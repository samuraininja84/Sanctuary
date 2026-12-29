using System;
using Sanctuary.Core;

namespace Sanctuary
{
	/// <summary>
	/// What a save does besides writing the shards: 
	/// <see cref="SaveManager.SaveAsync(string, System.Collections.Generic.IReadOnlyList{IDataShard}, SaveOptions, System.Threading.CancellationToken)"/>.
	/// </summary>
	public readonly struct SaveOptions
	{
		/// <summary>
		/// The save's metadata file, in any format you choose (JSON, a binary struct, an image): 
		/// stored beside the save under <c>slot/meta</c> so a load screen can read it without loading the save (<see cref="ISlotMetadataLayout"/>). 
		/// Empty: the save has none, and a file an earlier save left is deleted. 
		/// The bytes are read during the save and not copied: keep them unchanged until it completes.
		/// </summary>
		public ReadOnlyMemory<byte> Metadata { get; }

		/// <summary>
		/// Keep the save the slot held before as this version (<see cref="SlotVersionNames"/>), replacing it, with its metadata file. 
		/// Null: the previous save is replaced (<see cref="IVersionedSaveLayout"/>).
		/// </summary>
		public string KeepPreviousAs { get; }

		/// <param name="metadata">See <see cref="Metadata"/>.</param>
		/// <param name="keepPreviousAs">See <see cref="KeepPreviousAs"/>.</param>
		public SaveOptions(ReadOnlyMemory<byte> metadata = default, string keepPreviousAs = null)
		{
			Metadata = metadata;
			KeepPreviousAs = keepPreviousAs;
		}

        // Implicit conversion from ReadOnlyMemory<byte> to SaveOptions
        public static implicit operator SaveOptions(ReadOnlyMemory<byte> bytes) => new(metadata: bytes);

        // Implicit conversion from byte[] to SaveOptions
        public static implicit operator SaveOptions(byte[] bytes) => new(metadata: bytes);

        // Implicit conversion from string to SaveOptions
        public static implicit operator SaveOptions(string status) => new(keepPreviousAs: status);
    }
}
