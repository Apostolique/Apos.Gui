using System;
using System.Runtime.CompilerServices;
using Apos.Gui;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>Room in the layout for something that's only drawn, like an ornament or a gauge.</summary>
    public class Canvas(long id) : Component(id) {
        public Action<Canvas>? Look { get; set; }
        public Vector2 Center => Bounds.Center;

        public override void Draw(GameTime gameTime) => Look?.Invoke(this);

        public static Canvas Put(float width, float height, Action<Canvas> look, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            Canvas c = IMGUI.Put(id, isAbsoluteId, file, id => new Canvas(id));
            c.PrefSize = new Vector2(width, height);
            c.Look = look;
            return c;
        }
    }
}
