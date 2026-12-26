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

        /// <summary>Puts itself to the right of where its parent placed it.</summary>
        private class Spot(long id) : SingleParent(id) {
            public Interaction Interaction { get; } = new();
            public override float X { get => base.X + 200f; set => base.X = value; }
            public override void UpdateInput(GameTime gameTime) => Interaction.UpdateInput(this);
        }

        private Button Noted(Button b) {
            b.Look = _ => _drawn.Add(b);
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
        private readonly SimulatedInput _input = new();
        private readonly IMGUI _ui;
        private TimeSpan _time = TimeSpan.Zero;

        private static readonly ShapeFont _font = new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "source-code-pro-medium.ttf")));
    }
}
