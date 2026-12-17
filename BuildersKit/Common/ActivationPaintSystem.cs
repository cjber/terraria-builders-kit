using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace BuildersKit.Common;

/// <summary>
/// Stores which tiles carry Activation Paint, saves the set with the world, syncs it to joining
/// clients, keeps it pruned when painted tiles are removed, and hooks the two TileDrawing
/// GetFinalLight overloads so painted tiles get the opposite inactive light tint.
/// </summary>
public class ActivationPaintSystem : ModSystem
{
    private static ActivationPaintSystem instance = null;
    private readonly PaintMap map = new();
    private int pruneTimer;

    private delegate Color OrigFinalLightColor(Tile tileCache, ushort typeCache, Color tileLight, Color tint);

    private delegate Color HookFinalLightColor(OrigFinalLightColor orig, Tile tileCache, ushort typeCache, Color tileLight, Color tint);

    private delegate void OrigFinalLightVector(Tile tileCache, ushort typeCache, ref Vector3 tileLight, ref Vector3 tint);

    private delegate void HookFinalLightVector(OrigFinalLightVector orig, Tile tileCache, ushort typeCache, ref Vector3 tileLight, ref Vector3 tint);

    public static ActivationPaintSystem Instance => instance;

    public int PaintedCount => map.Count;

    public override void Load()
    {
        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Static;
        MethodInfo colorMethod = typeof(TileDrawing).GetMethod(
            "GetFinalLight",
            Flags,
            null,
            new[] { typeof(Tile), typeof(ushort), typeof(Color), typeof(Color) },
            null);
        MethodInfo vectorMethod = typeof(TileDrawing).GetMethod(
            "GetFinalLight",
            Flags,
            null,
            new[] { typeof(Tile), typeof(ushort), typeof(Vector3).MakeByRefType(), typeof(Vector3).MakeByRefType() },
            null);
        if (colorMethod == null || vectorMethod == null)
            throw new Exception("Activation Paint: TileDrawing.GetFinalLight overloads were not found");
        // tModLoader has no hook for a tile's final light color, and drawing a tile ourselves would lose
        // vanilla lighting, slopes and animation, so hook the two private GetFinalLight overloads.
        MonoModHooks.Add(colorMethod, (HookFinalLightColor)HookColor);
        MonoModHooks.Add(vectorMethod, (HookFinalLightVector)HookVector);
    }

    private static Color HookColor(OrigFinalLightColor orig, Tile tileCache, ushort typeCache, Color tileLight, Color tint)
    {
        Color result = orig(tileCache, typeCache, tileLight, tint);
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableActivationPaint)
            return result;
        if (!TryGetPaintedTile(tileCache, out bool painted) || !painted)
            return result;
        Rgb adjusted = AppearanceTint.Adjust(new Rgb(result.R, result.G, result.B), tileCache.IsActuated, true);
        return new Color(adjusted.R, adjusted.G, adjusted.B, result.A);
    }

    private static void HookVector(OrigFinalLightVector orig, Tile tileCache, ushort typeCache, ref Vector3 tileLight, ref Vector3 tint)
    {
        orig(tileCache, typeCache, ref tileLight, ref tint);
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableActivationPaint)
            return;
        if (!TryGetPaintedTile(tileCache, out bool painted) || !painted)
            return;
        tileLight *= AppearanceTint.LightScale(tileCache.IsActuated, true);
    }

    private static bool TryGetPaintedTile(Tile tileCache, out bool painted)
    {
        painted = false;
        ActivationPaintSystem system = instance;
        if (system == null)
            return false;
        int index = tileCache.GetHashCode();
        int height = Main.tile.Height;
        if (index < 0 || height <= 0)
            return false;
        int x = index / height;
        int y = index % height;
        if (!PaintRules.InWorld(x, y, Main.tile.Width, height))
            return false;
        painted = system.IsPainted(x, y);
        return true;
    }

    public override void OnModLoad()
    {
        instance = this;
    }

    public override void OnModUnload()
    {
        if (instance == this)
            instance = null;
    }

    public override void ClearWorld()
    {
        map.Clear();
        pruneTimer = 0;
    }

    public override void OnWorldUnload()
    {
        map.Clear();
    }

    public bool IsPainted(int x, int y)
    {
        return map.Contains(x, y);
    }

    public void SetPaintedLocal(int x, int y, bool painted)
    {
        if (painted)
            map.Set(x, y);
        else
            map.Remove(x, y);
    }

    public override void SaveWorldData(TagCompound tag)
    {
        int[] pairs = map.ToIntArray();
        if (pairs.Length > 0)
            tag.Set("painted", pairs);
    }

    public override void LoadWorldData(TagCompound tag)
    {
        map.Clear();
        if (tag.TryGet("painted", out int[] pairs))
            map.LoadFromIntArray(pairs);
    }

    public override void NetSend(BinaryWriter writer)
    {
        int[] pairs = map.ToIntArray();
        writer.Write(pairs.Length / 2);
        foreach (int value in pairs)
            writer.Write(value);
    }

    public override void NetReceive(BinaryReader reader)
    {
        map.Clear();
        int count = reader.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            int x = reader.ReadInt32();
            int y = reader.ReadInt32();
            map.Set(x, y);
        }
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        if (++pruneTimer < 15)
            return;
        pruneTimer = 0;
        var removed = map.Prune((x, y) =>
            PaintRules.InWorld(x, y, Main.maxTilesX, Main.maxTilesY) && Main.tile[x, y].HasTile);
        if (Main.netMode == NetmodeID.Server)
        {
            foreach ((int x, int y) in removed)
                BuildersKitMod.SendPaintUpdate(x, y, false);
        }
    }
}
