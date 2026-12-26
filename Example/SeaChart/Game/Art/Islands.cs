using System;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace GameProject {
    /// <summary>
    /// The places of the three voyages. Each one is drawn with a pen first. The same drawing in color goes over it, where the watercolor has reached.
    /// </summary>
    public static class Islands {
        public static readonly Color[] Tints = [Paint.Red, Paint.Teal, Paint.Green];

        /// <param name="center">The middle of the waterline.</param>
        public static void Draw(ShapeBatch sb, int island, Vector2 center, bool isPainted, float time) {
            Pen pen = new(sb, center, isPainted);
            if (isPainted) {
                Color sky = Color.Lerp(Paint.Paper, island == 0 ? Paint.Ochre : island == 1 ? new Color(120, 178, 200) : new Color(236, 190, 170), 0.8f);
                sb.FillRectangle(center - new Vector2(420f, 420f), new Vector2(840f, 420f), new Gradient(center - new Vector2(0f, 340f), sky, center, Color.Lerp(sky, Paint.Paper, 0.65f)));
                sb.FillCircle(center + new Vector2(150f, -230f), 40f, island == 0 ? new Color(232, 110, 70) : new Color(255, 244, 214));
            } else {
                sb.BorderCircle(center + new Vector2(150f, -230f), 40f, Paint.Sepia, 1.2f);
            }
            // What's under the waterline doesn't show.
            sb.PushClip(new RectangleF(center.X - 420f, center.Y - 500f, 840f, 510f));
            switch (island) {
                case 0: DrawVolcano(pen, time); break;
                case 1: DrawWhale(pen, time); break;
                case 2: DrawOrchard(pen, time); break;
            }
            sb.PopClip();
            DrawSea(sb, center, isPainted, time);
        }

        private static void DrawVolcano(Pen pen, float time) {
            for (int i = 6; i >= 0; i--) {
                float t = (i + time * 0.35f) % 7f / 7f;
                Vector2 at = new(-14f + 74f * t * t + MathF.Sin(i * 2f + time * 0.3f) * 8f, -238f - 118f * t);
                pen.Circle(at, 15f + 30f * t, Color.Lerp(new Color(150, 84, 74), new Color(196, 172, 160), t), 1f - t * 0.75f);
            }
            Vector2[] mountain = [new(-250f, 12f), new(-172f, -34f), new(-112f, -116f), new(-52f, -226f), new(-34f, -238f), new(-10f, -226f), new(14f, -238f), new(34f, -222f), new(88f, -124f), new(150f, -46f), new(232f, 12f)];
            pen.Polygon(mountain, new Color(150, 84, 66));
            pen.Polygon([new(14f, -238f), new(34f, -222f), new(88f, -124f), new(150f, -46f), new(232f, 12f), new(66f, 12f), new(50f, -70f), new(22f, -130f)], new Color(104, 56, 58));
            Color lava = new(248, 146, 62);
            pen.Stroke([new(-14f, -226f), new(-20f, -176f), new(-2f, -132f), new(-30f, -82f), new(-20f, -36f), new(-46f, 8f)], 7f, lava);
            pen.Stroke([new(-6f, -140f), new(24f, -104f), new(26f, -60f)], 4f, lava);
            for (int i = 0; i < 4; i++) pen.Line(new(-140f + i * 22f, -26f - i * 32f), new(-120f + i * 20f, 2f - i * 28f));
            for (int i = 0; i < 9; i++) pen.Palm(new Vector2(-214f + i * 21f + (i > 3 ? 170f : 0f), 6f - i % 3 * 6f), 32f + i % 3 * 8f, i % 2 == 0 ? 1f : -1f);
        }

        private static void DrawWhale(Pen pen, float time) {
            float bob = MathF.Sin(time * 0.8f) * 6f;
            pen.Move(new Vector2(0f, bob));
            float spray = 0.6f + 0.4f * MathF.Sin(time * 1.6f);
            for (int side = -1; side <= 1; side += 2) {
                for (int i = 0; i < 3; i++) {
                    float reach = 14f + i * 15f;
                    pen.Stroke([new(-176f, -72f), new(-176f + side * reach * 0.4f, -72f - (58f - i * 9f) * spray), new(-176f + side * reach, -72f - (64f - i * 15f) * spray), new(-176f + side * reach * 1.5f, -72f - (40f - i * 13f) * spray)], 2.2f, new Color(150, 200, 214));
                }
            }
            pen.Path([new(196f, -6f), new(236f, -46f), new(238f, -92f), new(206f, -120f), new(250f, -116f), new(262f, -98f), new(282f, -124f), new(322f, -122f), new(286f, -92f), new(274f, -44f), new(236f, 24f)], new Color(56, 98, 124));
            pen.Path([new(-268f, 30f), new(-272f, -26f), new(-236f, -66f), new(-160f, -82f), new(-20f, -80f), new(110f, -58f), new(210f, -20f), new(240f, 30f)], new Color(66, 112, 138));
            pen.Path([new(-270f, 34f), new(-264f, 2f), new(-200f, 14f), new(-90f, 24f), new(20f, 40f)], new Color(214, 222, 212));
            for (int i = 0; i < 5; i++) pen.Line(new(-250f + i * 9f, 8f + i * 5f), new(-120f + i * 12f, 22f + i * 4f));
            pen.Circle(new Vector2(-206f, -12f), 5f, Paint.Ink);
            // A village that never stays in the same place.
            pen.Path([new(-118f, -76f), new(-88f, -104f), new(-10f, -112f), new(70f, -96f), new(116f, -56f), new(0f, -66f)], new Color(136, 160, 92));
            Color[] roofs = [Paint.Red, Paint.Ochre, new(176, 90, 110), Paint.Red];
            for (int i = 0; i < 4; i++) {
                Vector2 foot = new(-74f + i * 38f, -100f + MathF.Abs(i - 1.3f) * 4f);
                float tall = 30f + i % 2 * 15f;
                pen.Polygon([foot + new Vector2(-13f, 0f), foot + new Vector2(-13f, -tall), foot + new Vector2(13f, -tall), foot + new Vector2(13f, 0f)], new Color(246, 230, 200));
                pen.Polygon([foot + new Vector2(-18f, -tall), foot + new Vector2(0f, -tall - 23f), foot + new Vector2(18f, -tall)], roofs[i]);
                pen.Polygon([foot + new Vector2(-4f, -tall + 7f), foot + new Vector2(4f, -tall + 7f), foot + new Vector2(4f, -tall + 18f), foot + new Vector2(-4f, -tall + 18f)], new Color(250, 196, 92));
            }
            pen.Tree(new Vector2(-104f, -90f), 30f);
            pen.Tree(new Vector2(80f, -86f), 34f);
        }

        private static void DrawOrchard(Pen pen, float time) {
            pen.Path([new(-226f, 14f), new(-180f, -24f), new(-92f, -46f), new(20f, -50f), new(126f, -38f), new(204f, -10f), new(232f, 14f)], new Color(150, 168, 96));
            pen.Path([new(-34f, -40f), new(-20f, -92f), new(-26f, -150f), new(-60f, -196f), new(-38f, -200f), new(-8f, -168f), new(4f, -214f), new(22f, -212f), new(22f, -164f), new(62f, -196f), new(74f, -186f), new(34f, -138f), new(30f, -90f), new(52f, -38f)], new Color(134, 92, 66));
            for (int i = 0; i < 3; i++) pen.Line(new(-8f + i * 11f, -62f), new(-10f + i * 12f, -138f));
            float sway = MathF.Sin(time * 0.7f) * 4f;
            Vector2[] crowns = [new(-128f, -190f), new(130f, -196f), new(-70f, -258f), new(78f, -262f), new(2f, -296f), new(2f, -226f)];
            Span<Vector2> leaves = stackalloc Vector2[18];
            for (int i = 0; i < crowns.Length; i++) {
                Vector2 at = crowns[i] + new Vector2(sway * (1f + i % 3 * 0.4f), 0f);
                for (int k = 0; k < leaves.Length; k++) leaves[k] = at + Vector2.Rotate(new Vector2(k % 2 == 0 ? 70f : 57f, 0f), MathHelper.TwoPi * k / leaves.Length + i) * new Vector2(1f, 0.74f);
                pen.Path(leaves, i % 2 == 0 ? new Color(104, 142, 84) : new Color(128, 162, 90));
                for (int k = 0; k < 5; k++) {
                    Vector2 fruit = at + Vector2.Rotate(new Vector2(15f + k * 8f, 0f), k * 2.4f + i) * new Vector2(1f, 0.7f);
                    pen.Circle(fruit, 5.5f, k % 2 == 0 ? Paint.Red : Paint.Ochre);
                }
            }
            // Someone has to pick them.
            pen.Line(new(70f, -30f), new(104f, -148f));
            pen.Line(new(86f, -28f), new(118f, -146f));
            for (int i = 0; i < 6; i++) pen.Line(new(73.5f + i * 5.7f, -45f - i * 18f), new(88.5f + i * 5.4f, -43f - i * 18f));
            pen.Polygon([new(-128f, -30f), new(-124f, -52f), new(-88f, -52f), new(-84f, -30f)], new Color(190, 138, 82));
            for (int i = 0; i < 3; i++) pen.Circle(new Vector2(-117f + i * 11f, -55f), 6f, Paint.Red);
            pen.Tree(new Vector2(-172f, -22f), 34f);
            pen.Tree(new Vector2(172f, -16f), 30f);
        }

        private static void DrawSea(ShapeBatch sb, Vector2 center, bool isPainted, float time) {
            if (isPainted) {
                sb.FillRectangle(center + new Vector2(-420f, 8f), new Vector2(840f, 260f), new Gradient(center, new Color(84, 160, 164), center + new Vector2(0f, 150f), new Color(38, 98, 122)));
            }
            Color c = isPainted ? new Color(226, 240, 230) : Paint.Ink;
            Span<Vector2> wave = stackalloc Vector2[7];
            for (int row = 0; row < 6; row++) {
                for (int i = 0; i < 7; i++) {
                    float x = -276f + i * 88f + row % 2 * 44f + MathF.Sin(time * 0.6f + row) * 9f;
                    float edge = 1f - MathF.Abs(x) / 330f;
                    if (edge <= 0f || !isPainted && row > 3) continue;
                    for (int k = 0; k < wave.Length; k++) wave[k] = center + new Vector2(x + k * 7f, 16f + row * 17f - MathF.Sin(MathF.PI * k / 6f) * (5f + 2f * MathF.Sin(time * 1.5f + i + row)));
                    sb.FillPath(wave, 1.1f, new Color(c, MathF.Min(edge * 2f, 1f) * (isPainted ? 0.75f : 0.7f - row * 0.15f)));
                }
            }
        }

        /// <summary>Draws in color or only the outlines. Either way the shapes cover what's behind them.</summary>
        private struct Pen(ShapeBatch sb, Vector2 origin, bool isPainted) {
            public void Move(Vector2 by) => _origin += by;

            public readonly void Polygon(ReadOnlySpan<Vector2> points, Color c) {
                Span<Vector2> moved = stackalloc Vector2[points.Length];
                for (int i = 0; i < points.Length; i++) moved[i] = _origin + points[i];
                sb.DrawShape(moved, Fill(c), Outline, 2.4f);
            }
            public readonly void Path(ReadOnlySpan<Vector2> points, Color c) {
                Span<Vector2> moved = stackalloc Vector2[points.Length];
                for (int i = 0; i < points.Length; i++) moved[i] = _origin + points[i];
                sb.DrawSmooth(moved, Fill(c), Outline, 2.4f);
            }
            public readonly void Stroke(ReadOnlySpan<Vector2> points, float radius, Color c) {
                Span<Vector2> moved = stackalloc Vector2[points.Length];
                for (int i = 0; i < points.Length; i++) moved[i] = _origin + points[i];
                sb.DrawPath(moved, radius, Fill(c), Outline, isPainted ? 0f : MathF.Min(radius, 1.4f));
            }
            public readonly void Line(Vector2 a, Vector2 b) => sb.FillLine(_origin + a, _origin + b, 0.9f, Outline);
            public readonly void Circle(Vector2 at, float radius, Color c, float alpha = 1f) {
                sb.DrawCircle(_origin + at, radius, new Color(Fill(c), alpha), new Color(Outline, alpha), 1.5f);
            }
            public readonly void Tree(Vector2 foot, float height) {
                Line(foot, foot - new Vector2(0f, height * 0.5f));
                sb.DrawEllipse(_origin + foot - new Vector2(0f, height * 0.75f), height * 0.32f, height * 0.46f, Fill(Paint.Green), Outline, 1.6f);
            }
            public readonly void Palm(Vector2 foot, float height, float lean) {
                Vector2 top = foot + new Vector2(lean * height * 0.25f, -height);
                Stroke([foot, foot + new Vector2(lean * height * 0.05f, -height * 0.5f), top], 1.8f, new Color(120, 80, 60));
                for (int i = 0; i < 5; i++) {
                    Vector2 way = Vector2.Rotate(new Vector2(height * 0.46f, 0f), -MathF.PI * (i / 4f * 1.3f - 0.15f));
                    sb.FillPath([_origin + top, _origin + top + way * 0.6f - new Vector2(0f, 4f), _origin + top + way + new Vector2(0f, 4f)], [1.2f, 2.4f, 0.5f], isPainted ? new Color(78, 124, 80) : Outline);
                }
            }

            private readonly Color Fill(Color c) => isPainted ? c : new Color(242, 230, 205);
            private readonly Color Outline => isPainted ? Color.Lerp(Paint.Ink, Color.Black, 0.1f) : Paint.Ink;
            private Vector2 _origin = origin;
        }
    }
}
