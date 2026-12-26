using System;
using System.Runtime.CompilerServices;
using Apos.Tweens;
using Microsoft.Xna.Framework;

namespace Apos.Gui {
    /// <summary>
    /// A group that takes time to open and to close. Put it every frame, and put what's in it while <see cref="IsVisible"/> is true.
    /// It fades by default. It can slide too with <see cref="SlideFrom"/>, and what's in it can have its own spot on the timeline with <see cref="At"/>.
    /// While it closes it's only there to be seen: the pointer goes through it, and it gives up the focus.
    /// </summary>
    /// <remarks>
    /// It leaves the layout to the component in it, usually a stack, a <see cref="MenuPanel"/>, a <see cref="FloatingWindow"/> or a
    /// <see cref="Popup"/>. More than one go over each other. It sets its own <see cref="ListParent.Opacity"/> and
    /// <see cref="ListParent.DrawOffset"/>, so set those on a parent inside it instead.
    /// </remarks>
    public class Transition : ListParent {
        /// <summary>Creates the group. <see cref="Push"/> calls this on the first frame it's put.</summary>
        public Transition(long id) : base(id) {
            ClipChildren = false;
            // Turning around in the middle only takes the part of the duration that's left.
            _progress = new(0f, (from, to) => MathF.Abs(to - from) * (to > from ? OpenDuration : CloseDuration), Apos.Tweens.Easing.Linear, GuiHelper.Clock);
        }

        /// <summary>Whether it's open or opening.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>True on the frame it starts to open. That's a good time to move the focus into it.</summary>
        public bool JustOpened { get; private set; }
        /// <summary>Whether any of it can show. It stays true until it's done closing.</summary>
        public bool IsVisible => IsOpen || Progress > 0f;
        /// <summary>How far it's open, from 0 to 1. It moves at a constant speed.</summary>
        public float Progress => _progress.Value;
        /// <summary>In milliseconds. <see cref="Push"/> sets it.</summary>
        public double OpenDuration { get; private set; }
        /// <summary>In milliseconds. <see cref="Push"/> sets it.</summary>
        public double CloseDuration { get; private set; }

        /// <summary>Whether it fades in and out.</summary>
        public bool Fades { get; set; } = true;
        /// <summary>Where it comes from and goes back to, in UI units from where the layout puts it.</summary>
        public Vector2 SlideFrom { get; set; } = Vector2.Zero;
        /// <summary>The easing of the fade, of the slide, and of <see cref="At"/>. Closing plays it backward. Defaults to CubeOut.</summary>
        public EasingFunction Easing { get; set; } = Apos.Tweens.Easing.CubeOut;

        /// <summary>
        /// How far a part of the opening is, from 0 to 1. Use it for the opacity or the offset of something in the group, so parts can
        /// show up one after the other. Closing goes through all of them backward.
        /// </summary>
        /// <param name="start">When the part starts, in milliseconds since the group started to open.</param>
        /// <param name="duration">How long the part takes, in milliseconds.</param>
        /// <param name="easing">Null uses <see cref="Easing"/>.</param>
        public float At(double start, double duration, EasingFunction? easing = null) {
            // Everything is in place once it's open, even a part that was meant to end later.
            if (Progress >= 1f) return 1f;

            double elapsed = Progress * OpenDuration - start;
            if (elapsed <= 0.0) return 0f;
            return elapsed < duration ? (easing ?? Easing)((float)(elapsed / duration)) : 1f;
        }

        /// <summary>A window in it still comes to the front of the other windows.</summary>
        public override bool IsFloatable { get => base.IsFloatable || _children.Exists(c => c.IsFloatable); set => base.IsFloatable = value; }

        /// <inheritdoc/>
        public override void UpdatePrefSize(GameTime gameTime) {
            base.UpdatePrefSize(gameTime);
            Show();
        }
        private void Show() {
            float shown = Easing(Progress);
            Opacity = Fades ? MathHelper.Clamp(shown, 0f, 1f) : 1f;
            DrawOffset = SlideFrom * (1f - shown);
        }
        /// <inheritdoc/>
        public override void UpdateLayout(GameTime gameTime) {
            // What's in it can place itself anywhere, so the parent around it can't skip it based on where it is.
            if (!ClipChildren) Clip = ContentClip;

            foreach (IComponent c in _children) {
                // A window keeps track of its own position.
                if (!c.IsFloatable) c.XY = XY;
                c.Size = new Vector2(Fit(Width, PrefWidth, c.PrefWidth), Fit(Height, PrefHeight, c.PrefHeight));
                LayoutChild(c, gameTime);
            }

            // They keep their own sizes, until the parent stretches the group or runs out of room.
            static float Fit(float size, float pref, float childPref) => size > pref + 0.01f ? size : MathF.Min(size, childPref);
        }

        private void SetOpen(bool isOpen) {
            JustOpened = isOpen && !IsOpen;
            IsOpen = isOpen;
            IgnoresInput = !isOpen;
            _progress.Target = isOpen ? 1f : 0f;
            // A popup that opens next to something in it needs the current offset. The fade and the slide can still change before the layout.
            Show();
        }

        private readonly EasedValue<float> _progress;

        /// <summary>
        /// Starts a group that opens and closes. Put what's in it only while <see cref="IsVisible"/> is true, and always call <see cref="Pop"/>.
        /// </summary>
        /// <param name="isOpen">Your open state. The group opens or closes when it changes.</param>
        /// <param name="openDuration">In milliseconds.</param>
        /// <param name="closeDuration">In milliseconds.</param>
        /// <param name="id">Usually the caller's line number.</param>
        /// <param name="isAbsoluteId">Whether to use the id as is instead of combining it with the current parent's.</param>
        /// <param name="file">The caller's file. The same line in two files gives two different ids.</param>
        public static Transition Push(bool isOpen, double openDuration = 200, double closeDuration = 150, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            Transition t = IMGUI.Push(id, isAbsoluteId, file, id => new Transition(id));
            t.OpenDuration = openDuration;
            t.CloseDuration = closeDuration;
            t.SetOpen(isOpen);
            return t;
        }
        /// <summary>Ends the group started with <see cref="Push"/>.</summary>
        public static void Pop() {
            GuiHelper.CurrentIMGUI.Pop();
        }
    }
}
