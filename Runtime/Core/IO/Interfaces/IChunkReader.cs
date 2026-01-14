using System;
using System.Collections.Generic;

namespace Gamenator.Core.Replays.IO
{
    /// <summary>
    /// Deserialises an outer ZIP produced by <see cref="IChunkWriter"/>.
    /// </summary>
    public interface IChunkReader
    {
        /// <summary>
        /// Extracts every inner ZIP and its single <c>.bin</c> file.
        /// </summary>
        /// <param name="outerZip">A span that contains exactly one outer ZIP.</param>
        /// <returns>
        /// Dictionary <c>playerId → .bin bytes</c>. Empty if the archive is
        /// malformed or empty.
        /// </returns>
        Dictionary<string, byte[]> ReadChunk(ReadOnlySpan<byte> outerZip);
    }
}
