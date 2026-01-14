using System;
using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents.Interfaces;
using UnityEngine;

namespace Gamenator.Core.Replays.Runtime
{
    public interface IReplayRecordService
    {
        public int CurrentReplayGameNumber { get; }
        public int CurrentChunk { get; }
        public bool IsRecording { get; }

        public event Action<int> ChunkChanged;

        void Start(Transform playerTransform,
                          string serverId,
                          string gameId,
                          int replayGameNumber,
                          RecorderMetaData meta,
                          float chunkDurationSec,
                          float recordingStartTime,
                          float serverTimeGlobal, // NEW: global server time when recording started
                          int recordingStartChunk,
                          int tickRate, // Added back for backward compatibility
                          int serverTickGlobal, // Added back for backward compatibility
                          int recordingStartTick); // Added back for backward compatibility
        void Tick(float deltaTime, float currentTime);
        void Pause();
        void Resume();
        void Stop(bool flushChunk);
        void RecordEvent(IReplayEvent evt);
        /// <summary>Change any field in the live meta; will be applied to NEXT chunk.</summary>
        void UpdateMeta(Action<RecorderMetaData> mutator);
    }
}
