using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Gamenator.Core.Replays.Networking
{
    public sealed class ReplayDownloader : IReplayDownloader
    {
        private const string BASE_URL = "https://api.example.com/replays/";

        private const string QUERY_OPTIONS = "withSize=false&withPack=true";

        /// <inheritdoc/>
        public async UniTask<byte[]> DownloadChunkAsync(
            string streamId,
            string gameId,
            int chunkIndex,
            int gameNumber,
            CancellationToken ct)
        {
            string chunkQ = chunkIndex.ToString("D4");

            // 1) metadata request → JSON with { url : "<zip-file-url>" }
            string metaUrl =
                $"{BASE_URL}{gameId}?{QUERY_OPTIONS}&chunk={chunkQ}&gameNumberByServer={gameNumber}&streamId={streamId}";
            // $"{BASE_URL}{serverName}/{gameId}?{QUERY_OPTIONS}&chunk={chunkQ}&gameNumberByServer={gameNumber}";
            Debug.Log($"[ReplayPlayback] DownloadChunkAsync: {metaUrl}");

            using UnityWebRequest metaReq = UnityWebRequest.Get(metaUrl);
            await metaReq.SendWebRequest();

            bool metaOk = metaReq.result == UnityWebRequest.Result.Success &&
                          (metaReq.responseCode == 200 || metaReq.responseCode == 201);

            if (!metaOk)
                throw new ReplayNetworkException(
                    $"Meta request failed → {metaUrl} ({metaReq.error})");

            Debug.Log($"[ReplayPlayback] DownloadChunkAsync response: {metaReq.downloadHandler.text}");

            MetaResponse meta =
                JsonUtility.FromJson<MetaResponse>(metaReq.downloadHandler.text);

            if (string.IsNullOrWhiteSpace(meta?.url))
                return null;
            //     throw new ReplayNetworkException(
            //         $"Chunk {chunkQ} not found on server (empty URL).");

            // 2) download outer ZIP
            using UnityWebRequest zipReq = UnityWebRequest.Get(meta.url);
            await zipReq.SendWebRequest();

            bool zipOk = zipReq.result == UnityWebRequest.Result.Success &&
                         (zipReq.responseCode == 200 || zipReq.responseCode == 201);

            if (!zipOk)
                throw new ReplayNetworkException(
                    $"ZIP download failed → {meta.url} ({zipReq.error})");

            return zipReq.downloadHandler.data;   // caller owns the byte[]
        }

        /// <summary>
        /// Minimal JSON scaffold returned by the metadata endpoint.
        /// </summary>
        [Serializable]
        private sealed class MetaResponse
        {
            // ReSharper disable once InconsistentNaming  (matches JSON exactly)
            public string url;
        }
    }
}
