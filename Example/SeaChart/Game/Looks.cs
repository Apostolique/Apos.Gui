using System;
using Apos.Gui;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace GameProject {
    /// <summary>How everything in the menus is drawn. The components themselves come with Apos.Gui or are in the Components folder.</summary>
    public static class Looks {
        /// <summary>For what's written by hand on the paper.</summary>
        public static ShapeFont Italic { get; set; } = null!;

        private static ShapeBatch Sb => GuiHelper.ShapeBatch;
        private static ShapeFont Font => GuiHelper.Font;
        private static readonly Flourish Curl = new();

        public static void SetTheme() {
            Theme.Text = Paint.Foam;
            Theme.Border = Paint.Sepia;
            Theme.Focus = Paint.Red;
            Theme.Highlight = Paint.Red;
            Theme.Panel = Paint.Paper;
            Theme.Surface = Paint.OldPaper;
            Theme.Accent = Paint.Red;
            Theme.Backdrop = new Color(74, 50, 28, 120);
            Theme.BorderThickness = 1.5f;
            Slider.DefaultLook = DrawSlider;
            TabButton.DefaultLook = DrawTab;
            StackPanel.DefaultScrollbarLook = DrawScrollbar;
        }

        /// <summary>A line of the main menu. A brush paints over it when it gets focus.</summary>
        public static void DrawMenuItem(GameButton b) {
            Vector2 center = b.Bounds.Center;
            float half = Paint.MeasureSpaced(Font, b.Text, 36f, 3f).X / 2f + 34f;
            Sb.Brush(center + new Vector2(-half, 3f), center + new Vector2(half, 1f), 19f, Paint.Red, b.Glow);
            Color c = b.IsEnabled ? Color.Lerp(Paint.Foam, Color.White, b.Glow) : new Color(Paint.Mist, 0.4f);
            Sb.DrawCentered(Font, b.Text, center + new Vector2(0f, 2f * b.Interaction.Press), 36f, 3f, c);
        }
        /// <summary>A smaller one for the bottom of a screen that's on ink.</summary>
        public static void DrawInkItem(GameButton b) => DrawSmallItem(b, Paint.Foam, Color.White);
        /// <summary>A smaller one for the bottom of a screen that's on paper.</summary>
        public static void DrawPaperItem(GameButton b) => DrawSmallItem(b, Paint.Ink, Color.White);
        private static void DrawSmallItem(GameButton b, Color color, Color focused) {
            Vector2 center = b.Bounds.Center;
            float half = Paint.MeasureSpaced(Font, b.Text, 28f, 3f).X / 2f + 24f;
            Sb.Brush(center + new Vector2(-half, 2f), center + new Vector2(half, 1f), 15f, Paint.Red, b.Glow);
            Sb.DrawCentered(Font, b.Text, center + new Vector2(0f, 2f * b.Interaction.Press), 28f, 3f, Color.Lerp(color, focused, b.Glow));
        }

        /// <summary>A title over a wave that rolls out from its center.</summary>
        /// <param name="t">From 0 to 1.</param>
        public static void DrawHeading(Canvas c, string text, Color color, float t, float time) {
            Sb.DrawCentered(Font, text, c.Center - new Vector2(0f, 14f), 58f, 6f, color);
            Wave(c.Center.X - 210f * t, c.Center.X + 210f * t, c.Center.Y + 30f, 5f, color, 1.8f, time);
            Wave(c.Center.X - 130f * t, c.Center.X + 130f * t, c.Center.Y + 41f, 4f, new Color(color, 0.5f), 1.3f, time + 2f);
        }
        /// <summary>A line that moves like water and fades out toward its ends.</summary>
        public static void Wave(float left, float right, float y, float height, Color c, float radius, float time) {
            if (right - left < 4f) return;
            float middle = (left + right) / 2f;
            Span<Vector2> points = stackalloc Vector2[64];
            for (int i = 0; i < points.Length; i++) {
                float x = MathHelper.Lerp(left, right, i / (points.Length - 1f));
                points[i] = new Vector2(x, y + WaveAt(x - middle, time) * height);
            }
            Sb.FillPath(points, radius, new Gradient(new Vector2(middle, y), c, new Vector2(right, y), new Color(c, 0f), Paint.WaveFade, Gradient.Shape.Bilinear));
        }
        /// <param name="x">From the middle of the wave. From the screen, it would rush by whenever the wave moves with the camera.</param>
        private static float WaveAt(float x, float time) => MathF.Sin(x * 0.075f + time * 2f) * 0.7f + MathF.Sin(x * 0.031f - time * 1.1f) * 0.3f;

        private static void DrawTab(TabButton t) {
            float light = t.IsFocused ? 1f : t.Interaction.Hover * 0.5f;
            Vector2 center = t.Bounds.Center;
            Sb.Brush(center + new Vector2(-t.Width / 2f - 4f, 2f), center + new Vector2(t.Width / 2f + 8f, 1f), 16f, new Color(Paint.Red, light), light > 0f ? 1f : 0f);
        }
        /// <summary>The water under a row of tabs, with a paper boat that sails to the selected one.</summary>
        /// <param name="speed">How fast the boat goes, so it leans into it.</param>
        public static void DrawTabLine(Canvas c, float boat, float speed, float time) {
            float y = c.Bottom - 12f;
            Wave(c.X, c.Right, y, 4.5f, Paint.Foam, 1.6f, time);
            float x = boat - c.Center.X;
            Vector2 at = new(boat, y - 3f + WaveAt(x, time) * 4.5f);
            float lean = (WaveAt(x + 10f, time) - WaveAt(x - 10f, time)) * 0.2f - MathHelper.Clamp(speed * 0.0016f, -0.35f, 0.35f);
            Vector2 P(float x, float y) => at + Vector2.Rotate(new Vector2(x, y), lean);
            Sb.FillTriangle(P(-12f, -9f), P(0f, -29f), P(0f, -9f), Paint.Foam);
            Sb.FillTriangle(P(0f, -9f), P(0f, -29f), P(12f, -9f), new Color(196, 200, 196));
            Sb.FillShape([P(-24f, -11f), P(24f, -11f), P(14f, 3f), P(-14f, 3f)], Paint.Coral);
        }

        private static void DrawSlider(Slider s) {
            float y = s.Y + s.Height / 2f;
            float left = s.X + 15f, right = s.Right - 15f;
            Vector2 thumb = new(s.ThumbX, y);
            Sb.FillLine(new Vector2(left, y), new Vector2(right, y), 1f, new Color(Paint.Mist, 0.5f));
            for (int i = 0; i <= 10; i++) {
                float x = MathHelper.Lerp(left, right, i / 10f);
                Sb.FillLine(new Vector2(x, y + 9f), new Vector2(x, y + (i % 5 == 0 ? 16f : 12f)), 0.7f, new Color(Paint.Mist, 0.6f));
            }
            Sb.Brush(new Vector2(left, y), thumb, 5f, s.IsFocused ? Paint.Coral : Paint.Mist, 1f);
            float size = 9f + 2.5f * MathF.Max(s.Interaction.Hover, s.Interaction.Press);
            Sb.DrawCircle(thumb, size, s.IsFocused ? Paint.Coral : Paint.Foam, Paint.Foam, 2.5f);
        }
        private static void DrawScrollbar(StackPanel s) {
            var thumb = s.ScrollbarThumb;
            float x = thumb.X + thumb.Width / 2f;
            Sb.FillLine(new Vector2(x, s.Y + 4f), new Vector2(x, s.Bottom - 4f), 0.7f, new Color(Paint.Sepia, 0.6f));
            Color c = Color.Lerp(Paint.Sepia, Paint.Red, MathF.Max(s.ScrollbarInteraction.Hover, s.ScrollbarInteraction.Press));
            Sb.FillPath([new Vector2(x, thumb.Y + 4f), new Vector2(x, thumb.Center.Y), new Vector2(x, thumb.Bottom - 4f)], [1.5f, 3.4f, 1.5f], c);
        }

        /// <summary>The name of a place under its drawing.</summary>
        public static void DrawVoyage(GameButton b, string story, Color tint) {
            float glow = b.Glow;
            Vector2 center = new(b.Bounds.Center.X, b.Y + 28f);
            float half = Paint.MeasureSpaced(Font, b.Text, 36f, 2f).X / 2f + 30f;
            Sb.Brush(center + new Vector2(-half, 2f), center + new Vector2(half, 0f), 20f, tint, glow);
            Sb.DrawCentered(Font, b.Text, center, 36f, 2f, Color.Lerp(Paint.Ink, Color.White, glow));

            float y = b.Y + 80f;
            foreach (string line in story.Split('\n')) {
                Sb.DrawCentered(Italic, line, new Vector2(center.X, y), 27f, 0f, new Color(Paint.Ink, 0.5f + 0.5f * glow));
                y += 31f;
            }
        }

        /// <summary>A page of a book, with a border that was drawn by hand.</summary>
        /// <param name="t">The curls in its corners, from 0 to 1.</param>
        public static void DrawPage(Canvas c, float t) {
            var r = c.Bounds;
            Vector2 size = c.Size, center = r.Center;
            Sb.FillRectangleBlurred(r.Position + new Vector2(10f, 20f), size, new Color(20, 34, 40, 170), 26f, 6f);
            // The pages under it.
            for (int i = 3; i >= 1; i--) Sb.DrawRectangle(r.Position + new Vector2(i * 4f, i * 3.5f), size, Color.Lerp(Paint.Paper, Paint.OldPaper, 0.35f + i * 0.2f), new Color(Paint.Sepia, 0.6f), 1f, 5f);
            Sb.DrawRectangle(r.Position, size, new Gradient(center, new Color(248, 238, 216), center + new Vector2(size.X * 0.62f, 0f), new Color(226, 207, 172), Gradient.Shape.Radial), new Color(Paint.Sepia, 0.8f), 1.2f, 5f);
            // Ruled with a pen, so the lines go a bit too far at the corners.
            Vector2 half = size / 2f - new Vector2(24f);
            for (int side = -1; side <= 1; side += 2) {
                Rule(center + new Vector2(-half.X - 13f, side * half.Y), center + new Vector2(half.X + 11f, side * half.Y));
                Rule(center + new Vector2(side * half.X, half.Y + 12f), center + new Vector2(side * half.X, -half.Y - 14f));
            }
            Sb.BorderRectangle(r.Position + new Vector2(30f), size - new Vector2(60f), new Color(Paint.Ink, 0.6f), 1f);
            for (int i = 0; i < 4; i++) {
                Vector2 side = new(i % 2 == 0 ? -1f : 1f, i < 2 ? -1f : 1f);
                Vector2 corner = center + (size / 2f - new Vector2(24f)) * side;
                Curl.Draw(Sb, corner - new Vector2(16f, 28f) * side, new Vector2(-0.5f, 0.5f) * side, new Color(Paint.Ink, 0.8f), t);
            }
        }
        /// <summary>A line that's heavier where the pen starts.</summary>
        private static void Rule(Vector2 from, Vector2 to) => Sb.FillPath([from, Vector2.Lerp(from, to, 0.04f), to], [1.5f, 1.1f, 0.7f], Paint.Ink);
        /// <summary>A ribbon with a title on it.</summary>
        public static void DrawBanner(Canvas c, string text, float t) {
            Vector2 center = c.Center + new Vector2(0f, 6f);
            float half = 150f + 40f * t;
            for (int side = -1; side <= 1; side += 2) {
                Vector2 fold = center + new Vector2(side * half, 0f);
                float tail = 74f * t;
                Sb.DrawShape([fold + new Vector2(-side * 28f, -16f), fold + new Vector2(side * tail, -16f), fold + new Vector2(side * (tail - 20f), 13f), fold + new Vector2(side * tail, 42f), fold + new Vector2(-side * 28f, 42f)], new Color(156, 46, 38), Paint.Ink, 1.6f);
                Sb.FillShape([fold + new Vector2(0f, 29f), fold + new Vector2(-side * 28f, 29f), fold + new Vector2(-side * 28f, 42f)], new Color(90, 24, 26));
            }
            Sb.DrawRectangle(center - new Vector2(half, 30f), new Vector2(half * 2f, 60f), new Gradient(center - new Vector2(0f, 30f), new Color(210, 78, 56), center + new Vector2(0f, 30f), new Color(182, 56, 44)), Paint.Ink, 1.6f);
            Sb.DrawCentered(Font, text, center, 44f, 3f, Paint.Foam);
        }
        public static void DrawSectionTitle(RectangleF c, string text) {
            Sb.DrawCentered(Italic, text, c.Center - new Vector2(0f, 8f), 38f, 0.5f, Paint.Ink);
            Sb.FadedLine(new Vector2(c.Center.X, c.Bottom - 8f), c.Width * 0.45f, 1f, Paint.Red, 0.9f);
        }

        /// <summary>A bookmark that sticks out of the side of the page.</summary>
        public static void DrawBookmark(GameButton b, Color color, Action<Vector2, Color> icon) {
            var r = b.Bounds;
            // It comes out more when it's in use.
            float left = r.X + 20f - 20f * MathF.Max(b.IsSelected ? 1f : 0f, b.Glow * 0.6f);
            Color fill = b.IsSelected ? color : Color.Lerp(color, Paint.Ink, 0.4f - 0.3f * b.Glow);
            Sb.DrawShape([new(left, r.Y), new(r.Right + 6f, r.Y), new(r.Right + 6f, r.Bottom), new(left, r.Bottom), new(left + 15f, r.Center.Y)], fill, Color.Lerp(Paint.Ink, Color.White, b.Glow), 1.6f + b.Glow);
            icon(new Vector2(left + 48f, r.Center.Y), Paint.Foam);
        }
        /// <summary>A paper label.</summary>
        public static void DrawTag(GameButton b) {
            var r = b.Bounds;
            Sb.DrawChamfer(r, new CornerChamfers(12f), Color.Lerp(Paint.Paper, Paint.Red, b.Glow), Paint.Ink, 1.6f);
            Sb.DrawCentered(Font, b.Text, (Vector2)r.Center + new Vector2(0f, 1.5f * b.Interaction.Press), 26f, 2f, Color.Lerp(Paint.Ink, Color.White, b.Glow));
        }
        /// <summary>A round button of the HUD.</summary>
        public static void DrawRound(GameButton b, Action<Vector2, Color> icon) {
            Vector2 center = b.Bounds.Center;
            float radius = b.Width / 2f - 9f + 3f * b.Glow - 3f * b.Interaction.Press;
            Sb.FillEllipseBlurred(center + new Vector2(5f, 10f), radius, radius, new Color(16, 44, 56, 130), 9f);
            Sb.DrawCircle(center, radius, Color.Lerp(Paint.Paper, Paint.Red, b.Glow), Paint.Ink, 2.2f);
            Sb.BorderCircle(center, radius - 6f, new Color(Color.Lerp(Paint.Sepia, Color.White, b.Glow), 0.8f), 1.2f, dash: new DashStyle(9f, 5f));
            icon(center, Color.Lerp(Paint.Ink, Color.White, b.Glow));
        }
    }

    public static class Icons {
        private static ShapeBatch Sb => GuiHelper.ShapeBatch;

        public static void Sail(Vector2 at, Color c) {
            Sb.FillLine(at + new Vector2(-1f, -18f), at + new Vector2(-1f, 11f), 1.4f, c);
            Sb.FillTriangle(at + new Vector2(2f, -16f), at + new Vector2(15f, 6f), at + new Vector2(2f, 6f), c);
            Sb.FillTriangle(at + new Vector2(-4f, -11f), at + new Vector2(-4f, 6f), at + new Vector2(-14f, 6f), c);
            Sb.FillShape([at + new Vector2(-16f, 10f), at + new Vector2(16f, 10f), at + new Vector2(10f, 17f), at + new Vector2(-10f, 17f)], c);
        }
        public static void Barrel(Vector2 at, Color c) {
            Sb.FillPath([at + new Vector2(0f, -16f), at, at + new Vector2(0f, 16f)], [9f, 13f, 9f], c, PathJoin.Round, PathCap.Butt);
            foreach (float y in (ReadOnlySpan<float>)[-9f, 9f]) Sb.FillLine(at + new Vector2(-12f, y), at + new Vector2(12f, y), 1.2f, Color.Lerp(c, c.R > 128 ? Color.Black : Color.White, 0.5f));
        }
        public static void Bowl(Vector2 at, Color c) {
            Sb.FillPie(at + new Vector2(0f, -1f), 0f, MathF.PI, 16f, c);
            Sb.FillRectangle(at + new Vector2(-7f, 13f), new Vector2(14f, 3f), c);
            for (int i = -1; i <= 1; i++) Sb.FillPath([at + new Vector2(i * 7f, -5f), at + new Vector2(i * 7f + 2f, -9f), at + new Vector2(i * 7f - 1f, -13f), at + new Vector2(i * 7f + 1f, -17f)], 1.1f, c);
        }
        public static void Hammer(Vector2 at, Color c) {
            Sb.FillLine(at + new Vector2(-10f, 13f), at + new Vector2(5f, -5f), 2.4f, c);
            Sb.FillLine(at + new Vector2(-3f, -13f), at + new Vector2(13f, 1f), 5.4f, c);
        }
        public static void Drop(Vector2 at, Color c) {
            Sb.FillCircle(at + new Vector2(0f, 3f), 6.5f, c);
            Sb.FillTriangle(at + new Vector2(0f, -11f), at + new Vector2(5.8f, 0f), at + new Vector2(-5.8f, 0f), c);
        }
        public static void Person(Vector2 at, Color c) {
            Sb.FillCircle(at + new Vector2(0f, -8f), 6.5f, c);
            Sb.FillPie(at + new Vector2(0f, 14f), MathF.PI, MathHelper.TwoPi, 13f, c);
        }
        public static void Hammock(Vector2 at, Color c) {
            Sb.FillPath([at + new Vector2(-16f, -8f), at + new Vector2(-9f, 3f), at + new Vector2(0f, 7f), at + new Vector2(9f, 3f), at + new Vector2(16f, -8f)], [1f, 3f, 4.6f, 3f, 1f], c);
            for (int side = -1; side <= 1; side += 2) Sb.FillLine(at + new Vector2(side * 16f, -14f), at + new Vector2(side * 16f, 12f), 1.4f, c);
        }
        public static void Book(Vector2 at, Color c) {
            Sb.FillPath([at + new Vector2(-17f, -9f), at + new Vector2(-8f, -12f), at + new Vector2(0f, -8f), at + new Vector2(8f, -12f), at + new Vector2(17f, -9f), at + new Vector2(17f, 10f), at + new Vector2(8f, 7f), at + new Vector2(0f, 11f), at + new Vector2(-8f, 7f), at + new Vector2(-17f, 10f)], 1.2f, c, PathJoin.Miter, closed: true);
            Sb.FillLine(at + new Vector2(0f, -8f), at + new Vector2(0f, 11f), 1.1f, c);
            for (int i = 0; i < 3; i++) {
                Sb.FillLine(at + new Vector2(-12f, -5f + i * 4.5f), at + new Vector2(-5f, -5f + i * 4.5f), 0.7f, c);
                Sb.FillLine(at + new Vector2(5f, -5f + i * 4.5f), at + new Vector2(12f, -5f + i * 4.5f), 0.7f, c);
            }
        }
        public static void Anchor(Vector2 at, Color c) {
            Sb.BorderCircle(at + new Vector2(0f, -14f), 5f, c, 2.2f);
            Sb.FillLine(at + new Vector2(0f, -9f), at + new Vector2(0f, 16f), 1.7f, c);
            Sb.FillLine(at + new Vector2(-8f, -4f), at + new Vector2(8f, -4f), 1.5f, c);
            Sb.FillPath([at + new Vector2(-15f, 3f), at + new Vector2(-10f, 12f), at + new Vector2(0f, 16f), at + new Vector2(10f, 12f), at + new Vector2(15f, 3f)], 1.8f, c);
        }
    }
}
