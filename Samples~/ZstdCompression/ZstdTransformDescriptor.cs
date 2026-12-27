using System;
using Sanctuary.Core;
using Sanctuary.Storage.Transforms.Zstd;
using UnityEngine;

namespace Sanctuary.Configuration.Storage.Transforms
{
	[Serializable]
	public class ZstdTransformDescriptor : ITransformDescriptor
	{
		[SerializeField] private int compressionLevel = 3;
		
		public IStorageTransform Create() => new ZstdTransform(compressionLevel);
	}
}