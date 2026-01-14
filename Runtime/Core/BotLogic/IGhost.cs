using System;
using Gamenator.Core.Replays.Data;

namespace Gamenator.Core.Replays.Bots
{
    public interface IGhost
    {
        public static uint GhostCounter;

        /// <summary>
        /// True when the ghost has played every buffered tick
        /// and is waiting for the next chunk.
        /// </summary>
        bool WaitingForChunk { get; }


        /// <summary>Raised when the ghost plays its last buffered tick.</summary>
        event Action<IGhost> ReplayFinished;
        event Action<string> GameChanged;

        void Initialise(RecorderMetaData meta);
        void AddTicks(RecorderData data, float firstTimeGlobal);
        /// <summary>Sets playback speed multiplier (1 = normal).</summary>
        void SetPlaybackSpeed(float speed);
        void Dispose();
    }
}
