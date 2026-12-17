using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Content.Projectiles;

public class LightningBoltProjectile : ModProjectile
{
    public const int LifetimeTicks = 22;
    const int BoltSegments = 16;
    const float SkyHeight = 620f;

    public override string Texture => "BuildersKit/Content/Projectiles/LightningBoltProjectile";

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 800;
    }

    public override void SetDefaults()
    {
        Projectile.width = 2;
        Projectile.height = 2;
        Projectile.aiStyle = -1;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = LifetimeTicks;
        Projectile.netImportant = true;
    }

    public override void AI()
    {
        Projectile.velocity = Vector2.Zero;
        if (Main.dedServ)
            return;
        if (Projectile.localAI[0] == 0f)
        {
            Projectile.localAI[0] = 1f;
            Main.lightning = MathF.Max(Main.lightning, 0.45f);
            SoundEngine.PlaySound(SoundID.Thunder, Projectile.Center);
        }
        float glow = Projectile.timeLeft / (float)LifetimeTicks;
        Lighting.AddLight(Projectile.Center, 0.9f * glow, 1.2f * glow, 1.6f * glow);
        if (Main.rand.NextBool(2))
        {
            Vector2 offset = new(Main.rand.NextFloat(-9f, 9f), Main.rand.NextFloat(-4f, 8f));
            Dust dust = Dust.NewDustPerfect(
                Projectile.Center + offset,
                DustID.Electric,
                new Vector2(Main.rand.NextFloat(-2.4f, 2.4f), Main.rand.NextFloat(-1.8f, 0.6f)),
                0,
                default,
                1.2f);
            dust.noGravity = true;
        }
        if (Main.rand.NextBool(3))
        {
            Vector2 offset = new(Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(8f, 58f));
            Dust dust = Dust.NewDustPerfect(
                Projectile.Center + offset,
                DustID.Electric,
                new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), Main.rand.NextFloat(-1.6f, 0.2f)),
                0,
                default,
                0.95f);
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Main.dedServ)
            return false;
        float progress = 1f - Projectile.timeLeft / (float)LifetimeTicks;
        float alpha = MathHelper.Clamp(1.15f - progress * 1.2f, 0f, 1f);
        if (Projectile.timeLeft < LifetimeTicks - 2 && Projectile.timeLeft % 3 == 1)
            alpha *= 0.6f;
        if (alpha <= 0f)
            return false;

        float seed = Projectile.ai[0];
        Vector2 tip = Projectile.Center;
        Vector2 sky = tip + new Vector2(SkyOffset(seed), -SkyHeight);
        var points = new Vector2[BoltSegments + 1];
        points[0] = sky;
        points[BoltSegments] = tip;
        for (int i = 1; i < BoltSegments; i++)
        {
            float t = i / (float)BoltSegments;
            float taper = MathF.Sin(t * MathF.PI);
            float jitter = (Hash(seed, i) - 0.5f) * (18f + 110f * taper);
            Vector2 basePoint = Vector2.Lerp(sky, tip, t);
            basePoint.X += jitter;
            basePoint.Y += (Hash(seed, i + 50) - 0.5f) * 16f * taper;
            points[i] = basePoint;
        }

        DrawPolyline(points, new Color(80, 170, 255) * (alpha * 0.32f), 10f);
        DrawPolyline(points, new Color(150, 220, 255) * (alpha * 0.7f), 4.5f);
        DrawPolyline(points, Color.White * alpha, 2.2f);

        for (int b = 0; b < 3; b++)
        {
            int startIndex = 3 + (int)(Hash(seed, 200 + b) * (BoltSegments - 6));
            Vector2 start = points[startIndex];
            float side = Hash(seed, 300 + b) < 0.5f ? -1f : 1f;
            var branch = new Vector2[5];
            branch[0] = start;
            Vector2 dir = new Vector2(side * (0.55f + 0.35f * Hash(seed, 310 + b)), 0.55f + 0.35f * Hash(seed, 320 + b));
            dir.Normalize();
            for (int i = 1; i < branch.Length; i++)
            {
                float step = 24f + 18f * Hash(seed, 330 + b + i);
                float bend = (Hash(seed, 350 + b * 7 + i) - 0.5f) * 0.9f;
                Vector2 rotated = new(
                    dir.X * MathF.Cos(bend) - dir.Y * MathF.Sin(bend),
                    dir.X * MathF.Sin(bend) + dir.Y * MathF.Cos(bend));
                branch[i] = branch[i - 1] + rotated * step;
            }
            DrawPolyline(branch, new Color(120, 200, 255) * (alpha * 0.5f), 3.2f);
            DrawPolyline(branch, Color.White * (alpha * 0.85f), 1.4f);
        }

        Vector2 impact = tip;
        DrawLine(impact - new Vector2(26f, 0f), impact + new Vector2(26f, 0f), new Color(170, 230, 255) * (alpha * 0.55f), 3f);
        DrawLine(impact - new Vector2(0f, 26f), impact + new Vector2(0f, 26f), new Color(170, 230, 255) * (alpha * 0.55f), 3f);
        return false;
    }

    static float SkyOffset(float seed) => (Hash(seed, 500) - 0.5f) * 360f;

    static float Hash(float seed, int index)
    {
        float value = MathF.Sin(seed * 12.9898f + index * 78.233f) * 43758.5453f;
        return value - MathF.Floor(value);
    }

    static void DrawPolyline(Vector2[] points, Color color, float thickness)
    {
        for (int i = 0; i < points.Length - 1; i++)
            DrawLine(points[i], points[i + 1], color, thickness);
    }

    static void DrawLine(Vector2 start, Vector2 end, Color color, float thickness)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length <= 0.01f)
            return;
        Main.EntitySpriteDraw(
            TextureAssets.MagicPixel.Value,
            start - Main.screenPosition,
            new Rectangle(0, 0, 1, 1),
            color,
            delta.ToRotation(),
            new Vector2(0f, 0.5f),
            new Vector2(length, thickness),
            SpriteEffects.None,
            0f);
    }
}
