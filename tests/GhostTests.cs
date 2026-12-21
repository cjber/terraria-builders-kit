using BuildersKit.Common;
using static Tests.TestRunner;

namespace Tests;

internal static class GhostTests
{
    public static void Run()
    {
        GhostTileData MakeState(int x = 10, int y = 20, ushort type = 1, short fx = 18, short fy = 36, byte block = 0, byte paint = 0, bool full = false, bool invisible = false, long expires = 1000)
        {
            return new GhostTileData
            {
                X = x,
                Y = y,
                OriginalType = type,
                FrameX = fx,
                FrameY = fy,
                BlockType = block,
                Paint = paint,
                FullBright = full,
                Invisible = invisible,
                ExpiresAtTick = expires
            };
        }

        // Duration, radius, range and transparency constants
        Check("duration is 3 minutes at 60 ticks per second", GhostLogic.DurationTicks == 3 * 60 * 60);
        Check("radius is 6 tiles", GhostLogic.RadiusTiles == 6);
        Check("max reach is 30 tiles", GhostLogic.MaxRangeTiles == 30);
        Check("ghost alpha is semi-transparent", GhostLogic.GhostAlpha > 0.2f && GhostLogic.GhostAlpha < 0.8f);

        // Which tiles can turn into ghosts
        Check("solid dirt/stone block is ghostable", GhostLogic.IsGhostable(true, true, false, false, false));
        Check("air is not ghostable", !GhostLogic.IsGhostable(false, true, false, false, false));
        Check("non-solid tile is not ghostable", !GhostLogic.IsGhostable(true, false, false, false, false));
        Check("solid-top platform is not ghostable", !GhostLogic.IsGhostable(true, true, true, false, false));
        Check("frame-important furniture is not ghostable", !GhostLogic.IsGhostable(true, true, false, true, false));
        Check("actuated block is not ghostable", !GhostLogic.IsGhostable(true, true, false, false, true));

        // Area of effect
        var zero = GhostLogic.TilesInCircle(50, 60, 0).ToList();
        Check("radius 0 contains only the center", zero.Count == 1 && zero[0] == (50, 60));
        var one = GhostLogic.TilesInCircle(50, 60, 1).ToList();
        Check("radius 1 contains 5 tiles (no diagonal corners)", one.Count == 5);
        Check("radius 1 excludes diagonal corner", !one.Contains((51, 61)));
        Check("radius 2 contains 13 tiles", GhostLogic.TilesInCircle(0, 0, 2).Count() == 13);
        var six = GhostLogic.TilesInCircle(100, 200, 6).ToList();
        Check("radius 6 contains 113 tiles", six.Count == 113);
        Check("every circle tile is within radius", six.All(p => GhostLogic.InRange(p.X - 100, p.Y - 200, 6)));
        Check("circle includes the horizontal edge and excludes the diagonal corner", six.Contains((106, 200)) && !six.Contains((106, 206)));
        Check("circle is symmetric around its center", six.All(p => six.Contains((200 - p.X, 400 - p.Y))));

        // Cursor clamping to the wand reach
        Check("target inside reach is unchanged", GhostLogic.ClampTarget(100, 100, 110, 105, 30) == (110, 105));
        Check("target exactly at reach is unchanged", GhostLogic.ClampTarget(100, 100, 130, 100, 30) == (130, 100));
        Check("horizontal target beyond reach clamps to max range", GhostLogic.ClampTarget(100, 100, 200, 100, 30) == (130, 100));
        Check("vertical target beyond reach clamps to max range", GhostLogic.ClampTarget(100, 100, 100, 400, 30) == (100, 130));
        for (int angle = 0; angle < 16; angle++)
        {
            double a = Math.PI * 2 * angle / 16;
            int tx = 100 + (int)Math.Round(Math.Cos(a) * 80);
            int ty = 100 + (int)Math.Round(Math.Sin(a) * 80);
            var (cx, cy) = GhostLogic.ClampTarget(100, 100, tx, ty, 30);
            int dx = cx - 100;
            int dy = cy - 100;
            Check($"clamped target angle {angle} stays within range", dx * dx + dy * dy <= 30 * 30);
            Check($"clamped target angle {angle} keeps direction", dx * (tx - 100) >= 0 && dy * (ty - 100) >= 0);
        }
        Check("target at origin is unchanged", GhostLogic.ClampTarget(10, 20, 10, 20, 30) == (10, 20));

        // Settings from config
        GhostSettings defaults = GhostSettings.Default;
        Check("default settings match the documented constants", defaults.DurationSeconds == GhostLogic.DurationSeconds && defaults.RadiusTiles == GhostLogic.RadiusTiles && defaults.MaxRangeTiles == GhostLogic.MaxRangeTiles);
        Check("default settings use the 3 minute duration", defaults.DurationTicks == GhostLogic.DurationTicks);
        GhostSettings clampedLow = GhostSettings.Normalize(-5, -1, 1);
        Check("settings clamp low values to their minimums", clampedLow.DurationSeconds == GhostLogic.MinDurationSeconds && clampedLow.RadiusTiles == GhostLogic.MinRadiusTiles && clampedLow.MaxRangeTiles == GhostLogic.MinMaxRangeTiles);
        GhostSettings clampedHigh = GhostSettings.Normalize(99999, 99, 999);
        Check("settings clamp high values to their maximums", clampedHigh.DurationSeconds == GhostLogic.MaxDurationSeconds && clampedHigh.RadiusTiles == GhostLogic.MaxRadiusTiles && clampedHigh.MaxRangeTiles == GhostLogic.MaxMaxRangeTiles);
        GhostSettings custom = GhostSettings.Normalize(240, 8, 45);
        Check("settings keep values inside the allowed range", custom.DurationSeconds == 240 && custom.DurationTicks == 240 * 60 && custom.RadiusTiles == 8 && custom.MaxRangeTiles == 45);

        // Timers
        Check("timer is not expired before deadline", !GhostLogic.IsExpired(1000, 999));
        Check("timer is expired at deadline", GhostLogic.IsExpired(1000, 1000));
        Check("timer is expired after deadline", GhostLogic.IsExpired(1000, 1001));
        Check("recast refreshes a changed expiry", GhostLogic.ShouldRefreshExpiry(1000, 1200));
        Check("recast with the same expiry makes no change", !GhostLogic.ShouldRefreshExpiry(1200, 1200));
        Check("clock formats zero seconds", GhostLogic.FormatClock(0) == "0:00");
        Check("clock formats single digit seconds", GhostLogic.FormatClock(5) == "0:05");
        Check("clock formats minutes and seconds", GhostLogic.FormatClock(180) == "3:00" && GhostLogic.FormatClock(61) == "1:01");
        Check("clock treats negative seconds as zero", GhostLogic.FormatClock(-4) == "0:00");
        Check("full duration shows 180 seconds remaining", GhostLogic.RemainingSeconds(GhostLogic.DurationTicks, 0) == 180);
        Check("one tick remaining rounds up to 1 second", GhostLogic.RemainingSeconds(1, 0) == 1);
        Check("61 ticks remaining shows 2 seconds", GhostLogic.RemainingSeconds(61, 0) == 2);
        Check("expired timer shows 0 seconds", GhostLogic.RemainingSeconds(100, 100) == 0);
        Check("overdue timer shows 0 seconds", GhostLogic.RemainingSeconds(100, 150) == 0);

        // Restore decisions on expiry
        Check("live ghost is left alone", GhostLogic.DecideRestore(true, 5, 5, 1000, 999) == RestoreAction.None);
        Check("expired ghost tile restores original block", GhostLogic.DecideRestore(true, 5, 5, 1000, 1000) == RestoreAction.Restore);
        Check("expired ghost inside a player waits instead of trapping them", GhostLogic.DecideRestore(true, 5, 5, 1000, 1000, occupied: true) == RestoreAction.Wait);
        Check("expired slot cleared by player is discarded without refilling", GhostLogic.DecideRestore(false, 0, 5, 1000, 1001) == RestoreAction.Discard);
        Check("expired slot replaced by another tile is discarded", GhostLogic.DecideRestore(true, 1, 5, 1000, 1001) == RestoreAction.Discard);
        Check("occupied replaced slot is still discarded", GhostLogic.DecideRestore(true, 1, 5, 1000, 1001, occupied: true) == RestoreAction.Discard);

        // Discarded ghost count on expiry
        Check("discarded count is zero when every expired ghost restores", GhostLogic.DiscardedCount(3, 3) == 0);
        Check("discarded count equals removed when every expired ghost is discarded", GhostLogic.DiscardedCount(3, 0) == 3);
        Check("discarded count subtracts restored ghosts from removed ghosts", GhostLogic.DiscardedCount(5, 2) == 3);
        Check("discarded count is zero when nothing expired", GhostLogic.DiscardedCount(0, 0) == 0);

        // Player and town NPC boxes over tiles
        Check("box standing on top of a tile does not overlap it", !GhostLogic.TileOverlapsBox(10, 20, 160f, 278f, 180f, 320f));
        Check("box inside a tile overlaps it", GhostLogic.TileOverlapsBox(10, 20, 160f, 300f, 180f, 342f));
        Check("box beside a tile does not overlap it", !GhostLogic.TileOverlapsBox(10, 20, 176f, 300f, 196f, 342f));
        Check("box clipping a tile edge overlaps it", GhostLogic.TileOverlapsBox(10, 20, 175f, 300f, 195f, 342f));
        Check("box below a tile does not overlap it", !GhostLogic.TileOverlapsBox(10, 20, 160f, 336f, 180f, 378f));

        // Conversion state: Clentaminator changes the stored original and keeps the tile ghosted
        GhostTileData original = MakeState(type: 25, fx: 18, fy: 0, expires: 5000);
        GhostConversionResult converted = GhostLogic.ResolveConversion(original, true, 1, 36, 18, 0, 0, false, false);
        Check("conversion keeps the tile ghosted", converted.KeepGhost);
        Check("conversion reports the change", converted.Changed);
        Check("conversion stores the purified original type", converted.State.OriginalType == 1);
        Check("conversion stores the new frame", converted.State.FrameX == 36 && converted.State.FrameY == 18);
        Check("conversion keeps coordinates", converted.State.X == 10 && converted.State.Y == 20);
        Check("conversion keeps expiry", converted.State.ExpiresAtTick == 5000);

        GhostConversionResult unchanged = GhostLogic.ResolveConversion(original, true, 25, 18, 0, 0, 0, false, false);
        Check("unconvertible block reports no change and keeps original state", !unchanged.Changed && unchanged.State.OriginalType == 25);

        GhostConversionResult vanished = GhostLogic.ResolveConversion(original, false, 0, 0, 0, 0, 0, false, false);
        Check("conversion that would remove the tile keeps the old ghost instead of leaving a hole", vanished.KeepGhost && !vanished.Changed && vanished.State.OriginalType == 25);

        GhostTileData painted = MakeState(type: 1, fx: 0, fy: 0, block: 2, paint: 7, full: true, invisible: false);
        GhostConversionResult paintChanged = GhostLogic.ResolveConversion(painted, true, 1, 0, 0, 2, 7, true, true);
        Check("conversion compares coating and paint changes", paintChanged.Changed && paintChanged.State.Invisible && paintChanged.State.BlockType == 2 && paintChanged.State.Paint == 7);

        // Packet codec roundtrip
        GhostTileData sample = MakeState(x: -12, y: 3456, type: 203, fx: 36, fy: 54, block: 4, paint: 13, full: true, invisible: true, expires: 1234567890123);
        byte[] bytes;
        using (var ms = new MemoryStream())
        {
            using (var bw = new BinaryWriter(ms))
                GhostCodec.Write(bw, sample);
            bytes = ms.ToArray();
        }
        GhostTileData read;
        using (var ms = new MemoryStream(bytes))
        {
            using (var br = new BinaryReader(ms))
                read = GhostCodec.Read(br);
        }
        Check("codec roundtrips all fields", read.X == sample.X && read.Y == sample.Y && read.OriginalType == sample.OriginalType && read.FrameX == sample.FrameX && read.FrameY == sample.FrameY && read.BlockType == sample.BlockType && read.Paint == sample.Paint && read.FullBright == sample.FullBright && read.Invisible == sample.Invisible && read.ExpiresAtTick == sample.ExpiresAtTick);

        bool rejectedBadVersion = false;
        try
        {
            bytes[0] = 99;
            using var ms = new MemoryStream(bytes);
            using var br = new BinaryReader(ms);
            GhostCodec.Read(br);
        }
        catch (InvalidDataException)
        {
            rejectedBadVersion = true;
        }
        Check("codec rejects unknown versions", rejectedBadVersion);

        // World save codec
        GhostTileData second = MakeState(x: 4, y: 5, type: 2, fx: 0, fy: 0, expires: 999);
        byte[] worldBytes;
        using (var ms = new MemoryStream())
        {
            using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
                GhostCodec.WriteWorld(bw, 7654321, new[] { sample, second });
            worldBytes = ms.ToArray();
        }
        using (var ms = new MemoryStream(worldBytes))
        {
            using var br = new BinaryReader(ms);
            bool ok = GhostCodec.TryReadWorld(br, out long tick, out List<GhostTileData> tiles);
            Check("world codec roundtrips the tick and every tile", ok && tick == 7654321 && tiles.Count == 2 && tiles[0].OriginalType == sample.OriginalType && tiles[1].X == 4);
        }
        bool rejectedWorld = false;
        using (var ms = new MemoryStream())
        {
            using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                bw.Write(0L);
                bw.Write(GhostCodec.MaxSavedGhosts + 1);
                bw.Flush();
            }
            ms.Position = 0;
            using var br = new BinaryReader(ms);
            rejectedWorld = !GhostCodec.TryReadWorld(br, out _, out _);
        }
        Check("world codec rejects a tile count above the limit", rejectedWorld);
        bool rejectedNegativeWorld = false;
        using (var ms = new MemoryStream())
        {
            using (var bw = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                bw.Write(0L);
                bw.Write(-1);
                bw.Flush();
            }
            ms.Position = 0;
            using var br = new BinaryReader(ms);
            rejectedNegativeWorld = !GhostCodec.TryReadWorld(br, out _, out _);
        }
        Check("world codec rejects a negative tile count", rejectedNegativeWorld);
    }
}
