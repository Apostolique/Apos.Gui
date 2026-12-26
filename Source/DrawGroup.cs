using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace Apos.Gui {
    /// <summary>
    /// How parents hand input and drawing to a child that's a group with a <see cref="IParent.DrawOffset"/> or an <see cref="IParent.Opacity"/>.
    /// Everything in a group stays where the layout put it. For input, the pointer moves the other way instead. While it draws,
    /// the components move for real, so any look follows without knowing about it.
    /// </summary>
    internal static class DrawGroup {
        /// <summary>How far a component is drawn from where its own parent put it.</summary>
        public static Vector2 OffsetOf(IComponent c) => c is IParent p ? p.DrawOffset : Vector2.Zero;
        /// <summary>How far a component is drawn from its position. The root's offset is part of the UI's matrix.</summary>
        public static Vector2 TotalOffset(IComponent c) {
            Vector2 total = Vector2.Zero;
            for (IComponent? p = c; p != null && p.Parent != null; p = p.Parent) {
                total += OffsetOf(p);
            }
            return total;
        }
        /// <summary>The clip a parent gives a child that's drawn at an offset, in the coordinates the child is laid out in.</summary>
        public static RectangleF ClipFrom(IParent parent, Vector2 offset) => Move(parent.ContentClip, -offset);
        public static RectangleF Move(RectangleF r, Vector2 by) => new(r.X + by.X, r.Y + by.Y, r.Width, r.Height);

        public static void UpdateInput(IComponent c, GameTime gameTime) {
            if (c.IgnoresInput) return;

            Vector2 offset = OffsetOf(c);
            if (offset == Vector2.Zero) {
                c.UpdateInput(gameTime);
                return;
            }

            IMGUI ui = c.Root;
            Vector2 before = ui.InputOffset;
            ui.InputOffset += offset;
            c.UpdateInput(gameTime);
            ui.InputOffset = before;
        }
        public static void Draw(IComponent c, GameTime gameTime) {
            IParent? p = c as IParent;
            float opacity = (p?.Opacity ?? 1f) * FadeOf(c);
            if (!(opacity > 0f)) return;

            Vector2 offset = OffsetOf(c);
            if (offset == Vector2.Zero && opacity >= 1f) {
                c.Draw(gameTime);
                return;
            }

            IMGUI ui = c.Root;
            int moved = p != null ? ui.MoveGroup(p, offset) : 0;
            float before = ui.PushOpacity(opacity);
            c.Draw(gameTime);
            ui.PopOpacity(opacity, before);
            if (p != null) ui.MoveBack(moved);
        }
        /// <summary>How opaque being disabled makes a component. What's in a disabled parent already fades with it.</summary>
        public static float FadeOf(IComponent c) {
            return c.IsDisabled && (c.Parent == null || !IMGUI.IsInDisabled(c.Parent)) ? Theme.DisabledOpacity : 1f;
        }
    }
}
