using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Gamenator.Core.Replays.Networking
{
    /// <summary>
    /// Editor-side stand-in for the backend uploader.
    /// Writes each chunk as
    /// <c>Replays/Local/{streamId}/{NNN_gameId}/{replayId}/{chunk}.zip</c>
    /// and echoes the freshly generated <c>replayId</c> only on the first
    /// call for a given (streamId + gameId) pair – exactly like the server.
    /// </summary>
    public sealed class LocalFileReplayUploader : IReplayUploader
    {
        /* ─── static helpers ───────────────────────────────────────── */

        // %PROJECT%/Replays/Local
        private static readonly string RootLocal =
            Path.Combine(Application.dataPath, "../Replays/Local");

        /// <summary>Caches the first generated ID so later chunks land
        /// in the same folder.</summary>
        private static readonly ConcurrentDictionary<(string serverId, string game), string> ReplayIds = new();
        private static readonly ConcurrentDictionary<string, string> StreamIds = new();

        /* ─── IReplayUploader ──────────────────────────────────────── */

        public UniTask<string> UploadChunkAsync(string serverId,
                                                string gameId,
                                                string replayId,   // null on first chunk
                                                int chunkIndex,
                                                int gameNumber,
                                                ReadOnlyMemory<byte> zipBytes,
                                                CancellationToken _)
        {
            var streamKey = serverId;
            string generatedStreamId = StreamIds.GetOrAdd(streamKey,
                _ => Guid.NewGuid().ToString("N"));
            // string generatedStreamId = serverId;

            /* 1) Ensure a stable replay-id */
            var replayKey = (generatedStreamId, gameId);
            string id = replayId ?? ReplayIds.GetOrAdd(replayKey,
                                                       _ => Guid.NewGuid().ToString("N"));

            /* 2) Build path: Replays/Local/STREAM_NAME/SERVER_NAME/000_gameId/replayId/0030.zip */
            string gameFolder = $"{gameNumber:D3}_{gameId}";
            string dir = Path.Combine(RootLocal, generatedStreamId, serverId, gameFolder, id);
            Directory.CreateDirectory(dir);

            // string fileName = $"recorderData_{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.zip";
            string fileName = $"{chunkIndex:D4}.zip";
            string path = Path.Combine(dir, fileName);
            File.WriteAllBytes(path, zipBytes.ToArray());

            Debug.Log($"<color=orange>[LocalUploader]</color> {path}");

            /* 3) Echo id only on first chunk (backend semantics) */
            return UniTask.FromResult(replayId == null ? id : replayId);
        }


#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void SubsystemRegistration()
        {
            ReplayIds?.Clear();
            StreamIds?.Clear();
        }
#endif
    }
}
