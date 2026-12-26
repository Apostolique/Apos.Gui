using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Apos.Gui;
using Apos.Shapes;
using Apos.Tweens;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>Picks one value out of a few, with left and right or by pressing its arrows. It wraps around.</summary>
    public class Selector : Component {
        public Selector(long id) : base(id) {
            _slide = new(0f, 220, Easing.QuartOut, GuiHelper.Clock);
        }

        public IReadOnlyList<string> Values { get; set; } = [];
        public int Selected { get; set; }
        public Interaction Interaction { get; } = new();
        public override bool IsFocusable { get; set; } = true;

        public override void UpdateInput(GameTime gameTime) {
            Interaction.UpdateInput(this);
            GameButton.FollowMouse(this, Interaction);

            if (Interaction.Clicked) Move(Interaction.Position.X < Bounds.Center.X && !_fromButton ? -1 : 1);
            _fromButton = Interaction.Source == InteractionSource.Button;
            if (IsFocused) {
                if (Root.Bindings.MoveLeft.Pressed()) Move(-1);
                if (Root.Bindings.MoveRight.Pressed()) Move(1);
            }
        }
        public override void UpdatePrefSize(GameTime gameTime) {
            PrefSize = new Vector2(300f, 44f);
        }

        public override void Draw(GameTime gameTime) {
            float side = Interaction.Position.X < Bounds.Center.X ? -1f : 1f;
            DrawArrow(-1f, side < 0f ? Interaction.Press : 0f);
            DrawArrow(1f, side > 0f ? Interaction.Press : 0f);

            // The old value leaves on one side while the new one comes in from the other.
            float t = _slide.Value;
            GuiHelper.PushClip(new(X + 30f, Y, Width - 60f, Height));
            DrawValue(Selected, -t * 60f, 1f - MathF.Abs(t));
            if (t != 0f) DrawValue(_old, (MathF.Sign(t) - t) * 60f, MathF.Abs(t));
            GuiHelper.PopClip();
        }

        private void DrawValue(int index, float offset, float alpha) {
            Color c = IsFocused ? Color.White : Paint.Foam;
            GuiHelper.ShapeBatch.DrawCentered(GuiHelper.Font, Values[index], (Vector2)Bounds.Center + new Vector2(offset, 0f), 28f, 0f, new Color(c, alpha));
        }
        private void DrawArrow(float side, float press) {
            Vector2 tip = new(side < 0f ? Left + 10f - press * 4f : Right - 10f + press * 4f, Y + Height / 2f);
            Color c = new(IsFocused ? Paint.Coral : Paint.Mist, 0.55f + 0.45f * MathF.Max(Interaction.Hover, press));
            Span<Vector2> points = [tip + new Vector2(-side * 8f, -9f), tip, tip + new Vector2(-side * 8f, 9f)];
            GuiHelper.ShapeBatch.FillPath(points, 1.6f, c);
        }

        private void Move(int direction) {
            _old = Selected;
            Selected = (Selected + direction + Values.Count) % Values.Count;
            _slide.Snap(-direction);
            _slide.Target = 0f;
        }

        private SyncedValue<int> _synced;
        private readonly EasedValue<float> _slide;
        private int _old;
        private bool _fromButton;

        public static Selector Put(ref int selected, IReadOnlyList<string> values, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            Selector s = IMGUI.Put(id, isAbsoluteId, file, id => new Selector(id));
            s.Values = values;
            s.Selected = s._synced.Sync(ref selected, s.Selected, s.IsFocused);
            return s;
        }
    }

    /// <summary>A line of the settings. It names its child, which goes on the right.</summary>
    public class OptionRow : SingleParent {
        public OptionRow(long id) : base(id) {
            _glow = new(0f, 260, Easing.QuadOut, GuiHelper.Clock);
        }

        public string Text { get; set; } = "";

        public override void Update(GameTime gameTime) {
            _glow.Target = Child?.IsFocused == true ? 1f : 0f;
            base.Update(gameTime);
        }
        public override void UpdatePrefSize(GameTime gameTime) {
            base.UpdatePrefSize(gameTime);
            PrefSize = new Vector2(700f, 50f);
        }
        public override void UpdateLayout(GameTime gameTime) {
            if (Child == null) return;
            Child.Size = Child.PrefSize;
            Child.XY = new Vector2(Right - 20f - Child.Width, Y + (Height - Child.Height) / 2f);
            LayoutChild(gameTime);
        }
        public override void Draw(GameTime gameTime) {
            float glow = _glow.Value;
            GuiHelper.ShapeBatch.Brush(new Vector2(X + 18f, Y + Height / 2f + 2f), new Vector2(X + 360f, Y + Height / 2f), 18f, Paint.Red, glow);
            Vector2 text = new(X + 20f + 4f * glow, Y + (Height - GuiHelper.Font.LineHeight * 25f) / 2f);
            GuiHelper.ShapeBatch.DrawSpaced(GuiHelper.Font, Text, text, 25f, 1.5f, Color.Lerp(Paint.Foam, Color.White, glow));
            base.Draw(gameTime);
        }

        private readonly EasedValue<float> _glow;

        /// <summary>The next component put goes on the right of the text.</summary>
        public static OptionRow Put(string text, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            OptionRow r = IMGUI.Push(id, isAbsoluteId, file, id => new OptionRow(id), 1);
            r.Text = text;
            return r;
        }
    }
}
