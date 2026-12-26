using System.Collections.Generic;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace Apos.Gui {
    /// <summary>
    /// A parent with any number of children, kept in the order they were put.
    /// Children draw in that order, except floatables which stay on top in the order they were brought there.
    /// By default each child keeps its own position and gets its preferred size. Override UpdatePrefSize and UpdateLayout to arrange them.
    /// </summary>
    public class ListParent(long id) : Component(id), IParent {
        /// <inheritdoc/>
        public override void UpdateSetup(GameTime gameTime) {
            foreach (var c in _children)
                c.UpdateSetup(gameTime);
        }
        /// <inheritdoc/>
        public override void UpdateInput(GameTime gameTime) {
            for (int i = _childrenRenderOrder.Count - 1; i >= 0; i--) {
                UpdateChildInput(_childrenRenderOrder[i], gameTime);
            }
        }
        /// <inheritdoc/>
        public override void Update(GameTime gameTime) {
            foreach (var c in _children)
                c.Update(gameTime);
        }

        /// <inheritdoc/>
        public override void UpdatePrefSize(GameTime gameTime) {
            float maxWidth = 0;
            float maxHeight = 0;

            foreach (var c in _children) {
                c.UpdatePrefSize(gameTime);
                maxWidth = MathHelper.Max(c.PrefWidth, maxWidth);
                maxHeight = MathHelper.Max(c.PrefHeight, maxHeight);
            }

            PrefWidth = maxWidth;
            PrefHeight = maxHeight;
        }
        /// <inheritdoc/>
        public virtual void UpdateLayout(GameTime gameTime) {
            foreach (var c in _children) {
                c.Width = c.PrefWidth;
                c.Height = c.PrefHeight;
                LayoutChild(c, gameTime);
            }
        }
        /// <summary>
        /// Clips a child to this parent and lays out the child's own children. Call it after placing the child.
        /// </summary>
        protected void LayoutChild(IComponent c, GameTime gameTime) {
            c.Clip = c.Bounds.Intersect(DrawGroup.ClipFrom(this, DrawGroup.OffsetOf(c)));

            if (c is IParent p) {
                p.UpdateLayout(gameTime);
            }
        }

        /// <summary>Updates a child's input where its <see cref="DrawOffset"/> draws it. Call it instead of the child's own UpdateInput.</summary>
        protected static void UpdateChildInput(IComponent c, GameTime gameTime) => DrawGroup.UpdateInput(c, gameTime);
        /// <summary>Draws a child with its <see cref="DrawOffset"/> and its <see cref="Opacity"/>. Call it instead of the child's own Draw.</summary>
        protected static void DrawChild(IComponent c, GameTime gameTime) => DrawGroup.Draw(c, gameTime);

        /// <summary>
        /// Moves this parent and everything in it when drawing, in UI units, without changing the layout. What's around it doesn't move,
        /// and the parents around it still clip it. Presses follow, so the player can press things where they see them.
        /// The focus moves around as if there was no offset.
        /// </summary>
        public Vector2 DrawOffset { get; set; } = Vector2.Zero;
        /// <summary>
        /// Fades this parent and everything in it as one image, from 0 to 1. Custom looks fade too. Below 1 it takes a render target
        /// about as large as the group, so fade one parent instead of each of its children. It doesn't change input, even at 0.
        /// </summary>
        public float Opacity { get; set; } = 1f;

        /// <summary>
        /// Cuts the children where this parent ends. Turn it off for something that slides out of it. Its children then draw,
        /// and can be pressed, as far as the parents around this one let them. A stack that scrolls shows everything it scrolled away.
        /// </summary>
        public bool ClipChildren { get; set; } = true;
        /// <inheritdoc/>
        public virtual RectangleF ContentClip => ClipChildren || Parent == null ? Clip : DrawGroup.ClipFrom(Parent, DrawOffset);
        /// <summary>Corner radius of the clip the children draw in.</summary>
        public float ClipRounding { get; set; } = 0f;

        /// <inheritdoc/>
        public override void Draw(GameTime gameTime) {
            bool clips = ClipChildren;
            // The clip stack cuts the bounds down to what the parents leave visible.
            if (clips) GuiHelper.PushClip(Bounds, ClipRounding);
            RectangleF visible = Clip;
            foreach (var c in _childrenRenderOrder) {
                RectangleF clip = DrawGroup.Move(c.Clip, DrawGroup.OffsetOf(c));
                // A child's clip is already the part of it that shows. Without a cut here, it doesn't have to be inside this parent.
                if (clips ? visible.Intersects(clip) : clip.Width > 0f && clip.Height > 0f) {
                    DrawChild(c, gameTime);
                }
            }
            if (clips) GuiHelper.PopClip();
        }

        /// <inheritdoc/>
        public virtual void Add(IComponent c) {
            c.Parent = this;
            ChildList.Insert(_children, _childrenRenderOrder, c);
        }
        /// <inheritdoc/>
        public virtual void Remove(IComponent c) {
            c.Parent = null;
            ChildList.Remove(_children, _childrenRenderOrder, c);
        }
        /// <inheritdoc/>
        public virtual void Reset() {
            _nextChildIndex = 0;
        }
        /// <inheritdoc/>
        public virtual int PeekNextIndex() => _nextChildIndex;
        /// <inheritdoc/>
        public virtual int NextIndex() => _nextChildIndex++;

        /// <summary>
        /// If this component has a parent, it will ask the parent to return this component's previous neighbor.
        /// If it has children, it will return the last one.
        /// Otherwise it will return itself.
        /// </summary>
        public override IComponent GetPrev() {
            return Parent?.GetPrev(this) ?? (_children.Count > 0 ? _children[^1].GetLast() : this);
        }
        /// <summary>
        /// If this component has children, it will return the first one.
        /// If it has a parent it will ask the parent to return this component's next neighbor.
        /// Otherwise, it will return itself.
        /// </summary>
        public override IComponent GetNext() {
            return _children.Count > 0 ? _children[0] : Parent?.GetNext(this) ?? this;
        }
        /// <summary>
        /// If the child isn't the first one, it will return the child before it.
        /// Otherwise it will return itself.
        /// </summary>
        public virtual IComponent GetPrev(IComponent c) {
            int index = c.Index - 1;
            return index >= 0 ? _children[index].GetLast() : this;
        }
        /// <summary>
        /// If the child isn't the last one, it will return the child after it.
        /// If it has a parent, it will ask the parent to return this component's next neighbor.
        /// Otherwise it will return itself.
        /// </summary>
        public virtual IComponent GetNext(IComponent c) {
            int index = c.Index + 1;
            return index < _children.Count ? _children[index] : Parent?.GetNext(this) ?? this;
        }
        /// <summary>
        /// Returns the last child in this component tree.
        /// </summary>
        public override IComponent GetLast() {
            return _children.Count > 0 ? _children[^1].GetLast() : this;
        }

        /// <inheritdoc/>
        public virtual void SendToTop(IComponent c) {
            LastFocus = Root.CurrentFrame;
            if (c.IsFloatable) {
                _childrenRenderOrder.Remove(c);
                _childrenRenderOrder.Add(c);
            }

            Parent?.SendToTop(this);
        }

        /// <inheritdoc/>
        public virtual bool IsFocusScope { get; set; } = false;
        /// <inheritdoc/>
        public virtual IComponent? Navigate(IComponent from, Direction direction) => null;
        /// <inheritdoc/>
        public virtual Interaction? TakeDrag(Vector2 drag, bool evenAtEnd) => null;

        /// <summary>Children with a higher one draw over the others.</summary>
        internal int DrawIndexOf(IComponent c) => _childrenRenderOrder.IndexOf(c);

        /// <summary>The index the next child gets. <see cref="Reset"/> sets it back to 0 every frame.</summary>
        protected int _nextChildIndex = 0;
        /// <summary>The children in the order they were put.</summary>
        protected List<IComponent> _children = [];
        /// <summary>The children in the order they draw. A floatable moves to the end when it's sent to the top.</summary>
        protected List<IComponent> _childrenRenderOrder = [];
    }
}
