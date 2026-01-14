using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Gamenator.Core.Replays.Networking
{
    public sealed class ReplayUploader : IReplayUploader
    {
        private const int MAX_RETRIES = 5;
        private const string BASE_URL = "https://api.example.com/replays/";

        public async UniTask<string> UploadChunkAsync(
            string serverId,
            string gameId,
            string replayId,
            int chunkIndex,
            int gameNumber,
            ReadOnlyMemory<byte> zipBytes,
            CancellationToken ct)
        {
            string chunkQ = chunkIndex.ToString("D4");           // 0030, 0060…
            string url = $"{BASE_URL}{gameId}?serverName={serverId}&chunk={chunkQ}&gameNumberByServer={gameNumber}";
            url += replayId == null ? string.Empty : $"&replayId={replayId}";
            Debug.Log("IReplayUploader.UploadChunkAsync: " + url);

            for (int attempt = 0; attempt < MAX_RETRIES; attempt++)
            {
                ct.ThrowIfCancellationRequested();

                string fileName = $"recorderData_{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.zip";

                WWWForm form = new();
                form.AddBinaryData("file", zipBytes.ToArray(), fileName, "application/zip");

                using UnityWebRequest req = UnityWebRequest.Post(url, form);
                await req.SendWebRequest();

                bool ok = req.result == UnityWebRequest.Result.Success &&
                          (req.responseCode == 200 || req.responseCode == 201);

                if (ok)
                    // backend echoes replayId only on first POST
                    return replayId == null ? req.downloadHandler.text : null;

                double delaySec = Math.Pow(2, attempt) * 0.5;     // 0.5→1→2→4→8 s
                await UniTask.Delay(TimeSpan.FromSeconds(delaySec), cancellationToken: ct);
            }

            throw new ReplayNetworkException(
                $"Upload failed after {MAX_RETRIES} attempts → {url}");
        }
    }
}
