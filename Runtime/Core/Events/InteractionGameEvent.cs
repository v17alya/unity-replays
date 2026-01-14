using Gamenator.Core.ReplaysEvents.Interfaces;

namespace Gamenator.Core.ReplaysEvents
{
    public abstract class GameEvent : IReplayEvent
    {
        public float Duration { get; }

        public GameEvent(float duration)
        {
            Duration = duration;
        }
    }

    public class InteractionGameEvent : GameEvent
    {
        public int InteractionObjectType { get; }

        public InteractionGameEvent(int type, float duration) : base(duration)
        {
            InteractionObjectType = type;
        }

        public override string ToString()
        {
            return $"InteractionGameEvent: {InteractionObjectType}, Duration: {Duration}";
        }
    }

    public sealed class FinishGameEvent : InteractionGameEvent
    {
        public float Progress { get; }

        public FinishGameEvent(int type, float duration, float progress) : base(type, duration)
        {
            Progress = progress;
        }
    }

    public sealed class PortalGameEvent : InteractionGameEvent
    {
        public int StartPortalIndex { get; }
        public int EndPortalIndex { get; }

        public PortalGameEvent(int type, float duration, int startPortalIndex, int endPortalIndex) : base(type, duration)
        {
            StartPortalIndex = startPortalIndex;
            EndPortalIndex = endPortalIndex;
        }
    }

    public sealed class RestartGameEvent : IReplayEvent
    {
        public bool Global { get; }

        public RestartGameEvent(bool global) { Global = global; }
    }

    public sealed class FlyModeGameEvent : IReplayEvent
    {
        public bool Enabled { get; }

        public FlyModeGameEvent(bool enabled) { Enabled = enabled; }
    }
}
