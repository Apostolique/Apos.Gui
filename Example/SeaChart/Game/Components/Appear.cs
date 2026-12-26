using System.Runtime.CompilerServices;
using Apos.Gui;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>
    /// Fades and slides its child in, without moving anything in the layout. Inside a <see cref="Dock"/>, the child comes out from
    /// behind the edge of the dock since that clips it.
    /// </summary>
    public class Appear(long id) : SingleParent(id) {
        /// <param name="t">From 0, where the child is hidden, to 1.</param>
        /// <param name="from">Where the child comes from, relative to where it ends up.</param>
        /// <param name="fades">Turn it off for something that only slides.</param>
        public static Appear Put(float t, Vector2 from, bool fades = true, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            Appear a = IMGUI.Push(id, isAbsoluteId, file, id => new Appear(id), 1);
            a.DrawOffset = from * (1f - t);
            a.Opacity = fades ? t : t > 0f ? 1f : 0f;
            return a;
        }
    }
}
