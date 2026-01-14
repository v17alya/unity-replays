using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Gamenator.Core.Replays.Networking;

namespace Gamenator.Core.Replays.IO
{
    /// <summary>
    /// Editor-only stream-catalogue loader.<br/>
    /// Scans:
    ///   Replays/Local/{streamId}/{serverName}/NNN_gameId_chunk.zip …
    /// and returns a <see cref="StreamInfo"/> with the detected serverName
    /// and ordered list of <see cref="GameInfo"/> (gameNumber + gameId).
    /// </summary>
    public sealed class LocalDirectoryStreamInfoProvider : IStreamInfoProvider
    {
        // %PROJECT%/Replays/Local
        private static readonly string RootPackages =
            Path.Combine(Application.dataPath, "../Replays/Local");

        /// <inheritdoc/>
        public UniTask<StreamInfo> GetStreamInfoAsync(string streamId, CancellationToken _)
        {
            // 1) Locate the stream folder
            string streamDir = Path.Combine(RootPackages, streamId);
            if (!Directory.Exists(streamDir))
            {
                Debug.LogWarning($"[StreamInfo] Stream folder not found: {streamDir}");
                return UniTask.FromResult<StreamInfo>(null);
            }

            // 2) Descend one level to find the serverName folder
            string[] serverDirs = Directory.GetDirectories(streamDir);
            if (serverDirs.Length == 0)
            {
                Debug.LogWarning($"[StreamInfo] No serverName folder under: {streamDir}");
                return UniTask.FromResult<StreamInfo>(null);
            }
            // (we pick the first; adapt if you need a different selection strategy)
            string serverFolder = serverDirs[0];
            string serverName = Path.GetFileName(serverFolder);

            // 3) Scan all ZIPs in that serverFolder
            var games = new List<GameInfo>();
            foreach (var gameFullPath in Directory.GetDirectories(serverFolder))
                // foreach (var zipPath in Directory.GetFiles(serverFolder, "*.zip", SearchOption.TopDirectoryOnly))
            {
                var gameFolderPath = Path.GetFileName(gameFullPath);

                // expected: "001_GAME-XYZ"
                int firstUnd = gameFolderPath.IndexOf('_');

                // parse the leading number
                string numStr = gameFolderPath.Substring(0, firstUnd);
                if (!int.TryParse(numStr, out int number))
                    continue;

                // extract gameId between the two underscores
                string gameId = gameFolderPath.Substring(firstUnd + 1, gameFolderPath.Length - firstUnd - 1);
                games.Add(new GameInfo(number, gameId));
            }

            // 4) Dedupe by number and sort ascending
            var ordered = games
                .GroupBy(g => g.Number)
                .Select(grp => grp.First())
                .OrderBy(g => g.Number)
                .ToList();

            // 5) Return the catalog
            var info = new StreamInfo(serverName, streamId, ordered);
            return UniTask.FromResult(info);
        }
    }
}
