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
    /// <summary>Groups that take time to open and to close.</summary>
    public class TransitionTests {
        public TransitionTests() {
            GuiHelper.Font = _font;
            InputHelper.Setup(_input);
            _ui = new IMGUI { Area = new RectangleF(0, 0, 800, 480) };
        }

        [Fact]
        public void ItOpensThenClosesThenGoesAway() {
            bool isOpen = false;
            Transition t = null!;
            int opened = 0, put = 0;
            void Build() {
                t = Transition.Push(isOpen, 160, 80);
                if (t.JustOpened) opened++;
                put = 0;
                if (t.IsVisible) {
                    Label.Put("Hi");
                    put = 1;
                }
                Transition.Pop();
            }

            Frame(Build);
            Assert.Equal(0, put);
            isOpen = true;
            Frame(Build);
            Assert.Equal(1, put);
            Assert.Equal(0f, t.Opacity);
            Frames(Build, 5);
            Assert.Equal(0.5f, t.Progress, 2);
            Assert.InRange(t.Opacity, 0.5f, 0.99f);
            Frames(Build, 6);
            Assert.Equal(1f, t.Opacity);
            Assert.Equal(1, opened);

            isOpen = false;
            Frames(Build, 3);
            Assert.InRange(t.Progress, 0.5f, 0.9f);
            Assert.Equal(1, put);
            Frames(Build, 5);
            Assert.Equal(0, put);
            Assert.False(t.IsVisible);
        }

        [Fact]
        public void TurningAroundStartsFromWhereItIs() {
            bool isOpen = true;
            Transition t = null!;
            void Build() {
                t = Transition.Push(isOpen, 160, 160);
                if (t.IsVisible) Label.Put("Hi");
                Transition.Pop();
            }

            Frames(Build, 6);
            float before = t.Progress;
            isOpen = false;
            Frame(Build);
            Assert.Equal(before, t.Progress, 0.11f);
            Frame(Build);
            Assert.InRange(t.Progress, 0.3f, before);
        }

        [Fact]
        public void NoDurationOpensRightAway() {
            bool isOpen = true;
            Transition t = null!;
            void Build() {
                t = Transition.Push(isOpen, 0, 0);
                if (t.IsVisible) Label.Put("Hi");
                Transition.Pop();
            }

            Frames(Build, 2);
            Assert.Equal(1f, t.Opacity);
            Assert.Equal(1f, t.At(50, 100));
            isOpen = false;
            Frames(Build, 2);
            Assert.False(t.IsVisible);
        }

        [Fact]
        public void EachPartHasItsSpot() {
            Transition t = null!;
            void Build() {
                t = Transition.Push(true, 160, 80);
                t.Easing = Apos.Tweens.Easing.Linear;
                Transition.Pop();
            }

            Frames(Build, 6);
            Assert.Equal(1f, t.At(0, 40));
            Assert.Equal(0.5f, t.At(40, 80), 2);
            Assert.Equal(0f, t.At(100, 60));
            Frames(Build, 6);
            Assert.Equal(1f, t.At(100, 600));
        }

        [Fact]
        public void WhileItClosesTheNextScreenGetsTheInput() {
            bool isFirst = true;
            Button old = null!, next = null!;
            int oldClicks = 0, nextClicks = 0;
            void Build() {
                Transition b = Transition.Push(!isFirst, 160, 160);
                if (b.IsVisible) {
                    next = Button.Put("Next");
                    if (next.Clicked) nextClicks++;
                }
                Transition.Pop();
                // It's put last, so it draws over the other one.
                Transition a = Transition.Push(isFirst, 160, 160);
                if (a.IsVisible) {
                    old = Button.Put("Old!");
                    if (old.Clicked) oldClicks++;
                }
                Transition.Pop();
            }

            Frames(Build, 15);
            _ui.GrabFocus(old);
            _input.Mouse = Mouse(old.Bounds.Center, ButtonState.Released);
            Frame(Build);
            Assert.True(old.Interaction.Hovered);

            isFirst = false;
            Frame(Build);
            Assert.Null(_ui.Focused);
            Click(Build, old.Bounds.Center);
            Assert.Equal(0, oldClicks);
            Assert.Equal(1, nextClicks);
            Assert.True(next.IsFocused);
            Assert.False(old.Interaction.Hovered);

            Tap(Build, Keys.Tab);
            Assert.True(next.IsFocused);
        }

        [Fact]
        public void ClosingDropsAPress() {
            bool isOpen = true;
            float value = 0f;
            Slider s = null!;
            Button under = null!;
            bool leaked = false, clicked = false;
            void Build() {
                under = Button.Put("Under");
                clicked |= under.Clicked;
                Transition t = Transition.Push(isOpen, 32, 320);
                if (t.IsVisible) s = Slider.Put(ref value, 0f, 1f);
                Transition.Pop();
                ICondition mouse = _ui.Bindings.MouseInteraction;
                if (!isOpen) leaked |= mouse.Held(false) || mouse.Released(false);
            }

            Frames(Build, 5);
            _input.Mouse = Mouse(s.Bounds.Center, ButtonState.Pressed);
            Frame(Build);
            Assert.True(s.Interaction.Pressed);
            isOpen = false;
            Frame(Build);
            Frame(Build);
            Assert.False(s.Interaction.Pressed);
            Assert.Null(_ui.MouseCapture);
            float before = value;
            _input.Mouse = Mouse(s.Bounds.Center + new Vector2(50f, 0f), ButtonState.Pressed);
            Frame(Build);
            _input.Mouse = Mouse(under.Bounds.Center, ButtonState.Released);
            Frame(Build);
            Assert.Equal(before, value);
            Assert.False(leaked, "leaked");
            Assert.False(clicked, "clicked");
        }

        [Fact]
        public void ItSlidesFromSomewhere() {
            Transition t = null!;
            Label l = null!;
            Vector2 at = Vector2.Zero;
            void Build() {
                t = Transition.Push(true, 160, 80);
                t.SlideFrom = new Vector2(0f, 100f);
                t.Fades = false;
                l = Label.Put("Hi");
                l.Look = c => at = c.XY;
                Transition.Pop();
            }

            Frame(Build);
            Draw();
            Assert.Equal(1f, t.Opacity);
            Assert.Equal(new Vector2(0f, 100f), at);
            Frames(Build, 12);
            Draw();
            Assert.Equal(Vector2.Zero, at);
        }

        [Fact]
        public void ItLeavesTheLayoutToWhatsInIt() {
            MenuPanel menu = null!;
            Vertical a = null!, b = null!, stretched = null!;
            bool isDrawn = false;
            Frame(() => {
                Transition.Push(true);
                menu = MenuPanel.Push();
                Vertical outer = Vertical.Push();
                outer.Align = CrossAlign.Stretch;
                Block.Put(300f, 20f);
                Label.Put("Wide");
                Transition.Push(true);
                stretched = Vertical.Push();
                Label.Put("Hi");
                Vertical.Pop();
                Transition.Pop();
                Vertical.Pop();
                MenuPanel.Pop();
                Transition.Pop();

                // Two docks keep their own rectangles, even far from where the group starts.
                Transition t = Transition.Push(true);
                t.Fades = false;
                Dock.Put(500f, 300f, 600f, 340f).Fill = true;
                a = Vertical.Push();
                Vertical.Pop();
                Dock.Put(700f, 400f, 790f, 470f).Fill = true;
                b = Vertical.Push();
                Label.Put("Hi").Look = _ => isDrawn = true;
                Vertical.Pop();
                Transition.Pop();
            });
            Draw();

            Assert.Equal(new RectangleF(0f, 0f, 800f, 480f), menu.Bounds);
            Assert.Equal(300f, stretched.Width);
            Assert.Equal(new RectangleF(500f, 300f, 100f, 40f), a.Bounds);
            Assert.Equal(new RectangleF(700f, 400f, 90f, 70f), b.Bounds);
            Assert.Equal(b.Bounds, b.Clip);
            Assert.True(isDrawn);
        }

        [Fact]
        public void APopupOpensAndClosesWithIt() {
            bool isOpen = true;
            Popup p = null!;
            Transition t = null!;
            Button yes = null!, behind = null!;
            bool clicked = false;
            void Build() {
                behind = Button.Put("Behind");
                clicked |= behind.Clicked;
                t = Transition.Push(isOpen, 160, 160);
                t.SlideFrom = new Vector2(0f, 40f);
                if (t.IsVisible) {
                    p = Popup.Push(ref isOpen, modal: true);
                    yes = Button.Put("Yes");
                    Popup.Pop();
                }
                Transition.Pop();
            }

            Frames(Build, 4);
            Assert.InRange(p.Opacity, 0.1f, 0.95f);
            Assert.Equal(t.Opacity, p.Opacity);
            Assert.Equal(t.DrawOffset, p.DrawOffset);
            Frames(Build, 12);
            Assert.Equal(1f, p.Opacity);
            _ui.GrabFocus(yes);

            Tap(Build, Keys.Escape);
            Assert.False(isOpen);
            Assert.True(t.IsVisible);
            Assert.True(p.IgnoresInput);
            Assert.False(yes.IsFocused);
            Click(Build, behind.Bounds.Center);
            Assert.True(clicked);
            Frames(Build, 12);
            Assert.False(t.IsVisible);
        }

        [Fact]
        public void ADropdownInItDoesntMoveTwice() {
            bool isOpen = true;
            int selected = 0;
            Dropdown d = null!;
            Button option = null!;
            void Build() {
                Transition t = Transition.Push(isOpen, 32, 320);
                t.SlideFrom = new Vector2(100f, 0f);
                if (t.IsVisible) d = Dropdown.Put(ref selected, ["One", "Two"]);
                Transition.Pop();
            }

            Frames(Build, 5);
            Click(Build, d.Bounds.Center);
            Assert.True(d.IsOpen);
            option = (Button)_ui.Focused!;
            isOpen = false;
            Frames(Build, 12);
            Popup p = (Popup)option.Parent!;
            Assert.True(d.Parent is Transition { DrawOffset.X: > 5f });
            Assert.Equal(Vector2.Zero, p.DrawOffset);
            Assert.Equal(IMGUI.GetDrawnBounds(d).X, IMGUI.GetDrawnBounds(p).X, 1f);
            Assert.True(p.IgnoresInput);
            Assert.True(p.Opacity < 1f);
        }

        [Fact]
        public void AWindowInItCanMoveAndComesToTheFront() {
            FloatingWindow a = null!, b = null!;
            Button bottom = null!;
            void Build() {
                Transition.Push(true, 0, 0);
                a = FloatingWindow.Push("Bag");
                bottom = Button.Put("Drop");
                FloatingWindow.Pop();
                Transition.Pop();
                b = FloatingWindow.Push("Map");
                Block.Put(200f, 200f);
                Label.Put("Sea");
                FloatingWindow.Pop();
            }

            Frames(Build, 3);
            Vector2 start = a.XY;
            a.XY = new Vector2(300f, 60f);
            b.XY = new Vector2(320f, 80f);
            Frames(Build, 2);
            Assert.Equal(new Vector2(300f, 60f), a.XY);

            _ui.GrabFocus(b);
            Frame(Build);
            Click(Build, a.XY + new Vector2(5f));
            Assert.True(a.IsFocused);
            // The windows overlap there, and the one that was pressed last is on top.
            Vector2 shared = bottom.Bounds.Center;
            Assert.True(b.Bounds.Contains(shared));
            Click(Build, shared);
            Assert.True(bottom.IsFocused);
        }

        [Fact]
        public void ASwipeThatWasCutOffFinishesIfItOpensAgain() {
            bool isOpen = true;
            int page = 0;
            Pager p = null!;
            void Build() {
                Transition t = Transition.Push(isOpen, 32, 3200);
                if (t.IsVisible) p = Pager.Put(ref page, 3, i => { Block.Put(300f, 200f, id: i); Label.Put("Page"); });
                Transition.Pop();
            }

            Frames(Build, 5);
            Vector2 at = p.Bounds.Center;
            Touch(Build, TouchLocationState.Pressed, at);
            for (int i = 1; i <= 5; i++) Touch(Build, TouchLocationState.Moved, at - new Vector2(i * 20f, 0f));
            Assert.True(p.Position > 0.1f);
            isOpen = false;
            Touch(Build, TouchLocationState.Moved, at - new Vector2(100f, 0f));
            Touch(Build, TouchLocationState.Moved, at - new Vector2(100f, 0f));
            isOpen = true;
            Touch(Build, TouchLocationState.Released, at - new Vector2(100f, 0f));
            Frames(Build, 40);
            Assert.Equal(0f, p.Position);
            Assert.Equal(0, page);
        }

        private void Frames(Action build, int count) {
            for (int i = 0; i < count; i++) Frame(build);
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
