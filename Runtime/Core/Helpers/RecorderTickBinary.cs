using System.IO;
using Gamenator.Core.Replays.Data;
using Gamenator.Core.ReplaysEvents;
using UnityEngine;

namespace Gamenator.Core.Replays.IO
{
    /// <summary>Low-level (de)serialiser for <see cref="RecorderTickData"/>.</summary>
    internal static class RecorderTickBinary
    {
        private const byte TYPE_NONE = 0;
        private const byte TYPE_CHGAME = 1;
        private const byte TYPE_INTERACTION = 2;
        private const byte TYPE_INTERACTION_FINISH = 3;
        private const byte TYPE_RESTART = 4;
        private const byte TYPE_INTERACTION_PORTAL = 5;
        private const byte TYPE_FLY_MODE = 6;
        private const byte TYPE_BUFF_RECEVIED = 7;
        private const byte TYPE_EFFECT_RECEVIED = 8;
        private const byte TYPE_XSOLLA_KEY_SPAWNED = 9;
        private const byte TYPE_XSOLLA_KEY_PICKUP = 10;
        private const byte TYPE_DONATE_SPAWNED = 11;
        private const byte TYPE_DONATE_PICKUP = 12;
        private const byte TYPE_SPECIAL_ITEM_SPAWNED = 13;
        private const byte TYPE_SPECIAL_ITEM_PICKUP = 14;
        private const byte TYPE_NICKNAME_CHANGED = 15;
        private const byte TYPE_BUFFS_CLEARED = 16;
        private const byte TYPE_EFFECTS_CLEARED = 17;

        public static void Write(this RecorderTickData src, BinaryWriter bw)
        {
            // six legacy fields (24 bytes) – DO NOT CHANGE ORDER
            bw.Write(src.P.x); bw.Write(src.P.y); bw.Write(src.P.z);
            bw.Write(src.R.y);
            bw.Write(src.timestamp);

            // flag + payload
            bool hasPayload = src.ReplayEvent != null;
            bw.Write(hasPayload);
            if (!hasPayload) return;


            switch (src.ReplayEvent)
            {
                case ChangeGameEvent cge:
                    bw.Write(TYPE_CHGAME);
                    bw.Write(cge.NextGameId);
                    break;
                case RestartGameEvent cge:
                    bw.Write(TYPE_RESTART);
                    bw.Write(cge.Global);
                    break;
                case FinishGameEvent cge:
                    bw.Write(TYPE_INTERACTION_FINISH);
                    bw.Write(cge.InteractionObjectType);
                    bw.Write(cge.Duration);
                    bw.Write(cge.Progress);
                    break;
                case PortalGameEvent cge:
                    bw.Write(TYPE_INTERACTION_PORTAL);
                    bw.Write(cge.InteractionObjectType);
                    bw.Write(cge.Duration);
                    bw.Write(cge.StartPortalIndex);
                    bw.Write(cge.EndPortalIndex);
                    break;
                case InteractionGameEvent cge:
                    bw.Write(TYPE_INTERACTION);
                    bw.Write(cge.InteractionObjectType);
                    bw.Write(cge.Duration);
                    break;
                case FlyModeGameEvent cge:
                    bw.Write(TYPE_FLY_MODE);
                    bw.Write(cge.Enabled);
                    break;
                case BuffReceiviedEvent cge:
                    bw.Write(TYPE_BUFF_RECEVIED);
                    bw.Write(cge.Id);
                    bw.Write(cge.Sender);
                    bw.Write(cge.Duration);
                    break;
                case EffectReceiviedEvent cge:
                    bw.Write(TYPE_EFFECT_RECEVIED);
                    bw.Write(cge.Id);
                    bw.Write(cge.Sender);
                    bw.Write(cge.Duration);
                    break;
                case XsollaKeySpawnGameEvent cge:
                    bw.Write(TYPE_XSOLLA_KEY_SPAWNED);
                    bw.Write(cge.Id);
                    bw.Write(cge.ModelType);
                    bw.Write(cge.XsollaKeyType);
                    bw.Write(cge.Position.x); bw.Write(cge.Position.y); bw.Write(cge.Position.z);
                    break;
                case XsollaKeyPickUpGameEvent cge:
                    bw.Write(TYPE_XSOLLA_KEY_PICKUP);
                    bw.Write(cge.Id);
                    break;
                case DonateSpawnGameEvent cge:
                    bw.Write(TYPE_DONATE_SPAWNED);
                    bw.Write(cge.Id);
                    bw.Write(cge.Quantity);
                    bw.Write(cge.Sender);
                    bw.Write(cge.Position.x); bw.Write(cge.Position.y); bw.Write(cge.Position.z);
                    break;
                case DonatePickUpGameEvent cge:
                    bw.Write(TYPE_DONATE_PICKUP);
                    bw.Write(cge.Id);
                    break;
                case SpecialItemSpawnGameEvent cge:
                    bw.Write(TYPE_SPECIAL_ITEM_SPAWNED);
                    bw.Write(cge.Id);
                    bw.Write(cge.ItemClass);
                    bw.Write(cge.ItemType);
                    bw.Write(cge.Position.x); bw.Write(cge.Position.y); bw.Write(cge.Position.z);
                    break;
                case SpecialItemPickUpGameEvent cge:
                    bw.Write(TYPE_SPECIAL_ITEM_PICKUP);
                    bw.Write(cge.Id);
                    bw.Write(cge.ItemClass);
                    bw.Write(cge.ItemType);
                    break;
                case NicknameChangedEvent cge:
                    bw.Write(TYPE_NICKNAME_CHANGED);
                    bw.Write(cge.NewNickname);
                    break;
                case BuffsClearedEvent cge:
                    bw.Write(TYPE_BUFFS_CLEARED);
                    bw.Write(cge.Sender);
                    break;
                case EffectsClearedEvent cge:
                    bw.Write(TYPE_EFFECTS_CLEARED);
                    bw.Write(cge.Sender);
                    break;
                default:
                    Debug.LogWarning($"[Replay] Unknown event {src.ReplayEvent!.GetType().Name} skipped.");
                    bw.Write(TYPE_NONE);
                    break;
            }
        }

        public static RecorderTickData Read(BinaryReader br)
        {
            var t = new RecorderTickData
            {
                P = new(new UnityEngine.Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle())),
                R = new(br.ReadSingle()),
                timestamp = br.ReadSingle(),
            };

            if (!br.ReadBoolean()) return t;

            switch (br.ReadByte())
            {
                case TYPE_CHGAME: t.ReplayEvent = new ChangeGameEvent(br.ReadString()); break;
                case TYPE_BUFF_RECEVIED: t.ReplayEvent = new BuffReceiviedEvent(br.ReadUInt16(), br.ReadUInt32(), br.ReadSingle()); break;
                case TYPE_EFFECT_RECEVIED: t.ReplayEvent = new EffectReceiviedEvent(br.ReadUInt16(), br.ReadUInt32(), br.ReadSingle()); break;
                case TYPE_RESTART: t.ReplayEvent = new RestartGameEvent(br.ReadBoolean()); break;
                case TYPE_INTERACTION: t.ReplayEvent = new InteractionGameEvent(br.ReadInt32(), br.ReadSingle()); break;
                case TYPE_INTERACTION_FINISH: t.ReplayEvent = new FinishGameEvent(br.ReadInt32(), br.ReadSingle(), br.ReadSingle()); break;
                case TYPE_INTERACTION_PORTAL: t.ReplayEvent = new PortalGameEvent(br.ReadInt32(), br.ReadSingle(), br.ReadInt32(), br.ReadInt32()); break;
                case TYPE_FLY_MODE: t.ReplayEvent = new FlyModeGameEvent(br.ReadBoolean()); break;
                case TYPE_XSOLLA_KEY_SPAWNED: t.ReplayEvent = new XsollaKeySpawnGameEvent(br.ReadString(), br.ReadByte(), br.ReadInt32(), new(new UnityEngine.Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()))); break;
                case TYPE_XSOLLA_KEY_PICKUP: t.ReplayEvent = new XsollaKeyPickUpGameEvent(br.ReadString()); break;
                case TYPE_DONATE_SPAWNED: t.ReplayEvent = new DonateSpawnGameEvent(br.ReadString(), br.ReadInt32(), br.ReadUInt32(), new(new UnityEngine.Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()))); break;
                case TYPE_DONATE_PICKUP: t.ReplayEvent = new DonatePickUpGameEvent(br.ReadString()); break;
                case TYPE_SPECIAL_ITEM_SPAWNED: t.ReplayEvent = new SpecialItemSpawnGameEvent(br.ReadInt32(), br.ReadInt32(), br.ReadInt32(), new(new UnityEngine.Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()))); break;
                case TYPE_SPECIAL_ITEM_PICKUP: t.ReplayEvent = new SpecialItemPickUpGameEvent(br.ReadInt32(), br.ReadInt32(), br.ReadInt32()); break;
                case TYPE_NICKNAME_CHANGED: t.ReplayEvent = new NicknameChangedEvent(br.ReadString()); break;
                case TYPE_BUFFS_CLEARED: t.ReplayEvent = new BuffsClearedEvent(br.ReadUInt32()); break;
                case TYPE_EFFECTS_CLEARED: t.ReplayEvent = new EffectsClearedEvent(br.ReadUInt32()); break;
                default: break;   // unknown payload ignored
            }
            return t;
        }

        // // ───────────── helpers ───────────── //
        // private static void WriteString(BinaryWriter bw, string value)
        // {
        //     bw.Write(value.Length);
        //     bw.Write(Encoding.UTF8.GetBytes(value));
        // }

        // private static string ReadString(BinaryReader br)
        // {
        //     int len = br.ReadInt32();
        //     return Encoding.UTF8.GetString(br.ReadBytes(len));
        // }
    }
}
