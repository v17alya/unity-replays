using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.Networking;
using UnityEngine;

namespace Gamenator.Core.Replays.Networking
{
    /// <summary>Concrete provider that hits the configured replay stream endpoint.</summary>
    public sealed class HttpStreamInfoProvider : IStreamInfoProvider
    {
        private const string BASE = "https://api.example.com/replays/stream/";

        public async UniTask<StreamInfo> GetStreamInfoAsync(string streamId, CancellationToken ct)
        {
            string url = BASE + streamId;

            using UnityWebRequest req = UnityWebRequest.Get(url);
            await req.SendWebRequest().WithCancellation(ct);

            if (req.result != UnityWebRequest.Result.Success)
                throw new Exception($"Stream info request failed: {req.error}");

            StreamInfoDto dto = JsonUtility.FromJson<StreamInfoDto>(req.downloadHandler.text);

            IReadOnlyList<GameInfo> games = dto.games
                                               .OrderBy(g => g.number)
                                               .Select(g => new GameInfo(g.number, g.gameId))
                                               .ToList();

            return new StreamInfo(dto.serverName, dto.streamId, games);
        }
    }
}
