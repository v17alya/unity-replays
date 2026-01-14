using System;
using System.IO;
using System.IO.Compression;

namespace Gamenator.Core.Replays.IO
{
    public sealed class ZipChunkWriter : IChunkWriter
    {
        public byte[] CreateChunk(ReadOnlySpan<byte> binData)
        {
            string ts = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff");
            string binName = $"recorderData_{ts}.bin";
            using var msZip = new MemoryStream();

            using (var zip = new ZipArchive(msZip, ZipArchiveMode.Create, leaveOpen: true))
            {
                ZipArchiveEntry entry = zip.CreateEntry(binName, CompressionLevel.Optimal);
                using Stream entryStream = entry.Open();
                entryStream.Write(binData);
            }
            return msZip.ToArray();
        }
    }
}
