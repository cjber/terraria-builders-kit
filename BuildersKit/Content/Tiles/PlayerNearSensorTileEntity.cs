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

public class PlayerNearSensorTileEntity : ModTileEntity
{
    public byte Preset { get; private set; }

    public bool On { get; private set; }

    private bool initialized;

    public override bool IsTileValidForEntity(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        return tile.HasTile && tile.TileType == ModContent.TileType<PlayerNearSensorTile>();
    }

    public void CyclePreset(bool reverse)
    {
        int next = reverse ? SensorGeometry.PreviousPlayerNearPreset(Preset) : SensorGeometry.NextPlayerNearPreset(Preset);
        Preset = (byte)next;
    }

    public void SetPresetFromServer(byte preset)
    {
        Preset = (byte)SensorGeometry.NormalizePlayerNearPreset(preset);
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
                SetState(false, trip: true);
            }
            return;
        }
        bool state = SensorRuntime.AnyPlayerIn(SensorGeometry.PlayerNearArea(Preset, Position.X, Position.Y));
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
        if (tile.HasTile && tile.TileType == ModContent.TileType<PlayerNearSensorTile>())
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
            SensorRuntime.QueueTrip(Position);
        }
    }

    public override void PostGlobalUpdate()
    {
        SensorRuntime.FlushTrips();
    }

    public override void OnKill()
    {
        if (!On || Main.netMode == NetmodeID.MultiplayerClient)
        {
            return;
        }
        SensorRuntime.QueueTrip(Position);
    }

    public override void SaveData(TagCompound tag)
    {
        if (Preset != 0)
        {
            tag["preset"] = (int)Preset;
        }
        if (initialized)
        {
            tag["on"] = On;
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
        Preset = (byte)SensorGeometry.NormalizePlayerNearPreset(preset);
        initialized = tag.ContainsKey("on");
        On = initialized && tag.GetBool("on");
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Preset);
        writer.Write(On);
    }

    public override void NetReceive(BinaryReader reader)
    {
        Preset = (byte)SensorGeometry.NormalizePlayerNearPreset(reader.ReadByte());
        On = reader.ReadBoolean();
        initialized = true;
    }
}
