#if PERSISTENCE_HAS_CLOUDSAVE
using System;
using Sanctuary.Core;
using Sanctuary.Storage.CloudSave;
using UnityEngine;

namespace Sanctuary.Configuration.Storage
{
	[Serializable]
	public sealed class CloudSaveStorageDescriptor : IStorageDescriptor
	{
		[SerializeField] private char reservedCharacter = '.';
		
		public IStorage Create() => new CloudSaveStorage(reservedCharacter);
	}
}
#endif