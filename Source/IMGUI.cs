using System;
using System.Collections.Generic;
using System.Linq;
using Apos.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input.Touch;
using MonoGame.Extended;
using Track = Apos.Input.Track;

namespace Apos.Gui {
    /// <summary>
    /// The root of a UI. Components are put into it every frame, and the ones that weren't put by the end of the frame are removed.
    /// It's always the top component. It can't go inside another one.
    /// </summary>
    public class IMGUI : ListParent {
        /// <summary>Creates a UI and makes it <see cref="GuiHelper.CurrentIMGUI"/>.</summary>
        public IMGUI() : base(0) {
            Root = this;
            _currentParent = this;
            _activeComponents.Add(Id, this);

            GuiHelper.CurrentIMGUI = this;
        }

        /// <summary>How big the UI is drawn. 2f makes everything twice as big. Defaults to 1f.</summary>
        public float Scale {
            get => _scale;
            set {
                if (value > 0f) {
                    _scale = value;
                }
            }
        }
        /// <summary>
        /// Where the UI goes on the screen, in pixels. The UI lays out in this area divided by <see cref="Scale"/>.
        /// Null fills the window. When you draw the UI to a render target, set it to the render target's size.
        /// </summary>
        public RectangleF? Area { get; set; }
        /// <summary>
        /// Maps a screen position to the space the UI is drawn in, before <see cref="Area"/> and <see cref="Scale"/> apply.
        /// Null means the UI is drawn straight to the screen. Set it when the UI is drawn to a render target that's shown somewhere else,
        /// like on a screen in the game world, so the mouse and touch still hit the right spot.
        /// </summary>
        public Func<Vector2, Vector2>? PointerTransform { get; set; }
        /// <summary>The inputs this UI listens to.</summary>
        public Bindings Bindings { get; set; } = new();
        /// <summary>
        /// How far a touch or a held mouse moves before it's a drag instead of a tap, in the pixels the UI is drawn to. <see cref="Scale"/> doesn't change it.
        /// Fingers are less steady on a dense screen, so multiply it by the screen's density. Defaults to 12f.
        /// </summary>
        public float DragThreshold { get; set; } = 12f;

        /// <summary>Goes from the UI's coordinates to the pixels it's drawn to.</summary>
        public Matrix Matrix {
            get {
                RectangleF area = AreaOrWindow;
                return Matrix.CreateScale(Scale, Scale, 1f) * Matrix.CreateTranslation(area.X + DrawOffset.X * Scale, area.Y + DrawOffset.Y * Scale, 0f);
            }
        }
        /// <summary>
        /// Converts a position from the screen to the UI's coordinates. During UpdateInput, inside a parent with a <see cref="ListParent.DrawOffset"/>,
        /// it goes to the spot where the layout put what's drawn there. <see cref="Mouse"/> and <see cref="Pointer"/> do too.
        /// </summary>
        public Vector2 ToUI(Vector2 screen) {
            if (PointerTransform != null) {
                screen = PointerTransform(screen);
            }
            return Vector2.Transform(screen, Matrix.Invert(Matrix)) - InputOffset;
        }
        /// <summary>Position of the mouse or of the oldest touch contact in the UI's coordinates.</summary>
        public Vector2 Pointer => ToUI(Apos.Input.Pointer.Position);
        /// <summary>Position of InputHelper.OldMouse in the UI's coordinates.</summary>
        public Vector2 OldMouse => ToUI(InputHelper.OldMouse.Position.ToVector2());
        /// <summary>Position of InputHelper.NewMouse in the UI's coordinates.</summary>
        public Vector2 Mouse => ToUI(InputHelper.NewMouse.Position.ToVector2());

        /// <summary>
        /// Counts the UI's frames. Starts a new frame in UpdateSetup. Components that weren't put during the
        /// current frame are removed in Cleanup.
        /// </summary>
        public uint CurrentFrame { get; private set; } = 0;

        /// <summary>
        /// Only call this if you didn't call UpdateStart. Starts a new frame.
        /// </summary>
        public override void UpdateSetup(GameTime gameTime) {
            _previous = GuiHelper.CurrentIMGUI;
            GuiHelper.CurrentIMGUI = this;

            CurrentFrame++;
            LastPing = CurrentFrame;
            _idsUsedThisFrame.Add(Id, 1);

            base.UpdateSetup(gameTime);
        }
        /// <summary>
        /// Only call this if you didn't call UpdateStart. This should be called after UpdateSetup.
        /// </summary>
        /// <param name="gameTime">Current gametime.</param>
        public override void UpdateInput(GameTime gameTime) {
            for (int i = _untilReleased.Count - 1; i >= 0; i--) {
                ICondition c = _untilReleased[i];
                bool isHeld = c.Held(false);
                c.Consume();
                if (!isHeld) _untilReleased.RemoveAt(i);
            }

            // After the loop above, which would take a button that was just consumed for one that's up.
            ReleaseIgnored();
            if (IgnoresInput) return;

            // Before the components, so the one that takes a touch over already moves with it this frame.
            HandOverDrags();
            HandOverMouse();

            // A drag keeps the pointer, so what it moves over doesn't light up.
            if (MouseCapture != null) {
                Track.MouseCondition.Consume(MouseSensor.Pointer);
            }
            base.UpdateInput(gameTime);
            if (Bindings.UsesPointer) {
                foreach (TouchLocation t in InputHelper.NewTouch) {
                    if (Bounds.Contains(ToUI(t.Position))) HoldLooseTouch(t, this);
                }
            }

            if (!_nextPressed && Bindings.FocusPrev.Pressed()) {
                _prevPressed = true;
            } else if (_prevPressed) {
                if (Bindings.FocusPrev.Released()) {
                    FindPrevFocus();
                    _prevPressed = false;
                } else {
                    Bindings.FocusPrev.Consume();
                }
            }

            if (!_prevPressed && Bindings.FocusNext.Pressed()) {
                _nextPressed = true;
            } else if (_nextPressed) {
                if (Bindings.FocusNext.Released()) {
                    FindNextFocus();
                    _nextPressed = false;
                } else {
                    Bindings.FocusNext.Consume();
                }
            }

            // The focused component already had its turn, so a slider or a textbox that used the arrows consumed them.
            if (Bindings.MoveLeft.Pressed()) Navigate(Direction.Left);
            if (Bindings.MoveRight.Pressed()) Navigate(Direction.Right);
            if (Bindings.MoveUp.Pressed()) Navigate(Direction.Up);
            if (Bindings.MoveDown.Pressed()) Navigate(Direction.Down);
        }
        /// <summary>
        /// Only call this if you didn't call UpdateStart. This should be called after UpdateInput.
        /// </summary>
        /// <param name="gameTime">Current gametime</param>
        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
        }

        /// <summary>
        /// Call this at the start of your update loop.
        /// It calls UpdateSetup, UpdateInput, and Update.
        /// </summary>
        /// <param name="gameTime">Current gametime.</param>
        /// <param name="callUpdateInput">false will skip UpdateInput.</param>
        public void UpdateStart(GameTime gameTime, bool callUpdateInput = true) {
            UpdateSetup(gameTime);
            if (callUpdateInput)
                UpdateInput(gameTime);
            Update(gameTime);
        }

        /// <summary>
        /// Don't call this.
        /// </summary>
        public override void UpdatePrefSize(GameTime gameTime) { }
        /// <summary>
        /// Only call this if you didn't call UpdateEnd. This should be called after Cleanup.
        /// </summary>
        /// <param name="gameTime">Current gametime</param>
        public override void UpdateLayout(GameTime gameTime) {
            IMGUI previous = MakeCurrent();

            // IMGUI manages itself so it can set its own position and size.
            RectangleF area = AreaOrWindow;
            X = 0f;
            Y = 0f;
            Width = area.Width / Scale;
            Height = area.Height / Scale;

            for (int pass = 0; pass < MaxLayoutPasses; pass++) {
                _layoutAgain = false;
                foreach (var c in _children) {
                    c.UpdatePrefSize(gameTime);
                }
                base.UpdateLayout(gameTime);
                if (!_layoutAgain) break;
            }

            // A component that got focus on its first frame didn't have a position until now.
            if (_reveal is IComponent reveal) {
                _reveal = null;
                if (Focused == reveal) reveal.SendToTop();
            }

            GuiHelper.CurrentIMGUI = previous;
        }
        /// <summary>
        /// Asks for another layout pass in this frame. For a component whose preferred size depends on the size its parent gave it,
        /// like text that wraps. Call it from the component when that size changes. A frame does at most a few passes.
        /// </summary>
        public void InvalidateLayout() {
            _layoutAgain = true;
        }

        /// <summary>
        /// This should be called at the end of your update loop.
        /// </summary>
        public void UpdateEnd(GameTime gameTime) {
            Cleanup();
            UpdateLayout(gameTime);
        }

        /// <summary>
        /// Draws all components in the UI.
        /// </summary>
        /// <param name="gameTime">Current gametime.</param>
        public override void Draw(GameTime gameTime) {
            IMGUI previous = MakeCurrent();

            float opacity = Opacity * DrawGroup.FadeOf(this);
            if (opacity > 0f) {
                GuiHelper.Begin();
                float before = PushOpacity(opacity);
                float whole = _drawOpacity;
                base.Draw(gameTime);
                for (int i = 0; i < _onTop.Count; i++) {
                    // It left the groups it was called from, so it fades on its own.
                    var (draw, total) = _onTop[i];
                    float own = total / whole;
                    float outside = PushOpacity(own);
                    draw(gameTime);
                    PopOpacity(own, outside);
                }
                _onTop.Clear();
                PopOpacity(opacity, before);
                GuiHelper.End();
            }

            GuiHelper.CurrentIMGUI = previous;
        }

        /// <summary>
        /// Inserts a parent at the top of the parent stack.
        /// </summary>
        /// <param name="p">The parent to insert.</param>
        /// <param name="maxChildren">The parent's max amount of children, 0 means infinite.</param>
        public void Push(IParent p, int maxChildren = 0) {
            _parents.Push((_currentParent, _maxChildren, _childrenCount));
            _currentParent = p;
            _maxChildren = maxChildren;
            _childrenCount = 0;
            PushId(p.Id);
        }
        /// <summary>
        /// Removes a parent from the top of the parent stack.
        /// </summary>
        public void Pop() {
            var pop = _parents.Pop();
            _currentParent = pop.Parent;
            _maxChildren = pop.MaxChildren;
            _childrenCount = pop.ChildrenCount;
            PopId();
        }
        /// <summary>
        /// Inserts an id at the top of the id stack.
        /// </summary>
        /// <param name="id">The id to push onto the id stack.</param>
        public void PushId(long id) {
            _idStack.Push(_idHash);
            _idHash = Combine(_idHash, id);
        }
        /// <summary>
        /// Removes an id from the top of the id stack.
        /// </summary>
        public void PopId() {
            _idHash = _idStack.Pop();
        }
        /// <summary>
        /// Tries to get the component with the given id if it exists.
        /// </summary>
        /// <param name="id">The id of the component to get.</param>
        /// <param name="c">When this method returns, contains the component associated with the specified id.</param>
        /// <returns>true if the component with the specified id is found; otherwise false.</returns>
        public bool TryGetValue(long id, out IComponent? c) {
            return _activeComponents.TryGetValue(id, out c);
        }
        /// <summary>
        /// Used for parenting a child component to a parent.
        /// If a child already has a parent, it will be adopted by the current parent if the parent is different.
        /// </summary>
        /// <param name="c">The child that will be parented.</param>
        public void GrabParent(IComponent c) {
            IParent current = _currentParent;

            if (c.Parent == null) {
                _activeComponents.Add(c.Id, c);
            }

            // Note: This might be considered a hack. Is it more proper to reset parent components during their LastPing?
            if (c is IParent p) {
                p.Reset();
            }

            if (c.Parent != current || current.PeekNextIndex() != c.Index) {
                c.Parent?.Remove(c);
                c.Index = current.NextIndex();
                c.Root = this;

                current.Add(c);
            } else {
                // Same parent, same slot as last frame. Leave it in place so that its render order is kept.
                current.NextIndex();
            }

            if (_maxChildren > 0 && ++_childrenCount >= _maxChildren) {
                Pop();
            }

            c.LastPing = CurrentFrame;
        }
        /// <summary>
        /// Gives focus to a component. Can also clear the focus if null is passed.
        /// </summary>
        /// <param name="c">The component that should receive focus.</param>
        public void GrabFocus(IComponent? c) {
            if (c == null) {
                Focus = null;
            } else if (Focus != c.Id) {
                Focus = c.Id;
                c.SendToTop();
                _reveal = c;
            }
        }
        /// <summary>
        /// Keeps consuming a condition until it's released, release included. For a component that goes away when it's pressed,
        /// so that the rest of the press doesn't reach your game.
        /// </summary>
        /// <param name="condition">A condition that was pressed this frame.</param>
        public void ConsumeUntilReleased(ICondition condition) {
            condition.Consume();
            if (!_untilReleased.Contains(condition)) {
                _untilReleased.Add(condition);
            }
        }
        /// <summary>
        /// Moves the focus in a direction. See <see cref="IParent.Navigate"/> for how the next component is picked.
        /// When nothing has focus, the first focusable component gets it.
        /// </summary>
        public void Navigate(Direction direction) {
            if (Focus is not long id || !_activeComponents.TryGetValue(id, out IComponent? from)) {
                FindNextFocus();
                return;
            }

            // A focused scope, like a floating window, lets the focus in.
            if (from is IParent { IsFocusScope: true } s) {
                IComponent? first = Walk().FirstOrDefault(c => CanFocus(c) && ScopeOf(c) == s);
                if (first != null) {
                    GrabFocus(first);
                }
                return;
            }

            IParent scope = ScopeOf(from);
            for (IParent? p = from.Parent; p != null; p = p == scope ? null : p.Parent) {
                IComponent? target = p.Navigate(from, direction);
                if (target != null) {
                    GrabFocus(target);
                    return;
                }
            }

            IComponent? closest = Navigation.Closest(from, direction, Walk().Where(c => CanFocus(c) && ScopeOf(c) == scope));
            if (closest != null) {
                GrabFocus(closest);
            }
        }
        /// <summary>
        /// Draws something over the whole UI once, after everything else is drawn. Call it from a component's Draw.
        /// Tooltips use it so that the components that come after them don't cover the tip.
        /// It fades with the parents it's called from. It doesn't move with their <see cref="ListParent.DrawOffset"/> though,
        /// so place it with <see cref="GetDrawnBounds"/>.
        /// </summary>
        public void DrawOnTop(Action<GameTime> draw) {
            _onTop.Add((draw, _drawOpacity));
        }
        /// <summary>
        /// Where a component shows in the UI, with the <see cref="ListParent.DrawOffset"/> of the parents around it. It's the same as Bounds without any.
        /// </summary>
        public static RectangleF GetDrawnBounds(IComponent c) => DrawGroup.Move(c.Bounds, DrawGroup.TotalOffset(c));
        /// <summary>
        /// Whether a component, or a parent around it, is disabled. An <see cref="Interaction"/> checks it by itself.
        /// Check it in a component that reads the keys on its own while it has focus.
        /// </summary>
        public static bool IsInDisabled(IComponent c) {
            for (IComponent? p = c; p != null; p = p.Parent) {
                if (p.IsDisabled) return true;
            }
            return false;
        }
        /// <summary>The component that has focus, or null.</summary>
        public IComponent? Focused => _focus is long id && _activeComponents.TryGetValue(id, out IComponent? c) ? c : null;
        /// <summary>The component holding a mouse press. While it's set, other components don't get hovered.</summary>
        public IComponent? MouseCapture { get; set; }

        /// <summary>
        /// Guaranteed to return a unique id during the span of the current frame.
        /// Calls that would get the same id, like a loop or two calls on one line, are told apart by their order.
        /// </summary>
        /// <param name="id">An id that should be part of the generation process.</param>
        /// <param name="isAbsoluteId">Whether to use the id as is instead of combining it with the id stack and the file.</param>
        /// <param name="file">The caller's file.</param>
        public long CreateId(int id, bool isAbsoluteId, string file) {
            long result = isAbsoluteId ? id : Combine(Combine(_idHash, file.GetHashCode()), id);

            if (_idsUsedThisFrame.TryGetValue(result, out int count)) {
                long unique;
                do {
                    count++;
                    unique = Combine(result, count);
                } while (_idsUsedThisFrame.ContainsKey(unique));
                _idsUsedThisFrame[result] = count;
                _idsUsedThisFrame.Add(unique, 1);
                result = unique;
            } else {
                _idsUsedThisFrame.Add(result, 1);
            }

            return result;
        }

        /// <summary>Creates an id on <see cref="GuiHelper.CurrentIMGUI"/> with <see cref="CreateId"/>, and gets the component that had it last frame.</summary>
        /// <param name="id">An id that should be part of the generation process.</param>
        /// <param name="isAbsoluteId">Whether to use the id as is instead of combining it with the id stack and the file.</param>
        /// <param name="file">The caller's file.</param>
        /// <param name="c">The component that had the id last frame, or null.</param>
        /// <returns>The id.</returns>
        public static long TryCreateId(int id, bool isAbsoluteId, string file, out IComponent? c) {
            long result = GuiHelper.CurrentIMGUI.CreateId(id, isAbsoluteId, file);
            GuiHelper.CurrentIMGUI.TryGetValue(result, out c);

            return result;
        }

        /// <summary>
        /// Gets the component that was put with this id last frame, or creates it, then parents it to the current parent.
        /// This is what a component's static Put method is made of.
        /// </summary>
        /// <param name="id">Usually the caller's line number.</param>
        /// <param name="isAbsoluteId">Whether to use the id as is instead of combining it with the current parent's.</param>
        /// <param name="file">The caller's file. Forward the one your Put method got from [CallerFilePath].</param>
        /// <param name="create">Creates the component when there isn't one yet. Gets the final id.</param>
        public static T Put<T>(int id, bool isAbsoluteId, string file, Func<long, T> create) where T : IComponent {
            IMGUI ui = GuiHelper.CurrentIMGUI;
            long key = TryCreateId(id, isAbsoluteId, file, out IComponent? c);

            if (c is not T a) {
                if (c != null) {
                    // A different kind of component had this id last frame.
                    ui.Remove(key, c);
                }
                a = create(key);
            }

            ui.GrabParent(a);
            return a;
        }
        /// <summary>
        /// Same as <see cref="Put{T}"/> for a parent. The components put after it become its children until it's popped.
        /// </summary>
        /// <param name="id">Usually the caller's line number.</param>
        /// <param name="isAbsoluteId">Whether to use the id as is instead of combining it with the current parent's.</param>
        /// <param name="file">The caller's file. Forward the one your Push method got from [CallerFilePath].</param>
        /// <param name="create">Creates the component when there isn't one yet. Gets the final id.</param>
        /// <param name="maxChildren">Pops the parent by itself after this many children. 0 means no limit.</param>
        public static T Push<T>(int id, bool isAbsoluteId, string file, Func<long, T> create, int maxChildren = 0) where T : IParent {
            T a = Put(id, isAbsoluteId, file, create);
            GuiHelper.CurrentIMGUI.Push(a, maxChildren);
            return a;
        }

        /// <inheritdoc/>
        public override uint LastFocus { get; set; } = uint.MaxValue;

        /// <summary>
        /// Only call this if you didn't call UpdateEnd. Removes the components that weren't put during this frame.
        /// This should be called after all your components were put, before UpdateLayout.
        /// Gives back the current UI spot to the one that had it before UpdateSetup.
        /// </summary>
        public void Cleanup() {
            Reset();
            foreach (var kc in _activeComponents.Reverse()) {
                if (kc.Value.LastPing != CurrentFrame) {
                    Remove(kc.Key, kc.Value);
                }
            }
            // What's going away doesn't hold on to the focus.
            if (Focused is IComponent focused && IsIgnored(focused)) {
                Focus = null;
            }
            _currentParent = this;
            _maxChildren = 0;
            _childrenCount = 0;
            _parents.Clear();
            _idStack.Clear();
            _idHash = 0;
            _idsUsedThisFrame.Clear();

            GuiHelper.CurrentIMGUI = _previous ?? this;
            _previous = null;
        }
        private void Remove(long id, IComponent c) {
            if (Focus == id) {
                Focus = null;
            }
            if (MouseCapture == c) {
                MouseCapture = null;
            }

            _activeComponents.Remove(id);
            c.Parent?.Remove(c);
        }
        /// <summary>Remembers who a touch presses, until it's a drag that a parent takes over or until the press ends.</summary>
        /// <param name="touch">A touch that landed this frame.</param>
        /// <param name="owner">What it landed on.</param>
        /// <param name="holder">Null when the owner doesn't react to it, like a disabled button. A parent can still scroll with it then.</param>
        internal void HoldTouch(TouchLocation touch, IComponent owner, Interaction? holder) {
            _heldTouches.Add(new HeldTouch(touch.Id, ToUI(touch.Position) + InputOffset, owner, holder, TouchRole.Press));
        }
        /// <summary>
        /// Keeps a touch that landed between the components, when a pager around there could turn the page with it.
        /// Otherwise it's left alone.
        /// </summary>
        /// <param name="touch">Only counts if it landed this frame and nothing used it.</param>
        /// <param name="window">The popup it landed on, or this UI.</param>
        internal void HoldLooseTouch(TouchLocation touch, IParent window) {
            if (!TouchCondition.Pressed(touch) || !Track.TouchCondition.IsUnique(touch.Id)) return;

            HeldTouch held = new(touch.Id, ToUI(touch.Position) + InputOffset, window, null, TouchRole.Press);
            if (FindPager(held, Vector2.UnitX, true) == null && FindPager(held, Vector2.UnitX, false) == null) return;

            _heldTouches.Add(held);
            Track.TouchCondition.Consume(touch.Id);
        }
        /// <summary>Remembers what the mouse presses, until it's a drag that a parent takes over or until the press ends.</summary>
        /// <param name="owner">What it pressed.</param>
        /// <param name="holder">Null when it landed between the components of a popup.</param>
        internal void HoldMouse(IComponent owner, Interaction? holder) {
            _heldMouse = new HeldTouch(0, Mouse + InputOffset, owner, holder, TouchRole.Press) { IsMouse = true };
        }
        /// <summary>Forgets the touch an interaction was pressed by.</summary>
        internal void DropTouch(Interaction holder) {
            _heldTouches.RemoveAll(t => t.Holder == holder);
        }
        /// <summary>Keeps the rest of a touch from the game and from everything else.</summary>
        internal void SpendTouch(int id, IComponent owner) {
            _heldTouches.Add(new HeldTouch(id, Vector2.Zero, owner, null, TouchRole.Spent));
        }
        /// <summary>Remembers an interaction that's hovered or pressed, in case its component stops getting input.</summary>
        internal void Watch(Interaction i) {
            if (!_watched.Contains(i)) _watched.Add(i);
        }
        /// <summary>Lets go of what was hovered or pressed in something that ignores input now, since it won't hear about it.</summary>
        private void ReleaseIgnored() {
            for (int i = _watched.Count - 1; i >= 0; i--) {
                Interaction watched = _watched[i];
                IComponent owner = watched.Owner!;
                bool isIgnored = IsActive(owner) && IsIgnored(owner);
                if (isIgnored) watched.Release();
                if (isIgnored || !IsActive(owner) || !watched.Hovered && !watched.Pressed) _watched.RemoveAt(i);
            }
        }
        /// <summary>Whether a component, or a parent around it, ignores input.</summary>
        internal static bool IsIgnored(IComponent c) {
            for (IComponent? p = c; p != null; p = p.Parent) {
                if (p.IgnoresInput) return true;
            }
            return false;
        }
        /// <summary>Whether the focus can move to a component.</summary>
        internal static bool CanFocus(IComponent c) => c.IsFocusable && !IsInDisabled(c) && !IsIgnored(c);
        /// <summary>Finds the parent that takes over a drag, and the interaction it takes it with.</summary>
        private IParent? FindDragTaker(HeldTouch held, Vector2 drag, out Interaction? taker) {
            // A popup is above everything, so its pager gets the drag even when it's at its end.
            Pager? popup = FindPager(held, drag, true);
            if (popup != null) {
                taker = Ask(popup, drag, true, held.IsMouse);
                return popup;
            }

            Pager? around = IsOnPager(held.Owner, drag, held.IsMouse) ? null : FindPager(held, drag, false);
            return AskParents(held.Owner, around, drag, false, held.IsMouse, out taker) ?? AskParents(held.Owner, around, drag, true, held.IsMouse, out taker);
        }
        /// <summary>Asks a parent if it takes a drag. The mouse only goes to an interaction that uses it.</summary>
        private static Interaction? Ask(IParent p, Vector2 drag, bool evenAtEnd, bool isMouse) {
            Interaction? taker = p.TakeDrag(drag, evenAtEnd);
            return isMouse && taker is { UsesMouse: false } ? null : taker;
        }
        /// <summary>Asks a component and its parents, from the closest one up, then a pager that isn't one of them.</summary>
        private static IParent? AskParents(IComponent? from, Pager? around, Vector2 drag, bool evenAtEnd, bool isMouse, out Interaction? taker) {
            for (IComponent? c = from; c != null; c = c.Parent) {
                if (c is IParent p) {
                    taker = Ask(p, drag, evenAtEnd, isMouse);
                    if (taker != null) return p;
                }
                // What's behind a popup or a window isn't around it.
                if (c.IsFloatable) break;
            }
            taker = around != null ? Ask(around, drag, evenAtEnd, isMouse) : null;
            return taker != null ? around : null;
        }
        /// <summary>Whether a drag started on a pager that has pages to turn. It doesn't turn the pages of another one next to it then.</summary>
        private static bool IsOnPager(IComponent from, Vector2 drag, bool isMouse) {
            for (IComponent? c = from; c != null; c = c.Parent) {
                if (c is Pager p && Ask(p, drag, true, isMouse) != null) return true;
                if (c.IsFloatable) break;
            }
            return false;
        }
        /// <summary>Finds the pager that takes a drag from around it, see <see cref="Pager.SwipeArea"/>.</summary>
        /// <param name="held">The touch or the mouse that drags.</param>
        /// <param name="drag">How far it moved. A pager that doesn't go that way isn't picked.</param>
        /// <param name="fromPopups">Only looks in the popups in front of what the touch landed on. Otherwise only everywhere else.</param>
        private Pager? FindPager(HeldTouch held, Vector2 drag, bool fromPopups) {
            IComponent window = WindowOf(held.Owner);
            Pager? best = null;
            IComponent? bestWindow = null;
            float closest = 0f;
            foreach (IComponent c in _activeComponents.Values) {
                if (c is not Pager { SwipeArea: not SwipeArea.Pager } p || Ask(p, drag, true, held.IsMouse) == null || IsIgnored(p)) continue;

                IComponent own = WindowOf(p);
                if ((own != window && own is Popup) != fromPopups) continue;
                bool isReached = p.SwipeArea == SwipeArea.Screen || own == this;
                // What's next to a modal popup lands on it too.
                if (own == window ? !isReached && held.Holder == null && !GetDrawnClip(own).Contains(held.Start) : !isReached || !IsInFront(own, window)) continue;

                RectangleF bounds = GetDrawnBounds(p);
                float distance = Vector2.DistanceSquared(held.Start, Vector2.Clamp(held.Start, bounds.TopLeft, bounds.BottomRight));
                bool isBetter = bestWindow == null
                    || (fromPopups && own != bestWindow ? IsInFront(own, bestWindow) : distance < closest);
                if (isBetter) (best, bestWindow, closest) = (p, own, distance);
            }
            return best;
        }
        private static RectangleF GetDrawnClip(IComponent c) => DrawGroup.Move(c.Clip, DrawGroup.TotalOffset(c));
        /// <summary>The popup or floating window a component is in, or the root. It can be the component itself.</summary>
        private IComponent WindowOf(IComponent c) {
            for (IComponent? w = c; w != null; w = w.Parent) {
                if (w.IsFloatable) return w;
            }
            return this;
        }
        /// <summary>Whether a component draws over another one. What's inside a parent draws over it.</summary>
        private static bool IsInFront(IComponent a, IComponent b) {
            int depthA = DepthOf(a);
            int depthB = DepthOf(b);
            for (int i = depthA; i > depthB; i--) a = a.Parent!;
            for (int i = depthB; i > depthA; i--) b = b.Parent!;
            if (a == b) return depthA > depthB;

            while (a.Parent != b.Parent) (a, b) = (a.Parent!, b.Parent!);
            return a.Parent is ListParent p ? p.DrawIndexOf(a) > p.DrawIndexOf(b) : a.Index > b.Index;

            static int DepthOf(IComponent c) {
                int depth = 0;
                for (IParent? p = c.Parent; p != null; p = p.Parent) depth++;
                return depth;
            }
        }
        /// <summary>Whether a pointer moved too far to be a tap. In UI units.</summary>
        internal bool IsDrag(Vector2 moved) {
            float length = DragLength(moved);
            return length > 0f && length * Scale >= DragThreshold;
        }
        private static float DragLength(Vector2 moved) => MathF.Max(MathF.Abs(moved.X), MathF.Abs(moved.Y));
        private void HandOverDrags() {
            for (int i = _heldTouches.Count - 1; i >= 0; i--) {
                HeldTouch held = _heldTouches[i];
                bool isThere = InputHelper.NewTouch.FindById(held.Id, out TouchLocation touch);
                if (isThere && held.Holder == null) {
                    Track.TouchCondition.Consume(held.Id);
                    if (held.Role == TouchRole.Spent) continue;
                }
                // Letting go of a touch forgets it, so what comes next gets added after.
                _heldTouches.RemoveAt(i);
                if (!isThere || !IsActive(held.Owner) || IsIgnored(held.Owner)) continue;

                Vector2 at = ToUI(touch.Position);
                HeldTouch? next = held.Role switch {
                    TouchRole.Scroll => FollowScroll(held, at),
                    TouchRole.Rest => FollowRest(held, at),
                    _ => FollowPress(held, at),
                };
                if (next != null) _heldTouches.Add(next.Value);
            }
        }
        /// <summary>Hands a press over once it's a drag that a parent wants.</summary>
        /// <returns>What the touch does next, or null when there's nothing left to follow.</returns>
        private HeldTouch? FollowPress(HeldTouch held, Vector2 at) {
            Vector2 drag = at - held.Start;
            if (held.Holder is { KeepsDrag: true } || !IsDrag(drag)) return held;

            IParent? p = FindDragTaker(held, drag, out Interaction? taker);
            if (p == null) return held;

            if (taker != held.Holder) {
                held.Holder?.Cancel();
                if (taker!.Pressed) {
                    // Another finger already drags it. Nobody gets this one, and neither does the game.
                    Track.TouchCondition.Consume(held.Id);
                    return held with { Holder = null, Role = TouchRole.Spent };
                }
                taker.TakeTouch(p, held.Id, DragStart(held, drag) - DrawGroup.TotalOffset(p));
            }
            return p is StackPanel s && taker == s.DragInteraction ? FollowScroll(held with { Owner = s, Holder = taker, Role = TouchRole.Scroll }, at) : null;
        }
        /// <summary>Hands a mouse press over once it's a drag that a parent wants.</summary>
        private void HandOverMouse() {
            if (_heldMouse is not HeldTouch held) return;
            _heldMouse = null;

            ICondition button = Bindings.MouseInteraction;
            bool isThere = held.Holder != null
                ? held.Holder.Source == InteractionSource.Mouse
                : MouseCapture == null && (button.Held(false) || button.Released(false));
            if (!isThere || !InputHelper.IsActive || !IsActive(held.Owner) || IsIgnored(held.Owner)) return;

            Vector2 drag = Mouse - held.Start;
            IParent? p = null;
            Interaction? taker = null;
            if (held.Holder is not { KeepsDrag: true } && IsDrag(drag)) p = FindDragTaker(held, drag, out taker);
            if (p == null) {
                _heldMouse = held;
                return;
            }
            if (taker == held.Holder) return;

            held.Holder?.Cancel();
            if (taker!.Pressed) {
                // A finger already drags it.
                ConsumeUntilReleased(button);
            } else {
                taker.TakeMouse(p, DragStart(held, drag) - DrawGroup.TotalOffset(p));
            }
        }
        /// <summary>Where a drag went past the threshold, so what it moves doesn't jump.</summary>
        private Vector2 DragStart(HeldTouch held, Vector2 drag) => held.Start + drag * (DragThreshold / Scale / DragLength(drag));
        /// <summary>
        /// Hands the rest of a drag to a pager when the stack it scrolls reaches its end. Another stack doesn't get it,
        /// otherwise a list would drag the one around it along.
        /// </summary>
        private HeldTouch? FollowScroll(HeldTouch held, Vector2 at) {
            StackPanel s = (StackPanel)held.Owner;
            Vector2 past = s.PastEnd(at - DrawGroup.TotalOffset(s));
            if (DragLength(past) <= 0.5f) return held;

            Pager? around = IsOnPager(s, past, false) ? null : FindPager(held, past, false);
            IParent? p = AskParents(s.IsFloatable ? null : s.Parent, around, past, false, false, out Interaction? taker);
            if (p is not Pager || taker!.Pressed) return held;

            s.EndDrag(past);
            taker.TakeTouch(p, held.Id, at - past - DrawGroup.TotalOffset(p));
            return held with { Owner = p, Holder = taker, Role = TouchRole.Rest, Lender = s, End = at - past, Past = past };
        }
        /// <summary>Gives the drag back to the stack when the finger comes back to where the stack reached its end.</summary>
        private HeldTouch? FollowRest(HeldTouch held, Vector2 at) {
            StackPanel s = held.Lender!;
            // The page the stack was in can be gone by now.
            if (!IsActive(s)) return null;
            if (Vector2.Dot(at - held.End, held.Past) >= 0f || s.DragInteraction.Pressed) return held;

            ((Pager)held.Owner).UndoSwipe();
            s.DragInteraction.TakeTouch(s, held.Id, held.End - DrawGroup.TotalOffset(s));
            return FollowScroll(held with { Owner = s, Holder = s.DragInteraction, Role = TouchRole.Scroll, Lender = null }, at);
        }
        private bool IsActive(IComponent c) => _activeComponents.TryGetValue(c.Id, out IComponent? active) && active == c;
        /// <summary>The offset of the groups that UpdateInput is in.</summary>
        internal Vector2 InputOffset { get; set; } = Vector2.Zero;
        /// <summary>Moves a parent and everything in it until <see cref="MoveBack"/>.</summary>
        /// <returns>What to pass to MoveBack.</returns>
        internal int MoveGroup(IParent p, Vector2 offset) {
            int start = _moved.Count;
            if (offset == Vector2.Zero) return start;

            IComponent last = p.GetLast();
            for (IComponent c = p; ; c = c.GetNext()) {
                // Some clips follow the bounds by themselves, and have to keep doing that after.
                RectangleF? clip = c is Component own ? own.OwnClip : c.Clip;
                _moved.Add((c, c.X, c.Y, clip));
                c.X += offset.X;
                c.Y += offset.Y;
                if (clip is RectangleF r) c.Clip = DrawGroup.Move(r, offset);

                if (c == last || c.GetNext() == this) break;
            }
            return start;
        }
        /// <summary>Puts everything exactly where it was before <see cref="MoveGroup"/>.</summary>
        internal void MoveBack(int start) {
            for (int i = _moved.Count - 1; i >= start; i--) {
                var (c, x, y, clip) = _moved[i];
                c.X = x;
                c.Y = y;
                if (clip is RectangleF r) c.Clip = r;
            }
            _moved.RemoveRange(start, _moved.Count - start);
        }
        /// <summary>Fades what draws until <see cref="PopOpacity"/>, as one image.</summary>
        /// <returns>What to pass to PopOpacity.</returns>
        internal float PushOpacity(float opacity) {
            float before = _drawOpacity;
            if (opacity < 1f) {
                _drawOpacity *= opacity;
                GuiHelper.ShapeBatch?.PushLayer(opacity);
            }
            return before;
        }
        internal void PopOpacity(float opacity, float before) {
            if (opacity < 1f) {
                GuiHelper.ShapeBatch?.PopLayer();
            }
            _drawOpacity = before;
        }
        /// <summary>How opaque the groups that are drawing are together.</summary>
        internal float DrawOpacity => _drawOpacity;
        /// <summary>The closest parent that's a focus scope, or the root.</summary>
        internal IParent ScopeOf(IComponent c) {
            for (IParent? p = c.Parent; p != null; p = p.Parent) {
                if (p.IsFocusScope) return p;
            }
            return this;
        }
        /// <summary>Every component in the order they were put.</summary>
        private IEnumerable<IComponent> Walk() {
            for (IComponent c = GetNext(); c != this; c = c.GetNext()) {
                yield return c;
            }
        }
        private IMGUI MakeCurrent() {
            IMGUI previous = GuiHelper.CurrentIMGUI;
            GuiHelper.CurrentIMGUI = this;
            return previous ?? this;
        }
        private RectangleF AreaOrWindow => Area ?? new RectangleF(0f, 0f, InputHelper.WindowWidth, InputHelper.WindowHeight);

        private void FindPrevFocus() {
            FindFocus(ExtractPrev);
        }
        private void FindNextFocus() {
            FindFocus(ExtractNext);
        }
        private IComponent ExtractPrev(long id) => _activeComponents[id].GetPrev();
        private IComponent ExtractNext(long id) => _activeComponents[id].GetNext();
        private void FindFocus(Func<long, IComponent> getNeighbor) {
            long initialFocus = Id;
            if (Focus != null) {
                initialFocus = Focus.Value;
            }
            long newFocus = initialFocus;
            do {
                var c = getNeighbor(newFocus);
                newFocus = c.Id;
                if (CanFocus(c)) {
                    GrabFocus(c);
                    return;
                }
            } while (initialFocus != newFocus);
        }
        /// <summary>
        /// Mixes every bit of both values into the result with Murmur3's 64 bit finalizer.
        /// A linear combine gives neighbor parents neighbor ids, which lines up their children's ids.
        /// </summary>
        private static long Combine(long seed, long value) {
            unchecked {
                ulong h = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)value;
                h ^= h >> 33;
                h *= 0xFF51AFD7ED558CCDUL;
                h ^= h >> 33;
                h *= 0xC4CEB9FE1A85EC53UL;
                h ^= h >> 33;
                return (long)h;
            }
        }

        /// <summary>The id hash that each PushId saved so that PopId can restore it.</summary>
        private readonly Stack<long> _idStack = new();
        private long _idHash = 0;

        private readonly Stack<(IParent Parent, int MaxChildren, int ChildrenCount)> _parents = new();
        private readonly Dictionary<long, IComponent> _activeComponents = [];
        private long? Focus {
            get => _focus;
            set {
                if (_focus != null) {
                    _activeComponents[_focus.Value].IsFocused = false;
                }
                _focus = value;
                if (_focus != null) {
                    _activeComponents[_focus.Value].IsFocused = true;
                }
            }
        }
        private long? _focus;
        /// <summary>Got focus since the last layout. Its parents scroll to it once it has a position.</summary>
        private IComponent? _reveal;
        internal IParent CurrentParent => _currentParent;
        private IParent _currentParent;
        private int _maxChildren = 0;
        private int _childrenCount = 0;
        private readonly Dictionary<long, int> _idsUsedThisFrame = [];

        private float _scale = 1f;
        private readonly List<(Action<GameTime> Draw, float Opacity)> _onTop = [];
        /// <summary>Where the components of the groups that are drawing were.</summary>
        private readonly List<(IComponent C, float X, float Y, RectangleF? Clip)> _moved = [];
        private float _drawOpacity = 1f;
        private readonly List<ICondition> _untilReleased = [];
        private enum TouchRole {
            /// <summary>Presses a component, or nothing when there's no holder. It can still turn into a drag.</summary>
            Press,
            /// <summary>Scrolls the stack that owns it.</summary>
            Scroll,
            /// <summary>Swipes the pager that owns it, after the stack it scrolled reached its end.</summary>
            Rest,
            /// <summary>Only kept from the game.</summary>
            Spent
        }
        /// <summary>A touch or a mouse press, and where it landed in UI coordinates.</summary>
        private readonly record struct HeldTouch(int Id, Vector2 Start, IComponent Owner, Interaction? Holder, TouchRole Role) {
            /// <summary>Whether it's the mouse, which doesn't have an id.</summary>
            public bool IsMouse { get; init; }
            /// <summary>The stack that gets the drag back if the finger turns around.</summary>
            public StackPanel? Lender { get; init; }
            /// <summary>Where the finger was when that stack reached its end.</summary>
            public Vector2 End { get; init; }
            /// <summary>Points past that end.</summary>
            public Vector2 Past { get; init; }
        }
        private readonly List<HeldTouch> _heldTouches = [];
        private HeldTouch? _heldMouse;
        private readonly List<Interaction> _watched = [];
        private bool _layoutAgain;
        private const int MaxLayoutPasses = 3;
        private IMGUI? _previous;

        private bool _prevPressed = false;
        private bool _nextPressed = false;
    }
}
