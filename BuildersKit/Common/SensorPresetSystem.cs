using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Tile_Entities;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using BuildersKit.Content.Items;
using BuildersKit.Content.Tiles;

namespace BuildersKit.Common;

public class SensorPresetSystem : ModSystem
{
    private readonly Dictionary<Point16, byte> abovePresets = new Dictionary<Point16, byte>();

    public override void OnModLoad()
    {
        // The resizable Player Above sensor is a vanilla tile, so tModLoader has no ModTile hook for hammering it.
        On_TELogicSensor.GetState += SensorHooks.OnLogicSensorGetState;
        On_TELogicSensor.Kill += SensorHooks.OnLogicSensorKill;
        On_TELogicSensor.Hook_AfterPlacement += SensorHooks.OnLogicSensorPlacement;
        On_Player.ItemCheck_UseMiningTools_ActuallyUseMiningTool += SensorHooks.OnMiningTool;
    }

    public override void OnModUnload()
    {
        On_TELogicSensor.GetState -= SensorHooks.OnLogicSensorGetState;
        On_TELogicSensor.Kill -= SensorHooks.OnLogicSensorKill;
        On_TELogicSensor.Hook_AfterPlacement -= SensorHooks.OnLogicSensorPlacement;
        On_Player.ItemCheck_UseMiningTools_ActuallyUseMiningTool -= SensorHooks.OnMiningTool;
        abovePresets.Clear();
    }

    public override void ClearWorld()
    {
        SensorRuntime.ClearTrips();
        abovePresets.Clear();
    }

    public override void PostWorldLoad()
    {
        PruneStalePresets();
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu)
        {
            return;
        }
        BuildersKitConfig config = BuildersKitConfig.Instance;
        Player player = Main.LocalPlayer;
        if (config == null || !config.EnableSensorResize || !config.ShowAreaPreview || player == null || !player.active || player.HeldItem == null || player.HeldItem.hammer <= 0)
        {
            return;
        }
        // Main.MouseWorld is not converted for world zoom during PostDrawTiles, so use the update-time target instead.
        int tileX = Player.tileTargetX;
        int tileY = Player.tileTargetY;
        if (!TryGetSensorInfo(tileX, tileY, out byte kind, out byte preset))
        {
            return;
        }
        SensorRect area = SensorGeometry.SensorArea(kind, preset, tileX, tileY);
        Color color = kind switch
        {
            SensorGeometry.KindPlayerAbove => new Color(255, 225, 120),
            SensorGeometry.KindCreature => new Color(240, 130, 84),
            _ => new Color(92, 196, 178),
        };
        color.A = 200;
        Vector2 screenCenter = new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
        Vector2 viewCenterWorld = Main.screenPosition + screenCenter;
        Vector2 zoom = Main.GameViewMatrix.Zoom;
        Vector2 topLeft = screenCenter + (new Vector2(area.X, area.Y) - viewCenterWorld) * zoom;
        int left = (int)MathF.Round(topLeft.X);
        int top = (int)MathF.Round(topLeft.Y);
        int width = Math.Max(1, (int)MathF.Round(area.Width * zoom.X));
        int height = Math.Max(1, (int)MathF.Round(area.Height * zoom.Y));
        int thickness = Math.Max(1, (int)MathF.Round(2f * MathF.Min(zoom.X, zoom.Y)));
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        SpriteBatch spriteBatch = Main.spriteBatch;
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer);
        spriteBatch.Draw(pixel, new Rectangle(left, top, width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(left, top + height - thickness, width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(left, top, thickness, height), color);
        spriteBatch.Draw(pixel, new Rectangle(left + width - thickness, top, thickness, height), color);
        spriteBatch.End();
    }

    public static bool IsAboveSensorTile(Tile tile)
    {
        return tile != null && tile.HasTile && tile.TileType == TileID.LogicSensor && tile.TileFrameY / 18 == 2;
    }

    public bool IsAboveSensorAt(int x, int y)
    {
        return WorldGen.InWorld(x, y) && IsAboveSensorTile(Main.tile[x, y]);
    }

    public byte GetAbovePreset(int x, int y)
    {
        return abovePresets.TryGetValue(new Point16(x, y), out byte preset) ? preset : (byte)0;
    }

    public void SetAbovePreset(int x, int y, int preset)
    {
        int normalized = SensorGeometry.NormalizePlayerAbovePreset(preset);
        Point16 key = new Point16(x, y);
        if (normalized == 0)
        {
            abovePresets.Remove(key);
        }
        else
        {
            abovePresets[key] = (byte)normalized;
        }
    }

    public void RemoveAbovePresetLocal(int x, int y)
    {
        abovePresets.Remove(new Point16(x, y));
    }

    public void RemoveAbovePreset(int x, int y)
    {
        if (!abovePresets.Remove(new Point16(x, y)))
        {
            return;
        }
        if (Main.netMode == NetmodeID.Server)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)BuildersKitMod.MessageType.PresetRemoved);
            packet.Write((short)x);
            packet.Write((short)y);
            packet.Send();
        }
    }

    public void PruneStalePresets()
    {
        if (Main.maxTilesX <= 0 || Main.maxTilesY <= 0)
        {
            return;
        }
        List<Point16> stale = new List<Point16>();
        foreach (Point16 key in abovePresets.Keys)
        {
            if (!IsAboveSensorAt(key.X, key.Y))
            {
                stale.Add(key);
            }
        }
        foreach (Point16 key in stale)
        {
            abovePresets.Remove(key);
        }
    }

    public bool TryGetNearEntity(int x, int y, out PlayerNearSensorTileEntity entity)
    {
        if (TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity tileEntity) && tileEntity is PlayerNearSensorTileEntity near)
        {
            entity = near;
            return true;
        }
        entity = null;
        return false;
    }

    public bool TryGetCreatureEntity(int x, int y, out CreatureSensorTileEntity entity)
    {
        if (TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity tileEntity) && tileEntity is CreatureSensorTileEntity creature)
        {
            entity = creature;
            return true;
        }
        entity = null;
        return false;
    }

    public bool TryGetSensorInfo(int x, int y, out byte kind, out byte preset)
    {
        kind = 0;
        preset = 0;
        if (!WorldGen.InWorld(x, y))
        {
            return false;
        }
        Tile tile = Main.tile[x, y];
        if (tile == null || !tile.HasTile)
        {
            return false;
        }
        if (IsAboveSensorTile(tile))
        {
            kind = SensorGeometry.KindPlayerAbove;
            preset = GetAbovePreset(x, y);
            return true;
        }
        if (tile.TileType == ModContent.TileType<PlayerNearSensorTile>() && TryGetNearEntity(x, y, out PlayerNearSensorTileEntity entity))
        {
            kind = SensorGeometry.KindPlayerNear;
            preset = entity.Preset;
            return true;
        }
        if (tile.TileType == ModContent.TileType<CreatureSensorTile>() && TryGetCreatureEntity(x, y, out CreatureSensorTileEntity creature))
        {
            kind = SensorGeometry.KindCreature;
            preset = creature.Preset;
            return true;
        }
        return false;
    }

    public bool IsResizableSensor(int x, int y)
    {
        return TryGetSensorInfo(x, y, out _, out _);
    }

    public bool TryCycleLocal(int x, int y, bool reverse, out byte kind, out byte preset)
    {
        kind = 0;
        preset = 0;
        if (!WorldGen.InWorld(x, y))
        {
            return false;
        }
        Tile tile = Main.tile[x, y];
        if (tile == null || !tile.HasTile)
        {
            return false;
        }
        if (IsAboveSensorTile(tile))
        {
            int current = GetAbovePreset(x, y);
            byte next = (byte)(reverse ? SensorGeometry.PreviousPlayerAbovePreset(current) : SensorGeometry.NextPlayerAbovePreset(current));
            SetAbovePreset(x, y, next);
            kind = SensorGeometry.KindPlayerAbove;
            preset = next;
            return true;
        }
        if (tile.TileType == ModContent.TileType<PlayerNearSensorTile>() && TryGetNearEntity(x, y, out PlayerNearSensorTileEntity entity))
        {
            entity.CyclePreset(reverse);
            kind = SensorGeometry.KindPlayerNear;
            preset = entity.Preset;
            if (Main.netMode == NetmodeID.Server)
            {
                NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, entity.ID);
            }
            return true;
        }
        if (tile.TileType == ModContent.TileType<CreatureSensorTile>() && TryGetCreatureEntity(x, y, out CreatureSensorTileEntity creature))
        {
            creature.CyclePreset(reverse);
            kind = SensorGeometry.KindCreature;
            preset = creature.Preset;
            if (Main.netMode == NetmodeID.Server)
            {
                NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, creature.ID);
            }
            return true;
        }
        return false;
    }

    /// <summary>Cycles the filter of a Creature Logic Sensor on the server or in single player.</summary>
    public bool TryCycleFilterLocal(int x, int y, out CreatureFilter filter)
    {
        filter = CreatureFilter.Hostile;
        if (!WorldGen.InWorld(x, y) || !TryGetCreatureEntity(x, y, out CreatureSensorTileEntity creature))
        {
            return false;
        }
        creature.CycleFilter();
        filter = creature.Filter;
        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, creature.ID);
        }
        return true;
    }

    public void RequestFilterCycle(int x, int y)
    {
        if (!TryGetCreatureEntity(x, y, out CreatureSensorTileEntity creature))
        {
            return;
        }
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)BuildersKitMod.MessageType.CycleCreatureFilter);
            packet.Write((short)x);
            packet.Write((short)y);
            packet.Send();
            ShowFilterMessage(CreatureSensorRules.NextFilter(creature.Filter));
            return;
        }
        if (TryCycleFilterLocal(x, y, out CreatureFilter filter))
        {
            ShowFilterMessage(filter);
        }
    }

    public void HandleFilterCycleRequest(int x, int y)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (Main.netMode != NetmodeID.Server || (config != null && !config.EnableSensorResize))
        {
            return;
        }
        TryCycleFilterLocal(x, y, out _);
    }

    private static void ShowFilterMessage(CreatureFilter filter)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null || !config.EnableSensorResize || !config.ShowAreaMessages)
        {
            return;
        }
        string name = Language.GetTextValue("Mods.BuildersKit.Messages.CreatureFilter" + filter);
        Main.NewText(Language.GetTextValue("Mods.BuildersKit.Messages.CreatureSensorFilter", name), 240, 130, 84);
    }

    public bool RequestCycle(int x, int y, int requester, bool reverse)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableSensorResize)
        {
            return false;
        }
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)BuildersKitMod.MessageType.CycleSensor);
            packet.Write((short)x);
            packet.Write((short)y);
            packet.Write(reverse);
            packet.Send();
            return true;
        }
        if (!TryCycleLocal(x, y, reverse, out byte kind, out byte preset))
        {
            return false;
        }
        if (Main.netMode == NetmodeID.Server)
        {
            BroadcastPresetChanged(kind, x, y, preset, (byte)requester);
        }
        ShowPresetMessage(kind, preset);
        return true;
    }

    public void HandleCycleRequest(int x, int y, int requester, bool reverse)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (Main.netMode != NetmodeID.Server || (config != null && !config.EnableSensorResize))
        {
            return;
        }
        if (!TryCycleLocal(x, y, reverse, out byte kind, out byte preset))
        {
            return;
        }
        BroadcastPresetChanged(kind, x, y, preset, (byte)requester);
    }

    public void ApplyPresetChanged(byte kind, int x, int y, byte preset, byte requester)
    {
        if (kind == SensorGeometry.KindPlayerAbove)
        {
            SetAbovePreset(x, y, preset);
        }
        else if (kind == SensorGeometry.KindCreature)
        {
            if (TryGetCreatureEntity(x, y, out CreatureSensorTileEntity creature))
            {
                creature.SetPresetFromServer(preset);
            }
        }
        else if (TryGetNearEntity(x, y, out PlayerNearSensorTileEntity entity))
        {
            entity.SetPresetFromServer(preset);
        }
        if (Main.netMode == NetmodeID.MultiplayerClient && requester == Main.myPlayer)
        {
            ShowPresetMessage(kind, preset);
        }
    }

    private void BroadcastPresetChanged(byte kind, int x, int y, byte preset, byte requester)
    {
        ModPacket packet = Mod.GetPacket();
        packet.Write((byte)BuildersKitMod.MessageType.PresetChanged);
        packet.Write(kind);
        packet.Write((short)x);
        packet.Write((short)y);
        packet.Write(preset);
        packet.Write(requester);
        packet.Send();
    }

    private static void ShowPresetMessage(byte kind, byte preset)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null || !config.EnableSensorResize || !config.ShowAreaMessages)
        {
            return;
        }
        string key = kind switch
        {
            SensorGeometry.KindPlayerAbove => "Mods.BuildersKit.Messages.PlayerAboveArea",
            SensorGeometry.KindCreature => "Mods.BuildersKit.Messages.CreatureArea",
            _ => "Mods.BuildersKit.Messages.PlayerNearArea",
        };
        Main.NewText(Language.GetTextValue(key, SensorGeometry.SensorLabel(kind, preset)), 255, 225, 120);
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (abovePresets.Count == 0)
        {
            return;
        }
        int[] packed = new int[abovePresets.Count];
        int index = 0;
        foreach (KeyValuePair<Point16, byte> pair in abovePresets)
        {
            packed[index++] = SensorGeometry.PackPreset(pair.Key.X, pair.Key.Y, pair.Value);
        }
        tag["abovePresets"] = packed;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        abovePresets.Clear();
        if (!tag.ContainsKey("abovePresets"))
        {
            return;
        }
        foreach (int packed in tag.GetIntArray("abovePresets"))
        {
            (int x, int y, int preset) = SensorGeometry.UnpackPreset(packed);
            int normalized = SensorGeometry.NormalizePlayerAbovePreset(preset);
            if (normalized != 0)
            {
                abovePresets[new Point16(x, y)] = (byte)normalized;
            }
        }
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write((short)abovePresets.Count);
        foreach (KeyValuePair<Point16, byte> pair in abovePresets)
        {
            writer.Write((short)pair.Key.X);
            writer.Write((short)pair.Key.Y);
            writer.Write(pair.Value);
        }
    }

    public override void NetReceive(BinaryReader reader)
    {
        abovePresets.Clear();
        int count = reader.ReadInt16();
        for (int i = 0; i < count; i++)
        {
            int x = reader.ReadInt16();
            int y = reader.ReadInt16();
            byte preset = reader.ReadByte();
            int normalized = SensorGeometry.NormalizePlayerAbovePreset(preset);
            if (normalized != 0)
            {
                abovePresets[new Point16(x, y)] = (byte)normalized;
            }
        }
    }
}
