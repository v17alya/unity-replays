using Gamenator.Core.Replays.Data;
using UnityEngine;

namespace Gamenator.Core.Replays.Bots
{
    public interface IGhostFactory
    {
        IGhost SpawnGhost(RecorderMetaData meta);
        void SetPrefab(GameObject prefab);
    }
}
