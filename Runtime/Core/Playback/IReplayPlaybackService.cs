using System;
using Cysharp.Threading.Tasks;

namespace Gamenator.Core.Replays.Runtime
{
    /// <summary>
    /// Client-side replay playback controller.
    /// </summary>
    public interface IReplayPlaybackService
    {
        public int CurrentReplayGameNumber { get; }
        public int CurrentChunk { get; }

        /// <summary>
        /// Starts downloading outer-zip bundles for the specified <paramref name="streamId"/>
        /// and (optionally) the first <paramref name="gameId"/> and immediately spawns
        /// ghosts for chunk 0000.<br/>
        /// If <paramref name="gameId"/> is empty the backend returns the first level.
        /// </summary>
        /// <param name="streamId">Logical server (e.g. “EU1”).</param>
        /// <param name="gameId">Level / match identifier or empty for the first level.</param>
        /// <param name="replayGameNumber">Number of game in replay.</param>
        UniTask StartAsync(string streamId, string gameId, int replayGameNumber);

        /// <summary>
        /// Stops progressive loading, disposes all ghosts and cancels internal tasks.
        /// </summary>
        void Stop();

        UniTask PreloadStreamAsync(string streamId);
        string GetGameIdByNumber(int number);

        /// <summary>
        /// Raised when <c>ChangeGameEvent</c> is met in any tick.
        /// The string argument is the <c>NextGameId</c>.
        /// </summary>
        event Action<string> GameChanged;
        event Action<int> ChunkChanged;

        /// <summary>
        /// Sets playback speed multiplier (1 = normal).
        /// </summary>
        void SetPlaybackSpeed(float speed);
    }
}
