using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Gamenator.Core.Replays.Networking
{
    public interface IReplayUploader
    {
        /// <summary>
        /// Sends one chunk to the <c>/replay</c> endpoint.
        /// </summary>
        /// <param name="serverId">
        /// Logical server name, e.g. <c>"EU1"</c>.
        /// </param>
        /// <param name="gameId">
        /// The current game / level identifier, e.g. <c>"Level_01"</c>.
        /// </param>
        /// <param name="replayId">
        /// <c>null</c> for the very first chunk; the <c>replayId</c> returned
        /// by that first call for every subsequent chunk in the same match.
        /// </param>
        /// <param name="chunkIndex">
        /// Absolute time-based index in seconds (0030, 0060, 0090 …).
        /// </param>
        /// <param name="gameNumber">
        /// Number of game in replay.
        /// </param>
        /// <param name="zipBytes">
        /// Binary data.
        /// </param>
        /// <param name="ct">
        /// External cancellation token; honoured between retries.
        /// </param>
        /// <returns>
        /// The <c>replayId</c> assigned by the backend if <paramref name="replayId"/>
        /// was <c>null</c>; otherwise <c>null</c>.
        /// </returns>
        /// <exception cref="ReplayNetworkException">
        /// Thrown after five failed attempts or on a non-200/201 response.
        /// </exception>
        UniTask<string> UploadChunkAsync(
            string serverId,
            string gameId,
            string replayId,
            int chunkIndex,      // 0, 30, 60 …
            int gameNumber,
            ReadOnlyMemory<byte> zipBytes,
            CancellationToken ct);
    }
}
