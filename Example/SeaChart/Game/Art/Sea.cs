using System;
using System.Collections.Generic;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GameProject {
    /// <summary>A ship on the open sea, seen from above. It's what the game would draw behind its HUD.</summary>
    public class Sea {
        public Sea() {
            Random r = new(8);
            Vector2[] places = [new(-760f, -330f), new(700f, -420f), new(1180f, 260f), new(-1240f, 420f), new(180f, 720f), new(-150f, -860f), new(1560f, -560f), new(-640f, 640f)];
            Color[] lands = [Paint.Green, Paint.Ochre, new(136, 156, 92), Paint.Red, Paint.Green, Paint.Ochre, Paint.Green, new(150, 140, 110)];
            for (int i = 0; i < places.Length; i++) {
                float size = 110f + 120f * r.NextSingle();
                Vector2 radius = new(size * (0.9f + 0.6f * r.NextSingle()), size);
                List<Vector3> trees = [];
                for (int k = 0; k < 34; k++) {
                    Vector2 way = Vector2.Rotate(Vector2.UnitX, r.NextSingle() * MathHelper.TwoPi) * MathF.Sqrt(r.NextSingle()) * radius * 0.6f;
                    trees.Add(new Vector3(way, 9f + 9f * r.NextSingle()));
                }
                trees.Sort((a, b) => a.Y.CompareTo(b.Y));
                _lands.Add(new Land(places[i], Paint.Coast(i + 31, radius, 0.8f), radius, lands[i], [.. trees]));
            }
        }

        /// <summary>From 0 to 1.</summary>
        public float Waves { get; set; } = 0.5f;
        /// <summary>From 0 to 1.</summary>
        public float Wind { get; set; } = 0.5f;

        public void Update(float seconds) {
            _time += seconds;
            _sailed += seconds * (14f + 34f * Wind);
        }

        /// <param name="blur">In UI units.</param>
        public void Draw(ShapeBatch sb, Vector2 size, float zoom, float blur) {
            sb.PushLayer(blur: blur);
            Vector2 center = size / 2f;
            sb.FillRectangle(-new Vector2(60f), size + new Vector2(120f), new Gradient(center, new Color(96, 168, 168), center + new Vector2(size.X * 0.6f, 0f), new Color(44, 108, 128), Gradient.Shape.Radial));

            Vector2 travel = Heading * _sailed;
            // Where the water is deeper, the pigment is darker.
            for (int i = 0; i < 9; i++) {
                Vector2 at = Wrap(new Vector2(i * 733f, i * 411f) - travel, new Vector2(3400f, 2300f)) * zoom + center;
                sb.FillEllipseBlurred(at, 210f, 74f, i % 3 == 0 ? new Color(178, 214, 196, 60) : new Color(24, 78, 104, 70), 74f, 0.4f + i);
            }
            DrawWaves(sb, size, center, travel, zoom);
            foreach (Land l in _lands) DrawLand(sb, l, center + Wrap(l.At - travel, new Vector2(3600f, 2300f)) * zoom, zoom, size);
            DrawShip(sb, center + new Vector2(0f, 10f), zoom);
            sb.PopLayer();
        }

        private void DrawWaves(ShapeBatch sb, Vector2 size, Vector2 center, Vector2 travel, float zoom) {
            Span<Vector2> points = stackalloc Vector2[6];
            const int columns = 24, rows = 22;
            for (int i = 0; i < columns * rows; i++) {
                if ((i * 7 + i / columns * 3) % 3 != 0) continue;
                Vector2 at = center + Wrap(new Vector2(i % columns * 110f + i / columns % 2 * 55f, i / columns * 74f) - travel * 1.02f, new Vector2(columns * 110f, rows * 74f)) * zoom;
                if (at.X < -60f || at.Y < -30f || at.X > size.X + 60f || at.Y > size.Y + 30f) continue;
                float swell = MathF.Sin(_time * 1.4f + i * 1.9f);
                float alpha = 0.16f + 0.5f * Waves * MathF.Max(swell, 0f);
                float width = 32f + 9f * swell;
                for (int k = 0; k < points.Length; k++) points[k] = at + new Vector2((k / 5f - 0.5f) * width, -MathF.Sin(MathF.PI * k / 5f) * (4f + 4f * Waves)) * zoom;
                sb.FillPath(points, 1.3f * zoom, new Color(new Color(232, 246, 238), alpha));
            }
        }
        private void DrawLand(ShapeBatch sb, Land l, Vector2 at, float zoom, Vector2 size) {
            float reach = MathF.Max(l.Radius.X, l.Radius.Y) * 1.7f * zoom;
            if (at.X < -reach || at.Y < -reach || at.X > size.X + reach || at.Y > size.Y + reach) return;

            sb.FillPath(l.Coast, at, new Color(150, 210, 196, 120), scale: new Vector2(1.28f * zoom));
            for (int i = 0; i < 3; i++) {
                float t = (_time * 0.16f + i / 3f) % 1f;
                sb.BorderPath(l.Coast, at, new Color(new Color(244, 250, 240), 0.85f * MathF.Sin(MathF.PI * t)), 2.4f, scale: new Vector2((1.24f - 0.2f * t) * zoom));
            }
            sb.DrawPath(l.Coast, at, new Color(240, 220, 176), Paint.Ink, 2f, scale: new Vector2(zoom));
            sb.FillPath(l.Coast, at, new Gradient(at, Color.Lerp(l.Color, Paint.Paper, 0.25f), at + new Vector2(l.Radius.X * zoom, 0f), l.Color, Gradient.Shape.Radial), scale: new Vector2(0.8f * zoom));
            foreach (Vector3 t in l.Trees) {
                Vector2 tree = at + new Vector2(t.X, t.Y) * zoom;
                sb.FillCircle(tree + new Vector2(5f, 6f) * zoom, t.Z * zoom, new Color(40, 40, 40, 60));
                sb.DrawCircle(tree, t.Z * zoom, Color.Lerp(Paint.Green, l.Color, 0.35f), Paint.Ink, 1.2f);
                sb.FillCircle(tree - new Vector2(2.5f) * zoom, t.Z * 0.5f * zoom, new Color(255, 250, 220, 60));
            }
        }

        private void DrawShip(ShapeBatch sb, Vector2 at, float zoom) {
            float angle = MathF.Atan2(Heading.Y, Heading.X) + MathF.Sin(_time * 0.5f) * 0.05f;
            float rock = MathF.Sin(_time * 1.2f) * Waves;
            Vector2 P(float x, float y) => at + Vector2.Rotate(new Vector2(x, y + rock * 2.5f), angle) * zoom;

            // The wake opens up behind it.
            Color foam = new(240, 250, 242);
            for (int side = -1; side <= 1; side += 2) {
                sb.FillPath([P(84f, side * 8f), P(0f, side * 42f), P(-130f, side * 74f), P(-330f, side * 118f)], [2f * zoom, 5f * zoom, 7f * zoom, 2f * zoom], new Gradient(P(80f, 0f), new Color(foam, 0.8f), P(-330f, 0f), new Color(foam, 0f)));
            }
            sb.FillPath([P(-80f, 0f), P(-200f, 6f * rock), P(-420f, 0f)], [17f * zoom, 26f * zoom, 34f * zoom], new Gradient(P(-80f, 0f), new Color(foam, 0.5f), P(-400f, 0f), new Color(foam, 0f)), PathJoin.Round, PathCap.Butt);

            Vector2 middle = P(0f, 0f);
            sb.FillPath(_hull, middle + new Vector2(12f, 18f) * zoom, new Color(14, 44, 60, 110), angle, new Vector2(zoom));
            sb.DrawPath(_hull, middle, new Color(126, 74, 48), Paint.Ink, 2.4f, angle, new Vector2(zoom));
            sb.FillPath(_hull, middle, new Color(204, 156, 100), angle, new Vector2(zoom * 0.84f, zoom * 0.76f));
            for (int i = -2; i <= 2; i++) sb.FillLine(P(-76f, i * 8f), P(74f - MathF.Abs(i) * 16f, i * 8f), 0.6f * zoom, new Color(110, 70, 44, 150));
            sb.DrawRectangle(P(-62f, 0f) - new Vector2(17f, 17f) * zoom, new Vector2(34f) * zoom, new Color(160, 100, 62), Paint.Ink, 1.6f, 4f * zoom, rotation: angle);

            // The more wind there is, the more the sails belly out.
            float belly = 12f + 22f * Wind + 2.5f * MathF.Sin(_time * 2.1f);
            foreach (float mast in (ReadOnlySpan<float>)[-34f, 12f, 56f]) {
                float half = mast == 12f ? 66f : 52f;
                Vector2 stretch = new Vector2(belly, half) * zoom;
                sb.FillPath(_sail, P(mast, 0f) + new Vector2(10f, 16f) * zoom, new Color(30, 30, 40, 70), angle, stretch);
                sb.DrawPath(_sail, P(mast, 0f), new Gradient(P(mast, 0f), new Color(226, 208, 172), P(mast + belly, 0f), new Color(255, 249, 232)), Paint.Ink, 1.8f, angle, stretch);
                sb.FillLine(P(mast, -half - 5f), P(mast, half + 5f), 2.2f * zoom, new Color(92, 58, 42));
                sb.DrawCircle(P(mast, 0f), 5f * zoom, new Color(150, 98, 62), Paint.Ink, 1.4f);
            }
            Vector2 flag = P(-92f, 0f);
            sb.FillPath([flag, flag + new Vector2(-14f, 5f + 5f * MathF.Sin(_time * 7f)), flag + new Vector2(-32f, 7f + 6f * MathF.Sin(_time * 7f - 1.5f))], [6f, 6f, 5f], Paint.Red, PathJoin.Round, PathCap.Butt);
        }

        /// <summary>1 unit deep and 1 unit to each side. It's stretched when it's drawn.</summary>
        private static ShapePath MakeSail() {
            // The tolerance is in the same units.
            ShapePath sail = new(0.005f);
            sail.MoveTo(new Vector2(0f, -1f));
            sail.QuadTo(new Vector2(2f, 0f), new Vector2(0f, 1f));
            sail.QuadTo(new Vector2(0.5f, 0f), new Vector2(0f, -1f));
            sail.Close();
            return sail;
        }
        private static ShapePath MakeHull() {
            ShapePath hull = new();
            hull.MoveTo(new Vector2(112f, 0f));
            hull.QuadTo(new Vector2(70f, -31f), new Vector2(10f, -32f));
            hull.LineTo(new Vector2(-70f, -28f));
            hull.QuadTo(new Vector2(-94f, -22f), new Vector2(-94f, 0f));
            hull.QuadTo(new Vector2(-94f, 22f), new Vector2(-70f, 28f));
            hull.LineTo(new Vector2(10f, 32f));
            hull.QuadTo(new Vector2(70f, 31f), new Vector2(112f, 0f));
            hull.Close();
            return hull;
        }

        /// <summary>Repeats the sea so the ship never reaches the end of it.</summary>
        private static Vector2 Wrap(Vector2 at, Vector2 size) {
            return new Vector2(((at.X + size.X / 2f) % size.X + size.X) % size.X - size.X / 2f, ((at.Y + size.Y / 2f) % size.Y + size.Y) % size.Y - size.Y / 2f);
        }

        private static readonly Vector2 Heading = Vector2.Normalize(new Vector2(1f, -0.32f));
        private readonly record struct Land(Vector2 At, ShapePath Coast, Vector2 Radius, Color Color, Vector3[] Trees);
        private readonly List<Land> _lands = [];
        private readonly ShapePath _hull = MakeHull();
        private readonly ShapePath _sail = MakeSail();
        private float _time;
        private float _sailed;
    }
}
