using System;
using System.Runtime.CompilerServices;
using Apos.Tweens;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace Apos.Gui {
    /// <summary>Where a swipe can start to turn the pages of a <see cref="Pager"/>.</summary>
    public enum SwipeArea {
        /// <summary>On the pager.</summary>
        Pager,
        /// <summary>Anywhere in the popup or the floating window the pager is in. Without one, it's the same as <see cref="Screen"/>.</summary>
        Window,
        /// <summary>Anywhere in the UI, except on a popup or a floating window in front of the pager's own.</summary>
        Screen
    }

    /// <summary>
    /// Shows one page at a time and slides to the next one with a swipe, <see cref="Bindings.PrevPage"/> and <see cref="Bindings.NextPage"/>,
    /// or whatever else changes your variable, like <see cref="Tabs"/>.
    /// </summary>
    public class Pager : ListParent {
        /// <summary>Creates the pager. <see cref="Put"/> calls this on the first frame it's put.</summary>
        public Pager(long id, int selected) : base(id) {
            Selected = selected;
            _goal = selected;
            // A page that's already part of the way there takes less time.
            _position = new(selected, SlideTime, Easing.CubeOut, GuiHelper.Clock);
        }

        /// <summary>Index of the page it shows or slides to.</summary>
        public int Selected { get; protected set; }
        /// <summary>How many pages there are.</summary>
        public int Count { get; protected set; }
        /// <summary>True on the frame the player went to another page.</summary>
        public bool Changed => _synced.Changed;
        /// <summary>
        /// Where the slide is. 1f shows the second page, and 1.5f is halfway between the second and the third.
        /// It goes a bit under 0 or over the last page when a swipe pulls past the ends.
        /// </summary>
        public float Position => _position.Value;

        /// <summary>Space between a page's components, in UI units.</summary>
        public float Spacing { get; set; } = 0f;
        /// <summary>Space around a page's components, in UI units.</summary>
        public float Padding { get; set; } = 0f;
        /// <summary>How a page's components line up from left to right.</summary>
        public CrossAlign Align { get; set; } = CrossAlign.Start;
        /// <summary>
        /// Cuts what's in a page where the page ends. It sets the <see cref="ListParent.ClipChildren"/> of the pages, while the pager's own
        /// is what cuts the pages where the pager ends. Turn both off for something in a page that draws past the pager.
        /// A page that's too tall then shows everything it scrolled away.
        /// </summary>
        public bool ClipPageChildren { get; set; } = true;

        /// <summary>
        /// Fades the pages in and out as they slide. When <see cref="ListParent.ClipChildren"/> is off and there's empty space next to the pager,
        /// the old page would otherwise still show at the end of the slide and then vanish. It sets the <see cref="ListParent.Opacity"/> of the pages.
        /// </summary>
        public bool FadePages { get; set; } = false;

        /// <summary>A swipe that ends at this speed goes to the next page however short it is, in UI units per second.</summary>
        public float FlickSpeed { get; set; } = 500f;
        /// <summary>A slower swipe goes to the next page once it moved this much of the pager's width, from 0 to 1. Otherwise it springs back.</summary>
        public float SwipeDistance { get; set; } = 0.33f;
        /// <summary>
        /// Where a swipe can start. Past the pager itself, taps still click what they land on, and components that use drags keep them.
        /// Your game doesn't get the touches that land on nothing there. The mouse has to start on the pager, on a component, or in a popup or a window,
        /// so your game still gets the presses that land on nothing.
        /// </summary>
        /// <remarks>
        /// A swipe that starts on another pager doesn't turn this one's pages. When more than one pager could take a swipe,
        /// the closest to where it started does. A <see cref="Popup"/> comes before what's behind it though, so when its pager uses the
        /// whole screen, a pager behind it doesn't get any swipes.
        /// </remarks>
        public SwipeArea SwipeArea { get; set; } = SwipeArea.Pager;
        /// <summary>How long it takes to slide to another page, in milliseconds.</summary>
        public double SlideDuration { get; set; } = 300;
        /// <summary>The swipe. A finger or the mouse can start it on a component or between them. Turn off <see cref="Interaction.UsesMouse"/> to leave the mouse out.</summary>
        public Interaction DragInteraction { get; } = new() { GrabsFocus = false, UsesFocusButton = false };

        /// <summary>
        /// Takes over drags that go sideways. On the first and the last page, a parent that can go that way gets the drag instead.
        /// </summary>
        public override Interaction? TakeDrag(Vector2 drag, bool evenAtEnd) {
            if (Count < 2 || IMGUI.IsInDisabled(this) || MathF.Abs(drag.X) <= MathF.Abs(drag.Y)) return null;

            return evenAtEnd || ClampPage(Selected - MathF.Sign(drag.X)) != Selected ? DragInteraction : null;
        }

        /// <inheritdoc/>
        public override void UpdateInput(GameTime gameTime) {
            base.UpdateInput(gameTime);

            bool isDisabled = IMGUI.IsInDisabled(this);
            if (isDisabled) DragInteraction.Cancel();
            if (Count > 1 && !isDisabled && ListensToKeys()) {
                if (Root.Bindings.PrevPage.Pressed()) Turn(-1);
                if (Root.Bindings.NextPage.Pressed()) Turn(1);
            }
            if (Count > 1 || DragInteraction.Pressed) {
                // When a parent takes the drag over, the press is already gone here.
                bool wasPressed = DragInteraction.Pressed;
                DragInteraction.UpdateInput(this);
                Swipe((float)gameTime.ElapsedGameTime.TotalSeconds, wasPressed);
            }
        }

        /// <summary>As big as the page. It eases from one page's size to the other's during a slide.</summary>
        public override void UpdatePrefSize(GameTime gameTime) {
            foreach (IComponent c in _children) {
                if (c is Vertical page) {
                    page.Spacing = Spacing;
                    page.Padding = Padding;
                    page.Align = Align;
                    page.ClipChildren = ClipPageChildren;
                }
                c.UpdatePrefSize(gameTime);
            }

            if (_children.Count > 0) {
                float t = MathHelper.Clamp(Position - _first, 0f, 1f);
                PrefSize = Vector2.Lerp(_children[0].PrefSize, _children[^1].PrefSize, t);
            } else {
                PrefSize = Vector2.Zero;
            }
        }
        /// <inheritdoc/>
        public override void UpdateLayout(GameTime gameTime) {
            _stride = Width;
            foreach (IComponent c in _children) {
                // A page keeps its own size while the pager eases to it, unless there's no room for the pager itself.
                c.Bounds = new RectangleF(X, Y, Fit(Width, PrefWidth, c.PrefWidth, ref _maxWidth), Fit(Height, PrefHeight, c.PrefHeight, ref _maxHeight));
                if (c.Index == 0) _stride = c.Width;
            }
            PlacePages();
            foreach (IComponent c in _children) LayoutChild(c, gameTime);

            static float Fit(float size, float pref, float pagePref, ref float max) {
                if (size + 0.01f < pref) {
                    max = size;
                    return size;
                }
                if (size > max) max = float.PositiveInfinity;
                return MathF.Max(size, MathF.Min(pagePref, max));
            }
        }

        /// <summary>Moves the pages to where the slide is.</summary>
        private void PlacePages() {
            // A pull past the ends doesn't bring another page in, so nothing fades.
            float inside = MathHelper.Clamp(Position, 0f, Math.Max(Count - 1, 0));
            foreach (IComponent c in _children) {
                if (c is Vertical page) {
                    int index = _first + c.Index;
                    page.DrawOffset = new Vector2((index - Position) * _stride, 0f);
                    page.Opacity = FadePages ? MathHelper.Clamp(1f - MathF.Abs(index - inside), 0f, 1f) : 1f;
                }
            }
        }
        /// <summary>Lets go of a swipe as if it never started, for a stack that takes its drag back.</summary>
        internal void UndoSwipe() {
            DragInteraction.Cancel();
            _position.Snap(_dragStart);
            PlacePages();
        }

        /// <summary>Follows the finger, then picks a page when it lifts.</summary>
        private void Swipe(float seconds, bool wasPressed) {
            if (DragInteraction.JustPressed) {
                _dragStart = Position;
                _dragPosition = Position;
                _dragX = DragInteraction.PressPosition.X;
                _speed = 0f;
            }
            if (!DragInteraction.Pressed && !DragInteraction.JustReleased) return;
            if (!DragInteraction.Pressed && !wasPressed) {
                // Something else has the drag now, so the page slides back from where it is.
                _goal = ClampPage(Selected);
                _position.Target = _goal;
                return;
            }

            // Lifting the finger barely moves it, and that shouldn't slow the flick down.
            bool isMoved = DragInteraction.Pressed || MathF.Abs(DragInteraction.Delta.X) > 0.5f;
            if (seconds > 0f && isMoved) {
                _speed = MathHelper.Lerp(_speed, DragInteraction.Delta.X / seconds, 1f - MathF.Exp(-seconds / SpeedMemory));
            }

            // The pages can have different widths, so what the finger already did stays as it was measured.
            float stride = MathF.Max(_stride, 1f);
            _dragPosition -= (DragInteraction.Position.X - _dragX) / stride;
            _dragX = DragInteraction.Position.X;
            float inside = Pull(_dragPosition);
            if (DragInteraction.Pressed) return;

            float distance = _dragPosition - Selected;
            float whole = MathF.Truncate(distance);
            int page = Selected;
            if (MathF.Abs(_speed) > FlickSpeed) {
                page = (int)(_speed < 0f ? MathF.Ceiling(_dragPosition) : MathF.Floor(_dragPosition));
            } else if (distance * (_dragPosition - _dragStart) > 0f) {
                // Otherwise it's a tap that catches the page before it's in place, which lets it finish.
                page += (int)whole + (MathF.Abs(distance - whole) > SwipeDistance ? MathF.Sign(distance) : 0);
            }
            page = ClampPage(page);
            if (page != Selected) {
                Selected = page;
                _isSwiped = true;
            }
            _goal = ClampPage(Selected);
            Release(inside == _dragPosition ? -_speed / stride : 0f, isMoved ? 0f : seconds);
        }
        /// <summary>Shows a position, with less of what's past the ends.</summary>
        /// <returns>The closest position that isn't past them.</returns>
        private float Pull(float position) {
            float inside = MathHelper.Clamp(position, 0f, Math.Max(Count - 1, 0));
            _position.Snap(inside + (position - inside) * PullPastEnd);
            return inside;
        }
        /// <summary>Slides to the goal, starting at the speed the finger had.</summary>
        /// <param name="speed">In pages per second.</param>
        /// <param name="late">How long ago the finger last moved, in seconds. The page already goes that far, otherwise it stops for a frame.</param>
        private void Release(float speed, float late) {
            float left = _goal - Position;
            if (left == 0f || speed * left < 0f) speed = 0f;

            float step = speed * late;
            if (MathF.Abs(step) < MathF.Abs(left)) {
                _position.Snap(Position + step);
                left -= step;
            }
            double duration = SlideDuration;
            // A fast one gets there sooner, otherwise it would go past the page and come back.
            if (speed != 0f) duration = Math.Min(duration, 3000.0 * left / speed);
            _releaseSlope = left != 0f ? (float)(speed * duration / 1000.0 / left) : 0f;

            _releaseDuration = duration;
            _position.Easing = _releaseEasing ??= EaseRelease;
            _position.Target = _goal;
            _position.Easing = Easing.CubeOut;
            _releaseDuration = null;
        }
        /// <summary>Goes from 0 to 1. It starts with the slope of the release and ends at rest.</summary>
        private float EaseRelease(float t) => t * (1f - t) * (1f - t) * _releaseSlope + t * t * (3f - 2f * t);
        private double SlideTime(float from, float to) => _releaseDuration ?? SlideDuration * Math.Min(MathHelper.Distance(from, to), 1f);
        private void Turn(int direction) {
            Selected = ClampPage(ClampPage(Selected) + direction);
        }
        private int ClampPage(int page) => Math.Clamp(page, 0, Math.Max(Count - 1, 0));

        /// <summary>Another pager with the focus in it goes first, and one behind a popup or a window with the focus doesn't react.</summary>
        private bool ListensToKeys() {
            IComponent? focused = Root.Focused;
            if (focused == null) return true;
            for (IComponent? c = focused; c != null; c = c.Parent) {
                if (c is Pager p) return p == this;
            }
            return Root.ScopeOf(focused) == Root.ScopeOf(this);
        }

        private void Build(Action<int> page) {
            IMGUI ui = Root;
            int selected = ClampPage(Selected);
            if (selected != _goal) {
                // Something other than a swipe changed the page.
                DragInteraction.Cancel();
                _isSwiped = false;
                _goal = selected;
                _position.Target = selected;
            } else if (IMGUI.IsIgnored(this)) {
                // It doesn't hear about the end of a swipe.
                _position.Target = _goal;
            }

            // Only the pages that show get put, so there's a second one during a slide.
            _first = ClampPage((int)MathF.Floor(Position));
            int last = ClampPage((int)MathF.Ceiling(Position));
            for (int i = _first; i <= last && i < Count; i++) {
                Vertical v = Vertical.Push(id: i, file: "");
                page(i);
                Vertical.Pop();

                if (i == selected && !_isSwiped) {
                    MoveFocus(ui, v);
                }
            }
        }
        /// <summary>The page that had the focus goes away, so the new one takes it. After a swipe nothing needs it.</summary>
        private void MoveFocus(IMGUI ui, Vertical page) {
            IComponent? old = ui.Focused;
            while (old != null && old.Parent != this) old = old.Parent;
            if (old == null || old == page) return;

            IComponent last = page.GetLast();
            for (IComponent c = page; c != last;) {
                c = c.GetNext();
                if (IMGUI.CanFocus(c)) {
                    ui.GrabFocus(c);
                    return;
                }
            }
            ui.GrabFocus(null);
        }

        /// <summary>Keeps the selected page and your variable the same.</summary>
        protected SyncedValue<int> _synced;
        /// <summary>Backs <see cref="Position"/>.</summary>
        private readonly EasedValue<float> _position;
        /// <summary>The page the slide goes to. During a swipe, it's the one the swipe started from.</summary>
        private int _goal;
        /// <summary>Index of the first page that's put.</summary>
        private int _first;
        /// <summary>How far apart the two pages are, in UI units. It's the width of the one on the left.</summary>
        private float _stride;
        /// <summary>The room there was the last time a page didn't fit, or infinity once the pager got bigger than that.</summary>
        private float _maxWidth = float.PositiveInfinity;
        private float _maxHeight = float.PositiveInfinity;
        private float _dragStart;
        /// <summary>Where the finger dragged the pages to. Unlike <see cref="Position"/>, it goes all the way past the ends.</summary>
        private float _dragPosition;
        /// <summary>Where the finger was on the last frame.</summary>
        private float _dragX;
        /// <summary>How fast the swipe goes to the right, in UI units per second.</summary>
        private float _speed;
        private bool _isSwiped;
        private float _releaseSlope;
        /// <summary>Only there while a release starts its slide.</summary>
        private double? _releaseDuration;
        private EasingFunction? _releaseEasing;

        /// <summary>How long the speed takes to follow the finger, in seconds. A finger that stops before it lifts isn't a flick.</summary>
        private const float SpeedMemory = 0.03f;
        /// <summary>How much of a pull past the first or the last page shows.</summary>
        private const float PullPastEnd = 0.25f;

        /// <summary>Pages that slide from one to the next.</summary>
        /// <param name="selected">Index of the page to show. Changes when the player goes to another one.</param>
        /// <param name="count">How many pages there are.</param>
        /// <param name="page">Puts the components of the page with the given index. They go in a vertical stack.</param>
        /// <param name="id">Usually the caller's line number.</param>
        /// <param name="isAbsoluteId">Whether to use the id as is instead of combining it with the current parent's.</param>
        /// <param name="file">The caller's file. The same line in two files gives two different ids.</param>
        public static Pager Put(ref int selected, int count, Action<int> page, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            int initial = selected;
            Pager a = IMGUI.Push(id, isAbsoluteId, file, id => new Pager(id, initial));
            a.Count = count;
            a.Selected = a._synced.Sync(ref selected, a.Selected, false);
            a.Build(page);
            GuiHelper.CurrentIMGUI.Pop();

            return a;
        }
    }
}
