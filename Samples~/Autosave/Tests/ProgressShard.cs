using System;
using UnityEngine;
using Sanctuary.Core;

namespace Sanctuary.Samples.Autosave.Tests
{
	[Serializable]
	public sealed class ProgressShard : IDataShard
	{
		[SerializeField] private SerializableGuid id;
		[SerializeField] public int value;

		public ProgressShard() { }

		public ProgressShard(Guid id, int value)
		{
			this.id = id;
			this.value = value;
		}

		public SerializableGuid Identifier => id;
	}
}
