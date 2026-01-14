using System;
using Gamenator.Core.Replays.Data;

namespace Gamenator.Core.Replays.IO
{
    /// <summary>
    /// Serialises / deserialises the whole 30-second buffer
    /// (metadata&nbsp;+ ticks) to / from raw <c>.bin</c> bytes.
    /// </summary>
    public interface IRecorderBinarySerializer
    {
        byte[] Serialize(RecorderData data);
        RecorderData Deserialize(ReadOnlySpan<byte> bin);
    }
}
