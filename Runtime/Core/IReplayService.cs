using System;
using Cysharp.Threading.Tasks;
using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents.Interfaces;
using UnityEngine;

namespace Gamenator.Core.Replays.Runtime
{
    /// <summary>
    /// Single entry-point that wraps both recording and playback
    /// subsystems and lets you change the runtime mode on the fly.
    /// </summary>
    public interface IReplayService : IService, IDisposable
    {
        event Action RecordingStarted;
        event Action RecordingStopped;

        /// <summary>Current runtime mode.</summary>
        ReplayRuntimeMode Mode { get; }

        /// <summary>
        /// Returns true if the recording is currently active.
        /// </summary>
        bool IsRecording { get; }

        /* ───────── RECORDING API ───────────────────────────── */

        int CurrentReplayGameNumber { get; }
        int CurrentChunk { get; }

        /// <inheritdoc cref="IReplayRecordService.Start"/>
        void StartRecording(Transform playerTransform,
                          string serverId,
                          string gameId,
                          int replayGameNumber,
                          RecorderMetaData meta,
                          float chunkDurationSec,
                          float recordingStartTime,
                          float serverTimeGlobal, // NEW: global server time
                          int recordingStartChunk,
                          int tickRate,
                          int serverTickGlobal,
                          int recordingStartTick);

        /// <inheritdoc cref="IReplayRecordService.Tick"/>
        void RecordTick(float deltaTime, float currentTime);

        /// <inheritdoc cref="IReplayRecordService.Pause"/>
        void PauseRecording();

        /// <inheritdoc cref="IReplayRecordService.Resume"/>
        void ResumeRecording();

        /// <inheritdoc cref="IReplayRecordService.Stop"/>
        void StopRecording(bool flushChunk);

        /// <inheritdoc cref="IReplayRecordService.RecordEvent"/>
        void RecordEvent(IReplayEvent evt);

        /// <inheritdoc cref="IReplayRecordService.UpdateMeta"/>
        void UpdateRecordingMeta(Action<RecorderMetaData> mutator);

        /* ───────── PLAYBACK  API ───────────────────────────── */

        /// <inheritdoc cref="IReplayPlaybackService.PreloadStreamAsync"/>
        UniTask PreloadStreamAsync(string streamId);

        /// <summary>
        /// Starts downloading &amp; playing the replay for the requested
        /// <paramref name="streamId"/> and <paramref name="gameNumber"/>.
        /// </summary>
        UniTask StartPlaybackAsync(string streamId,
                                   int gameNumber);

        /// <inheritdoc cref="IReplayPlaybackService.Stop"/>
        void StopPlayback();

        /// <inheritdoc cref="IReplayPlaybackService.GetGameIdByNumber"/>
        string GetGameIdByNumber(int number);

        /// <inheritdoc cref="IReplayPlaybackService.GameChanged"/>
        event Action<string> GameChanged;
        event Action<int> ChunkChanged;

        /// <summary>
        /// Sets playback speed multiplier (1 = normal). No-op if not in playback mode.
        /// </summary>
        void SetPlaybackSpeed(float speed);
    }
}
