using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents.Interfaces;

namespace Gamenator.Core.ReplaysEvents
{
    public class DonateGameEvent : IReplayEvent
    {
        public DonateGameEvent(string id)
        {
            Id = id;
        }

        public string Id { get; }
    }

    public class DonateSpawnGameEvent : DonateGameEvent
    {
        public DonateSpawnGameEvent(string id, int quantity, uint sender, SerializableVector3 pos) : base(id)
        {
            Quantity = quantity;
            Sender = sender;
            Position = pos;
        }

        public int Quantity { get; }
        public uint Sender { get; }
        public SerializableVector3 Position { get; }
    }

    public class DonatePickUpGameEvent : DonateGameEvent
    {
        public DonatePickUpGameEvent(string id) : base(id)
        {
        }
    }
}
