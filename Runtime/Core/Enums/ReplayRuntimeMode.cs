namespace Gamenator.Core.Replays.Runtime
{
    /// <summary>Allowed runtime modes.</summary>
    public enum ReplayRuntimeMode { Idle, Record, Playback }

    public static class ReplayRuntimeModeExtensions
    {
        public static ReplayRuntimeMode GetMode(bool isRecord, bool isLoad)
        {
            if (isLoad)
                return ReplayRuntimeMode.Playback;
            if (isRecord)
                return ReplayRuntimeMode.Record;
            return ReplayRuntimeMode.Idle;
        }
    }
}
