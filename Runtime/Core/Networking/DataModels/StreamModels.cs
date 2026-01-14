using System;
using System.Collections.Generic;

namespace Gamenator.Core.Replays.Networking
{
    /* ===== raw DTOs (JSON shape, private to networking layer) ===== */
    [Serializable]
    internal sealed class StreamInfoDto
    {
        public string serverName;
        public GameInfoDto[] games;
        public string streamId;
    }

    [Serializable]
    internal sealed class GameInfoDto
    {
        public int number;
        public string gameId;
    }

    /* ===== clean domain objects exposed to the rest of the code ==== */
    public sealed class StreamInfo
    {
        public string ServerName { get; }
        public string StreamId { get; }
        public IReadOnlyList<GameInfo> Games { get; }

        public StreamInfo(string serverName, string streamId, IReadOnlyList<GameInfo> games)
        {
            ServerName = serverName;
            StreamId   = streamId;
            Games      = games;
        }
    }

    public sealed class GameInfo
    {
        public int Number  { get; }
        public string GameId  { get; }

        public GameInfo(int number, string gameId)
        {
            Number = number;
            GameId = gameId;
        }
    }
}
