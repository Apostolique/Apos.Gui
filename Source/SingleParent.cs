using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace Apos.Gui {
    /// <summary>
    /// A parent with at most one child. By default the child gets the parent's size, and the parent prefers the child's size.
    /// Override UpdatePrefSize and UpdateLayout to place the child differently.
    /// </summary>
    public class SingleParent(long id) : Component(id), IParent {
        /// <summary>The child, or null when there isn't one.</summary>
        public IComponent? Child { get; set; }

        /// <inheritdoc/>
        public override void UpdateSetup(GameTime gameTime) {
            Child?.UpdateSetup(gameTime);
        }
        /// <inheritdoc/>
        public override void UpdateInput(GameTime gameTime) {
            if (Child != null) UpdateChildInput(Child, gameTime);
        }
        /// <inheritdoc/>
        public override void Update(GameTime gameTime) {
            Child?.Update(gameTime);
        }

        /// <inheritdoc/>
        public override void UpdatePrefSize(GameTime gameTime) {
            if (Child != null) {
                Child.UpdatePrefSize(gameTime);

                PrefWidth = Child.PrefWidth;
                PrefHeight = Child.PrefHeight;
            }
        }
        /// <inheritdoc/>
        public virtual void UpdateLayout(GameTime gameTime) {
            if (Child != null) {
                Child.Bounds = Bounds;
                LayoutChild(gameTime);
            }
        }
        /// <summary>
        /// Clips the child to this parent and lays out the child's own children. Call it after placing the child.
        /// </summary>
        protected void LayoutChild(GameTime gameTime) {
            if (Child != null) {
                Child.Clip = Child.Bounds.Intersect(DrawGroup.ClipFrom(this, DrawGroup.OffsetOf(Child)));

                if (Child is IParent p) {
                    p.UpdateLayout(gameTime);
                }
            }
        }

        /// <summary>Updates the child's input where its <see cref="DrawOffset"/> draws it. Call it instead of the child's own UpdateInput.</summary>
        protected static void UpdateChildInput(IComponent c, GameTime gameTime) => DrawGroup.UpdateInput(c, gameTime);
        /// <summary>Draws the child with its <see cref="DrawOffset"/> and its <see cref="Opacity"/>. Call it instead of the child's own Draw.</summary>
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
        /// Keeps the child's Clip inside this parent. Turn it off for something that slides out of it. The child can then draw,
        /// and be pressed, as far as the parents around this one let it.
        /// </summary>
        public bool ClipChildren { get; set; } = true;
        /// <inheritdoc/>
        public virtual RectangleF ContentClip => ClipChildren || Parent == null ? Clip : DrawGroup.ClipFrom(Parent, DrawOffset);

        /// <inheritdoc/>
        public override void Draw(GameTime gameTime) {
            if (Child == null) return;

            // A child that stays in place already fits. One that's drawn at an offset can leave this parent.
            bool cuts = ClipChildren && DrawGroup.OffsetOf(Child) != Vector2.Zero;
            if (cuts) GuiHelper.PushClip(Clip);
            DrawChild(Child, gameTime);
            if (cuts) GuiHelper.PopClip();
        }

        /// <inheritdoc/>
        public virtual void Add(IComponent c) {
            if (c != Child) {
                if (Child != null) {
                    Child.Parent = null;
                }
                Child = c;
                Child.Parent = this;
            }
        }
        /// <inheritdoc/>
        public virtual void Remove(IComponent c) {
            if (Child == c) {
                Child.Parent = null;
                Child = null;
            }
        }
        /// <inheritdoc/>
        public virtual void Reset() { }
        /// <inheritdoc/>
        public virtual int PeekNextIndex() => 0;
        /// <inheritdoc/>
        public virtual int NextIndex() => 0;

        /// <inheritdoc/>
        public override IComponent GetPrev() {
            return Parent?.GetPrev(this) ?? Child?.GetLast() ?? this;
        }
        /// <inheritdoc/>
        public override IComponent GetNext() {
            return Child ?? Parent?.GetNext(this) ?? this;
        }
        /// <inheritdoc/>
        public virtual IComponent GetPrev(IComponent c) {
            return this;
        }
        /// <inheritdoc/>
        public virtual IComponent GetNext(IComponent c) {
            return Parent?.GetNext(this) ?? this;
        }
        /// <inheritdoc/>
        public override IComponent GetLast() {
            return Child?.GetLast() ?? this;
        }

        /// <inheritdoc/>
        public virtual void SendToTop(IComponent c) {
            LastFocus = Root.CurrentFrame;
            Parent?.SendToTop(this);
        }

        /// <inheritdoc/>
        public virtual bool IsFocusScope { get; set; } = false;
        /// <inheritdoc/>
        public virtual IComponent? Navigate(IComponent from, Direction direction) => null;
        /// <inheritdoc/>
        public virtual Interaction? TakeDrag(Vector2 drag, bool evenAtEnd) => null;
    }
}
