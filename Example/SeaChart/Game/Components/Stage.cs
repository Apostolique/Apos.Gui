using System;
using System.Runtime.CompilerServices;
using Apos.Gui;
using Apos.Tweens;
using Microsoft.Xna.Framework;

namespace GameProject {
    /// <summary>
    /// A screen of the game that takes time to open and to close. Put it every frame, and only put what's in it while
    /// <see cref="IsVisible"/> is true. It has one timeline that goes forward to open and backward to close. What's in it reads it with <see cref="At"/>.
    /// While it closes it's only there to be seen, so the screen that opens at the same time gets all the input.
    /// </summary>
    public class Stage : ListParent {
        public Stage(long id) : base(id) {
            _time = new(0f, (from, to) => MathF.Abs(to - from) * (to > from ? OpenDuration : CloseDuration), Easing.Linear, GuiHelper.Clock);
        }

        public bool IsOpen { get; private set; }
        /// <summary>True on the frame it starts to open. That's when to move the focus into it.</summary>
        public bool JustOpened { get; private set; }
        public bool IsVisible => IsOpen || _time.Value > 0f;
        /// <summary>In milliseconds.</summary>
        public double OpenDuration { get; set; }
        /// <summary>In milliseconds.</summary>
        public double CloseDuration { get; set; }
        /// <summary>From 0 to 1.</summary>
        public float Time => _time.Value;

        /// <summary>How far a part of the opening is, from 0 to 1.</summary>
        /// <param name="start">When it starts, in milliseconds since the screen opened.</param>
        /// <param name="duration">In milliseconds.</param>
        /// <param name="easing">Defaults to QuartOut.</param>
        public float At(double start, double duration, Func<float, float>? easing = null) {
            float t = Paint.Clamp01((float)((_time.Value * OpenDuration - start) / duration));
            return easing != null ? easing(t) : Easing.QuartOut(t);
        }

        // The arrows and Tab stay in the open screen.
        public override bool IsFocusScope { get; set; } = true;
        public override IComponent GetNext() => IsOpen ? base.GetNext() : Parent?.GetNext(this) ?? this;
        public override IComponent GetLast() => IsOpen ? base.GetLast() : this;

        public override void UpdateInput(GameTime gameTime) {
            if (IsOpen) base.UpdateInput(gameTime);
        }
        public override void UpdatePrefSize(GameTime gameTime) {
            base.UpdatePrefSize(gameTime);
            PrefSize = Root.Size;
        }

        private void SetOpen(bool isOpen) {
            JustOpened = isOpen && !IsOpen;
            IsOpen = isOpen;
            _time.Target = isOpen ? 1f : 0f;
        }

        private readonly EasedValue<float> _time;

        public static Stage Push(bool isOpen, double openDuration, double closeDuration, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            Stage s = IMGUI.Push(id, isAbsoluteId, file, id => new Stage(id));
            s.OpenDuration = openDuration;
            s.CloseDuration = closeDuration;
            s.SetOpen(isOpen);
            return s;
        }
        public static void Pop() {
            GuiHelper.CurrentIMGUI.Pop();
        }
    }
}
