using System;
using UnityEngine;
using Sanctuary.Core;
using Sanctuary.Storage.Transforms.LZ4;
using K4os.Compression.LZ4;

namespace Sanctuary.Configuration.Storage.Transforms
{
	[Serializable]
	public sealed class LZ4TransformDescriptor : ITransformDescriptor
	{
		[SerializeField] private LZ4Level compressionLevel = LZ4Level.L00_FAST;
		
		public IStorageTransform Create() => new LZ4Transform(compressionLevel);
	}
}