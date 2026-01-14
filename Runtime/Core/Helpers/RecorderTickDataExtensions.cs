using System.Collections.Generic;
using System.Linq;
using Gamenator.Core.Replays.Data;
using UnityEngine;

namespace Gamenator.Core.ReplaysCore.Helpers
{
    public static class RecorderTickDataExtensions
    {
        public static List<RecorderTickData> FilterRecorderTickDatas(this List<RecorderTickData> originalData,
            float threshold = 0.1f) => originalData == null || originalData.Count == 0
                ? originalData
                : originalData.Where((tick, i) => i == 0 || Vector3.Distance(originalData[i - 1].P.ToVector3(), tick.P.ToVector3()) >= threshold).ToList();
    }
}
