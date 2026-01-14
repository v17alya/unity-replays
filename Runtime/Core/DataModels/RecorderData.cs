using System;
using System.Collections.Generic;

namespace Gamenator.Core.Replays.Data
{
    [Serializable]
    public class RecorderData
    {
        public RecorderMetaData metaData;

        public List<RecorderTickData> recorderTickDatas;

        public RecorderData(RecorderMetaData metaData)
        {
            this.metaData = metaData;
            recorderTickDatas = new List<RecorderTickData>();
        }
    }
}
