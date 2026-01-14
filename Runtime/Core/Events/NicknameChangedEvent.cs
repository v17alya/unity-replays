using Gamenator.Core.ReplaysEvents.Interfaces;

namespace Gamenator.Core.ReplaysEvents
{
    /// <summary>
    /// Event for updating player nickname during replay recording.
    /// </summary>
    public sealed class NicknameChangedEvent : IReplayEvent
    {
        public string NewNickname { get; }

        public NicknameChangedEvent(string newNickname)
        {
            NewNickname = newNickname;
        }

        public override string ToString() => $"NicknameChanged(newNickname: {NewNickname})";
    }
}
