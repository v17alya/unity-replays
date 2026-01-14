using System.Threading;
using Cysharp.Threading.Tasks;

namespace Gamenator.Core.Replays.Networking
{
    /// <summary>Fetches stream metadata from the backend.</summary>
    public interface IStreamInfoProvider
    {
        /// <exception cref="System.Exception">Thrown on request failure.</exception>
        UniTask<StreamInfo> GetStreamInfoAsync(string streamId, CancellationToken ct);
    }
}
