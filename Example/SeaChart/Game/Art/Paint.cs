using System;
using System.Collections.Generic;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GameProject {
    /// <summary>Small drawing helpers that the art and the looks share.</summary>
    public static class Paint {
        // The paper and what's drawn on it.
        public static readonly Color Paper = new(240, 228, 203);
        public static readonly Color OldPaper = new(214, 192, 154);
        public static readonly Color Ink = new(38, 42, 60);
        public static readonly Color Sepia = new(128, 100, 72);
        // The pigments.
        public static readonly Color Red = new(196, 68, 48);
        public static readonly Color Ochre = new(222, 164, 74);
        public static readonly Color Green = new(104, 136, 88);
        public static readonly Color Teal = new(48, 132, 138);
        // What's written on the ink.
        public static readonly Color Foam = new(236, 234, 218);
        public static readonly Color Mist = new(150, 172, 190);
        public static readonly Color Coral = new(244, 126, 92);

        /// <summary>Falls off fast at first and slowly at the end, like light does.</summary>
        public static readonly Ramp LightFalloff = MakeRamp(v => 1f - (1f - v) * (1f - v) * (1f - v));

        /// <summary>Only fades close to the ends.</summary>
        public static readonly Ramp WaveFade = MakeRamp(v => v * v * v * v);

        public static float Clamp01(float v) => MathHelper.Clamp(v, 0f, 1f);
        /// <summary>How far a part of an animation is, when it only runs from <paramref name="start"/> to <paramref name="end"/>.</summary>
        public static float Part(float t, float start, float end) => Clamp01((t - start) / (end - start));

        /// <summary>A soft light. Put it in a layer with <see cref="BlendState.Additive"/> to make it glow.</summary>
        public static void Glow(this ShapeBatch sb, Vector2 center, float radius, Color c, float strength) {
            sb.FillCircle(center, radius, new Gradient(center, new Color(c, strength), center + new Vector2(radius, 0f), new Color(c, 0f), LightFalloff, Gradient.Shape.Radial));
        }

        /// <summary>A line that fades out toward both ends.</summary>
        public static void FadedLine(this ShapeBatch sb, Vector2 center, float halfWidth, float radius, Color c, float alpha) {
            if (halfWidth <= 0f) return;
            Vector2 half = new(halfWidth, 0f);
            sb.FillLine(center - half, center + half, radius, new Gradient(center, new Color(c, alpha), center + half, new Color(c, 0f), Gradient.Shape.Bilinear));
        }

        /// <summary>One stroke of a wide brush, that starts thick and runs dry.</summary>
        /// <param name="t">How much of it is painted, from 0 to 1.</param>
        public static void Brush(this ShapeBatch sb, Vector2 from, Vector2 to, float radius, Color c, float t) {
            if (t <= 0.02f) return;
            const int count = 14;
            Span<Vector2> points = stackalloc Vector2[count];
            Span<float> radii = stackalloc float[count];
            for (int i = 0; i < count; i++) {
                float at = i / (count - 1f);
                points[i] = Vector2.Lerp(from, to, at * t) + new Vector2(0f, (Noise.At(at * 5f, radius) - 0.5f) * radius * 0.7f);
                radii[i] = radius * MathF.Min(0.55f + at * 4f, 1f) * (1.05f - 0.5f * at * at) * (0.85f + 0.3f * Noise.At(at * 9f, 7f));
            }
            sb.FillPath(points, radii, c);
        }

        /// <summary>Fills an outline with any number of corners.</summary>
        public static void FillShape(this ShapeBatch sb, ReadOnlySpan<Vector2> points, Gradient fill) => sb.FillPath(Reuse(points, false), points[0], fill);
        public static void DrawShape(this ShapeBatch sb, ReadOnlySpan<Vector2> points, Gradient fill, Color border, float thickness) => sb.DrawPath(Reuse(points, false), points[0], fill, border, thickness);
        /// <summary>Same as <see cref="DrawShape"/> with smooth corners.</summary>
        public static void DrawSmooth(this ShapeBatch sb, ReadOnlySpan<Vector2> points, Gradient fill, Color border, float thickness) => sb.DrawPath(Reuse(points, true), points[0], fill, border, thickness);
        /// <summary>A path is slow the first time it's drawn, so the ones with the same outline as before are kept, wherever they are.</summary>
        private static ShapePath Reuse(ReadOnlySpan<Vector2> points, bool isSmooth) {
            Span<Vector2> local = stackalloc Vector2[points.Length];
            HashCode hash = new();
            hash.Add(isSmooth);
            for (int i = 0; i < points.Length; i++) {
                // Moving around leaves tiny errors that would make it a new outline.
                local[i] = Vector2.Round((points[i] - points[0]) * 8f) / 8f;
                hash.Add(local[i]);
            }
            int key = hash.ToHashCode();
            if (_shapes.TryGetValue(key, out ShapePath? path)) return path;

            if (_shapes.Count > 600) _shapes.Clear();
            path = isSmooth ? Smooth(local) : Outline(local);
            _shapes.Add(key, path);
            return path;
        }
        private static readonly Dictionary<int, ShapePath> _shapes = [];
        public static ShapePath Outline(ReadOnlySpan<Vector2> points, bool isClosed = true) {
            ShapePath path = new();
            path.MoveTo(points[0]);
            foreach (Vector2 p in points[1..]) path.LineTo(p);
            if (isClosed) path.Close();
            return path;
        }

        /// <summary>A closed outline with smooth corners that goes between the points.</summary>
        public static ShapePath Smooth(ReadOnlySpan<Vector2> points) {
            // The coasts get outlined many times over, so they don't need to be more exact than what shows.
            ShapePath path = new(0.6f);
            path.MoveTo((points[^1] + points[0]) / 2f);
            for (int i = 0; i < points.Length; i++) path.QuadTo(points[i], (points[i] + points[(i + 1) % points.Length]) / 2f);
            path.Close();
            return path;
        }
        /// <summary>The coast of an island around its center.</summary>
        public static ShapePath Coast(int seed, Vector2 radius, float roughness) {
            Vector2[] points = new Vector2[52];
            for (int i = 0; i < points.Length; i++) {
                Vector2 way = Vector2.Rotate(Vector2.UnitX, MathHelper.TwoPi * i / points.Length);
                float bays = Noise.At(way.X * 1.7f + seed * 5.3f, way.Y * 1.7f + 20f) - 0.5f;
                float rocks = Noise.At(way.X * 6f + seed, way.Y * 6f + 40f) - 0.5f;
                points[i] = way * radius * (1f + roughness * (bays * 1.5f + rocks * 0.5f));
            }
            return Smooth(points);
        }

        /// <summary>Measures text with extra space between its letters.</summary>
        public static Vector2 MeasureSpaced(ShapeFont font, string text, float size, float tracking) {
            Vector2 s = font.MeasureString(text, size);
            return new Vector2(s.X + tracking * Math.Max(text.Length - 1, 0), font.LineHeight * size);
        }
        /// <summary>Draws text with extra space between its letters. Kerning still applies.</summary>
        public static void DrawSpaced(this ShapeBatch sb, ShapeFont font, string text, Vector2 xy, float size, float tracking, Gradient fill) {
            if (tracking == 0f) {
                sb.DrawString(font, text, xy, size, fill);
                return;
            }
            for (int i = 0; i < text.Length; i++) {
                float before = font.MeasureString(text[..(i + 1)], size).X - font.MeasureString(text[i].ToString(), size).X;
                sb.DrawString(font, text.AsSpan(i, 1), new Vector2(xy.X + before + tracking * i, xy.Y), size, fill);
            }
        }
        public static void DrawCentered(this ShapeBatch sb, ShapeFont font, string text, Vector2 center, float size, float tracking, Gradient fill) {
            sb.DrawSpaced(font, text, center - MeasureSpaced(font, text, size, tracking) / 2f, size, tracking, fill);
        }

        private static Ramp MakeRamp(Func<float, float> curve) {
            var stops = new (float, float)[17];
            for (int i = 0; i < stops.Length; i++) {
                float v = i / (stops.Length - 1f);
                stops[i] = (v, curve(v));
            }
            return new Ramp(stops);
        }
    }

    /// <summary>
    /// A curl of the pen that draws itself. It's a stroke that bends more and more along the way, with smaller ones branching off,
    /// so growing it is only a matter of drawing the first part of each stroke.
    /// </summary>
    public class Flourish {
        public Flourish() {
            AddStroke(Vector2.Zero, 0.1f, 118f, 0.004f, -0.115f, 2.1f, 0f);
            Vector2 a = _strokes[0].Points[16];
            AddStroke(a, 0.5f, 52f, 0.01f, 0.2f, 1.6f, 0.25f);
            Vector2 b = _strokes[0].Points[26];
            AddStroke(b, -0.9f, 46f, -0.02f, -0.22f, 1.5f, 0.4f);
            AddStroke(_strokes[0].Points[8], -0.5f, 30f, -0.02f, -0.24f, 1.3f, 0.15f);
        }

        /// <param name="t">How much of it is drawn, from 0 to 1.</param>
        /// <param name="scale">Negative values mirror it.</param>
        public void Draw(ShapeBatch sb, Vector2 xy, Vector2 scale, Color c, float t) {
            foreach (Stroke s in _strokes) {
                float own = Paint.Part(t, s.Delay, MathF.Min(s.Delay + 0.6f, 1f));
                int count = (int)MathF.Ceiling(own * s.Points.Length);
                if (count < 2) continue;
                for (int i = 0; i < count; i++) _points[i] = xy + s.Points[i] * scale;
                sb.FillPath(_points.AsSpan(0, count), s.Radii.AsSpan(0, count), c);
                if (own >= 1f) sb.FillCircle(_points[count - 1], 1.9f * MathF.Abs(scale.X), c);
            }
        }

        private void AddStroke(Vector2 from, float heading, float length, float bendStart, float bendEnd, float radius, float delay) {
            const int count = 48;
            Vector2[] points = new Vector2[count];
            float[] radii = new float[count];
            float step = length / (count - 1);
            for (int i = 0; i < count; i++) {
                float t = i / (count - 1f);
                points[i] = from;
                radii[i] = MathHelper.Lerp(radius, 0.55f, t);
                heading += MathHelper.Lerp(bendStart, bendEnd, t * t) * step;
                from += new Vector2(MathF.Cos(heading), MathF.Sin(heading)) * step;
            }
            _strokes.Add(new Stroke(points, radii, delay));
        }

        private readonly record struct Stroke(Vector2[] Points, float[] Radii, float Delay);
        private readonly List<Stroke> _strokes = [];
        private readonly Vector2[] _points = new Vector2[48];
    }
}
