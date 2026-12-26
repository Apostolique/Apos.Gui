using System;
using System.IO;
using Apos.Input;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using MonoGame.Extended;
using Xunit;

namespace Apos.Gui.Tests {
    /// <summary>Components the player can't use right now.</summary>
    public class DisabledTests {
        public DisabledTests() {
            GuiHelper.Font = _font;
            InputHelper.Setup(_input);
            _ui = new IMGUI { Area = new RectangleF(0, 0, 800, 480) };
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ADisabledButtonDoesntReact(bool isParent) {
            Button b = null!;
            bool clicked = false, leaked = false;
            void Build() {
                Vertical v = Vertical.Push();
                b = Button.Put("Buy");
                Vertical.Pop();
                v.IsDisabled = isParent;
                b.IsDisabled = !isParent;
                clicked |= b.Clicked || b.Interaction.Pressed || b.Interaction.Hovered;
                ICondition mouse = _ui.Bindings.MouseInteraction;
                leaked |= mouse.Pressed(false) || mouse.Held(false) || mouse.Released(false);
                foreach (TouchLocation t in InputHelper.NewTouch) leaked |= Apos.Input.Track.TouchCondition.IsUnique(t.Id);
            }

            Frame(Build);
            Vector2 at = b.Bounds.Center;
            Click(Build, at);
            Frame(Build);
            Touch(Build, TouchLocationState.Pressed, at);
            Touch(Build, TouchLocationState.Moved, at);
            Touch(Build, TouchLocationState.Released, at);
            Frame(Build);

            Assert.False(clicked);
            Assert.False(leaked);
            Assert.False(b.IsFocused);
        }

        [Fact]
        public void APressOnItDoesntReachWhatsBehind() {
            Button row = null!, buy = null!;
            bool clicked = false;
            void Build() {
                row = Button.Put();
                Vertical v = Vertical.Push();
                v.Padding = 20f;
                buy = Button.Put("Buy");
                buy.IsDisabled = true;
                Vertical.Pop();
                clicked |= row.Clicked;
            }

            Frame(Build);
            Click(Build, buy.Bounds.Center);
            Assert.False(clicked);
            Click(Build, row.XY + new Vector2(5f));
            Assert.True(clicked);
        }

        [Fact]
        public void TheFocusSkipsIt() {
            Button a = null!, b = null!, c = null!;
            void Build() {
                Vertical.Push();
                a = Button.Put("A");
                b = Button.Put("B");
                c = Button.Put("C");
                Vertical.Pop();
                b.IsDisabled = true;
            }

            Frame(Build);
            _ui.GrabFocus(a);
            Tap(Build, Keys.Down);
            Assert.True(c.IsFocused);
            Tap(Build, Keys.Up);
            Assert.True(a.IsFocused);
            Tap(Build, Keys.Tab);
            Assert.True(c.IsFocused);
        }

        [Fact]
        public void ItKeepsTheFocusItHad() {
            Button a = null!, b = null!;
            bool isDisabled = false;
            int clicks = 0;
            bool leaked = false;
            void Build() {
                Vertical.Push();
                a = Button.Put("A");
                b = Button.Put("B");
                Vertical.Pop();
                a.IsDisabled = isDisabled;
                if (a.Clicked) {
                    clicks++;
                    isDisabled = true;
                }
                leaked |= _ui.Bindings.ButtonInteraction.Pressed(false) || _ui.Bindings.ButtonInteraction.Held(false);
            }

            Frame(Build);
            _ui.GrabFocus(a);
            Tap(Build, Keys.Enter);
            Tap(Build, Keys.Enter);
            Tap(Build, Keys.Enter);
            Assert.Equal(1, clicks);
            Assert.True(a.IsFocused);
            Assert.False(leaked);

            Tap(Build, Keys.Down);
            Assert.True(b.IsFocused);
        }

        [Fact]
        public void DisablingItDropsAPress() {
            Button b = null!, other = null!;
            bool isDisabled = false;
            bool clicked = false;
            void Build() {
                Vertical.Push();
                b = Button.Put("Buy");
                other = Button.Put("Sell");
                Vertical.Pop();
                b.IsDisabled = isDisabled;
                clicked |= b.Clicked;
            }

            Frame(Build);
            _input.Mouse = Mouse(b.Bounds.Center, ButtonState.Pressed);
            Frame(Build);
            Assert.True(b.Interaction.Pressed);
            isDisabled = true;
            Frame(Build);
            Frame(Build);
            Assert.False(b.Interaction.Pressed);
            Assert.Null(_ui.MouseCapture);

            isDisabled = false;
            Frame(Build);
            _input.Mouse = Mouse(b.Bounds.Center, ButtonState.Released);
            Frame(Build);
            Assert.False(clicked);
            bool sold = false;
            Click(() => { Build(); sold |= other.Clicked; }, other.Bounds.Center);
            Assert.True(sold);
        }

        [Fact]
        public void AClickOnTheFrameItGetsDisabledDoesntCount() {
            Button b = null!;
            bool isDisabled = false;
            Frame(() => b = Button.Put("Buy", id: 1));
            void Build() {
                b = Button.Put("Buy", id: 1);
                b.IsDisabled = isDisabled;
            }
            _input.Mouse = Mouse(b.Bounds.Center, ButtonState.Pressed);
            Frame(Build);
            _input.Mouse = Mouse(b.Bounds.Center, ButtonState.Released);
            isDisabled = true;
            Frame(Build);
            Assert.False(b.Clicked);
        }

        [Fact]
        public void ValuesStayTheSame() {
            float value = 5f;
            string text = "Bess";
            Slider s = null!;
            Textbox t = null!;
            bool isDisabled = false;
            void Build() {
                Vertical v = Vertical.Push();
                s = Slider.Put(ref value, 0f, 10f, 1f);
                t = Textbox.Put(ref text);
                Vertical.Pop();
                v.IsDisabled = isDisabled;
            }

            Frame(Build);
            _ui.GrabFocus(s);
            isDisabled = true;
            Frame(Build);
            Tap(Build, Keys.Right);
            Click(Build, new Vector2(s.Right - 1f, s.Bounds.Center.Y));
            Assert.Equal(5f, value);

            _ui.GrabFocus(t);
            Tap(Build, Keys.Left);
            _input.Type('x', Keys.X);
            Frame(Build);
            Assert.Equal("Bess", text);
        }

        [Fact]
        public void AFingerStillScrollsWithIt() {
            var buttons = new Button[20];
            Vertical list = null!;
            bool isDisabled = false;
            void Build() {
                Dock.Put(0f, 0f, 300f, 200f);
                list = Vertical.Push();
                for (int i = 0; i < buttons.Length; i++) {
                    buttons[i] = Button.Put($"Item {i}", id: i);
                    buttons[i].IsDisabled = i == 1;
                }
                Vertical.Pop();
                list.IsDisabled = isDisabled;
            }

            Frame(Build);
            for (int pass = 0; pass < 2; pass++) {
                float before = list.OffsetY;
                Vector2 at = new(20f, 60f);
                Touch(Build, TouchLocationState.Pressed, at);
                for (int i = 1; i <= 5; i++) Touch(Build, TouchLocationState.Moved, at - new Vector2(0f, i * 10f));
                Touch(Build, TouchLocationState.Released, at - new Vector2(0f, 50f));
                Assert.True(list.OffsetY < before - 20f);
                // The whole list doesn't stop it either.
                isDisabled = true;
                Frame(Build);
            }
        }

        [Fact]
        public void ADisabledPagerStaysOnItsPage() {
            int page = 0;
            Pager p = null!;
            void Build() {
                p = Pager.Put(ref page, 3, i => { Block.Put(300f, 200f, id: i); Label.Put("Page"); });
                p.IsDisabled = true;
            }

            Frame(Build);
            Tap(Build, Keys.PageDown);
            Vector2 at = p.Bounds.Center;
            Touch(Build, TouchLocationState.Pressed, at);
            for (int i = 1; i <= 5; i++) Touch(Build, TouchLocationState.Moved, at - new Vector2(i * 25f, 0f));
            Touch(Build, TouchLocationState.Released, at - new Vector2(125f, 0f));
            Frame(Build);

            Assert.Equal(0, page);
            Assert.Equal(0f, p.Position);
        }

        [Fact]
        public void DisablingADropdownClosesIt() {
            int selected = 0;
            bool isDisabled = false;
            Dropdown d = null!;
            void Build() {
                d = Dropdown.Put(ref selected, ["One", "Two"]);
                d.IsDisabled = isDisabled;
            }

            Frame(Build);
            Click(Build, d.Bounds.Center);
            Assert.True(d.IsOpen);
            isDisabled = true;
            Frame(Build);
            Frame(Build);
            Assert.False(d.IsOpen);
        }

        [Fact]
        public void ADisabledDialogDoesntCloseButStillBlocks() {
            bool open = true;
            Button behind = null!;
            bool clicked = false;
            void Build() {
                behind = Button.Put("Behind");
                clicked |= behind.Clicked;
                if (!open) return;
                Popup p = Popup.Push(ref open, modal: true);
                Button.Put("Saving");
                Popup.Pop();
                p.IsDisabled = true;
            }

            Frame(Build);
            Tap(Build, Keys.Escape);
            Click(Build, behind.Bounds.Center);
            Frame(Build);
            Assert.True(open);
            Assert.False(clicked);
        }

        [Fact]
        public void ATooltipCanStillSayWhy() {
            Button b = null!;
            Tooltip t = null!;
            void Build() {
                t = Tooltip.Put();
                b = Button.Put("Buy");
                b.IsDisabled = true;
                Label.Put("Not enough gold");
            }

            Frame(Build);
            _input.Mouse = Mouse(b.Bounds.Center, ButtonState.Released);
            for (int i = 0; i < 40; i++) Frame(Build);
            Assert.True(t.IsOpen);
        }

        [Fact]
        public void ItFadesOnce() {
            float outer = 0f, inner = 0f, normal = 0f;
            Frame(() => {
                Vertical v = Vertical.Push();
                v.IsDisabled = true;
                Button b = Button.Put();
                b.IsDisabled = true;
                b.Look = _ => outer = _ui.DrawOpacity;
                Label.Put("Buy").Look = _ => inner = _ui.DrawOpacity;
                Vertical.Pop();
                Label.Put("Gold").Look = _ => normal = _ui.DrawOpacity;
            });
            Draw();

            Assert.Equal(Theme.DisabledOpacity, outer);
            Assert.Equal(Theme.DisabledOpacity, inner);
            Assert.Equal(1f, normal);
        }

        [Fact]
        public void AComponentThatIsntAParentFadesToo() {
            float opacity = 0f;
            Frame(() => {
                Label l = Label.Put("Buy");
                l.IsDisabled = true;
                l.Look = _ => opacity = _ui.DrawOpacity;
            });
            Draw();
            Assert.Equal(Theme.DisabledOpacity, opacity);
        }

        private void Click(Action build, Vector2 at) {
            _input.Mouse = Mouse(at, ButtonState.Pressed);
            Frame(build);
            _input.Mouse = Mouse(at, ButtonState.Released);
            Frame(build);
        }
        private void Tap(Action build, Keys key) {
            _input.Keyboard = new KeyboardState(key);
            Frame(build);
            _input.Keyboard = new KeyboardState();
            Frame(build);
        }
        private void Touch(Action build, TouchLocationState state, Vector2 at) {
            _input.Touch = new TouchCollection([new TouchLocation(1, state, at)]);
            Frame(build);
            _input.Touch = new TouchCollection([]);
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
        private void Draw() => _ui.Draw(new GameTime(_time, TimeSpan.FromMilliseconds(16)));
        private static MouseState Mouse(Vector2 p, ButtonState left) =>
            new((int)p.X, (int)p.Y, 0, left, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

        private readonly SimulatedInput _input = new();
        private readonly IMGUI _ui;
        private TimeSpan _time = TimeSpan.Zero;

        private static readonly ShapeFont _font = new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "source-code-pro-medium.ttf")));
    }
}
