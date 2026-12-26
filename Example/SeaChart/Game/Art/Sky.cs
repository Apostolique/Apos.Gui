using System;
using Apos.Shapes;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>What passes over the chart and the sea.</summary>
    public class Sky {
        /// <summary>From 0 to 1.</summary>
        public float Clouds { get; set; } = 0.5f;
        /// <summary>From 0 to 1.</summary>
        public float Wind { get; set; } = 0.5f;
        public bool HasGulls { get; set; } = true;

        public void Update(float seconds) {
            _drift += seconds * (6f + 90f * Wind);
            _time += seconds;
        }

        public void DrawClouds(ShapeBatch sb, Vector2 size, float camera) {
            int count = (int)MathF.Ceiling(Clouds * 9f);
            for (int i = 0; i < count; i++) {
                float fade = MathF.Min(Clouds * 9f - i, 1f);
                float width = size.X + 1100f;
                float x = ((i * 0.618f % 1f * width + _drift * (0.7f + i % 3 * 0.2f) - camera * 1.2f) % width + width) % width - 550f;
                Vector2 at = new(x, (i * 0.37f % 1f) * size.Y);
                for (int k = 0; k < 5; k++) {
                    Vector2 puff = at + new Vector2((k - 2f) * 105f, MathF.Sin(k * 2.1f + i) * 34f);
                    float r = 104f - MathF.Abs(k - 2f) * 24f;
                    sb.FillEllipseBlurred(puff + new Vector2(60f, 120f), r, r * 0.55f, new Color(70, 52, 34, (int)(16f * fade)), 34f);
                    sb.FillEllipseBlurred(puff, r, r * 0.55f, new Color(255, 251, 240, (int)(96f * fade)), 30f);
                }
            }
        }
        public void DrawGulls(ShapeBatch sb, Vector2 size) {
            if (!HasGulls) return;
            for (int i = 0; i < 6; i++) {
                float t = (_time * (0.028f + 0.03f * Wind) + i * 0.029f + i / 3 * 0.42f) % 1f;
                Vector2 at = new(MathHelper.Lerp(-140f, size.X + 140f, t), size.Y * (0.2f + 0.46f * (i / 3)) + i % 3 * 58f - 220f * t + MathF.Sin(_time * 0.8f + i * 2f) * 16f);
                float scale = 0.75f + 0.16f * (i % 3);
                // They flap for a bit, then they glide.
                float flap = MathF.Sin(_time * 7f + i * 1.7f) * Paint.Clamp01(MathF.Sin(_time * 0.9f + i * 2.4f) + 0.35f);
                Draw(at + new Vector2(24f, 60f), new Color(60, 44, 30, 40));
                Draw(at, Paint.Ink);

                void Draw(Vector2 at, Color c) {
                    for (int side = -1; side <= 1; side += 2) {
                        Vector2 elbow = at + new Vector2(side * 15f, -9f - flap * 8f) * scale;
                        Vector2 tip = at + new Vector2(side * 36f, -2f + flap * 13f) * scale;
                        sb.FillPath([at, Vector2.Lerp(at, elbow, 0.55f) - new Vector2(0f, 2f), elbow, Vector2.Lerp(elbow, tip, 0.5f) - new Vector2(0f, 2.5f), tip], [2.6f * scale, 2.9f * scale, 2.5f * scale, 1.6f * scale, 0.6f], c);
                    }
                }
            }
        }

        private float _drift = 400f;
        private float _time = 12f;
    }
}
