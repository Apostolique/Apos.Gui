using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Apos.Input;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input.Touch;
using MonoGame.Extended;
using Xunit;

namespace Apos.Gui.Tests {
    /// <summary>What gets drawn and where, and whether presses land on it. The looks only take notes.</summary>
    public class DrawTests {
        public DrawTests() {
            GuiHelper.Font = _font;
            InputHelper.Setup(_input);
            _ui = new IMGUI { Area = new RectangleF(0, 0, 800, 480) };
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AStackCanLetItsChildrenOut(bool clips) {
            var buttons = new Button[10];
            void Build() {
                // A dock clips its child too.
                Dock.Put(100f, 100f, 400f, 200f).ClipChildren = clips;
                Vertical v = Vertical.Push();
                v.ClipChildren = clips;
                v.ShowScrollbar = false;
                for (int i = 0; i < buttons.Length; i++) buttons[i] = Noted(Button.Put($"Item {i}", id: i));
                Vertical.Pop();
            }

            Frame(Build);
            List<IComponent> drawn = Draw();
            // Item 3 is under the stack, and the last one is under the screen.
            Assert.True(buttons[3].Top > 200f);
            Assert.True(buttons[9].Top > 480f);
            Assert.Contains(buttons[0], drawn);
            Assert.Equal(!clips, drawn.Contains(buttons[3]));
            Assert.DoesNotContain(buttons[9], drawn);

            // What can be seen can be pressed.
            Tap(Build, buttons[3].Bounds.Center);
            Assert.Equal(!clips, buttons[3].Clicked);
        }

        [Fact]
        public void TheParentsAroundStillClip() {
            Button b = null!;
            void Build() {
                Dock.Put(100f, 100f, 400f, 300f).Fill = true;
                Vertical.Push();
                Vertical v = Vertical.Push();
                v.ClipChildren = false;
                b = Button.Put("Play");
                Vertical.Pop();
                Vertical.Pop();
            }

            Frame(Build);

            Assert.True(b.Parent!.Width < 300f);
            Assert.Equal(new RectangleF(100f, 100f, 300f, 200f), b.Parent.ContentClip);
        }

        [Fact]
        public void APopupCanLetItsContentOutAndAPressOnItDoesntCloseIt() {
            bool open = true;
            Popup p = null!;
            Spot spot = null!;
            void Build() {
                if (!open) return;
                p = Popup.Push(ref open);
                p.Look = _ => { };
                p.ClipChildren = false;
                spot = IMGUI.Put(1, false, "", id => new Spot(id));
                Popup.Pop();
            }

            Frame(Build);
            Frame(Build);
            Assert.Equal(p.Bounds.Center.X + 200f, spot.Bounds.Center.X, 1);
            Assert.True(spot.Left > p.Right);
            Assert.Equal(spot.Bounds, spot.Clip);

            Tap(Build, spot.Bounds.Center);
            Assert.True(spot.Interaction.Clicked);
            Assert.True(open);
        }

        [Fact]
        public void AnOffsetMovesAGroupOnlyWhileItDraws() {
            Button before = null!, a = null!, b = null!, after = null!;
            Vertical inner = null!, outer = null!;
            void Build() {
                Vertical.Push();
                before = Noted(Button.Put("Before"));
                outer = Vertical.Push();
                outer.DrawOffset = new Vector2(100.1f, 0f);
                a = Noted(Button.Put("A"));
                inner = Vertical.Push();
                inner.DrawOffset = new Vector2(0.3f, 50f);
                b = Noted(Button.Put("B"));
                Vertical.Pop();
                Vertical.Pop();
                after = Noted(Button.Put("After"));
                Vertical.Pop();
            }

            Frame(Build);
            RectangleF[] layout = [before.Bounds, a.Bounds, b.Bounds, after.Bounds, b.Clip, outer.Clip];
            Draw();

            Assert.Equal(before.XY, _at[before]);
            Assert.Equal(a.XY + new Vector2(100.1f, 0f), _at[a]);
            Assert.Equal(b.X + 100.4f, _at[b].X, 3);
            Assert.Equal(b.Y + 50f, _at[b].Y, 3);
            Assert.Equal(after.XY, _at[after]);
            Assert.Equal(b.X + 100.4f, IMGUI.GetDrawnBounds(b).X, 3);
            // Drawing doesn't leave rounding errors behind, and nothing made room for the offset.
            Assert.Equal(layout, new[] { before.Bounds, a.Bounds, b.Bounds, after.Bounds, b.Clip, outer.Clip });
            Assert.Equal(a.Bottom, b.Top);
            Assert.Equal(b.Bottom, after.Top, 3);
        }

        [Fact]
        public void PressesLandWhereTheGroupDraws() {
            Vector2 offset = new(200f, 100f);
            Button b = null!;
            Slider s = null!;
            float value = 0f;
            bool clicked = false;
            void Build() {
                Vertical v = Vertical.Push();
                v.DrawOffset = offset;
                b = Button.Put("Play");
                s = Slider.Put(ref value, 0f, 1f);
                Vertical.Pop();
                clicked |= b.Clicked;
            }

            Frame(Build);
            Tap(Build, b.Bounds.Center);
            Assert.False(clicked);
            Tap(Build, b.Bounds.Center + offset);
            Assert.True(clicked);

            Tap(Build, s.Bounds.Center + offset);
            Assert.Equal(0.5f, value, 2);
        }

        [Fact]
        public void TheParentsAroundClipAGroupWhereItDraws() {
            var buttons = new Button[4];
            float offset = 60f;
            void Build() {
                Dock.Put(0f, 0f, 400f, 100f);
                Vertical window = Vertical.Push();
                window.ShowScrollbar = false;
                Vertical v = Vertical.Push();
                v.DrawOffset = new Vector2(0f, offset);
                for (int i = 0; i < buttons.Length; i++) buttons[i] = Noted(Button.Put($"Item {i}", id: i));
                Vertical.Pop();
                Vertical.Pop();
            }

            // The second button shows under the window, where it's cut.
            Frame(Build);
            Assert.True(buttons[1].Top < 100f);
            Assert.DoesNotContain(buttons[1], Draw());
            Tap(Build, IMGUI.GetDrawnBounds(buttons[1]).Center);
            Assert.False(buttons[1].Clicked);

            // The offset brings in what the layout has under the window, and takes out what was in it.
            offset = -130f;
            Frame(Build);
            List<IComponent> drawn = Draw();
            Assert.True(buttons[3].Top > 100f);
            Assert.DoesNotContain(buttons[0], drawn);
            Assert.Contains(buttons[3], drawn);
            Tap(Build, IMGUI.GetDrawnBounds(buttons[3]).Center);
            Assert.True(buttons[3].Clicked);
        }

        [Fact]
        public void ADragInAGroupScrollsIt() {
            Vector2 offset = new(300f, 50f);
            Vertical v = null!;
            Button b = null!;
            void Build() {
                Dock.Put(0f, 0f, 300f, 150f).DrawOffset = offset;
                v = Vertical.Push();
                for (int i = 0; i < 10; i++) {
                    Button item = Button.Put($"Item {i}", id: i);
                    if (i == 1) b = item;
                }
                Vertical.Pop();
            }
            _ui.DragThreshold = 10f;

            Frame(Build);
            Vector2 at = b.Bounds.Center + offset;
            Touch(Build, TouchLocationState.Pressed, at);
            Assert.True(b.Interaction.Pressed);
            Touch(Build, TouchLocationState.Moved, at + new Vector2(0f, -40f));

            Assert.True(v.DragInteraction.Pressed);
            Assert.Equal(-30f, v.OffsetY, 3);
        }

        [Fact]
        public void OpacityMultipliesInsideAndSkipsWhatCantBeSeen() {
            Button a = null!, b = null!, hidden = null!;
            bool clicked = false;
            void Build() {
                Vertical outer = Vertical.Push();
                outer.Opacity = 0.5f;
                a = Noted(Button.Put("A"));
                Vertical inner = Vertical.Push();
                inner.Opacity = 0.5f;
                b = Noted(Button.Put("B"));
                Vertical.Pop();
                Vertical none = Vertical.Push();
                none.Opacity = 0f;
                hidden = Noted(Button.Put("Hidden"));
                Vertical.Pop();
                Vertical.Pop();
                clicked |= hidden.Clicked;
            }

            Frame(Build);
            List<IComponent> drawn = Draw();
            Assert.Equal(0.5f, _opacity[a]);
            Assert.Equal(0.25f, _opacity[b]);
            Assert.DoesNotContain(hidden, drawn);
            Assert.Equal(1f, _ui.DrawOpacity);

            Tap(Build, hidden.Bounds.Center);
            Assert.True(clicked);

            _ui.Opacity = 0.5f;
            Draw();
            Assert.Equal(0.25f, _opacity[a]);
            _ui.Opacity = 0f;
            Assert.Empty(Draw());
        }

        [Fact]
        public void TheRootsOffsetMovesTheWholeUI() {
            _ui.Scale = 2f;
            _ui.DrawOffset = new Vector2(50f, 0f);
            Button b = null!;
            void Build() => b = Button.Put("Play");

            Frame(Build);
            Vector2 onScreen = (b.Bounds.Center + new Vector2(50f, 0f)) * 2f;

            Assert.Equal(onScreen, Vector2.Transform(b.Bounds.Center, _ui.Matrix));
            Tap(Build, onScreen);
            Assert.True(b.Clicked);
        }

        [Fact]
        public void ADropdownInAGroupOpensUnderWhereItShows() {
            int selected = 0;
            Dropdown d = null!;
            void Build() {
                Vertical.Push().DrawOffset = new Vector2(200f, 100f);
                d = Dropdown.Put(ref selected, ["One", "Two"]);
                Vertical.Pop();
            }

            Frame(Build);
            Tap(Build, d.Bounds.Center + new Vector2(200f, 100f));
            Frame(Build);

            Popup p = _ui.GetLast().Parent!.Parent as Popup ?? throw new InvalidOperationException("No popup.");
            Assert.Equal(new Vector2(200f, 100f + d.Bottom), p.XY);
        }

        [Fact]
        public void ATipShowsNextToItsComponentAndFadesWithIt() {
            Tooltip t = null!;
            Button b = null!;
            void Build() {
                Vertical v = Vertical.Push();
                v.DrawOffset = new Vector2(200f, 100f);
                v.Opacity = 0.5f;
                t = Tooltip.Put();
                t.Look = _ => { };
                b = Noted(Button.Put("Help"));
                Noted(Button.Put("Tip"));
                Vertical.Pop();
            }

            Frame(Build);
            _ui.GrabFocus(b);
            for (int i = 0; i < 40; i++) Frame(Build);
            Draw();

            Assert.True(t.IsOpen);
            Assert.Equal(200f, t.Bubble.X);
            Assert.True(t.Bubble.Top > 100f + b.Bottom);
            Assert.Equal(t.Bubble.Position + new Vector2(t.Padding), _at[t.Tip!]);
            Assert.Equal(0.5f, _opacity[t.Tip!]);
        }

        [Fact]
        public void AMovedPopupTakesItsPressesAndItsAnchorStaysPut() {
            bool open = true;
            var anchor = new RectangleF(100f, 20f, 50f, 30f);
            Popup p = null!;
            Button b = null!;
            bool clicked = false;
            void Build() {
                if (!open) return;
                p = Popup.Push(ref open, anchor);
                p.DrawOffset = new Vector2(0f, 200f);
                b = Button.Put("Yes");
                Popup.Pop();
                clicked |= b.Clicked;
            }

            Frame(Build);
            Frame(Build);
            Tap(Build, anchor.Center);
            Assert.True(open);
            Tap(Build, b.Bounds.Center + p.DrawOffset);
            Assert.True(clicked);
            Assert.True(open);
            Tap(Build, b.Bounds.Center);
            Assert.False(open);
        }

        /// <summary>Puts itself to the right of where its parent placed it.</summary>
        private class Spot(long id) : SingleParent(id) {
            public Interaction Interaction { get; } = new();
            public override float X { get => base.X + 200f; set => base.X = value; }
            public override void UpdateInput(GameTime gameTime) => Interaction.UpdateInput(this);
        }

        private Button Noted(Button b) {
            b.Look = _ => {
                _drawn.Add(b);
                _at[b] = b.XY;
                _opacity[b] = _ui.DrawOpacity;
            };
            if (b.Child is Label l) l.Look = _ => { };
            return b;
        }
        private List<IComponent> Draw() {
            _drawn.Clear();
            _ui.Draw(new GameTime(_time, TimeSpan.FromMilliseconds(16)));
            return _drawn;
        }

        private void Tap(Action build, Vector2 at) {
            Touch(build, TouchLocationState.Pressed, at);
            Touch(build, TouchLocationState.Released, at);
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

        private readonly List<IComponent> _drawn = [];
        /// <summary>Where each component was the last time it drew.</summary>
        private readonly Dictionary<IComponent, Vector2> _at = [];
        private readonly Dictionary<IComponent, float> _opacity = [];
        private readonly SimulatedInput _input = new();
        private readonly IMGUI _ui;
        private TimeSpan _time = TimeSpan.Zero;

        private static readonly ShapeFont _font = new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "source-code-pro-medium.ttf")));
    }
}
