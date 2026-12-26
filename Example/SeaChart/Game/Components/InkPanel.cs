using System.Runtime.CompilerServices;
using Apos.Gui;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>A place on the chart where a bottle of ink tipped over.</summary>
    /// <param name="Anchor">Where the ink goes, as a part of the screen, once the camera is there.</param>
    /// <param name="Camera">Where the camera goes to look at it.</param>
    /// <param name="BottleAngle">Which way the bottle points.</param>
    public record InkSpot(Spill Spill, Vector2 Anchor, float Camera, Color Color, Depths.Life Life, float BottleAngle) {
        /// <summary>The same color with less water in it.</summary>
        public Color Dark => Color.Lerp(Color, Color.Black, 0.55f);
        /// <summary>The middle of the ink on the screen.</summary>
        public Vector2 CenterOn(Vector2 screen, float camera) => screen * Anchor + new Vector2(Camera - camera, 0f);
    }

    /// <summary>
    /// A column of components on spilled ink. The ink is a mask, so the text shows up where the ink has reached.
    /// It belongs to the paper, so it moves away with it when the camera leaves.
    /// </summary>
    public class InkPanel(long id, InkSpot spot) : Vertical(id) {
        public bool IsOpen { get; set; }

        public override void Update(GameTime gameTime) {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _time += seconds;
            spot.Spill.Update(seconds, IsOpen);
            base.Update(gameTime);
        }
        public override void UpdateLayout(GameTime gameTime) {
            XY = Root.Size * spot.Anchor - Size / 2f;
            Clip = Bounds;
            base.UpdateLayout(gameTime);
        }
        public override void Draw(GameTime gameTime) {
            if (!spot.Spill.IsWet) return;

            var sb = GuiHelper.ShapeBatch;
            Vector2 center = Bounds.Center;
            // The water ahead of the ink is outside of the mask.
            spot.Spill.DrawRim(sb, center, spot.Dark);
            sb.PushMask();
            spot.Spill.Draw(sb, center, Color.White);
            sb.ApplyMask();
            Depths.Draw(sb, center, spot.Spill.Radius, spot.Color, spot.Life, _time);
            spot.Spill.DrawRim(sb, center, spot.Dark);
            base.Draw(gameTime);
            sb.PopMask();
            Bottle.Draw(sb, center + spot.Spill.Source, spot.BottleAngle, spot.Color);
        }

        private float _time;

        public static InkPanel Push(InkSpot spot, bool isOpen, float camera, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            InkPanel p = IMGUI.Push(id, isAbsoluteId, file, id => new InkPanel(id, spot) { Align = CrossAlign.Center });
            p.IsOpen = isOpen;
            p.DrawOffset = new Vector2(spot.Camera - camera, 0f);
            return p;
        }
    }
}
