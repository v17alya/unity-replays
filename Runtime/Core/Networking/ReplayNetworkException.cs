using System;

namespace Gamenator.Core.Replays.Networking
{
    public sealed class ReplayNetworkException : Exception
    {
        public ReplayNetworkException(string message) : base(message) { }
    }
}
