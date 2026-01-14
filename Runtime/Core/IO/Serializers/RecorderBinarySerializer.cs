using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Gamenator.Core.Replays.Data;

namespace Gamenator.Core.Replays.IO
{
    public sealed class RecorderBinarySerializer : IRecorderBinarySerializer
    {
        public byte[] Serialize(RecorderData data)
        {
            using MemoryStream ms = new();
            using BinaryWriter bw = new(ms, Encoding.UTF8);

            WriteString(bw, data.metaData.GameId);
            WriteString(bw, data.metaData.Username);
            WriteString(bw, data.metaData.SkinId);
            bw.Write(data.metaData.PlayerModelType);
            bw.Write(data.metaData.IsFinished);
            bw.Write(data.metaData.IsStreamer);
            bw.Write(data.metaData.TickRate);
            bw.Write(data.metaData.UID);

            bw.Write(data.recorderTickDatas.Count);
            foreach (var t in data.recorderTickDatas)
                t.Write(bw);

            return ms.ToArray();
        }

        public RecorderData Deserialize(ReadOnlySpan<byte> bin)
        {
            try
            {
                using MemoryStream ms = new(bin.ToArray(), writable: false);
                using BinaryReader br = new(ms, Encoding.UTF8);

                var meta = new RecorderMetaData(

                    gameId: ReadString(br),
                    username: ReadString(br),
                    skinId: ReadString(br),
                    playerModelType: br.ReadByte(),
                    isFinished: br.ReadBoolean(),
                    isStreamer: br.ReadBoolean(),
                    tickrate: br.ReadInt32(),
                    uid: br.ReadUInt32()
                );

                int count = br.ReadInt32();
                var ticks = new List<RecorderTickData>(count);
                for (int i = 0; i < count; i++) ticks.Add(RecorderTickBinary.Read(br));

                return new RecorderData(meta) { recorderTickDatas = ticks };
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"Deserialize failed: {ex.Message}");
                return null;            // gracefully skip corrupt chunk
            }
        }

        // ───────────── helpers ───────────── //
        private static void WriteString(BinaryWriter bw, string value)
        {
            bw.Write(value.Length);
            bw.Write(Encoding.UTF8.GetBytes(value));
        }

        private static string ReadString(BinaryReader br)
        {
            int len = br.ReadInt32();
            return Encoding.UTF8.GetString(br.ReadBytes(len));
        }
    }
}
