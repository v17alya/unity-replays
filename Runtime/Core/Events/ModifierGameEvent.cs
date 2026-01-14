namespace Gamenator.Core.ReplaysEvents
{
    public class ModifierReceiviedEvent : GameEvent
    {
        public ushort Id { get; }
        public uint Sender { get; }

        public ModifierReceiviedEvent(ushort id, uint sender, float duration) : base(duration)
        {
            Id = id;
            Sender = sender;
        }
    }

    public class BuffReceiviedEvent : ModifierReceiviedEvent
    {
        public BuffReceiviedEvent(ushort id, uint sender, float duration) : base(id, sender, duration)
        {
        }
    }

    public class EffectReceiviedEvent : ModifierReceiviedEvent
    {
        public EffectReceiviedEvent(ushort id, uint sender, float duration) : base(id, sender, duration)
        {
        }
    }

    public sealed class BuffsClearedEvent : GameEvent
    {
        public uint Sender { get; }

        public BuffsClearedEvent(uint sender) : base(0f)
        {
            Sender = sender;
        }
    }

    public sealed class EffectsClearedEvent : GameEvent
    {
        public uint Sender { get; }

        public EffectsClearedEvent(uint sender) : base(0f)
        {
            Sender = sender;
        }
    }
}
