using Gamenator.Core.ReplaysEvents.Interfaces;
using UnityEngine;

namespace Gamenator.Core.Replays.Data
{
    /// <summary>Snapshot of local-player state for a single physics tick.</summary>
    [System.Serializable]
    public struct RecorderTickData
    {
        public SerializableVector3 P;   // position
        public SerializableVector1 R;   // yaw only
        public float timestamp;         // Time.time at capture
        // public int eventIndex;

        /// <summary>
        /// Optional payload that contains a strongly-typed replay event
        /// (e.g. <see cref="ChangeGameEvent"/>). <c>null</c> for legacy ticks.
        /// </summary>
        public IReplayEvent ReplayEvent { get; set; }

        public override string ToString()
            => "P: " + P + ", R: " + R + ", Timestamp: " + timestamp;
    }

    [System.Serializable]
    public struct SerializableVector3
    {
        public const float PRECISION = 1000f;

        public float x, y, z;
        public SerializableVector3(Vector3 v)
        {
            x = RoundToPrecision(v.x);
            y = RoundToPrecision(v.y);
            z = RoundToPrecision(v.z);
        }
        public Vector3 ToVector3() => new(x, y, z);

        /// <summary>
        /// Rounds a float value to 3 decimal places
        /// </summary>
        public static float RoundToPrecision(float value)
        {
            return Mathf.Round(value * PRECISION) / PRECISION;
        }

        public override string ToString()
            => "x: " + x + ", y: " + y + ", z: " + z;
    }

    [System.Serializable]
    public struct SerializableVector1   // yaw wrapper
    {
        public float y;
        public SerializableVector1(float yaw) => y = Mathf.Round(yaw * SerializableVector3.PRECISION) / SerializableVector3.PRECISION;
        
        /// <summary>
        /// Rounds a float value to 3 decimal places
        /// </summary>
        public static float RoundToPrecision(float value)
        {
            return SerializableVector3.RoundToPrecision(value);
        }

        public override string ToString()
            => "y: " + y;
    }
}
