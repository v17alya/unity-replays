namespace Gamenator.Core.Replays.Config
{
    /// <summary>Select where chunks are saved / loaded during play-mode.</summary>
    public enum ReplayStorageMode
    {
        Server,      // POST / GET to backend
        LocalDisk    // write *.bin*, load *.zip* from disk (Editor only)
    }
}
