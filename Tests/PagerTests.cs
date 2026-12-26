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
    /// <summary>Going from page to page with a finger, the mouse, the keyboard, a gamepad and tabs.</summary>
    public class PagerTests {
        public PagerTests() {
            GuiHelper.Font = _font;
            InputHelper.Setup(_input);
            _ui = new IMGUI { Area = new RectangleF(0, 0, 800, 480), DragThreshold = 10f };
            Frame();
        }

        [Fact]
        public void ThePageFollowsTheFinger() {
            Assert.Null(_buttons[1]);
            Press(_center);
            Move(-60f);

            Assert.Equal(60f / 400f, _pager.Position, 3);
            Assert.Equal(-60f, IMGUI.GetDrawnBounds(_buttons[0]!).X, 2);
            Assert.Equal(340f, IMGUI.GetDrawnBounds(_buttons[1]!).X, 2);
            Assert.Equal(0, _selected);
        }

        [Fact]
        public void AQuickFlickIsEnough() {
            Press(_center);
            Move(-20f, -20f);
            Lift();

            Assert.Equal(1, _selected);
            Assert.True(_pager.Changed);
            Frame();
            Assert.False(_pager.Changed);
            Wait();
            Assert.Equal(1f, _pager.Position);
            Assert.Null(_buttons[0]);
            Assert.Equal(0f, IMGUI.GetDrawnBounds(_buttons[1]!).X);

            Press(_center);
            Move(20f, 20f);
            Lift();
            Assert.Equal(0, _selected);
        }

        [Theory]
        [InlineData(20, 0)]
        [InlineData(40, 1)]
        public void ASlowDragHasToGoFarEnough(int frames, int expected) {
            Press(_center + new Vector2(150f, 0f));
            // 5 units per frame is about 300 per second.
            for (int i = 0; i < frames; i++) Move(-5f);
            Lift();

            Assert.Equal(expected, _selected);
            Wait();
            Assert.Equal(expected, _pager.Position);
        }

        [Fact]
        public void AFlickThatGoesBackOrStopsStays() {
            Press(_center);
            Move(-40f, -40f, 20f, 20f, 20f);
            Lift();
            Assert.Equal(0, _selected);
            Wait();

            Press(_center);
            Move(-50f, -50f);
            for (int i = 0; i < 10; i++) Move(0f);
            Lift();
            Assert.Equal(0, _selected);
        }

        [Fact]
        public void ATapThatCatchesASlideLetsItFinish() {
            _selected = 1;
            Frame();
            Frame();
            Frame();
            Press(_center);
            Assert.InRange(_pager.Position, 0.01f, 0.6f);
            Lift();
            Assert.Equal(1, _selected);
            Wait();
            Assert.Equal(1f, _pager.Position);
        }

        [Fact]
        public void AStackAroundItTakesAVerticalDragWithoutTurningThePage() {
            Vertical list = null!;
            _build = () => {
                Dock.Put(0f, 0f, 400f, 300f);
                list = Vertical.Push();
                _pager = Pager.Put(ref _selected, 3, i => {
                    Block.Put(400f, 200f, id: 1);
                    Block.Pop();
                });
                for (int i = 0; i < 10; i++) Button.Put($"Item {i}", id: i);
                Vertical.Pop();
            };
            Wait();
            Press(new Vector2(200f, 100f));
            // Fast enough to be a flick, if it was going sideways.
            for (int i = 0; i < 3; i++) {
                _touch += new Vector2(-9f, -9.5f);
                Frame(TouchLocationState.Moved);
            }
            Assert.True(list.DragInteraction.Pressed);
            Assert.True(list.OffsetY < 0f);
            Lift();
            Wait();
            Assert.Equal(0, _selected);
            Assert.Equal(0f, _pager.Position);
        }

        [Fact]
        public void PastTheEndsItSpringsBack() {
            Press(_center);
            Move(100f, 40f);
            // Pulling past the end goes a quarter as far.
            Assert.Equal(-140f / 400f / 4f, _pager.Position, 3);
            Lift();
            Assert.Equal(0, _selected);
            Wait();
            Assert.Equal(0f, _pager.Position);

            _selected = 2;
            Wait();
            Press(_center);
            Move(-100f, -40f);
            Assert.True(_pager.Position > 2f);
            Lift();
            Wait();
            Assert.Equal(2, _selected);
            Assert.Equal(2f, _pager.Position);
        }

        [Fact]
        public void ASwipeOnAButtonDoesntClickItButATapDoes() {
            Vector2 at = _buttons[0]!.Bounds.Center;
            Press(at);
            Move(-20f, -20f);
            Lift();
            Assert.Equal(1, _selected);
            Assert.Equal(0, _clicks);
            Wait();

            Press(_buttons[1]!.Bounds.Center);
            Lift();
            Assert.Equal(1, _clicks);
            Assert.Equal(1, _selected);
        }

        [Fact]
        public void AVerticalDragScrollsThePage() {
            _items = 20;
            Frame();
            Press(_buttons[0]!.Bounds.Center);
            Vertical page = (Vertical)_buttons[0]!.Parent!;
            _touch += new Vector2(5f, -40f);
            Frame(TouchLocationState.Moved);
            Frame(TouchLocationState.Moved);

            Assert.True(page.DragInteraction.Pressed);
            Assert.Equal(-30f, page.OffsetY, 3);
            Assert.Equal(0f, _pager.Position);
        }

        [Fact]
        public void TheMouseCanDragBetweenTheComponents() {
            Mouse(_center, ButtonState.Pressed);
            Mouse(_center - new Vector2(200f, 0f), ButtonState.Pressed);
            Assert.Equal(0.5f, _pager.Position, 3);
            Mouse(_center - new Vector2(200f, 0f), ButtonState.Released);
            Assert.Equal(1, _selected);
        }

        [Fact]
        public void PageKeysAndShoulderButtonsTurnThePageAndTakeTheFocusAlong() {
            _ui.GrabFocus(_buttons[0]);
            Tap(Keys.PageDown);
            Assert.Equal(1, _selected);
            Wait();
            Assert.True(_buttons[1]!.IsFocused);

            _input.GamePads[0] = new GamePadState(new GamePadThumbSticks(), new GamePadTriggers(), new GamePadButtons(Buttons.RightShoulder), new GamePadDPad());
            Frame();
            _input.GamePads[0] = new GamePadState();
            Wait();
            Assert.Equal(2, _selected);
            Assert.True(_buttons[2]!.IsFocused);

            // There's nothing after the last one.
            Tap(Keys.PageDown);
            Assert.Equal(2, _selected);
            Tap(Keys.PageUp);
            Assert.Equal(1, _selected);
        }

        [Fact]
        public void PageKeysStayWithThePopupThatHasTheFocus() {
            bool open = true;
            Button yes = null!;
            _more = () => {
                Popup.Push(ref open);
                yes = Button.Put("Yes");
                Popup.Pop();
            };
            Frame();
            _ui.GrabFocus(yes);
            Tap(Keys.PageDown);

            Assert.Equal(0, _selected);
        }

        [Fact]
        public void ItSharesItsVariableWithTabs() {
            _hasTabs = true;
            Frame();
            TabButton third = (TabButton)((Horizontal)_tabs!).GetLast().Parent!;
            Mouse(third.Bounds.Center, ButtonState.Pressed);
            Mouse(third.Bounds.Center, ButtonState.Released);
            Assert.Equal(2, _selected);
            Assert.False(_pager.Changed);
            Frame();
            Assert.InRange(_pager.Position, 0.01f, 1.99f);
            Wait();
            Assert.Equal(2f, _pager.Position);

            Press(new Vector2(350f, _pager.Bounds.Center.Y));
            Move(20f, 20f);
            Lift();
            Frame();
            Assert.Equal(1, _selected);
            Assert.False(third.IsSelected);
        }

        [Fact]
        public void APagerAtItsEndPassesTheSwipeToTheOneAroundIt() {
            int inner = 1;
            Pager nested = null!;
            _page = i => {
                if (i == 0) nested = Pager.Put(ref inner, 2, j => Block.Put(400f, 100f, id: 1).IsFocusable = false);
            };
            Frame();
            Press(new Vector2(200f, 50f));
            Move(-20f, -20f);
            Assert.True(_pager.DragInteraction.Pressed);
            Assert.False(nested.DragInteraction.Pressed);
            Lift();
            Assert.Equal((1, 1), (_selected, inner));
        }

        [Fact]
        public void FewerPagesThanSelectedAndNoPagesAreFine() {
            _selected = 2;
            Wait();
            _count = 1;
            Wait();
            Assert.Equal(0f, _pager.Position);
            Assert.NotNull(_buttons[0]);
            _count = 0;
            Wait();
            Assert.Null(_buttons[0]);
            Assert.Equal(Vector2.Zero, _pager.PrefSize);
            _count = 3;
            _selected = 1;
            Wait();
            Assert.NotNull(_buttons[1]);
        }

        [Fact]
        public void ItsSizeGoesFromOnePagesToTheOthers() {
            Pager p = null!;
            int selected = 0;
            void Build() => p = Pager.Put(ref selected, 2, i => {
                Block.Put(200f, i == 0 ? 100f : 200f, id: 1);
                Block.Pop();
            });
            _build = Build;

            Wait();
            Assert.Equal(100f, p.Height);
            selected = 1;
            Frame();
            Frame();
            Assert.InRange(p.Height, 101f, 199f);
            Vertical second = (Vertical)p.GetLast().Parent!;
            Assert.Equal(200f, second.Height);
            Assert.False(second.CanScroll);
            Wait();
            Assert.Equal(200f, p.Height);
        }

        /// <summary>Three pages in a 400 by 300 area, each with a button or more.</summary>
        private void Build() {
            Dock.Put(0f, 0f, 400f, 300f).Fill = true;
            if (_hasTabs) Vertical.Push().Align = CrossAlign.Stretch;
            if (_hasTabs) _tabs = Tabs.Put(ref _selected, ["A", "B", "C"]);
            Array.Clear(_buttons);
            _pager = Pager.Put(ref _selected, _count, i => {
                if (_page != null) {
                    _page(i);
                    return;
                }
                for (int j = 0; j < _items; j++) {
                    Button b = Button.Put($"Page {i} {j}", id: j);
                    if (j == 0) _buttons[i] = b;
                    if (b.Clicked) _clicks++;
                }
            });
            if (_hasTabs) {
                Block.Put(10f, 200f);
                Block.Pop();
                Vertical.Pop();
            }
            _more?.Invoke();
        }

        private void Press(Vector2 at) {
            _id++;
            _touch = at;
            Frame(TouchLocationState.Pressed);
        }
        private void Move(params float[] steps) {
            foreach (float x in steps) {
                _touch.X += x;
                Frame(TouchLocationState.Moved);
            }
        }
        private void Lift() => Frame(TouchLocationState.Released);
        private void Frame(TouchLocationState state) {
            _input.Touch = new TouchCollection([new TouchLocation(_id, state, _touch)]);
            Frame();
            _input.Touch = new TouchCollection([]);
        }
        private void Mouse(Vector2 p, ButtonState left) {
            _input.Mouse = new MouseState((int)p.X, (int)p.Y, 0, left, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
            Frame();
        }
        private void Tap(Keys key) {
            _input.Keyboard = new KeyboardState(key);
            Frame();
            _input.Keyboard = new KeyboardState();
            Frame();
        }
        private void Wait() {
            for (int i = 0; i < 40; i++) Frame();
        }
        private void Frame() {
            _time += TimeSpan.FromMilliseconds(16);
            var gameTime = new GameTime(_time, TimeSpan.FromMilliseconds(16));
            GuiHelper.UpdateSetup(gameTime);
            _ui.UpdateStart(gameTime);
            (_build ?? Build)();
            _ui.UpdateEnd(gameTime);
            GuiHelper.UpdateCleanup();
        }

        private int _selected;
        private int _count = 3;
        private int _items = 1;
        private int _clicks;
        private bool _hasTabs;
        private Horizontal? _tabs;
        private Action? _build;
        private Action? _more;
        private Action<int>? _page;
        private Pager _pager = null!;
        private readonly Button?[] _buttons = new Button?[3];

        private readonly Vector2 _center = new(200f, 200f);
        private int _id;
        private Vector2 _touch;
        private readonly SimulatedInput _input = new();
        private readonly IMGUI _ui;
        private TimeSpan _time = TimeSpan.Zero;

        private static readonly ShapeFont _font = new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "source-code-pro-medium.ttf")));
    }
}
