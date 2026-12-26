using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Apos.Input;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using MonoGame.Extended;
using Xunit;
using Track = Apos.Input.Track;

namespace Apos.Gui.Tests {
    /// <summary>Taps, and drags that a parent takes over from what the finger landed on.</summary>
    public class TouchTests {
        public TouchTests() {
            GuiHelper.Font = _font;
            InputHelper.Setup(_input);
            _ui = new IMGUI { Area = new RectangleF(0, 0, 800, 480), DragThreshold = 10f };
        }

        [Fact]
        public void ATapThatMovesALittleStillClicks() {
            List(out Func<Vertical> list, out Button[] buttons, out Action build);
            bool clicked = false;
            void Build() {
                build();
                clicked |= buttons[1].Clicked;
            }

            Frame(Build);
            Vector2 at = buttons[1].Bounds.Center;
            Drag(Build, at, at + new Vector2(0f, -9f));
            Assert.False(clicked);
            Lift(Build);

            Assert.True(clicked);
            Assert.Equal(0f, list().OffsetY);
        }

        [Fact]
        public void ADragOnAButtonScrollsItsStack() {
            List(out Func<Vertical> list, out Button[] buttons, out Action build);
            bool clicked = false;
            void Build() {
                build();
                clicked |= buttons[1].Clicked;
            }

            Frame(Build);
            Vector2 at = buttons[1].Bounds.Center;
            // Ends on the button that it started on, since that one moves with the finger.
            Drag(Build, at, at + new Vector2(0f, -30f));
            Assert.False(buttons[1].Interaction.Pressed);
            Assert.True(list().DragInteraction.Pressed);
            // The threshold itself doesn't scroll, so the content doesn't jump.
            Assert.Equal(-20f, list().OffsetY, 3);

            Drag(Build, at + new Vector2(0f, -50f));
            Assert.Equal(-40f, list().OffsetY, 3);
            Lift(Build);

            Assert.False(clicked);
            Assert.False(list().DragInteraction.Pressed);
        }

        [Fact]
        public void AFlickThatLiftsRightAwayDoesntClick() {
            List(out _, out Button[] buttons, out Action build);
            bool clicked = false;
            void Build() {
                build();
                clicked |= buttons.Any(b => b.Clicked);
            }

            Frame(Build);
            Vector2 at = buttons[1].Bounds.Center;
            Touch(Build, TouchLocationState.Pressed, at);
            Touch(Build, TouchLocationState.Released, at + new Vector2(0f, -12f));

            Assert.False(clicked);
            Assert.False(buttons[1].Interaction.Pressed);
        }

        [Fact]
        public void ADragAcrossTheStackLeavesTheButtonAlone() {
            List(out Func<Vertical> list, out Button[] buttons, out Action build);

            Frame(build);
            Vector2 at = buttons[1].Bounds.Center;
            Drag(build, at, at + new Vector2(15f, 5f));

            Assert.True(buttons[1].Interaction.Pressed);
            Assert.False(list().DragInteraction.Pressed);
        }

        [Fact]
        public void AStackThatFitsLeavesTheButtonAlone() {
            Button b = null!;
            void Build() {
                Vertical.Push();
                b = Button.Put("Play");
                Vertical.Pop();
            }

            Frame(Build);
            Vector2 at = b.Bounds.Center;
            Drag(Build, at, at + new Vector2(0f, 15f));
            Lift(Build);

            Assert.True(b.Clicked);
        }

        [Fact]
        public void TheThresholdIsInPixelsWhateverTheScale() {
            _ui.Scale = 2f;
            List(out Func<Vertical> list, out Button[] buttons, out Action build);

            Frame(build);
            Vector2 at = buttons[1].Bounds.Center * 2f;
            Drag(build, at, at + new Vector2(0f, -9f));
            Assert.True(buttons[1].Interaction.Pressed);
            Drag(build, at + new Vector2(0f, -30f));

            Assert.False(buttons[1].Interaction.Pressed);
            Assert.Equal(-10f, list().OffsetY, 3);

            Lift(build);
            _ui.DragThreshold = 100f;
            at = buttons[2].Bounds.Center * 2f;
            Drag(build, at, at + new Vector2(0f, -30f));
            Assert.True(buttons[2].Interaction.Pressed);
        }

        [Fact]
        public void AMouseDragStillClicks() {
            List(out Func<Vertical> list, out Button[] buttons, out Action build);
            bool clicked = false;
            void Build() {
                build();
                clicked |= buttons[1].Clicked;
            }

            Frame(Build);
            Vector2 top = new(buttons[1].X + 5f, buttons[1].Top + 2f);
            Mouse(Build, top, ButtonState.Pressed);
            Mouse(Build, top + new Vector2(0f, 30f), ButtonState.Pressed);
            Assert.True(buttons[1].Interaction.Pressed);
            Mouse(Build, top + new Vector2(0f, 30f), ButtonState.Released);

            Assert.True(clicked);
            Assert.Equal(0f, list().OffsetY);
        }

        [Fact]
        public void ASliderKeepsItsDrag() {
            float value = 0.5f;
            Vertical list = null!;
            Slider s = null!;
            void Build() {
                Dock.Put(0f, 0f, 300f, 100f);
                list = Vertical.Push();
                s = Slider.Put(ref value, 0f, 1f);
                for (int i = 0; i < 10; i++) Button.Put($"Item {i}", id: i);
                Vertical.Pop();
            }

            Frame(Build);
            Vector2 at = s.Bounds.Center;
            Drag(Build, at, at + new Vector2(20f, -60f));

            Assert.True(s.Interaction.Pressed);
            Assert.True(value > 0.5f);
            Assert.Equal(0f, list.OffsetY);
        }

        [Fact]
        public void ATextboxKeepsItsDragToSelect() {
            string text = "one\ntwo\nthree";
            Vertical list = null!;
            Textbox t = null!;
            void Build() {
                Dock.Put(0f, 0f, 320f, 100f);
                list = Vertical.Push();
                t = Textbox.Put(ref text);
                t.Multiline = true;
                for (int i = 0; i < 10; i++) Button.Put($"Item {i}", id: i);
                Vertical.Pop();
            }

            Frame(Build);
            Vector2 at = t.XY + new Vector2(12f);
            Drag(Build, at, at + new Vector2(0f, 60f));

            Assert.True(t.HasSelection);
            Assert.False(list.DragInteraction.Pressed);
        }

        [Fact]
        public void AWindowKeepsItsTitleDrag() {
            FloatingWindow w = null!;
            void Build() {
                w = FloatingWindow.Push("Bag");
                Label.Put("Sword");
                FloatingWindow.Pop();
            }

            Frame(Build);
            Frame(Build);
            Vector2 before = w.XY;
            Vector2 at = w.TitleBar.Center;
            Drag(Build, at, at + new Vector2(0f, -30f));

            Assert.True(w.TitleInteraction.Pressed);
            Assert.Equal(before.Y - 30f, w.Y, 3);
        }

        [Fact]
        public void ADragInAWindowDoesntScrollWhatsBehindIt() {
            Button inside = null!;
            Vertical list = null!;
            void Build() {
                Dock.Put(0f, 0f, 800f, 480f);
                list = Vertical.Push();
                FloatingWindow.Push("Bag");
                inside = Button.Put("Sword");
                FloatingWindow.Pop();
                for (int i = 0; i < 30; i++) Button.Put($"Item {i}", id: i);
                Vertical.Pop();
            }

            Frame(Build);
            Frame(Build);
            Vector2 at = inside.Bounds.Center;
            Drag(Build, at, at + new Vector2(0f, -30f));
            Assert.True(inside.Interaction.Pressed);
            Assert.True(list.CanScroll);
            Assert.Equal(0f, list.OffsetY);
        }

        [Fact]
        public void TheScrollbarThumbKeepsItsDrag() {
            List(out Func<Vertical> list, out _, out Action build);

            Frame(build);
            Vector2 at = list().ScrollbarThumb.Center;
            Drag(build, at, at + new Vector2(0f, 20f));

            Assert.True(list().ScrollbarInteraction.Pressed);
            Assert.False(list().DragInteraction.Pressed);
            Assert.True(list().OffsetY < -20f);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void TheNestedStackInTheDragsDirectionGetsIt(bool onAButton) {
            Horizontal row = null!;
            Vertical column = null!;
            Component target = null!;
            void Build() {
                Dock.Put(0f, 0f, 400f, 200f);
                row = Horizontal.Push();
                for (int i = 0; i < 4; i++) {
                    _ui.PushId(i);
                    Vertical v = Vertical.Push();
                    for (int j = 0; j < 10; j++) {
                        // A label doesn't take the touch, so the column itself does.
                        Component c = onAButton ? Button.Put($"Item {i} {j}", id: j) : Label.Put($"Item {i} {j}", id: j);
                        if (i == 0 && j == 1) (column, target) = (v, c);
                    }
                    Vertical.Pop();
                    _ui.PopId();
                }
                Horizontal.Pop();
            }

            Frame(Build);
            Vector2 at = target.Bounds.Center;
            Drag(Build, at, at + new Vector2(-40f, -5f));
            Assert.True(row.DragInteraction.Pressed);
            Assert.False(column.DragInteraction.Pressed);
            Assert.True(row.OffsetX < 0f);
            // It stays with the one that got it, even if the finger turns.
            float x = row.OffsetX;
            Drag(Build, at + new Vector2(-40f, -100f));
            Assert.True(row.DragInteraction.Pressed);
            Assert.Equal(x, row.OffsetX);
            Lift(Build);

            at = target.Bounds.Center;
            Drag(Build, at, at + new Vector2(5f, -40f));
            Assert.True(column.DragInteraction.Pressed);
            Assert.False(row.DragInteraction.Pressed);
            Assert.True(column.OffsetY < 0f);
        }

        [Fact]
        public void AStackAtItsEndPassesTheDragOn() {
            Vertical outer = null!, inner = null!;
            Button b = null!;
            void Build() {
                Dock.Put(0f, 0f, 400f, 200f);
                outer = Vertical.Push();
                Block.Put(300f, 150f);
                inner = Vertical.Push();
                for (int i = 0; i < 10; i++) {
                    Button item = Button.Put($"Inner {i}", id: i);
                    if (i == 1) b = item;
                }
                Vertical.Pop();
                for (int i = 0; i < 10; i++) Button.Put($"Outer {i}", id: i);
                Vertical.Pop();
            }

            Frame(Build);
            Vector2 at = b.Bounds.Center;
            Drag(Build, at, at + new Vector2(0f, -30f));
            Assert.True(inner.DragInteraction.Pressed);
            Drag(Build, at + new Vector2(0f, 200f));
            Lift(Build);
            Assert.Equal(0f, inner.OffsetY);

            // Both are at their top, so the closest one gets it and the button still doesn't click.
            Drag(Build, at, at + new Vector2(0f, 20f));
            Assert.True(inner.DragInteraction.Pressed);
            Lift(Build);
            Assert.False(b.Clicked);

            // It doesn't get passed on in the middle of a swipe, so a long list doesn't drag the one around it along.
            Drag(Build, at, at + new Vector2(0f, -400f), at + new Vector2(0f, -500f));
            Assert.True(inner.DragInteraction.Pressed);
            Assert.Equal(0f, outer.OffsetY);
            Drag(Build, at + new Vector2(0f, 200f));
            Lift(Build);

            outer.OffsetY = -50f;
            for (int i = 0; i < 80; i++) Frame(Build);
            Assert.Equal(-50f, outer.OffsetY, 2);
            at = b.Bounds.Center;
            Drag(Build, at, at + new Vector2(0f, 20f));
            Assert.True(outer.DragInteraction.Pressed);
            Assert.False(inner.DragInteraction.Pressed);
        }

        [Fact]
        public void ASecondFingerOnAListThatScrollsDoesntClick() {
            List(out Func<Vertical> list, out Button[] buttons, out Action build);
            bool clicked = false, leaked = false;
            void Build() {
                build();
                clicked |= buttons.Any(b => b.Clicked);
                foreach (TouchLocation t in InputHelper.NewTouch) leaked |= Track.TouchCondition.IsUnique(t.Id);
            }

            Frame(Build);
            Vector2 a = buttons[1].Bounds.Center, b = buttons[2].Bounds.Center, up = new(0f, -20f);
            Touch(Build, (1, TouchLocationState.Pressed, a));
            Touch(Build, (1, TouchLocationState.Moved, a + up), (2, TouchLocationState.Pressed, b));
            Touch(Build, (1, TouchLocationState.Moved, a + up), (2, TouchLocationState.Moved, b + up));
            Assert.True(list().DragInteraction.Pressed);
            Assert.False(buttons[2].Interaction.Pressed);
            Touch(Build, (1, TouchLocationState.Moved, a + up), (2, TouchLocationState.Released, b + up));

            Assert.False(clicked);
            Assert.False(leaked);
            Assert.True(list().DragInteraction.Pressed);
        }

        [Fact]
        public void TheReleaseOfATapDoesntReachTheGame() {
            bool leaked = false;
            Button b = null!;
            void Build() {
                b = Button.Put("Play");
                foreach (TouchLocation t in InputHelper.NewTouch) leaked |= Track.TouchCondition.IsUnique(t.Id);
            }

            Frame(Build);
            Drag(Build, b.Bounds.Center);
            Lift(Build);
            Assert.True(b.Clicked);
            Assert.False(leaked);
        }

        [Fact]
        public void ACustomParentCanTakeADrag() {
            Tray tray = null!;
            Button b = null!;
            void Build() {
                tray = IMGUI.Push(1, false, "", id => new Tray(id));
                b = Button.Put("Card");
                _ui.Pop();
            }

            Frame(Build);
            Vector2 at = b.Bounds.Center;
            Drag(Build, at, at + new Vector2(0f, 30f));
            Assert.True(b.Interaction.Pressed);
            Drag(Build, at + new Vector2(50f, 30f));

            Assert.False(b.Interaction.Pressed);
            Assert.Equal(InteractionSource.Touch, tray.Drag.Source);
            Assert.Equal(40f, tray.Moved.X, 3);
            Lift(Build);
            Assert.False(tray.Drag.Pressed);
            Assert.False(b.Clicked);
        }

        [Fact]
        public void APopupClosesOnAPressOutsideByDefault() {
            bool open = true;
            Action build = PopupWith(() => open, v => open = v, false, out _);

            Frame(build);
            Drag(build, new Vector2(5f, 5f));
            Frame(build);

            Assert.False(open);
        }

        [Fact]
        public void APopupCanWaitForATapOutside() {
            bool open = true;
            Action build = PopupWith(() => open, v => open = v, true, out Func<Popup> popup);
            Vector2 outside = new(5f, 5f);

            // A swipe that starts outside, even one that comes back.
            Frame(build);
            Drag(build, outside, outside + new Vector2(50f, 0f), outside);
            Lift(build);
            Frame(build);
            Assert.True(open);

            // A tap inside, and one that slides in from right outside.
            Drag(build, popup().Bounds.Center);
            Lift(build);
            Frame(build);
            Assert.True(open);
            Vector2 edge = new(popup().Left - 2f, popup().Bounds.Center.Y);
            Drag(build, edge, edge + new Vector2(5f, 0f));
            Lift(build);
            Frame(build);
            Assert.True(open);

            Drag(build, outside, outside + new Vector2(3f, 0f));
            Assert.True(open);
            Lift(build);
            Assert.False(open);
        }

        [Fact]
        public void AMouseTapOutsideClosesAPopupThatWaitsForIt() {
            bool open = true;
            Action build = PopupWith(() => open, v => open = v, true, out _);
            Vector2 outside = new(5f, 5f);

            Frame(build);
            Mouse(build, outside, ButtonState.Pressed);
            Mouse(build, outside + new Vector2(50f, 0f), ButtonState.Pressed);
            Mouse(build, outside + new Vector2(50f, 0f), ButtonState.Released);
            Assert.True(open);

            Mouse(build, outside, ButtonState.Pressed);
            Assert.True(open);
            Mouse(build, outside, ButtonState.Released);
            Assert.False(open);
        }

        private static Action PopupWith(Func<bool> isOpen, Action<bool> setOpen, bool tap, out Func<Popup> popup) {
            Popup p = null!;
            popup = () => p;
            return () => {
                bool open = isOpen();
                if (!open) return;
                p = Popup.Push(ref open);
                if (tap) p.CloseOnOutsideTap = true;
                Button.Put("Yes");
                Popup.Pop();
                setOpen(open);
            };
        }

        /// <summary>Follows a sideways drag, from wherever in it the finger landed.</summary>
        private class Tray(long id) : ListParent(id) {
            public Interaction Drag { get; } = new() { UsesMouse = false };
            public Vector2 Moved { get; private set; }

            public override Interaction? TakeDrag(Vector2 drag, bool evenAtEnd) => MathF.Abs(drag.X) > MathF.Abs(drag.Y) ? Drag : null;
            public override void UpdateInput(GameTime gameTime) {
                base.UpdateInput(gameTime);
                Drag.UpdateInput(this);
                if (Drag.Pressed) Moved = Drag.Position - Drag.PressPosition;
            }
        }

        /// <summary>Ten buttons in a stack that shows about three.</summary>
        private static void List(out Func<Vertical> list, out Button[] buttons, out Action build) {
            Vertical v = null!;
            var b = new Button[10];
            list = () => v;
            buttons = b;
            build = () => {
                Dock.Put(0f, 0f, 300f, 180f);
                v = Vertical.Push(id: 1);
                for (int i = 0; i < b.Length; i++) b[i] = Button.Put($"Item {i}", id: i);
                Vertical.Pop();
            };
        }

        /// <summary>Lands on the first spot if the finger isn't down yet, then moves through the rest, one frame each.</summary>
        private void Drag(Action build, params Vector2[] path) {
            foreach (Vector2 p in path) {
                Touch(build, _isDown ? TouchLocationState.Moved : TouchLocationState.Pressed, p);
            }
        }
        private void Lift(Action build) => Touch(build, TouchLocationState.Released, _at);
        private void Touch(Action build, TouchLocationState state, Vector2 at) {
            if (state == TouchLocationState.Pressed) _id++;
            _isDown = state != TouchLocationState.Released;
            _at = at;
            Touch(build, (_id, state, at));
        }
        private void Touch(Action build, params (int Id, TouchLocationState State, Vector2 At)[] touches) {
            _input.Touch = new TouchCollection([.. touches.Select(t => new TouchLocation(t.Id, t.State, t.At))]);
            Frame(build);
            _input.Touch = new TouchCollection([]);
        }
        private void Mouse(Action build, Vector2 p, ButtonState left) {
            _input.Mouse = new MouseState((int)p.X, (int)p.Y, 0, left, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
            Frame(build);
        }

        private void Frame(Action build) {
            _time += TimeSpan.FromMilliseconds(16);
            var gameTime = new GameTime(_time, TimeSpan.FromMilliseconds(16));
            GuiHelper.UpdateSetup(gameTime);
            _ui.UpdateStart(gameTime);
            build();
            _ui.UpdateEnd(gameTime);
            GuiHelper.UpdateCleanup();
        }

        private int _id;
        private bool _isDown;
        private Vector2 _at;
        private readonly SimulatedInput _input = new();
        private readonly IMGUI _ui;
        private TimeSpan _time = TimeSpan.Zero;

        private static readonly ShapeFont _font = new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "source-code-pro-medium.ttf")));
    }
}
