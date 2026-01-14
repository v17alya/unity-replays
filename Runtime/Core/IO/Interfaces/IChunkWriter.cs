using System;

namespace Gamenator.Core.Replays.IO
{
    /// <summary>
    /// Creates a single-file ZIP:
    /// <c>recorderData_yyyy-MM-dd_HH-mm-ss-fff.bin → .zip</c>.
    /// </summary>
    public interface IChunkWriter
    {
        /// <param name="binData">Raw tickbuffer bytes (one 30-second slice).</param>
        /// <returns>ZIP bytes ready for upload.</returns>
        byte[] CreateChunk(ReadOnlySpan<byte> binData);
    }
}
