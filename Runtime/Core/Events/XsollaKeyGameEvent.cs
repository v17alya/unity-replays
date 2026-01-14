using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents.Interfaces;

namespace Gamenator.Core.ReplaysEvents
{
    public abstract class XsollaKeyGameEvent : IReplayEvent
    {
        public XsollaKeyGameEvent(string id)
        {
            Id = id;
        }

        public string Id { get; }
    }

    public class XsollaKeySpawnGameEvent : XsollaKeyGameEvent
    {
        public XsollaKeySpawnGameEvent(string id, byte modelType, int xsollaKeyType, SerializableVector3 pos) : base(id)
        {
            ModelType = modelType;
            XsollaKeyType = xsollaKeyType;
            Position = pos;
        }

        public byte ModelType { get; }
        public int XsollaKeyType { get; }
        public SerializableVector3 Position { get; }
    }

    public class XsollaKeyPickUpGameEvent : XsollaKeyGameEvent
    {
        public XsollaKeyPickUpGameEvent(string id) : base(id)
        {
            
        }
    }
}
