using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using BuildersKit.Common;

namespace BuildersKit.Content.Tiles;

public class CreatureSensorTileEntity : ModTileEntity
{
    public byte Preset { get; private set; }

    public CreatureFilter Filter { get; private set; }

    public bool On { get; private set; }

    private bool initialized;
    private bool pendingTrip;

    public override bool IsTileValidForEntity(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        return tile.HasTile && tile.TileType == ModContent.TileType<CreatureSensorTile>();
    }

    public void CyclePreset(bool reverse)
    {
        Preset = (byte)CreatureSensorRules.NextSize(Preset, reverse);
    }

    public void CycleFilter()
    {
        Filter = CreatureSensorRules.NextFilter(Filter);
    }

    public void SetPresetFromServer(byte preset)
    {
        Preset = (byte)CreatureSensorRules.NormalizeSize(preset);
    }

    public override void Update()
    {
        if (!IsTileValidForEntity(Position.X, Position.Y))
        {
            return;
        }
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableSensorResize)
        {
            if (On)
            {
                SetState(false, trip: false);
            }
            return;
        }
        bool state = SensorRuntime.AnyCreatureIn(CreatureSensorRules.Area(Preset, Position.X, Position.Y), Filter);
        if (!initialized)
        {
            initialized = true;
            SetState(state, trip: false);
        }
        else if (state != On)
        {
            SetState(state, trip: true);
        }
    }

    private void SetState(bool state, bool trip)
    {
        On = state;
        Tile tile = Main.tile[Position.X, Position.Y];
        if (tile.HasTile && tile.TileType == ModContent.TileType<CreatureSensorTile>())
        {
            short newFrameX = (short)(state ? 18 : 0);
            if (tile.TileFrameX != newFrameX)
            {
                tile.TileFrameX = newFrameX;
                if (Main.netMode == NetmodeID.Server)
                {
                    NetMessage.SendTileSquare(-1, Position.X, Position.Y);
                }
            }
        }
        if (trip && Main.netMode != NetmodeID.MultiplayerClient)
        {
            pendingTrip = true;
        }
    }

    public override void PostGlobalUpdate()
    {
        if (!pendingTrip)
        {
            return;
        }
        pendingTrip = false;
        if (!IsTileValidForEntity(Position.X, Position.Y))
        {
            return;
        }
        Wiring.blockPlayerTeleportationForOneIteration = true;
        Wiring.HitSwitch(Position.X, Position.Y);
        Wiring.blockPlayerTeleportationForOneIteration = false;
        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.HitSwitch, -1, -1, null, Position.X, Position.Y);
        }
    }

    public override void OnKill()
    {
        if (!On || Main.netMode == NetmodeID.MultiplayerClient)
        {
            return;
        }
        Wiring.blockPlayerTeleportationForOneIteration = true;
        Wiring.HitSwitch(Position.X, Position.Y);
        Wiring.blockPlayerTeleportationForOneIteration = false;
        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.HitSwitch, -1, -1, null, Position.X, Position.Y);
        }
    }

    public override void SaveData(TagCompound tag)
    {
        if (Preset != 0)
        {
            tag["preset"] = (int)Preset;
        }
        if (Filter != CreatureFilter.Hostile)
        {
            tag["filter"] = (int)Filter;
        }
    }

    public override void LoadData(TagCompound tag)
    {
        int preset = 0;
        if (tag.ContainsKey("preset"))
        {
            object raw = tag["preset"];
            if (raw != null)
            {
                preset = Convert.ToInt32(raw);
            }
        }
        Preset = (byte)CreatureSensorRules.NormalizeSize(preset);
        Filter = tag.ContainsKey("filter") ? CreatureSensorRules.NormalizeFilter(Convert.ToInt32(tag["filter"])) : CreatureFilter.Hostile;
        initialized = false;
        pendingTrip = false;
        On = false;
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Preset);
        writer.Write((byte)Filter);
        writer.Write(On);
    }

    public override void NetReceive(BinaryReader reader)
    {
        Preset = (byte)CreatureSensorRules.NormalizeSize(reader.ReadByte());
        Filter = CreatureSensorRules.NormalizeFilter(reader.ReadByte());
        On = reader.ReadBoolean();
        initialized = true;
        pendingTrip = false;
    }
}
