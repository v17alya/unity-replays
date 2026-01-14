namespace Gamenator.Core.Replays.Data
{
    /// <summary>Non-gameplay fields useful for UI / analytics.</summary>
    [System.Serializable]
    public sealed class RecorderMetaData
    {
        public string GameId = string.Empty;   // e.g. "GAME-ABC123"
        public string Username = string.Empty;
        public string SkinId = string.Empty;
        public byte PlayerModelType = default;
        // public string Email = string.Empty;
        // public int ChunkIndex = 0;              // 0, 1, 2 …  (×30 s)
        // public string ReplayId = string.Empty;   // backend-issued
        public bool IsFinished = false;
        public bool IsStreamer = false;
        public int TickRate;
        public uint UID;

        public RecorderMetaData(string gameId, string username, string skinId, byte playerModelType, bool isFinished, bool isStreamer, int tickrate, uint uid)
        {
            GameId = gameId;
            Username = username;
            SkinId = skinId;
            PlayerModelType = playerModelType;
            IsFinished = isFinished;
            IsStreamer = isStreamer;
            TickRate = tickrate;
            UID = uid;
        }

        // public int SessionNumber = 0;
        // public int DeathCount = 0;
        // public int ButtonCount = 0;

        // public string LevelID;
        // public string Username;
        // public string SkinID;

        // public RecorderMetaData(string levelID, string username, string skinID)
        // {
        //     LevelID = levelID;
        //     Username = username;
        //     SkinID = skinID;
        // }

        /// <summary>Deep-copy helper so each chunk owns its own immutable copy.</summary>
        public RecorderMetaData Clone() =>
            new RecorderMetaData(GameId, Username, SkinId, PlayerModelType, IsFinished, IsStreamer, TickRate, UID);

        public override string ToString() => $"RecorderMetaData {GameId} _ {Username} _ {SkinId}";
    }
}
