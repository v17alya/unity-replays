using System;
using Gamenator.Core.Replays.Data;
using Gamenator.Core.Replays.Runtime;
using UnityEngine;

namespace Gamenator.Core.Replays.Bots
{
    /// <summary>
    /// Prefab-based <see cref="IGhostFactory"/> that has **no** MonoBehaviour
    /// dependencies – you create one in code and hand it to
    /// <see cref="ReplayPlaybackService"/>.
    /// </summary>
    public sealed class GhostFactory : IGhostFactory
    {
        private GameObject _prefab;

        /// <param name="prefab">
        /// Prefab that contains <c>GhostPlayerController + BotBase + GhostInterpolator</c>.
        /// A <see cref="NullReferenceException"/> is thrown if <paramref name="prefab"/> is <c>null</c>.
        /// </param>
        public GhostFactory(GameObject prefab)
        {
            _prefab = prefab;
        }

        public void SetPrefab(GameObject prefab) => _prefab = prefab;

        /// <inheritdoc/>
        public IGhost SpawnGhost(RecorderMetaData meta)
        {
            var go = UnityEngine.Object.Instantiate(_prefab);
            // var go = UnityEngine.Object.Instantiate(_prefab, worldPositionStays: true);
            var ctrl = go.GetComponent<IGhost>();

            if (ctrl == null)
            {
                UnityEngine.Object.Destroy(go);
                throw new InvalidOperationException(
                    "[UnityGhostFactory] Prefab is missing GhostPlayerController.");
            }

            ctrl.Initialise(meta);
            return ctrl;
        }
    }
}
