using System;
using Apos.Input;
using Apos.Tweens;
using Microsoft.Xna.Framework;
using MonoGame.Extended;
using Track = Apos.Input.Track;

namespace Apos.Gui {
    /// <summary>Which way a stack lines up its children.</summary>
    public enum Orientation {
        /// <summary>From left to right.</summary>
        Horizontal,
        /// <summary>From top to bottom.</summary>
        Vertical
    }

    /// <summary>How children line up across a stack. Across a vertical stack is left to right, across a horizontal one is top to bottom.</summary>
    public enum CrossAlign {
        /// <summary>Left, or top for a horizontal stack.</summary>
        Start,
        /// <summary>In the middle.</summary>
        Center,
        /// <summary>Right, or bottom for a horizontal stack.</summary>
        End,
        /// <summary>Children take the stack's whole width, or its whole height for a horizontal stack.</summary>
        Stretch
    }

    /// <summary>
    /// Lines up its children one after the other, with spacing between them and padding around them.
    /// When they don't fit it scrolls with the mouse wheel, a scrollbar, or a touch drag.
    /// </summary>
    public class StackPanel : ListParent {
        /// <summary>Creates a stack. <see cref="Vertical.Push"/> and <see cref="Horizontal.Push"/> put one in the UI.</summary>
        public StackPanel(long id, Orientation orientation) : base(id) {
            Orientation = orientation;
            // Smooth keeps the speed of a scroll that's still going, so quick wheel notches flow into each other.
            _easedOffsetX = new(0f, (from, to) => GetDuration(from, to, ScrollSpeed, ScrollMaxDuration), Easing.ExpoOut, GuiHelper.Clock) { Smooth = true };
            _easedOffsetY = new(0f, (from, to) => GetDuration(from, to, ScrollSpeed, ScrollMaxDuration), Easing.ExpoOut, GuiHelper.Clock) { Smooth = true };
        }

        /// <summary>Which way the children line up.</summary>
        public Orientation Orientation { get; set; }
        /// <summary>Space between two children, in UI units.</summary>
        public float Spacing { get; set; } = 0f;
        /// <summary>Space around the children, in UI units.</summary>
        public float Padding { get; set; } = 0f;
        /// <summary>How the children line up across the stack.</summary>
        public CrossAlign Align { get; set; } = CrossAlign.Start;

        /// <summary>How far the children are scrolled sideways, in UI units. It's 0 or less. Setting it eases there.</summary>
        public float OffsetX {
            get => _offsetX;
            set => _easedOffsetX.Target = ClampOffsetX(value);
        }
        /// <summary>How far the children are scrolled up, in UI units. It's 0 or less. Setting it eases there.</summary>
        public float OffsetY {
            get => _offsetY;
            set => _easedOffsetY.Target = ClampOffsetY(value);
        }
        /// <summary><see cref="OffsetX"/> and <see cref="OffsetY"/> together.</summary>
        public Vector2 OffsetXY {
            get => new(OffsetX, OffsetY);
            set {
                OffsetX = value.X;
                OffsetY = value.Y;
            }
        }
        /// <summary>How big the children are together, padding and spacing included. Can be bigger than the stack.</summary>
        public Vector2 ContentSize { get; protected set; }
        /// <summary>The bigger of the stack's width and <see cref="ContentSize"/>'s.</summary>
        public float FullWidth => MathF.Max(ContentSize.X, Width);
        /// <summary>The bigger of the stack's height and <see cref="ContentSize"/>'s.</summary>
        public float FullHeight => MathF.Max(ContentSize.Y, Height);
        /// <summary><see cref="FullWidth"/> and <see cref="FullHeight"/> together.</summary>
        public Vector2 FullSize => new(FullWidth, FullHeight);
        /// <summary>
        /// Whether the stack scrolls when its children don't fit. When it's off, the ones that don't fit are cut, and drags go to the parents around it.
        /// Neither the focus nor <see cref="OffsetXY"/> scrolls it then.
        /// </summary>
        public bool Scrolls { get; set; } = true;
        /// <summary>The children don't fit along the stack's direction, and <see cref="Scrolls"/> is on.</summary>
        public bool CanScroll => Scrolls && MainOf(ContentSize) > MainOf(Size) + 0.5f;

        /// <summary>How far one wheel notch scrolls, in UI units.</summary>
        public float ScrollIncrement { get; set; } = 50f;
        /// <summary>How fast a scroll eases to where it's going, in UI units per millisecond.</summary>
        public float ScrollSpeed { get; set; } = 0.25f;
        /// <summary>The longest a scroll takes to get where it's going, in milliseconds.</summary>
        public double ScrollMaxDuration { get; set; } = 1000;

        /// <summary>Whether a scrollbar shows when the children don't fit.</summary>
        public bool ShowScrollbar { get; set; } = true;
        /// <summary>How thick the scrollbar is, in UI units.</summary>
        public float ScrollbarThickness { get; set; } = 6f;
        /// <summary>Space between the children and the scrollbar, in UI units.</summary>
        public float ScrollbarGap { get; set; } = 4f;
        /// <summary>
        /// Room kept beside the children for the scrollbar while the stack scrolls, so it doesn't cover them.
        /// It's part of the preferred size too, so a parent with room to spare widens the stack instead.
        /// </summary>
        public float ScrollbarRoom => _showsScrollbar ? ScrollbarThickness + ScrollbarGap : 0f;
        /// <summary>Dragging the scrollbar thumb.</summary>
        public Interaction ScrollbarInteraction { get; } = new() { GrabsFocus = false, UsesFocusButton = false, KeepsDrag = true, WorksDisabled = true };
        /// <summary>A touch drag that scrolls the stack. It starts between the children, or on one of them once <see cref="TakeDrag"/> takes it over.</summary>
        public Interaction DragInteraction { get; } = new() { GrabsFocus = false, UsesFocusButton = false, UsesMouse = false, WorksDisabled = true };

        /// <summary>Draws this stack's scrollbar. Null uses <see cref="DefaultScrollbarLook"/>.</summary>
        public Action<StackPanel>? ScrollbarLook { get; set; }
        /// <summary>Draws every scrollbar that doesn't have its own <see cref="ScrollbarLook"/>.</summary>
        public static Action<StackPanel> DefaultScrollbarLook { get; set; } = DrawDefaultScrollbar;

        /// <summary>Where the scrollbar thumb is, in UI coordinates. Empty when nothing scrolls.</summary>
        public RectangleF ScrollbarThumb {
            get {
                if (!CanScroll) return RectangleF.Empty;

                // The thumb moves inside the padding, in the room kept for it beside the children.
                float track = MathF.Max(MainOf(Size) - Padding * 2f, 0f);
                float length = MathF.Min(MathF.Max(track * MainOf(Size) / MainOf(ContentSize), 20f), track);
                float along = Padding + -MainOffset / (MainOf(ContentSize) - MainOf(Size)) * (track - length);
                return IsVertical
                    ? new RectangleF(Right - Padding - ScrollbarThickness, Top + along, ScrollbarThickness, length)
                    : new RectangleF(Left + along, Bottom - Padding - ScrollbarThickness, length, ScrollbarThickness);
            }
        }

        /// <inheritdoc/>
        public override void UpdateInput(GameTime gameTime) {
            base.UpdateInput(gameTime);

            // Only a stack that can scroll takes the wheel, so an outer stack still gets it.
            if (CanScroll && Root.Bindings.UsesPointer && Clip.Contains(Root.Mouse) && Track.MouseCondition.Scrolled()) {
                // A wheel notch is 120. Touchpads send smaller steps, which scroll smoothly.
                MainEasedOffset.Target = ClampMain(MainEasedOffset.Target + MouseCondition.ScrollDelta / 120f * ScrollIncrement);
            }

            if (ShowScrollbar && CanScroll || ScrollbarInteraction.Pressed) {
                RectangleF thumb = ScrollbarThumb;
                ScrollbarInteraction.UpdateInput(this, thumb);
                if (ScrollbarInteraction.JustPressed) {
                    _scrollDragStart = MainOffset;
                }
                if (ScrollbarInteraction.Pressed && CanScroll) {
                    float track = MainOf(Size) - Padding * 2f;
                    float moved = MainOf(ScrollbarInteraction.Position - ScrollbarInteraction.PressPosition);
                    SnapOffset(_scrollDragStart - moved * (MainOf(ContentSize) - MainOf(Size)) / MathF.Max(track - MainOf(thumb.Size), 1f));
                }
            }

            if (CanScroll || DragInteraction.Pressed) {
                DragInteraction.UpdateInput(this);
                if (DragInteraction.JustPressed) {
                    _scrollDragStart = MainOffset;
                }
                if (DragInteraction.Pressed) {
                    SnapOffset(_scrollDragStart + MainOf(DragInteraction.Position - DragInteraction.PressPosition));
                }
            }
        }

        /// <summary>
        /// Takes over drags that go along the stack while it can scroll. At the end of its content, a parent that can scroll
        /// that way gets the drag instead. When it gets to the end during a drag, only a <see cref="Pager"/> gets the rest of it.
        /// </summary>
        public override Interaction? TakeDrag(Vector2 drag, bool evenAtEnd) {
            if (!CanScroll || MathF.Abs(MainOf(drag)) <= MathF.Abs(CrossOf(drag))) return null;

            bool hasRoom = MathF.Abs(ClampMain(MainOffset + MathF.Sign(MainOf(drag))) - MainOffset) > 0.5f;
            return hasRoom || evenAtEnd ? DragInteraction : null;
        }

        /// <summary>How far a touch at this position would drag the children past the end of the scroll. Zero when it doesn't.</summary>
        internal Vector2 PastEnd(Vector2 at) {
            // The start of a drag that was just taken over isn't saved yet.
            float start = DragInteraction.JustPressed ? MainOffset : _scrollDragStart;
            float offset = start + MainOf(at - DragInteraction.PressPosition);
            return FromMainCross(offset - ClampMain(offset), 0f);
        }
        /// <summary>Scrolls all the way in a direction and lets go of the drag.</summary>
        internal void EndDrag(Vector2 direction) {
            SnapOffset(MainOf(direction) > 0f ? float.MaxValue : float.MinValue);
            DragInteraction.Cancel();
        }

        /// <inheritdoc/>
        public override void UpdatePrefSize(GameTime gameTime) {
            float main = 0f;
            float cross = 0f;
            int count = 0;

            foreach (var c in _children) {
                c.UpdatePrefSize(gameTime);
                main += MainOf(c.PrefSize);
                cross = MathF.Max(CrossOf(c.PrefSize), cross);
                count++;
            }

            main += Spacing * Math.Max(count - 1, 0) + Padding * 2f;
            cross += Padding * 2f;

            ContentSize = FromMainCross(main, cross);
            PrefSize = FromMainCross(main, cross + ScrollbarRoom);
        }
        /// <inheritdoc/>
        public override void UpdateLayout(GameTime gameTime) {
            MainEasedOffset.Target = ClampMain(MainEasedOffset.Target);

            // That speed can carry a scroll a bit past its target, which shouldn't show past the ends of the content.
            _offsetX = ClampOffsetX(_easedOffsetX.Value);
            _offsetY = ClampOffsetY(_easedOffsetY.Value);

            // Whether it scrolls is only known now, and the room for the scrollbar changes the preferred size.
            bool showsScrollbar = ShowScrollbar && CanScroll;
            if (showsScrollbar != _showsScrollbar) {
                _showsScrollbar = showsScrollbar;
                Root?.InvalidateLayout();
            }

            float innerCross = MathF.Max(CrossOf(Size) - Padding * 2f - ScrollbarRoom, 0f);
            float current = Padding;
            foreach (var c in _children) {
                float main = MainOf(c.PrefSize);
                float cross = Align == CrossAlign.Stretch ? innerCross : MathF.Min(CrossOf(c.PrefSize), innerCross);
                float crossAt = Padding + Align switch {
                    CrossAlign.Center => (innerCross - cross) / 2f,
                    CrossAlign.End => innerCross - cross,
                    _ => 0f,
                };

                c.XY = XY + OffsetXY + FromMainCross(current, crossAt);
                c.Size = FromMainCross(main, cross);
                LayoutChild(c, gameTime);

                current += main + Spacing;
            }
        }

        /// <inheritdoc/>
        public override void Draw(GameTime gameTime) {
            base.Draw(gameTime);

            if (ShowScrollbar && CanScroll) {
                (ScrollbarLook ?? DefaultScrollbarLook)(this);
            }
        }

        /// <summary>A rounded thumb that brightens while hovered or dragged.</summary>
        public static void DrawDefaultScrollbar(StackPanel s) {
            RectangleF thumb = s.ScrollbarThumb;
            float light = MathF.Max(s.ScrollbarInteraction.Hover, s.ScrollbarInteraction.Press);
            GuiHelper.ShapeBatch.FillRectangle(thumb.Position, thumb.Size, new Color(Theme.Highlight, 0.25f + 0.35f * light), s.ScrollbarThickness / 2f);
        }

        /// <summary>Scrolls just enough to show the component that got focus, which can be deep inside the child.</summary>
        public override void SendToTop(IComponent c) {
            var (start, end) = GetFocusSpan(c);
            if (start < 0f) {
                MainEasedOffset.Target = ClampMain(MainOffset - start);
            } else if (end > MainOf(Size)) {
                MainEasedOffset.Target = ClampMain(MainOffset - (end - MainOf(Size)));
            }

            base.SendToTop(c);
        }

        /// <summary>Where the focused component shows along the stack, or the whole child when the focus isn't in it.</summary>
        private (float Start, float End) GetFocusSpan(IComponent child) {
            IComponent from = child;
            for (IComponent? f = Root.Focused; f != null; f = f.Parent) {
                if (f == child) from = Root.Focused!;
            }

            float start = MainOf(from.XY);
            float end = start + MainOf(from.Size);
            for (IComponent c = from; ; c = c.Parent!) {
                float offset = MainOf(DrawGroup.OffsetOf(c));
                start += offset;
                end += offset;
                if (c == child) break;

                // A stack in between that scrolls brings it to its closest edge by itself.
                float top = MainOf(c.Parent!.XY);
                float bottom = top + MainOf(c.Parent.Size);
                start = MathHelper.Clamp(start, top, bottom);
                end = MathHelper.Clamp(end, top, bottom);
            }
            return (start - MainOf(XY), end - MainOf(XY));
        }

        /// <summary>Whether the stack goes from top to bottom.</summary>
        protected bool IsVertical => Orientation == Orientation.Vertical;
        /// <summary>The part of a vector along the stack: Y for a vertical stack, X for a horizontal one.</summary>
        protected float MainOf(Vector2 v) => IsVertical ? v.Y : v.X;
        /// <summary>The part of a vector across the stack: X for a vertical stack, Y for a horizontal one.</summary>
        protected float CrossOf(Vector2 v) => IsVertical ? v.X : v.Y;
        /// <summary>Builds a vector from a part along the stack and a part across it.</summary>
        protected Vector2 FromMainCross(float main, float cross) => IsVertical ? new Vector2(cross, main) : new Vector2(main, cross);
        /// <summary>The eased offset along the stack.</summary>
        protected EasedValue<float> MainEasedOffset => IsVertical ? _easedOffsetY : _easedOffsetX;
        /// <summary>The offset along the stack.</summary>
        protected float MainOffset => IsVertical ? _offsetY : _offsetX;
        /// <summary>Keeps an offset along the stack inside the scrollable range.</summary>
        protected float ClampMain(float offset) => IsVertical ? ClampOffsetY(offset) : ClampOffsetX(offset);

        /// <summary>Keeps a sideways offset inside the scrollable range, from 0 down to how far the children overflow.</summary>
        protected virtual float ClampOffsetX(float x) {
            return Scrolls ? MathF.Min(MathF.Max(x, Width - ContentSize.X), 0f) : 0f;
        }
        /// <summary>Keeps a vertical offset inside the scrollable range, from 0 down to how far the children overflow.</summary>
        protected virtual float ClampOffsetY(float y) {
            return Scrolls ? MathF.Min(MathF.Max(y, Height - ContentSize.Y), 0f) : 0f;
        }

        /// <summary>Jumps the offset along the stack's direction, for drags that should follow the pointer exactly.</summary>
        protected void SnapOffset(float offset) {
            MainEasedOffset.Snap(ClampMain(offset));
        }

        /// <summary>How long a scroll from a to b takes at a speed, in milliseconds, capped at maxDuration.</summary>
        protected static double GetDuration(float a, float b, float speed, double maxDuration) {
            return Math.Min(Math.Abs((b - a) / speed), maxDuration);
        }

        /// <summary>Eases <see cref="OffsetX"/>.</summary>
        protected EasedValue<float> _easedOffsetX;
        /// <summary>Eases <see cref="OffsetY"/>.</summary>
        protected EasedValue<float> _easedOffsetY;

        /// <summary>Backs <see cref="OffsetX"/>. The eased offset, clamped in the last layout.</summary>
        protected float _offsetX = 0;
        /// <summary>Backs <see cref="OffsetY"/>. The eased offset, clamped in the last layout.</summary>
        protected float _offsetY = 0;
        /// <summary>The offset along the stack when the current scrollbar or touch drag started.</summary>
        protected float _scrollDragStart = 0;
        /// <summary>Whether the last layout kept room for the scrollbar.</summary>
        protected bool _showsScrollbar = false;
    }
}
