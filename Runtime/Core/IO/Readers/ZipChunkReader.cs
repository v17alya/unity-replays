using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Gamenator.Core.Replays.IO
{
    /// <inheritdoc/>
    public sealed class ZipChunkReader : IChunkReader
    {
        /// <inheritdoc/>
        public Dictionary<string, byte[]> ReadChunk(ReadOnlySpan<byte> outerZip)
        {
            var map = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            if (outerZip.Length == 0) return map;

            using var msOuter = new MemoryStream(outerZip.ToArray(), writable: false);
            using var arcOuter = new ZipArchive(msOuter, ZipArchiveMode.Read);

            foreach (ZipArchiveEntry innerZip in arcOuter.Entries.Where(entry => entry.FullName.EndsWith(".zip")))
            // foreach (ZipArchiveEntry innerZip in arcOuter.Entries.Where(entry => entry.FullName.EndsWith(".bin")))
            // foreach (ZipArchiveEntry innerZip in arcOuter.Entries)
            {
                // // Expect "REPLAY-<replayId>_0030.zip"
                // if (!innerZip.Name.StartsWith("REPLAY-", StringComparison.OrdinalIgnoreCase))
                //     continue;

                string replayId = ParseReplayId(innerZip.Name);
                if (string.IsNullOrEmpty(replayId)) continue;

                using var msInner = new MemoryStream();
                innerZip.Open().CopyTo(msInner);
                msInner.Position = 0;

                using var arcInner = new ZipArchive(msInner, ZipArchiveMode.Read);
                if (arcInner.Entries.Count == 0) continue;

                using var binStream = arcInner.Entries[0].Open();
                using var binMs = new MemoryStream();
                binStream.CopyTo(binMs);

                map[replayId] = binMs.ToArray();
            }
            return map;
        }

        /// <summary>Extracts <c>replayId</c> from “REPLAY-&lt;id&gt;_0030.zip”.</summary>
        private static string ParseReplayId(string fname)
        {
            string[] parts = fname.Split('_');
            return parts.Length > 0 ? parts[0] : "UNKNOWN_REPLAY_ID";
            // // remove "REPLAY-" prefix
            // string rest = fname.Substring("REPLAY-".Length);
            // int underscore = rest.LastIndexOf('_');
            // return underscore > 0 ? rest[..underscore] : string.Empty;
        }
    }
}
