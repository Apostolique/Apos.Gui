using System;
using Apos.Shapes;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>The sea that shows up inside of the ink.</summary>
    public static class Depths {
        public enum Life { Whale, Fish, Jellies }

        public static void Draw(ShapeBatch sb, Vector2 center, Vector2 radius, Color ink, Life life, float time) {
            Vector2 reach = radius * 1.4f;
            Color light = Color.Lerp(ink, Color.White, 0.16f), dark = Color.Lerp(ink, Color.Black, 0.55f);
            sb.FillRectangle(center - reach, reach * 2f, new Gradient(center - new Vector2(0f, radius.Y), light, center + new Vector2(0f, radius.Y), dark));
            // Light from the surface.
            for (int i = 0; i < 5; i++) {
                float x = (i - 2f) * radius.X * 0.42f + MathF.Sin(time * 0.3f + i * 2f) * 30f;
                Vector2 top = center + new Vector2(x, -reach.Y), bottom = center + new Vector2(x - 190f, radius.Y * 0.7f);
                sb.FillPath([top, bottom], [26f, 90f], new Gradient(top, new Color(Color.White, 0.05f + 0.02f * MathF.Sin(time * 0.7f + i)), bottom, new Color(Color.White, 0f)), PathJoin.Round, PathCap.Butt);
            }
            switch (life) {
                case Life.Whale: DrawWhale(sb, center, radius, dark, light, time); break;
                case Life.Fish: DrawFish(sb, center, radius, light, time); break;
                case Life.Jellies: DrawJellies(sb, center, radius, light, time); break;
            }
            for (int i = 0; i < 26; i++) {
                float rise = (i * 0.137f + time * (0.02f + i % 5 * 0.006f)) % 1f;
                Vector2 at = center + new Vector2((i * 0.618f % 1f * 2f - 1f) * radius.X + MathF.Sin(time + i) * 8f, radius.Y * (1f - 2f * rise));
                sb.BorderCircle(at, 2.5f + i % 4 * 1.4f, new Color(Color.White, 0.2f * MathF.Sin(MathF.PI * rise)), 1.1f);
            }
        }

        private static void DrawWhale(ShapeBatch sb, Vector2 center, Vector2 radius, Color dark, Color light, float time) {
            float t = (time * 0.035f + 0.2f) % 1f;
            Vector2 at = center + new Vector2(MathHelper.Lerp(-1.7f, 1.7f, t) * radius.X, radius.Y * 0.5f + MathF.Sin(time * 0.5f) * 14f);
            Color body = Color.Lerp(dark, light, 0.75f);
            const int count = 16;
            Span<Vector2> spine = stackalloc Vector2[count];
            Span<float> radii = stackalloc float[count];
            for (int i = 0; i < count; i++) {
                float a = i / (count - 1f);
                spine[i] = at + new Vector2(150f - 400f * a, MathF.Sin(time * 1.1f - a * 3f) * 26f * a * a - 20f * a);
                radii[i] = MathHelper.Lerp(58f, 6f, MathF.Pow(MathF.Max(a - 0.08f, 0f) / 0.92f, 1.2f));
            }
            Vector2 tail = spine[^1];
            float flap = MathF.Sin(time * 1.1f - 3.4f) * 16f;
            sb.FillPath([tail, tail + new Vector2(-30f, -16f + flap), tail + new Vector2(-54f, -40f + flap)], [8f, 13f, 1f], body);
            sb.FillPath([tail, tail + new Vector2(-32f, 6f + flap), tail + new Vector2(-62f, 12f + flap)], [8f, 13f, 1f], body);
            sb.FillPath(spine, radii, body);
            Vector2 fin = at + new Vector2(56f, 36f);
            sb.FillPath([fin, fin + new Vector2(-34f, 38f), fin + new Vector2(-84f, 58f + MathF.Sin(time) * 10f)], [15f, 13f, 2f], Color.Lerp(body, dark, 0.35f));
            for (int i = 0; i < 4; i++) sb.FillPath([at + new Vector2(196f - i * 5f, 14f + i * 9f), at + new Vector2(110f, 26f + i * 8f), at + new Vector2(30f, 22f + i * 7f)], 0.9f, new Color(Color.White, 0.16f));
            sb.FillCircle(at + new Vector2(128f, -2f), 3.6f, new Color(Color.White, 0.75f));
        }
        private static void DrawFish(ShapeBatch sb, Vector2 center, Vector2 radius, Color light, float time) {
            for (int i = 0; i < 30; i++) {
                float t = (time * 0.05f + i % 7 * 0.013f + i / 30f * 0.32f) % 1f;
                float lane = (i * 0.618f % 1f - 0.5f) * 130f;
                Vector2 at = center + new Vector2(MathHelper.Lerp(1.3f, -1.3f, t) * radius.X, radius.Y * 0.68f + lane + MathF.Sin(t * 14f + i) * 16f);
                float size = 10f + i % 4 * 3f, wag = MathF.Sin(time * 9f + i) * 4f;
                Color c = Color.Lerp(light, Color.White, 0.16f + 0.05f * (i % 4));
                sb.FillPath([at + new Vector2(-size, 0f), at, at + new Vector2(size * 1.3f, wag * 0.4f)], [1.5f, size * 0.42f, 1f], c);
                sb.FillTriangle(at + new Vector2(size * 1.1f, wag * 0.3f), at + new Vector2(size * 1.9f, wag - 6f), at + new Vector2(size * 1.9f, wag + 6f), c);
            }
        }
        private static void DrawJellies(ShapeBatch sb, Vector2 center, Vector2 radius, Color light, float time) {
            Span<Vector2> points = stackalloc Vector2[9];
            for (int i = 0; i < 5; i++) {
                float t = (time * 0.022f + i * 0.23f) % 1f;
                float pulse = MathF.Sin(time * 1.8f + i * 2f);
                float size = 26f + i * 7f;
                Vector2 at = center + new Vector2((i % 2 == 0 ? -0.74f + i * 0.05f : 0.6f + i * 0.05f) * radius.X, radius.Y * (1.2f - 2.4f * t) + pulse * 5f);
                Color c = Color.Lerp(light, Color.White, 0.25f);
                for (int k = -2; k <= 2; k++) {
                    for (int p = 0; p < points.Length; p++) points[p] = at + new Vector2(k * size * 0.32f + MathF.Sin(time * 2f - p * 0.7f + k) * p * 1.2f, p * size * 0.27f);
                    sb.FillPath(points, 1.5f, new Gradient(at, new Color(c, 0.5f), at + new Vector2(0f, size * 2.2f), new Color(c, 0f)));
                }
                sb.FillPie(at, MathF.PI, MathHelper.TwoPi, size * (1f + 0.07f * pulse), new Gradient(at - new Vector2(0f, size), new Color(c, 0.75f), at, new Color(c, 0.3f)));
            }
        }
    }
}
