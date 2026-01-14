using System.IO;
using System.IO.Compression;
using System.Threading;
using Cysharp.Threading.Tasks;
using Gamenator.Core.Replays.Networking;
using UnityEngine;

namespace Gamenator.Core.Replays.IO
{
    /// <summary>
    /// Local replacement for a real backend downloader.
    /// Aggregates all per-player chunk ZIPs from:
    ///   Replays/Local/{streamId}/{serverName}/{NNN_gameId}/{replayId}/{chunk:D4}.zip
    /// into one in-memory outer ZIP and returns its bytes.
    /// </summary>
    public sealed class LocalFileReplayDownloader : IReplayDownloader
    {
        // Base folder where LocalFileReplayUploader deposits player chunks
        private static readonly string RootLocal =
            Path.Combine(Application.dataPath, "../Replays/Local");

        /// <inheritdoc/>
        public UniTask<byte[]> DownloadChunkAsync(
            string streamId,
            string gameId,
            int chunkIndex,
            int gameNumber,
            CancellationToken _)
        {
            // 1) Locate the top‐level stream folder
            string streamFolder = Path.Combine(RootLocal, streamId);
            if (!Directory.Exists(streamFolder))
            {
                Debug.LogWarning($"[LocalDownloader] Stream folder not found: {streamFolder}");
                return UniTask.FromResult<byte[]>(null);
            }

            // 2) Within that, find the serverName sub‐folder (we assume exactly one)
            string[] serverDirs = Directory.GetDirectories(streamFolder);
            if (serverDirs.Length == 0)
            {
                Debug.LogWarning($"[LocalDownloader] No server folder under stream: {streamFolder}");
                return UniTask.FromResult<byte[]>(null);
            }
            // pick the first (or extend logic to pick by name if needed)
            string serverFolder = serverDirs[0];

            // 3) Locate the game‐specific subfolder (e.g. "001_GAME-A")
            string gameFolderName = $"{gameNumber:D3}_{gameId}";
            string gameFolderPath = Path.Combine(serverFolder, gameFolderName);
            if (!Directory.Exists(gameFolderPath))
            {
                Debug.LogWarning($"[LocalDownloader] Game folder not found: {gameFolderPath}");
                return UniTask.FromResult<byte[]>(null);
            }

            // 4) Open an in‐memory outer ZIP and pack each player's chunk
            using var msOuter = new MemoryStream();
            int added = 0;
            using (var outerZip = new ZipArchive(msOuter, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (string replayDir in Directory.GetDirectories(gameFolderPath))
                {
                    string replayId = Path.GetFileName(replayDir);
                    string innerZipPath = Path.Combine(replayDir, $"{chunkIndex:D4}.zip");
                    if (!File.Exists(innerZipPath))
                        continue;
                    byte[] innerBytes = File.ReadAllBytes(innerZipPath);
                    // Name each entry "REPLAY-{replayId}_{chunkIndex}.zip"
                    string entryName = $"REPLAY-{replayId}_{chunkIndex:D4}.zip";
                    var entry = outerZip.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
                    using var entryStream = entry.Open();
                    entryStream.Write(innerBytes, 0, innerBytes.Length);
                    added++;
                }
            }

            byte[] result = msOuter.ToArray();
            if (result.Length == 0)
            {
                Debug.LogWarning(
                    $"[LocalDownloader] No player chunks found for {gameFolderName}/{chunkIndex:D4}");
                return UniTask.FromResult<byte[]>(null);
            }

            if (added == 0)
            {
                Debug.LogWarning(
                    $"[LocalDownloader] No player chunks for {gameFolderName}/{chunkIndex:D4}");
                return UniTask.FromResult<byte[]>(null);     // ← NEW
            }

            Debug.Log(
                $"[LocalDownloader] Aggregated chunk {gameFolderName}/{chunkIndex:D4} → {result.Length / 1024} KB");
            return UniTask.FromResult(result);
        }
    }
}
