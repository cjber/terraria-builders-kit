using System.Collections.Generic;
using System.IO;
using BuildersKit.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit;

public sealed class BuildersKitMod : Mod
{
    public enum MessageType : byte
    {
        ActivationPaintRequest = 0,
        ActivationPaintUpdate = 1,
        CycleSensor = 2,
        PresetChanged = 3,
        PresetRemoved = 4,
        NaturalStrike = 5,
        GhostCastRequest = 6,
        GhostStateDelta = 7,
        GhostStateRemoved = 8,
        GhostConvertedRequest = 9,
        GhostStateUpdated = 10,
        GhostRestoreRequest = 11,
        CycleCreatureFilter = 12,
    }

    public static BuildersKitMod Instance { get; private set; } = null!;

    public override void Load()
    {
        Instance = this;
    }

    public override void Unload()
    {
        Instance = null!;
    }

    public static void SendPaintRequest(int x, int y, bool painted)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.ActivationPaintRequest);
        packet.Write(x);
        packet.Write(y);
        packet.Write(painted);
        packet.Send();
    }

    public static void SendPaintUpdate(int x, int y, bool painted, int ignoreClient = -1)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.ActivationPaintUpdate);
        packet.Write(x);
        packet.Write(y);
        packet.Write(painted);
        packet.Send(ignoreClient: ignoreClient);
    }

    public static void RequestGhostCast(int x, int y)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.GhostCastRequest);
        packet.Write(x);
        packet.Write(y);
        packet.Send();
    }

    public static void RequestGhostRestore(int x, int y)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.GhostRestoreRequest);
        packet.Write(x);
        packet.Write(y);
        packet.Send();
    }

    public static void SendGhostConverted(GhostTileData data)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.GhostConvertedRequest);
        GhostCodec.Write(packet, data);
        packet.Send();
    }

    public static void BroadcastGhostDelta(IReadOnlyList<GhostTileData> entries)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.GhostStateDelta);
        packet.Write(entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            GhostCodec.Write(packet, entries[i]);
        }
        packet.Send(-1, -1);
    }

    public static void BroadcastGhostRemoved(IReadOnlyList<GhostTileData> entries)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.GhostStateRemoved);
        packet.Write(entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            packet.Write(entries[i].X);
            packet.Write(entries[i].Y);
        }
        packet.Send(-1, -1);
    }

    public static void BroadcastGhostUpdated(IReadOnlyList<GhostTileData> entries, int ignoreClient = -1)
    {
        ModPacket packet = Instance.GetPacket();
        packet.Write((byte)MessageType.GhostStateUpdated);
        packet.Write(entries.Count);
        for (int i = 0; i < entries.Count; i++)
        {
            GhostCodec.Write(packet, entries[i]);
        }
        packet.Send(-1, ignoreClient);
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        MessageType message = (MessageType)reader.ReadByte();
        switch (message)
        {
            case MessageType.ActivationPaintRequest when Main.netMode == NetmodeID.Server:
                HandlePaintRequest(reader, whoAmI);
                break;
            case MessageType.ActivationPaintUpdate when Main.netMode == NetmodeID.MultiplayerClient:
                HandlePaintUpdate(reader);
                break;
            case MessageType.CycleSensor when Main.netMode == NetmodeID.Server:
                {
                    short x = reader.ReadInt16();
                    short y = reader.ReadInt16();
                    bool reverse = reader.ReadBoolean();
                    ModContent.GetInstance<SensorPresetSystem>().HandleCycleRequest(x, y, whoAmI, reverse);
                    break;
                }
            case MessageType.CycleCreatureFilter when Main.netMode == NetmodeID.Server:
                {
                    short x = reader.ReadInt16();
                    short y = reader.ReadInt16();
                    ModContent.GetInstance<SensorPresetSystem>().HandleFilterCycleRequest(x, y);
                    break;
                }
            case MessageType.PresetChanged when Main.netMode == NetmodeID.MultiplayerClient:
                {
                    byte kind = reader.ReadByte();
                    short x = reader.ReadInt16();
                    short y = reader.ReadInt16();
                    byte preset = reader.ReadByte();
                    byte requester = reader.ReadByte();
                    ModContent.GetInstance<SensorPresetSystem>().ApplyPresetChanged(kind, x, y, preset, requester);
                    break;
                }
            case MessageType.PresetRemoved when Main.netMode == NetmodeID.MultiplayerClient:
                {
                    short x = reader.ReadInt16();
                    short y = reader.ReadInt16();
                    ModContent.GetInstance<SensorPresetSystem>().RemoveAbovePresetLocal(x, y);
                    break;
                }
            case MessageType.NaturalStrike:
                LightningRodSystem.HandleNaturalStrike(reader, whoAmI);
                break;
            case MessageType.GhostCastRequest when Main.netMode == NetmodeID.Server:
                {
                    int x = reader.ReadInt32();
                    int y = reader.ReadInt32();
                    GhostBlockSystem.Instance?.ServerHandleCast(whoAmI, x, y);
                    break;
                }
            case MessageType.GhostStateDelta when Main.netMode == NetmodeID.MultiplayerClient:
                GhostBlockSystem.Instance?.ReceiveDelta(reader);
                break;
            case MessageType.GhostStateRemoved when Main.netMode == NetmodeID.MultiplayerClient:
                GhostBlockSystem.Instance?.ReceiveRemoved(reader);
                break;
            case MessageType.GhostConvertedRequest when Main.netMode == NetmodeID.Server:
                GhostBlockSystem.Instance?.ServerHandleConverted(reader, whoAmI);
                break;
            case MessageType.GhostStateUpdated when Main.netMode == NetmodeID.MultiplayerClient:
                GhostBlockSystem.Instance?.ReceiveUpdated(reader);
                break;
            case MessageType.GhostRestoreRequest when Main.netMode == NetmodeID.Server:
                {
                    int x = reader.ReadInt32();
                    int y = reader.ReadInt32();
                    GhostBlockSystem.Instance?.ServerHandleRestore(whoAmI, x, y);
                    break;
                }
        }
    }

    private static void HandlePaintRequest(BinaryReader reader, int whoAmI)
    {
        int x = reader.ReadInt32();
        int y = reader.ReadInt32();
        bool painted = reader.ReadBoolean();
        ActivationPaintSystem system = ActivationPaintSystem.Instance;
        if (system == null)
        {
            return;
        }
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableActivationPaint)
        {
            return;
        }
        if (!PaintRules.InWorld(x, y, Main.maxTilesX, Main.maxTilesY))
        {
            return;
        }
        if (painted && !Main.tile[x, y].HasTile)
        {
            return;
        }
        system.SetPaintedLocal(x, y, painted);
        SendPaintUpdate(x, y, painted, ignoreClient: whoAmI);
    }

    private static void HandlePaintUpdate(BinaryReader reader)
    {
        int x = reader.ReadInt32();
        int y = reader.ReadInt32();
        bool painted = reader.ReadBoolean();
        ActivationPaintSystem system = ActivationPaintSystem.Instance;
        if (system == null)
        {
            return;
        }
        if (!PaintRules.InWorld(x, y, Main.maxTilesX, Main.maxTilesY))
        {
            return;
        }
        system.SetPaintedLocal(x, y, painted);
    }
}
