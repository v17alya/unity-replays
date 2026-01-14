using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents.Interfaces;
using UnityEngine;

namespace Gamenator.Core.Replays.Runtime
{
    /// <summary>
    /// Keeps a growing in-memory <see cref="RecorderData"/> buffer
    /// and exposes a single <see cref="Recording"/> method that the
    /// service calls once per physics tick.
    /// </summary>
    public sealed class ReplayRecorder
    {
        /// <summary>Live buffer for the current chunk.</summary>
        public RecorderData RecordedData { get; private set; }

        public ReplayRecorder(RecorderMetaData meta)
            => RecordedData = new RecorderData(meta);

        /// <summary>Adds one tick to the buffer.</summary>
        /// <param name="position">World-space position</param>
        /// <param name="yaw">Yaw angle (°)</param>
        /// <param name="timestamp">
        ///   Simulation time at capture.  
        ///   Use <c>float.MinValue</c> for padding/fake ticks.
        /// </param>
        /// <param name="eventType">Optional replay event for this tick</param>
        public void Recording(Vector3 position,
                              float yaw,
                              float timestamp,
                              IReplayEvent eventType)
        {
            RecordedData.recorderTickDatas.Add(new RecorderTickData
            {
                P = new SerializableVector3(position),
                R = new SerializableVector1(yaw),
                timestamp = timestamp,
                ReplayEvent = eventType
            });
        }

        /// <summary>Clears the buffer and starts a new chunk.</summary>
        public void Reset(RecorderMetaData meta) =>
            RecordedData = new RecorderData(meta);

        /// <summary>GC-free reuse when the whole session ends.</summary>
        public void Dispose() => RecordedData.recorderTickDatas.Clear();
    }
}
