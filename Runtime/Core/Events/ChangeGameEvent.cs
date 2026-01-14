using Gamenator.Core.ReplaysEvents.Interfaces;

namespace Gamenator.Core.ReplaysEvents
{
    /// <summary>
    /// Signals a transition from the current game/scene to <see cref="NextGameId"/>.
    /// </summary>
    public sealed class ChangeGameEvent : IReplayEvent
    {
        /// <summary>The build-time identifier of the new game / scene.</summary>
        public string NextGameId { get; }

        /// <summary>
        /// Creates a transition event.
        /// </summary>
        /// <param name="nextGameId">ID of the game the player entered.</param>
        public ChangeGameEvent(string nextGameId) => NextGameId = nextGameId;
    }
}
