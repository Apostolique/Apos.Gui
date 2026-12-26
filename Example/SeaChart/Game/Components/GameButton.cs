using System;
using System.Runtime.CompilerServices;
using Apos.Gui;
using Apos.Tweens;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>
    /// A button for menus where there's always one thing lit up. The mouse moves the focus instead of having a highlight of its own,
    /// so a mouse and a gamepad show the same thing.
    /// </summary>
    public class GameButton : Button {
        public GameButton(long id) : base(id) {
            _glow = new(0f, 260, Easing.QuadOut, GuiHelper.Clock);
        }

        public string Text { get; set; } = "";
        public bool IsEnabled { get; set; } = true;
        public bool IsSelected { get; set; }
        /// <summary>Goes to 1 while it has focus and back to 0 after.</summary>
        public float Glow => _glow.Value;

        public override void UpdateInput(GameTime gameTime) {
            IsFocusable = IsEnabled;
            if (!IsEnabled) return;

            base.UpdateInput(gameTime);
            FollowMouse(this, Interaction);
        }
        public override void Update(GameTime gameTime) {
            _glow.Target = IsFocused ? 1f : 0f;
            base.Update(gameTime);
        }
        public override void UpdatePrefSize(GameTime gameTime) {
            base.UpdatePrefSize(gameTime);
            if (Child == null) PrefSize = _size;
        }

        /// <summary>Focuses a component when the mouse moves over it. A mouse that's only resting there leaves the focus to the keyboard.</summary>
        public static void FollowMouse(IComponent c, Interaction i) {
            if (i.Hovered && !c.IsFocused && c.Root.Mouse != c.Root.OldMouse) c.Root.GrabFocus(c);
        }

        private readonly EasedValue<float> _glow;
        private Vector2 _size;

        /// <summary>A button without a child. The look draws everything.</summary>
        public static GameButton Put(string text, Vector2 size, Action<GameButton> look, bool isEnabled = true, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            GameButton b = IMGUI.Put(id, isAbsoluteId, file, id => new GameButton(id));
            b.Text = text;
            b.IsEnabled = isEnabled;
            b.IsFocusable = isEnabled;
            b._size = size;
            b.Look = c => look((GameButton)c);
            return b;
        }
    }
}
