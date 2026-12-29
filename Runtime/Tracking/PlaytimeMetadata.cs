using System;
using UnityEngine;
using Sanctuary.Core;

namespace Sanctuary.Tracking
{
    [Serializable]
    public class PlaytimeMetadata : IMetadata
    {
        public long creationTime;
        public double playTime;

        public static PlaytimeMetadata New => new(0);

        public static PlaytimeMetadata Create(double playTime) => new(playTime);

        public static PlaytimeMetadata Create(ReadOnlyMemory<byte> bytes) => JsonUtility.FromJson<PlaytimeMetadata>(System.Text.Encoding.UTF8.GetString(bytes.ToArray()));

        public PlaytimeMetadata()
        {
            this.creationTime = DateTime.UtcNow.Ticks;
            this.playTime = 0;
        }

        private PlaytimeMetadata(double playTime)
        {
            this.creationTime = DateTime.UtcNow.Ticks;
            this.playTime = playTime;
        }

        public PlaytimeMetadata(long creationTime, double playTime)
        {
            this.creationTime = creationTime;
            this.playTime = playTime;
        }

        public void Set(double deltaTime) => playTime += deltaTime;

        public void Update(double deltaTime) => playTime += deltaTime;

        public IMetadata FromBytes(ReadOnlyMemory<byte> bytes) => JsonUtility.FromJson<IMetadata>(System.Text.Encoding.UTF8.GetString(bytes.ToArray()));

        public ReadOnlyMemory<byte> ToBytes() => System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(this, true));

        // Format the playtime metadata as a {HH:MM:SS} string for display purposes
        public override string ToString() => $"{{{TimeSpan.FromSeconds(playTime):hh\\:mm\\:ss}}}";
    }
}