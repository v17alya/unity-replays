using System.Threading;
using Cysharp.Threading.Tasks;

namespace Gamenator.Core.Replays.Networking
{
    /// <summary>
    /// Downloads one outer-ZIP chunk produced by the backend aggregator.<br/>
    /// </summary>
    public interface IReplayDownloader
    {
        /// <summary>
        /// Retrieves the outer ZIP that contains one or more
        /// <c>REPLAY-…_&lt;chunk&gt;.zip</c> files.
        /// </summary>
        /// <param name="streamId">Stream Id.</param>
        /// <param name="gameId">Match / level identifier (e.g. <c>"GAME-ABC123"</c>).</param>
        /// <param name="chunkIndex">
        /// <param name="gameNumber">Number of game in replay.</param>
        /// Absolute seconds index of the desired chunk (30, 60, 90 …).  
        /// The method zero-pads it to four digits (<c>0030</c>) for the query string.
        /// </param>
        /// <param name="ct">External cancellation token.</param>
        /// <returns>
        /// A <see cref="byte[]"/> containing the raw of ZIP.  
        /// </returns>
        /// <exception cref="ReplayNetworkException">
        /// Thrown when either the metadata call or the ZIP download fails
        /// (non-200/201 HTTP code).
        /// </exception>
        UniTask<byte[]> DownloadChunkAsync(
            string streamId,
            string gameId,
            int chunkIndex,
            int gameNumber,
            CancellationToken ct);
    }
}
