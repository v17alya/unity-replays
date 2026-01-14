using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents.Interfaces;

namespace Gamenator.Core.ReplaysEvents
{
    public class SpecialItemGameEvent : IReplayEvent
    {
        public int Id { get; }
        public int ItemClass { get; }
        public int ItemType { get; }

        public SpecialItemGameEvent(int id, int itemClass, int itemType)
        {
            Id = id;
            ItemClass = itemClass;
            ItemType = itemType;
        }

        public override string ToString()
        {
            return $"SpecialItemGameEvent: {base.ToString()} `Id: {Id}, ItemClass: {ItemClass}, ItemType: {ItemType}`";
        }
    }

    public class SpecialItemSpawnGameEvent : SpecialItemGameEvent
    {
        public SpecialItemSpawnGameEvent(int id, int itemClass, int itemType, SerializableVector3 pos) : base(id, itemClass, itemType)
        {
            Position = pos;
        }

        public SerializableVector3 Position { get; }

        public override string ToString()
        {
            return $"SpecialItemSpawnGameEvent: {base.ToString()}";
        }
    }

    public class SpecialItemPickUpGameEvent : SpecialItemGameEvent
    {
        public SpecialItemPickUpGameEvent(int id, int itemClass, int itemType) : base(id, itemClass, itemType)
        {
        }

        public override string ToString()
        {
            return $"SpecialItemPickUpGameEvent: {base.ToString()}";
        }
    }
}
