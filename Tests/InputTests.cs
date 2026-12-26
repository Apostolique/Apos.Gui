using System;
using System.IO;
using Apos.Input;
using Apos.Shapes;
using Apos.Tweens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using Xunit;

namespace Apos.Gui.Tests {
    /// <summary>Drives whole frames with simulated devices, the way a game loop would.</summary>
    public class InputTests {
        public InputTests() {
            GuiHelper.Font = _font;
            InputHelper.Setup(_input);
            _ui = new IMGUI { Area = new RectangleF(0, 0, 800, 480) };
        }

        [Fact]
        public void MouseClicksAButton() {
            Button b = null!;
            void Build() => b = Button.Put("Play");

            Frame(Build);
            Vector2 center = b.Bounds.Center;
            _input.Mouse = Mouse(center, ButtonState.Pressed);
            Frame(Build);
            Assert.False(b.Clicked);
            _input.Mouse = Mouse(center, ButtonState.Released);
            Frame(Build);

            Assert.True(b.Clicked);
        }

        [Fact]
        public void ArrowsMoveTheFocusAndEnterClicks() {
            Button play = null!, quit = null!;
            void Build() {
                Vertical.Push();
                play = Button.Put("Play");
                quit = Button.Put("Quit");
                Vertical.Pop();
            }

            Frame(Build);
            Tap(Build, Keys.Down);
            Assert.True(play.IsFocused);
            Tap(Build, Keys.Down);
            Assert.True(quit.IsFocused);

            bool clicked = false;
            Tap(() => { Build(); clicked |= quit.Clicked; }, Keys.Enter);
            Assert.True(clicked);
        }

        [Fact]
        public void TheLeftStickMovesTheFocus() {
            Button play = null!, quit = null!;
            void Build() {
                Vertical.Push();
                play = Button.Put("Play");
                quit = Button.Put("Quit");
                Vertical.Pop();
            }

            Frame(Build);
            _ui.GrabFocus(play);
            _input.GamePads[0] = new GamePadState(new GamePadThumbSticks(new Vector2(0.1f, -0.9f), Vector2.Zero), new GamePadTriggers(), new GamePadButtons(), new GamePadDPad());
            Frame(Build);
            _input.GamePads[0] = new GamePadState();
            Frame(Build);

            Assert.True(quit.IsFocused);
        }

        [Fact]
        public void AFocusedSliderTakesTheArrowBeforeNavigation() {
            float value = 0f;
            Slider s = null!;
            Button right = null!;
            void Build() {
                Horizontal.Push();
                s = Slider.Put(ref value, 0f, 10f, 1f);
                right = Button.Put("Next");
                Horizontal.Pop();
            }

            Frame(Build);
            _ui.GrabFocus(s);
            Tap(Build, Keys.Right);

            Assert.Equal(1f, value);
            Assert.True(s.IsFocused);
            Assert.False(right.IsFocused);
        }

        [Fact]
        public void PressingTheEndsOfASliderReachesItsLimits() {
            float rounding = Theme.Rounding;
            Theme.Rounding = 8f;
            try {
                float value = 5f;
                Slider s = null!;
                void Build() => s = Slider.Put(ref value, 0f, 10f);

                Frame(Build);
                Click(Build, new Vector2(s.Right - 1f, s.Top + s.Height / 2f));
                Assert.Equal(10f, value);
                Click(Build, new Vector2(s.Left + 1f, s.Top + s.Height / 2f));
                Assert.Equal(0f, value);
            } finally {
                Theme.Rounding = rounding;
            }
        }

        [Fact]
        public void DraggingASliderSnapsToItsStep() {
            float value = 1f;
            Slider s = null!;
            void Build() => s = Slider.Put(ref value, 1f, 2f, 0.25f);

            Frame(Build);
            Vector2 thumb = new(s.ThumbX, s.Top + s.Height / 2f);
            _input.Mouse = Mouse(thumb, ButtonState.Pressed);
            Frame(Build);
            _input.Mouse = Mouse(thumb + new Vector2(s.Width * 0.3f, 0f), ButtonState.Pressed);
            Frame(Build);
            _input.Mouse = Mouse(thumb + new Vector2(s.Width * 0.3f, 0f), ButtonState.Released);
            Frame(Build);

            Assert.Equal(1.25f, value, 3);
        }

        [Fact]
        public void TextboxTypesAndErases() {
            string text = "";
            Textbox t = null!;
            void Build() => t = Textbox.Put(ref text);

            Frame(Build);
            _ui.GrabFocus(t);
            _input.Type("abc");
            Frame(Build);
            _input.Type('\b', Keys.Back);
            Frame(Build);

            Assert.Equal("ab", text);
        }

        [Fact]
        public void AGamePadUIIgnoresTheMouse() {
            _ui.Bindings = Bindings.ForGamePad(1);
            Button b = null!;
            void Build() => b = Button.Put("Play");

            Frame(Build);
            Vector2 center = b.Bounds.Center;
            _input.Mouse = Mouse(center, ButtonState.Pressed);
            Frame(Build);
            _input.Mouse = Mouse(center, ButtonState.Released);
            Frame(Build);

            Assert.False(b.Clicked);
        }

        [Fact]
        public void TheUIAnimatesWhileTheGamesTweensArePaused() {
            Button b = null!;
            void Build() => b = Button.Put("Play");

            Frame(Build);
            TweenHelper.Clock.Scale = 0f;
            try {
                _input.Mouse = Mouse(b.Bounds.Center, ButtonState.Released);
                for (int i = 0; i < 20; i++) Frame(Build);

                Assert.Equal(1f, b.Interaction.Hover);
            } finally {
                TweenHelper.Clock.Scale = 1f;
            }
        }

        [Fact]
        public void TooltipOpensAfterTheDelayAndStaysInTheUI() {
            Tooltip t = null!;
            Button b = null!;
            void Build() {
                // In the bottom right corner, so the tip has to go above and to the left.
                Dock.Put(700f, 430f, 800f, 480f);
                t = Tooltip.Put();
                b = Button.Put("Help");
                Label.Put("A tip that is a lot wider than the button it explains.");
            }

            Frame(Build);
            _ui.GrabFocus(b);
            Frame(Build);
            Assert.False(t.IsOpen);

            for (int i = 0; i < 30; i++) Frame(Build);

            Assert.True(t.IsOpen);
            Assert.True(t.Bubble.Bottom <= b.Top);
            Assert.True(t.Bubble.Right <= 800f);
            Assert.True(t.Bubble.Left >= 0f);
        }

        [Fact]
        public void TooltipOpensWhenTheMouseStaysOverItsComponent() {
            Tooltip t = null!;
            Button b = null!;
            void Build() {
                t = Tooltip.Put();
                b = Button.Put("Help");
                Label.Put("Tip");
            }

            Frame(Build);
            _input.Mouse = Mouse(b.Bounds.Center, ButtonState.Released);
            for (int i = 0; i < 30; i++) Frame(Build);
            Assert.True(t.IsOpen);
            Assert.True(t.Bubble.Top >= b.Bottom);

            _input.Mouse = Mouse(new Vector2(700f, 400f), ButtonState.Released);
            Frame(Build);
            Assert.False(t.IsOpen);
        }

        [Fact]
        public void TooltipWithoutATipDoesntTrapTheFocusWalk() {
            Button before = null!, after = null!;
            void Build() {
                Vertical.Push();
                before = Button.Put("Before");
                Tooltip.Put();
                Button.Put("Main");
                Tooltip.Pop();
                after = Button.Put("After");
                Vertical.Pop();
            }

            Frame(Build);
            _ui.GrabFocus(before);
            Tap(Build, Keys.Tab);
            Tap(Build, Keys.Tab);

            Assert.True(after.IsFocused);
        }

        [Fact]
        public void WindowOpensCenteredAndCantBeDraggedOut() {
            FloatingWindow w = null!;
            void Build() {
                w = FloatingWindow.Push("Inventory");
                Label.Put("Sword");
                FloatingWindow.Pop();
            }

            Frame(Build);
            Frame(Build);
            Assert.Equal((800f - w.Width) / 2f, w.X, 1);
            Assert.Equal(w.Top + w.TitleHeight, w.Content!.Top, 1);

            Vector2 grab = w.TitleBar.Center;
            _input.Mouse = Mouse(grab, ButtonState.Pressed);
            Frame(Build);
            _input.Mouse = Mouse(grab + new Vector2(2000f, 0f), ButtonState.Pressed);
            Frame(Build);
            _input.Mouse = Mouse(grab + new Vector2(2000f, 0f), ButtonState.Released);
            Frame(Build);

            Assert.Equal(800f, w.Right, 1);
        }

        [Fact]
        public void WindowOpensWhereItsStartPutsIt() {
            FloatingWindow w = null!;
            void Build() {
                w = FloatingWindow.Push("Map");
                w.StartAlign = new Vector2(1f, 0f);
                w.StartOffset = new Vector2(-10f, 10f);
                Label.Put("North");
                FloatingWindow.Pop();
            }

            Frame(Build);
            Frame(Build);

            Assert.Equal(800f - 10f, w.Right, 1);
            Assert.Equal(10f, w.Top, 1);
        }

        [Fact]
        public void WindowCloseButtonClosesIt() {
            bool open = true;
            FloatingWindow w = null!;
            void Build() {
                if (!open) return;
                w = FloatingWindow.Push(ref open, "Inventory");
                Label.Put("Sword");
                FloatingWindow.Pop();
            }

            Frame(Build);
            Frame(Build);
            Click(Build, w.CloseButton.Center);

            Assert.False(open);
        }

        [Fact]
        public void APlayerUIGetsItsGamePadNextToAUIWithoutGamePads() {
            _ui.Bindings = Bindings.ForKeyboardAndMouse();
            var player = new IMGUI { Area = new RectangleF(0, 240, 800, 240), Bindings = Bindings.ForGamePad(0) };
            bool ready = false;
            Button back = null!;
            Checkbox c = null!;
            void TwoUIs() {
                _time += TimeSpan.FromMilliseconds(16);
                var gameTime = new GameTime(_time, TimeSpan.FromMilliseconds(16));
                GuiHelper.UpdateSetup(gameTime);
                _ui.UpdateStart(gameTime);
                back = Button.Put("Back");
                _ui.UpdateEnd(gameTime);
                player.UpdateStart(gameTime);
                c = Checkbox.Put(ref ready, "Ready");
                player.UpdateEnd(gameTime);
                GuiHelper.UpdateCleanup();
            }

            TwoUIs();
            _ui.GrabFocus(back);
            player.GrabFocus(c);
            _input.GamePads[0] = new GamePadState(new GamePadThumbSticks(), new GamePadTriggers(), new GamePadButtons(Buttons.A), new GamePadDPad());
            TwoUIs();
            _input.GamePads[0] = new GamePadState();
            TwoUIs();

            Assert.True(ready);
            Assert.False(back.Clicked);
        }

        /// <summary>Presses the left mouse button at a spot for one frame, then lets it go.</summary>
        private void Click(Action build, Vector2 at) {
            _input.Mouse = Mouse(at, ButtonState.Pressed);
            Frame(build);
            _input.Mouse = Mouse(at, ButtonState.Released);
            Frame(build);
        }

        /// <summary>Presses a key for one frame, then lets it go for one frame.</summary>
        private void Tap(Action build, Keys key) {
            _input.Keyboard = new KeyboardState(key);
            Frame(build);
            _input.Keyboard = new KeyboardState();
            Frame(build);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void GrabbingFocusScrollsToTheComponent(int frame) {
            var buttons = new Button[30];
            Vertical list = null!;
            void Build() {
                Dock.Put(0f, 0f, 300f, 200f);
                list = Vertical.Push();
                for (int i = 0; i < buttons.Length; i++) {
                    buttons[i] = Button.Put($"Item {i}", id: i);
                }
                Vertical.Pop();
            }

            for (int i = 0; i < 100; i++) {
                bool grab = i == frame;
                Frame(() => { Build(); if (grab) _ui.GrabFocus(buttons[^1]); });
            }

            Assert.True(buttons[^1].IsFocused);
            Assert.True(list.OffsetY < 0f);
            Assert.InRange(buttons[^1].Bottom, 0f, list.Bottom + 0.5f);
        }

        [Fact]
        public void FocusInATallStackDoesntScrollToTheStacksEnd() {
            var buttons = new Button[20];
            Vertical list = null!;
            void Build() {
                Dock.Put(0f, 0f, 300f, 200f);
                list = Vertical.Push();
                Vertical.Push();
                for (int i = 0; i < buttons.Length; i++) {
                    buttons[i] = Button.Put($"Item {i}", id: i);
                }
                Vertical.Pop();
                Vertical.Pop();
            }
            void Reveal(int i) {
                _ui.GrabFocus(buttons[i]);
                for (int f = 0; f < 100; f++) Frame(Build);
            }

            Frame(Build);
            Reveal(1);
            Assert.Equal(0f, list.OffsetY);
            Reveal(5);
            Assert.Equal(200f, buttons[5].Bottom, 1);
            Reveal(1);
            Assert.Equal(0f, buttons[1].Top, 1);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ClosingWithBackKeepsTheWholePress(bool isWindow) {
            bool open = true;
            bool leaked = false;
            void Build() {
                if (open && isWindow) {
                    FloatingWindow.Push(ref open, "Bag");
                    Button b = Button.Put("Yes");
                    FloatingWindow.Pop();
                    _ui.GrabFocus(b);
                } else if (open) {
                    Popup.Push(ref open);
                    Button.Put("Yes");
                    Popup.Pop();
                }
                ICondition back = _ui.Bindings.Back;
                leaked |= back.Pressed(false) || back.Held(false) || back.Released(false);
            }

            Frame(Build);
            Frame(Build);
            _input.Keyboard = new KeyboardState(Keys.Escape);
            Frame(Build);
            Frame(Build);
            Frame(Build);
            Assert.False(open);
            _input.Keyboard = new KeyboardState();
            Frame(Build);
            Frame(Build);
            Assert.False(leaked);

            _input.Keyboard = new KeyboardState(Keys.Escape);
            Frame(Build);
            Assert.True(leaked);
        }

        [Fact]
        public void ADockCanStretchItsChild() {
            Vertical small = null!, filled = null!;
            Frame(() => {
                Dock.Put(100f, 50f, 500f, 350f);
                small = Vertical.Push();
                Label.Put("Hi");
                Vertical.Pop();
                Dock.Put(100f, 50f, 500f, 350f).Fill = true;
                filled = Vertical.Push();
                Label.Put("Hi");
                Vertical.Pop();
            });

            Assert.True(small.Width < 400f);
            Assert.True(small.Height < 300f);
            Assert.Equal(new RectangleF(100f, 50f, 400f, 300f), filled.Bounds);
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

        private static MouseState Mouse(Vector2 p, ButtonState left) =>
            new((int)p.X, (int)p.Y, 0, left, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

        private readonly SimulatedInput _input = new();
        private readonly IMGUI _ui;
        private TimeSpan _time = TimeSpan.Zero;

        private static readonly ShapeFont _font = new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "source-code-pro-medium.ttf")));
    }
}
