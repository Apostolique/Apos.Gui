using System;
using System.Collections.Generic;
using Apos.Gui;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GameProject {
    /// <summary>The chart that's on the table behind the main menus. The camera moves along it.</summary>
    public class Chart {
        public Chart(GraphicsDevice graphicsDevice) {
            const int size = 512;
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) {
                float x = i % size, y = i / size;
                // The left side becomes the right side, that way the tiles repeat without a seam.
                pixels[i] = Color.White * MathHelper.Lerp(Grain(x + size, y), Grain(x, y), MathHelper.SmoothStep(0f, 1f, x / size));
            }
            _grain = new Texture2D(graphicsDevice, size, size);
            _grain.SetData(pixels);

            static float Grain(float x, float y) {
                float fibers = Noise.At(x / 22f + y / 60f, y / 2.2f) * Noise.At(x / 3f, y / 14f);
                float stains = Noise.At(x / 90f, y / 90f) * 0.6f + Noise.At(x / 30f, y / 30f) * 0.4f;
                return Paint.Clamp01(0.55f * fibers + 0.9f * MathF.Pow(stains, 3f));
            }
        }

        /// <summary>From 0 to 1.</summary>
        public float Waves { get; set; } = 0.5f;

        public void Update(float seconds) => _time += seconds;

        public void Draw(ShapeBatch sb, Vector2 size, float camera) {
            DrawPaper(sb, size, camera);
            Vector2 origin = new(size.X / 2f - camera, size.Y / 2f);

            foreach (Vector2 rose in _roses) DrawRhumbLines(sb, origin + rose);
            foreach (Island i in _islands) DrawIsland(sb, origin + i.At, i, size);
            DrawRoute(sb, origin);
            foreach (Vector2 rose in _roses) DrawRose(sb, origin + rose, 118f);
            DrawSerpent(sb, origin + new Vector2(2440f, -10f), 1f);
            DrawSerpent(sb, origin + new Vector2(-690f, -425f), 0.8f);
        }

        /// <summary>A sheet of paper that covers the screen.</summary>
        public void DrawPaper(ShapeBatch sb, Vector2 size, float camera) {
            Vector2 center = size / 2f;
            sb.FillRectangle(Vector2.Zero, size, new Gradient(center, new Color(246, 235, 212), center + new Vector2(size.X * 0.62f, 0f), new Color(222, 202, 166), Gradient.Shape.Radial));
            const float tile = 1400f;
            for (float x = -(camera % tile + tile) % tile; x < size.X; x += tile) {
                sb.Draw(_grain, new Vector2(x, 0f), new Color(120, 84, 44) * 0.24f, 0f, Vector2.Zero, new Vector2(tile, MathF.Max(size.Y, tile)) / _grain.Width);
            }
            // It was folded.
            for (float fold = -(camera % 960f + 960f) % 960f; fold < size.X; fold += 960f) {
                sb.FillRectangle(new Vector2(fold - 26f, 0f), new Vector2(26f, size.Y), new Gradient(new Vector2(fold - 26f, 0f), new Color(120, 86, 50, 0), new Vector2(fold, 0f), new Color(120, 86, 50, 34)));
                sb.FillRectangle(new Vector2(fold, 0f), new Vector2(30f, size.Y), new Gradient(new Vector2(fold, 0f), new Color(255, 250, 232, 110), new Vector2(fold + 30f, 0f), new Color(255, 250, 232, 0)));
            }
        }

        private static void DrawRhumbLines(ShapeBatch sb, Vector2 center) {
            for (int i = 0; i < 32; i++) {
                Vector2 way = Vector2.Rotate(Vector2.UnitX, MathHelper.TwoPi * i / 32f);
                Color c = i % 4 == 0 ? Paint.Red : Paint.Sepia;
                sb.FillLine(center + way * 118f, center + way * 1500f, 0.5f, new Gradient(center, new Color(c, 0.4f), center + way * 1500f, new Color(c, 0f)));
            }
        }
        private void DrawRose(ShapeBatch sb, Vector2 center, float radius) {
            sb.BorderCircle(center, radius, Paint.Ink, 1.6f);
            sb.BorderCircle(center, radius - 9f, Paint.Ink, 6f, dash: new DashStyle(6f, 6f));
            sb.BorderCircle(center, radius * 0.45f, Paint.Sepia, 1.2f);
            for (int ring = 0; ring < 2; ring++) {
                for (int i = 0; i < 8; i++) {
                    if (ring == 1 && i % 2 == 1 || ring == 0 && i % 2 == 0) continue;
                    float length = ring == 1 ? radius * 1.22f : radius * 0.72f;
                    Vector2 tip = center + Vector2.Rotate(new Vector2(0f, -length), i * MathF.PI / 4f);
                    for (int side = -1; side <= 1; side += 2) {
                        Vector2 waist = center + Vector2.Rotate(new Vector2(side * length * 0.13f, -length * 0.13f), i * MathF.PI / 4f);
                        sb.DrawTriangle(center, waist, tip, side < 0 ? i == 0 ? Paint.Red : Paint.Ink : Paint.Paper, Paint.Ink, 1f);
                    }
                }
            }
            sb.DrawCentered(Looks.Italic, "N", center - new Vector2(0f, radius * 1.22f + 22f), 34f, 0f, Paint.Red);
        }

        private void DrawIsland(ShapeBatch sb, Vector2 at, Island island, Vector2 size) {
            float reach = MathF.Max(island.Radius.X, island.Radius.Y) * 1.5f;
            if (at.X < -reach || at.X > size.X + reach) return;

            // The waves come in toward the coast.
            for (int i = 0; i < 4; i++) {
                float t = (i + _time * 0.22f * (0.3f + Waves)) % 4f / 4f;
                float alpha = MathF.Sin(MathF.PI * t) * 0.6f;
                sb.BorderPath(island.Coast, at, new Color(Paint.Teal, alpha), 1.4f, scale: new Vector2(1.26f - 0.22f * t));
            }
            sb.FillPath(island.Coast, at + new Vector2(5f, 7f), new Color(120, 84, 44, 60));
            sb.FillPath(island.Coast, at, new Gradient(at, new Color(246, 234, 206), at + new Vector2(island.Radius.X * 1.1f, 0f), Color.Lerp(Paint.Paper, island.Wash, 0.75f), Gradient.Shape.Radial));
            sb.BorderPath(island.Coast, at, Paint.Ink, 2.4f);

            float line = 2.2f * MathF.Max(island.Radius.Y / 200f, 0.8f);
            foreach (Hill h in island.Hills) {
                sb.FillPath(h.Shape, at, Color.Lerp(Paint.Paper, island.Wash, 0.3f));
                sb.FillPath(h.Shade, at, new Color(Color.Lerp(island.Wash, Paint.Ink, 0.35f), 0.75f));
                sb.BorderPath(h.Ridge, at, Paint.Ink, line);
            }
            foreach (Vector3 t in island.Trees) {
                Vector2 tree = at + new Vector2(t.X, t.Y);
                sb.FillLine(tree, tree + new Vector2(0f, -t.Z), 0.9f, Paint.Ink);
                sb.DrawEllipse(tree + new Vector2(0f, -t.Z - 5f), 6f, 8f, Paint.Green, Paint.Ink, 1f);
            }
            sb.DrawCentered(Looks.Italic, island.Name, at + new Vector2(0f, island.Radius.Y * 1.2f + 22f), 32f, 5f, Paint.Ink);
        }

        private void DrawRoute(ShapeBatch sb, Vector2 origin) {
            Span<Vector2> points = stackalloc Vector2[64];
            for (int i = 0; i < points.Length; i++) points[i] = origin + RouteAt(i / (points.Length - 1f));
            sb.FillPath(points, 1.8f, new Color(Paint.Red, 0.85f), dash: new DashStyle(13f, 11f));
            Vector2 end = points[^1];
            sb.FillLine(end - new Vector2(13f), end + new Vector2(13f), 3f, Paint.Red);
            sb.FillLine(end + new Vector2(-13f, 13f), end + new Vector2(13f, -13f), 3f, Paint.Red);

            float at = 0.5f + 0.48f * MathF.Sin(_time * 0.02f - 0.55f);
            DrawShip(sb, origin + RouteAt(at), 1f);
        }
        private static Vector2 RouteAt(float t) => new(MathHelper.Lerp(-1720f, 1990f, t), 84f + 40f * MathF.Sin(t * 17f) - 60f * t);

        private void DrawShip(ShapeBatch sb, Vector2 at, float scale) {
            float sway = MathF.Sin(_time * 1.3f) * (0.03f + 0.09f * Waves);
            at.Y += MathF.Sin(_time * 1.7f) * 5f * Waves;
            Vector2 P(float x, float y) => at + Vector2.Rotate(new Vector2(x, y) * scale, sway);
            sb.FillEllipse(at + new Vector2(0f, 14f) * scale, 74f * scale, 11f * scale, new Color(Paint.Paper, 0.9f));
            foreach (float x in (ReadOnlySpan<float>)[-30f, 4f, 36f]) {
                float height = x == 4f ? 96f : 76f;
                sb.FillLine(P(x, -8f), P(x, -height), 1.5f * scale, Paint.Ink);
                for (int i = 0; i < 2; i++) sb.DrawPath(_sails[x == 4f ? i : i + 2], P(x, 0f), i == 0 ? new Color(236, 214, 176) : new Color(250, 242, 222), Paint.Ink, 1.3f, sway, new Vector2(scale));
                Vector2 flag = P(x, -height);
                sb.FillTriangle(flag, flag + new Vector2(0f, 9f) * scale, flag + new Vector2(17f, 4f + 2f * MathF.Sin(_time * 6f + x)) * scale, Paint.Red);
            }
            sb.DrawPath(_hull, at, new Color(150, 92, 56), Paint.Ink, 1.6f, sway, new Vector2(scale));
            sb.FillLine(P(-50f, -2f), P(60f, -2f), 1.1f * scale, Paint.Ochre);
            for (int i = 0; i < 4; i++) DrawWave(sb, at + new Vector2(-66f + i * 42f, 21f) * scale, 24f * scale, i);
        }
        private static ShapePath MakeSail(float height, int row) {
            float top = -height + 6f + row * height * 0.42f, tall = height * 0.36f, wide = 13f + row * 3f;
            ShapePath sail = new();
            sail.MoveTo(new Vector2(-wide, top));
            sail.LineTo(new Vector2(wide, top));
            sail.QuadTo(new Vector2(wide + 11f, top + tall * 0.6f), new Vector2(wide + 1f, top + tall));
            sail.QuadTo(new Vector2(0f, top + tall * 0.8f), new Vector2(-wide, top + tall));
            sail.QuadTo(new Vector2(-wide + 9f, top + tall * 0.5f), new Vector2(-wide, top));
            sail.Close();
            return sail;
        }
        private static ShapePath MakeHull() {
            ShapePath hull = new();
            hull.MoveTo(new Vector2(-56f, -20f));
            hull.LineTo(new Vector2(-34f, -9f));
            hull.LineTo(new Vector2(44f, -9f));
            hull.LineTo(new Vector2(72f, -19f));
            hull.QuadTo(new Vector2(58f, 15f), new Vector2(34f, 17f));
            hull.LineTo(new Vector2(-36f, 17f));
            hull.QuadTo(new Vector2(-54f, 12f), new Vector2(-56f, -20f));
            hull.Close();
            return hull;
        }
        private void DrawWave(ShapeBatch sb, Vector2 at, float width, int seed) {
            float lift = (3f + 6f * Waves) * (0.7f + 0.3f * MathF.Sin(_time * 2f + seed));
            sb.FillPath([at, at + new Vector2(width * 0.25f, -lift * 0.8f), at + new Vector2(width * 0.5f, -lift), at + new Vector2(width * 0.75f, -lift * 0.4f), at + new Vector2(width, 0f)], 1.3f, Paint.Teal);
        }

        private void DrawSerpent(ShapeBatch sb, Vector2 at, float side) {
            float bob = MathF.Sin(_time * 0.9f + at.Y) * 4f;
            Vector2 P(float x, float y) => at + new Vector2(x * side, y + bob);
            Span<Vector2> hump = stackalloc Vector2[13];
            for (int i = 0; i < 3; i++) {
                float x = 74f + i * 70f, r = 34f - i * 7f;
                for (int k = 0; k < hump.Length; k++) hump[k] = P(x, 0f) + Vector2.Rotate(new Vector2(-r, 0f), MathF.PI * k / 12f);
                sb.DrawPath(hump, 11f - i * 2f, new Color(116, 152, 118), Paint.Ink, 1.6f, cap: PathCap.Butt);
            }
            Span<Vector2> neck = [P(8f, 2f), P(16f, -34f), P(2f, -66f), P(-26f, -74f), P(-44f, -62f)];
            sb.DrawPath(neck, [15f, 13f, 12f, 13f, 8f], new Color(116, 152, 118), Paint.Ink, 1.6f, cap: PathCap.Round);
            sb.FillCircle(P(-28f, -78f), 3.4f, Paint.Ink);
            sb.FillPath([P(-50f, -60f), P(-64f, -58f), P(-72f, -64f)], 1.2f, Paint.Red);
            for (int i = 0; i < 3; i++) sb.DrawTriangle(P(6f + i * 7f, -72f + i * 14f), P(16f + i * 5f, -58f + i * 14f), P(24f + i * 5f, -76f + i * 14f), Paint.Red, Paint.Ink, 1f);
            for (int i = 0; i < 6; i++) DrawWave(sb, at + new Vector2((i * 44f - 30f) * side, 6f + i % 2 * 5f), 30f, i);
        }

        private class Island {
            public Island(string name, Vector2 at, Vector2 radius, Color wash, int hills, int trees, int seed) {
                Name = name;
                At = at;
                Radius = radius;
                Wash = wash;
                Coast = Paint.Coast(seed, radius, 0.6f);

                Random r = new(seed);
                for (int i = 0; i < hills; i++) {
                    // From the back to the front.
                    float row = (i + 0.5f) / hills;
                    Vector2 foot = new((r.NextSingle() - 0.5f) * 1.05f * radius.X, (row - 0.62f) * 1.05f * radius.Y);
                    float height = (44f + 34f * r.NextSingle()) * radius.Y / 200f, width = height * 0.72f;
                    Vector2 top = foot + new Vector2(width * 0.1f, -height), side = foot + new Vector2(width * 0.55f, -height * 0.45f), end = foot + new Vector2(width, 0f);
                    Vector2[] ridge = [foot + new Vector2(-width, 0f), foot + new Vector2(-width * 0.45f, -height * 0.5f), top, side, end];
                    Hills.Add(new Hill(
                        Paint.Outline(ridge),
                        Paint.Outline([top, side, end, foot + new Vector2(width * 0.15f, 0f), foot + new Vector2(width * 0.28f, -height * 0.5f)]),
                        Paint.Outline(ridge, isClosed: false)));
                }
                for (int i = 0; i < trees; i++) {
                    Vector2 way = Vector2.Rotate(Vector2.UnitX, r.NextSingle() * MathF.PI) * radius * (0.45f + 0.28f * r.NextSingle());
                    Trees.Add(new Vector3(way, 9f + 5f * r.NextSingle()));
                }
            }

            public string Name { get; }
            public Vector2 At { get; }
            public Vector2 Radius { get; }
            public Color Wash { get; }
            public ShapePath Coast { get; }
            public List<Hill> Hills { get; } = [];
            /// <summary>Where each one is and how tall it is.</summary>
            public List<Vector3> Trees { get; } = [];
        }
        private readonly record struct Hill(ShapePath Shape, ShapePath Shade, ShapePath Ridge);
        // From the center of the screen when the camera is at 0.
        private readonly List<Island> _islands = [
            new("Old Harrow", new(-560f, 290f), new(250f, 150f), Paint.Ochre, 7, 16, 4),
            new("Pim", new(90f, -425f), new(92f, 50f), Paint.Green, 2, 5, 9),
            new("Marrow Head", new(2230f, -240f), new(280f, 170f), Paint.Red, 9, 14, 6),
            new("Little Tern", new(2060f, 420f), new(120f, 60f), Paint.Green, 3, 8, 12),
            new("Saint Olla", new(-2280f, -190f), new(260f, 190f), Paint.Green, 8, 20, 18),
            new("Farewell", new(-2480f, 260f), new(130f, 70f), Paint.Ochre, 3, 6, 22),
        ];
        private readonly Vector2[] _roses = [new(-2020f, 330f), new(2420f, 260f)];
        private readonly ShapePath[] _sails = [MakeSail(96f, 0), MakeSail(96f, 1), MakeSail(76f, 0), MakeSail(76f, 1)];
        private readonly ShapePath _hull = MakeHull();
        private readonly Texture2D _grain;
        private float _time;
    }

    /// <summary>The bottle that the ink came out of.</summary>
    public static class Bottle {
        /// <param name="mouth">Where the ink comes out.</param>
        /// <param name="angle">Which way the mouth points.</param>
        public static void Draw(ShapeBatch sb, Vector2 mouth, float angle, Color ink) {
            Vector2 P(float x, float y) => mouth + Vector2.Rotate(new Vector2(x, y), angle);
            sb.FillRectangleBlurred(P(-78f, 0f) - new Vector2(56f, 42f) + new Vector2(10f, 16f), new Vector2(112f, 84f), new Color(70, 44, 20, 120), 12f, 12f, angle);
            // A neck, a body and the ink that's left on its lower side.
            sb.DrawPath([P(-6f, 0f), P(-40f, 0f)], 17f, new Color(190, 206, 206, 235), Paint.Ink, 2f, cap: PathCap.Butt);
            Span<Vector2> body = [P(-36f, -26f), P(-52f, -44f), P(-128f, -44f), P(-136f, -34f), P(-136f, 34f), P(-128f, 44f), P(-52f, 44f), P(-36f, 26f)];
            sb.DrawShape(body, new Gradient(P(-86f, -44f), new Color(214, 226, 222), P(-86f, 44f), new Color(150, 172, 176)), Paint.Ink, 2f);
            sb.FillShape([P(-40f, 0f), P(-128f, 8f), P(-128f, 36f), P(-54f, 36f), P(-42f, 22f)], ink);
            sb.FillLine(P(-6f, 0f), P(-40f, 6f), 7f, ink);
            sb.DrawPath([P(-4f, -19f), P(-4f, 19f)], 5f, new Color(206, 218, 214), Paint.Ink, 1.6f);
            sb.DrawRectangle(P(-92f, -12f) - new Vector2(26f, 17f), new Vector2(52f, 34f), Paint.Paper, Paint.Sepia, 1.4f, 2f, rotation: angle);
            sb.FillLine(P(-122f, -34f), P(-62f, -34f), 3f, new Color(255, 255, 255, 170));
        }
    }
}
