using System;
using System.IO;
using Apos.Input;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using MonoGame.Extended;
using Xunit;
using Track = Apos.Input.Track;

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

        [Theory]
        [InlineData(1, -1f)]
        [InlineData(1, 1f)]
        [InlineData(2, -1f)]
        [InlineData(2, 1f)]
        public void PagesWithDifferentWidthsFollowTheFingerPastAWholePage(int start, float way) {
            BuildWidths(400f, 100f, 400f, 100f);
            _selected = start;
            Wait();
            Press(_center);
            float last = _pager.Position;
            for (int i = 0; i < 60; i++) {
                Move(way * 9f);
                Assert.True((_pager.Position - last) * -way >= 0f, $"It went from {last} to {_pager.Position}.");
                last = _pager.Position;
            }
            Assert.True(MathF.Abs(last - start) > 1f);
            for (int i = 0; i < 10; i++) {
                Move(0f);
                Assert.Equal(last, _pager.Position);
            }
        }

        [Fact]
        public void ASlowDragPastAPageStopsOnTheClosestOne() {
            BuildWidths(100f, 100f, 100f, 100f);
            Wait();
            Press(_center);
            for (int i = 0; i < 44; i++) Move(-5f);
            Assert.InRange(_pager.Position, 2f, 2.3f);
            Lift();
            Assert.Equal(2, _selected);
            Wait();
            Assert.Equal(2f, _pager.Position);
        }

        [Theory]
        [InlineData(12f, 12, 0f)]
        [InlineData(20f, 12, 0f)]
        [InlineData(20f, 12, 0.1f)]
        [InlineData(40f, 5, 0f)]
        public void LettingGoKeepsTheSpeedOfTheFinger(float speed, int frames, float wobble) {
            Press(_center + new Vector2(150f, 0f));
            for (int i = 0; i < frames; i++) Move(-speed);
            float last = _pager.Position;
            _touch.X += wobble;
            Lift();
            Assert.Equal(1, _selected);

            float before = speed / 400f;
            bool isFirst = true;
            for (int i = 0; i < 40; i++) {
                float step = _pager.Position - last;
                if (isFirst) Assert.InRange(step, before * 0.8f, before * 1.2f);
                // It never goes back, and it doesn't jump from one speed to another either.
                Assert.InRange(step, 0f, 1f);
                Assert.InRange(step - before, -0.02f, 0.02f);
                (before, last, isFirst) = (step, _pager.Position, false);
                Frame();
            }
            Assert.Equal(1f, _pager.Position);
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
        public void AMouseDragOnAButtonTurnsThePageAndAClickStillClicks() {
            Vector2 at = _buttons[0]!.Bounds.Center;
            Mouse(at, ButtonState.Pressed);
            Mouse(at - new Vector2(5f, 0f), ButtonState.Pressed);
            Assert.True(_buttons[0]!.Interaction.Pressed);
            Assert.Equal(0f, _pager.Position);
            Drag(at, 210f);
            Assert.False(_buttons[0]!.Interaction.Pressed);
            Assert.Equal(0.5f, _pager.Position, 3);
            Mouse(at - new Vector2(210f, 0f), ButtonState.Released);
            Assert.Equal((1, 0), (_selected, _clicks));
            Assert.Null(_ui.MouseCapture);
            Wait();

            at = _buttons[1]!.Bounds.Center;
            Mouse(at, ButtonState.Pressed);
            Mouse(at - new Vector2(5f, 0f), ButtonState.Pressed);
            Mouse(at - new Vector2(5f, 0f), ButtonState.Released);
            Assert.Equal((1, 1), (_selected, _clicks));
        }

        [Fact]
        public void AMouseDragOnAButtonThatLiftsRightAwayDoesntClick() {
            Vector2 at = _buttons[0]!.Bounds.Center;
            Mouse(at, ButtonState.Pressed);
            Mouse(at - new Vector2(15f, 0f), ButtonState.Released);
            Assert.Equal(0, _clicks);
            Assert.False(_pager.DragInteraction.Pressed);
            Assert.Null(_ui.MouseCapture);
        }

        [Fact]
        public void AVerticalMouseDragStaysWithTheButton() {
            _items = 20;
            Frame();
            Vector2 at = _buttons[0]!.Bounds.Center;
            Mouse(at, ButtonState.Pressed);
            Mouse(at + new Vector2(5f, 40f), ButtonState.Pressed);
            Assert.True(_buttons[0]!.Interaction.Pressed);
            Assert.False(_pager.DragInteraction.Pressed);
            Assert.False(((Vertical)_buttons[0]!.Parent!).DragInteraction.Pressed);
        }

        [Fact]
        public void ThePagerCanLeaveTheMouseOut() {
            _pager.DragInteraction.UsesMouse = false;
            Vector2 at = _buttons[0]!.Bounds.Center;
            Drag(at, 200f);
            Assert.True(_buttons[0]!.Interaction.Pressed);
            Assert.Equal(0f, _pager.Position);
        }

        [Theory]
        [InlineData(SwipeArea.Pager, 0)]
        [InlineData(SwipeArea.Window, 1)]
        [InlineData(SwipeArea.Screen, 1)]
        public void TheMouseCanSwipeFromAnywhereInThePopup(SwipeArea area, int expected) {
            Book book = new(area);
            _build = book.Build;
            Wait();
            foreach (Vector2 at in new[] { book.Button.Bounds.Center, book.Label.Bounds.Center, book.Popup.XY + new Vector2(5f) }) {
                Drag(at, 200f);
                Mouse(at - new Vector2(200f, 0f), ButtonState.Released);
                Assert.Equal((expected, 0), (book.Selected, book.Clicks));
                Assert.True(book.IsOpen);
                book.Selected = 0;
                Wait();
            }

            Drag(book.Slider.Bounds.Center, 40f);
            Assert.True(book.Slider.Interaction.Pressed);
            Mouse(book.Slider.Bounds.Center, ButtonState.Released);
            Assert.Equal(0, book.Selected);
        }

        [Fact]
        public void MousePressesNextToItStillReachTheGame() {
            _more = () => _pager.SwipeArea = SwipeArea.Screen;
            Frame();
            Drag(new Vector2(700f, 400f), 200f);
            Assert.Equal(0f, _pager.Position);
            Assert.True(_ui.Bindings.MouseInteraction.Held(false));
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

        [Theory]
        [InlineData(SwipeArea.Pager, 0)]
        [InlineData(SwipeArea.Window, 1)]
        [InlineData(SwipeArea.Screen, 1)]
        public void ASwipeNextToItTurnsThePageWhenItsAreaReachesThere(SwipeArea area, int expected) {
            bool reachesTheGame = false;
            _more = () => {
                _pager.SwipeArea = area;
                foreach (TouchLocation t in InputHelper.NewTouch) reachesTheGame |= Track.TouchCondition.IsUnique(t.Id);
            };
            Frame();
            Press(new Vector2(600f, 400f));
            Move(-9f);
            Assert.Equal(0f, _pager.Position);
            Move(-20f, -20f);
            // Like any drag, it starts once it's past the threshold.
            Assert.Equal(expected * 39f / 400f, _pager.Position, 3);
            Lift();

            Assert.Equal(expected, _selected);
            Assert.Equal(expected == 0, reachesTheGame);
        }

        [Fact]
        public void TouchesNextToItReachTheGameWhenItHasOnePage() {
            bool reachesTheGame = false;
            _count = 1;
            _more = () => {
                _pager.SwipeArea = SwipeArea.Screen;
                foreach (TouchLocation t in InputHelper.NewTouch) reachesTheGame |= Track.TouchCondition.IsUnique(t.Id);
            };
            Frame();
            Press(new Vector2(600f, 400f));
            Assert.True(reachesTheGame);
        }

        [Fact]
        public void AVerticalDragNextToItDoesNothing() {
            _more = () => _pager.SwipeArea = SwipeArea.Screen;
            Frame();
            Press(new Vector2(600f, 200f));
            for (int i = 0; i < 4; i++) {
                _touch += new Vector2(-9f, -20f);
                Frame(TouchLocationState.Moved);
            }
            Lift();
            Assert.Equal(0, _selected);
            Assert.Equal(0f, _pager.Position);
        }

        [Fact]
        public void ASwipeCanStartAnywhereInThePopupAndTapsStillClick() {
            Book book = new(SwipeArea.Window);
            _build = book.Build;
            Wait();

            // On the button, then on the label, then in the padding around them.
            Press(book.Button.Bounds.Center);
            Move(-20f, -20f);
            Assert.False(book.Button.Interaction.Pressed);
            Lift();
            Assert.Equal((1, 0), (book.Selected, book.Clicks));
            Wait();
            Press(book.Label.Bounds.Center);
            Move(-20f, -20f);
            Lift();
            Assert.Equal(2, book.Selected);
            Wait();
            Press(book.Popup.XY + new Vector2(5f));
            Move(20f, 20f);
            Lift();
            Assert.Equal(1, book.Selected);
            Wait();

            Press(book.Button.Bounds.Center);
            Lift();
            Assert.Equal((1, 1), (book.Selected, book.Clicks));

            // Next to the popup isn't in it.
            Press(new Vector2(20f, 20f));
            Move(20f, 20f);
            Lift();
            Frame();
            Assert.Equal(1, book.Selected);
            Assert.True(book.IsOpen);
        }

        [Fact]
        public void ASliderInThePopupKeepsItsDrag() {
            Book book = new(SwipeArea.Screen);
            _build = book.Build;
            Wait();
            Press(book.Slider.Bounds.Center);
            Move(-20f, -20f);
            Assert.True(book.Slider.Interaction.Pressed);
            Assert.True(book.Volume < 0.5f);
            Lift();
            Assert.Equal(0, book.Selected);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ASwipeOutsideThePopupTurnsThePageAndATapClosesIt(bool modal) {
            Book book = new(SwipeArea.Screen) { Modal = modal };
            _build = book.Build;
            Wait();
            Press(new Vector2(60f, 20f));
            Move(-20f, -20f);
            Lift();
            Frame();
            Assert.True(book.IsOpen);
            Assert.Equal(1, book.Selected);

            Press(new Vector2(60f, 20f));
            Lift();
            Frame();
            Assert.False(book.IsOpen);
            Assert.Equal(1, book.Selected);
        }

        [Fact]
        public void ASwipeOnTheBackdropIsOutsideThePopup() {
            Book book = new(SwipeArea.Window) { Modal = true };
            _build = book.Build;
            Wait();
            Press(new Vector2(60f, 20f));
            Move(-20f, -20f);
            Lift();
            Assert.Equal(0, book.Selected);
        }

        [Fact]
        public void ASwipeCanStartAnywhereInAFloatingWindowExceptItsTitle() {
            FloatingWindow w = null!;
            _build = () => {
                w = FloatingWindow.Push("Bag");
                _pager = Pager.Put(ref _selected, 3, i => Label.Put($"Page {i}"));
                _pager.SwipeArea = SwipeArea.Window;
                Button.Put("Close");
                FloatingWindow.Pop();
            };
            Wait();
            // In the padding of the window's content.
            Press(new Vector2(w.Left + 4f, w.ContentArea.Center.Y));
            Move(-20f, -20f);
            Lift();
            Assert.Equal(1, _selected);
            Wait();
            Press(w.TitleBar.Center);
            Move(-20f, -20f);
            Lift();
            Assert.Equal(1, _selected);
        }

        [Fact]
        public void TheClosestOfTwoPagersTakesTheSwipe() {
            int left = 0, right = 0;
            Pager a = null!;
            _build = () => {
                Dock.Put(0f, 0f, 300f, 200f).Fill = true;
                a = Pager.Put(ref left, 3, i => Label.Put($"Left {i}"));
                Dock.Put(500f, 0f, 800f, 200f).Fill = true;
                Pager b = Pager.Put(ref right, 3, i => Label.Put($"Right {i}"));
                a.SwipeArea = b.SwipeArea = SwipeArea.Screen;
            };
            Wait();
            Press(new Vector2(350f, 300f));
            Move(-20f, -20f);
            Lift();
            Assert.Equal((1, 0), (left, right));
            Wait();
            Press(new Vector2(450f, 300f));
            Move(-20f, -20f);
            Lift();
            Assert.Equal((1, 1), (left, right));

            // One that starts on a pager stays with it, even past its last page.
            left = 2;
            Wait();
            Press(new Vector2(150f, 100f));
            Move(-20f, -20f);
            Assert.True(a.DragInteraction.Pressed);
            Lift();
            Assert.Equal((2, 1), (left, right));
        }

        [Theory]
        [InlineData(false, 1)]
        [InlineData(true, 0)]
        public void APagerBehindAPopupOnlyGetsTheSwipesNextToIt(bool modal, int expected) {
            bool open = true;
            Button yes = null!;
            _more = () => {
                _pager.SwipeArea = SwipeArea.Screen;
                Popup p = Popup.Push(ref open, modal: modal);
                p.CloseOnOutsideTap = true;
                p.Padding = 20f;
                yes = Button.Put("Yes");
                Popup.Pop();
            };
            Wait();
            foreach (Vector2 at in new[] { yes.Bounds.Center, yes.Parent!.XY + new Vector2(5f) }) {
                Press(at);
                Move(-20f, -20f);
                Lift();
                Assert.Equal(0, _selected);
            }
            Press(new Vector2(700f, 400f));
            Move(-20f, -20f);
            Lift();
            Assert.Equal(expected, _selected);
        }

        [Fact]
        public void APopupsPagerComesBeforeTheOneBehindIt() {
            Book book = new(SwipeArea.Screen);
            _more = () => {
                _pager.SwipeArea = SwipeArea.Screen;
                book.Build();
            };
            Wait();
            // On the pager behind it, on its button, then next to both.
            Vector2[] spots = [new Vector2(60f, 200f), _buttons[0]!.Bounds.Center, new Vector2(700f, 400f)];
            foreach (Vector2 at in spots) {
                book.Selected = 0;
                Wait();
                Press(at);
                Move(-20f, -20f);
                Lift();
                Assert.Equal((1, 0), (book.Selected, _selected));
            }
            // Past its last page too.
            book.Selected = 2;
            Wait();
            Press(spots[0]);
            Move(-20f, -20f);
            Lift();
            Assert.Equal((2, 0), (book.Selected, _selected));
        }

        [Fact]
        public void AFloatingWindowsPagerLeavesTheOneBehindItAlone() {
            int inWindow = 0;
            _more = () => {
                FloatingWindow.Push("Bag").StartAlign = Vector2.One;
                Pager.Put(ref inWindow, 3, i => Label.Put($"Page {i}")).SwipeArea = SwipeArea.Screen;
                FloatingWindow.Pop();
            };
            Wait();
            Press(_center);
            Move(-20f, -20f);
            Lift();
            Assert.Equal((1, 0), (_selected, inWindow));
            Press(new Vector2(700f, 20f));
            Move(-20f, -20f);
            Lift();
            Assert.Equal((1, 1), (_selected, inWindow));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ARowSlightlyTooWideDoesntStopTheSwipe(bool onAButton) {
            RowOf(408f);
            Wait();
            Assert.True(_row.CanScroll);

            Press(onAButton ? _buttons[0]!.Bounds.Center : _gap);
            Move(-20f, -20f, -20f);
            Assert.False(_row.DragInteraction.Pressed);
            Assert.Equal(-8f, _row.OffsetX, 3);
            // The row used the first 8 units, and the threshold takes 10 when it starts on a button.
            Assert.Equal((onAButton ? 42f : 52f) / 400f, _pager.Position, 3);
            Lift();

            Assert.Equal(1, _selected);
            Assert.Equal(0, _clicks);
        }

        [Fact]
        public void ARowSlightlyTooWideDoesntStopASwipeThatLiftsRightAway() {
            RowOf(408f);
            Wait();
            Press(_buttons[0]!.Bounds.Center);
            _touch.X -= 60f;
            Lift();
            Assert.Equal(1, _selected);
            Assert.Equal(0, _clicks);
        }

        [Fact]
        public void ARowGetsItsDragBackWhenTheFingerComesBack() {
            RowOf(500f);
            Wait();
            Press(_gap);
            Move(-60f, -60f, -60f);
            Assert.Equal(-100f, _row.OffsetX, 3);
            Assert.Equal(80f / 400f, _pager.Position, 3);
            Move(50f);
            Assert.Equal(30f / 400f, _pager.Position, 3);
            // The end of the row is 30 units further.
            Move(50f);
            Assert.True(_row.DragInteraction.Pressed);
            Assert.False(_pager.DragInteraction.Pressed);
            Assert.Equal(-80f, _row.OffsetX, 3);
            // It can go back and forth in the same swipe.
            Move(-60f);
            Assert.True(_pager.DragInteraction.Pressed);
            Assert.Equal(-100f, _row.OffsetX, 3);
            Move(60f, 0f);
            Lift();
            Wait();
            Assert.Equal(0, _selected);
            Assert.Equal(0f, _pager.Position);
            Assert.Equal(-80f, _row.OffsetX, 3);
        }

        [Fact]
        public void ARowKeepsTheDragWhenThereIsNoPageThatWay() {
            RowOf(408f);
            Wait();
            Press(_gap);
            Move(-6f, 40f, 40f);
            Assert.False(_pager.DragInteraction.Pressed);
            Lift();
            Assert.Equal(0, _selected);
        }

        [Fact]
        public void ARowInAWiderRowDoesntSkipIt() {
            Horizontal outer = null!;
            _page = i => {
                if (i > 0) return;
                outer = Horizontal.Push();
                Block.Put(300f, 100f);
                RowOfButtons(320f);
                Block.Put(300f, 100f);
                Block.Pop();
                Horizontal.Pop();
            };
            Wait();
            Press(_gap);
            Move(-60f, -60f);
            Assert.Equal(-20f, _row.OffsetX, 3);
            Assert.True(_row.DragInteraction.Pressed);
            Assert.Equal((0f, 0f), (outer.OffsetX, _pager.Position));
        }

        [Fact]
        public void ARowNextToThePagerPassesTheSwipeOnToo() {
            _build = () => {
                Dock.Put(0f, 0f, 400f, 300f).Fill = true;
                Vertical.Push();
                RowOfButtons(408f);
                _pager = Pager.Put(ref _selected, 3, i => Label.Put($"Page {i}"));
                _pager.SwipeArea = SwipeArea.Window;
                Vertical.Pop();
            };
            Wait();
            Press(_buttons[0]!.Bounds.Center);
            Move(-20f, -20f, -20f);
            Lift();
            Assert.Equal(1, _selected);
            Assert.Equal(0, _clicks);
        }

        [Fact]
        public void ARowThatDoesntScrollLeavesTheWholeSwipeToThePager() {
            _scrolls = false;
            RowOf(600f);
            Wait();
            Assert.False(_row.CanScroll);
            Press(_buttons[0]!.Bounds.Center);
            Move(-20f, -20f);
            Assert.Equal(30f / 400f, _pager.Position, 3);
            Assert.Equal(0f, _row.OffsetX);
            Lift();
            Assert.Equal(1, _selected);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ThePagesCanFadeAsTheySlide(bool fades) {
            _more = () => _pager.FadePages = fades;
            Frame();
            Assert.Equal(1f, OpacityOf(0));
            Press(_center);
            Move(-100f);
            Assert.Equal(fades ? 0.75f : 1f, OpacityOf(0), 3);
            Assert.Equal(fades ? 0.25f : 1f, OpacityOf(1), 3);
            Move(-50f);
            Lift();

            // The old page is almost gone by the time it isn't put anymore.
            float last = 1f;
            _more += () => last = _buttons[0] != null ? OpacityOf(0) : last;
            Wait();
            Assert.Null(_buttons[0]);
            Assert.Equal(1f, OpacityOf(1));
            Assert.InRange(last, fades ? 0f : 1f, fades ? 0.05f : 1f);
        }

        [Fact]
        public void APullPastTheEndDoesntFadeThePage() {
            _more = () => _pager.FadePages = true;
            Frame();
            Press(_center);
            Move(200f);
            Assert.True(_pager.Position < 0f);
            Assert.Equal(1f, OpacityOf(0));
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

        /// <summary>Puts a row in the first page, wider than the 400 units it gets.</summary>
        private void RowOf(float width) => _page = i => {
            if (i == 0) RowOfButtons(width);
        };
        /// <summary>Two buttons, with empty space between them.</summary>
        private void RowOfButtons(float width) {
            _row = Horizontal.Push();
            _row.Scrolls = _scrolls;
            _row.Spacing = 100f;
            for (int j = 0; j < 2; j++) {
                Block.Put((width - 100f) / 2f, 100f, id: j);
                Button b = Button.Put("Card", id: j);
                if (j == 0) _buttons[0] = b;
                if (b.Clicked) _clicks++;
            }
            Horizontal.Pop();
        }

        /// <summary>A popup in the middle of the screen with a pager, and other components under it.</summary>
        private class Book(SwipeArea area) {
            public bool IsOpen = true;
            public bool Modal;
            public int Selected;
            public int Clicks;
            public float Volume = 0.5f;
            public Popup Popup = null!;
            public Label Label = null!;
            public Button Button = null!;
            public Slider Slider = null!;

            public void Build() {
                if (!IsOpen) return;
                Popup = Popup.Push(ref IsOpen, modal: Modal);
                Popup.CloseOnOutsideTap = true;
                Popup.Padding = 20f;
                Pager.Put(ref Selected, 3, i => {
                    Block.Put(300f, 100f, id: 1);
                    Block.Pop();
                }).SwipeArea = area;
                Label = Label.Put("Three pages");
                Slider = Slider.Put(ref Volume, 0f, 1f);
                Button = Button.Put("Close");
                if (Button.Clicked) Clicks++;
                Popup.Pop();
            }
        }

        [Fact]
        public void APageThatDoesntFitKeepsItsSizeDuringTheSlide() {
            RowOf(500f);
            Wait();
            Assert.Equal(400f, _row.Width);
            Horizontal row = _row;
            foreach (int page in new[] { 1, 0 }) {
                _selected = page;
                for (int i = 0; i < 40; i++) {
                    Frame();
                    if (row.Parent != null || _row != row) Assert.Equal(400f, _row.Width);
                }
            }
            Assert.NotSame(row, _row);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public void APageCanLetItsChildrenOutOfThePager(bool pagerClips, bool pageClips) {
            Button b = null!;
            _build = () => {
                Dock.Put(100f, 100f, 400f, 300f).ClipChildren = false;
                _pager = Pager.Put(ref _selected, 1, _ => {
                    Vertical v = Vertical.Push();
                    v.ClipChildren = false;
                    v.DrawOffset = new Vector2(-50f, 0f);
                    b = Button.Put("Play");
                    Vertical.Pop();
                });
                _pager.ClipChildren = pagerClips;
                _pager.ClipPageChildren = pageClips;
            };
            Frame();
            Frame();

            // The part of the button that sticks out on the left.
            Vector2 outside = new(75f, b.Bounds.Center.Y);
            Assert.True(IMGUI.GetDrawnBounds(b).Contains(outside));
            Press(outside);
            Lift();
            Assert.Equal(!pagerClips && !pageClips, b.Clicked);
        }

        [Fact]
        public void APageThatScrollsStaysInAPagerThatDoesntClip() {
            _items = 20;
            _more = () => {
                ((Dock)_pager.Parent!).ClipChildren = false;
                _pager.ClipChildren = false;
            };
            Frame();
            Frame();

            var page = (Vertical)_buttons[0]!.Parent!;
            Assert.True(page.CanScroll);
            Assert.Equal(page.Clip, page.ContentClip);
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

        private float OpacityOf(int page) => _buttons[page]!.Parent!.Opacity;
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
        /// <summary>Presses the mouse and moves it to the left, without letting go.</summary>
        private void Drag(Vector2 from, float distance) {
            Mouse(from, ButtonState.Pressed);
            Mouse(from - new Vector2(distance, 0f), ButtonState.Pressed);
        }
        private void Tap(Keys key) {
            _input.Keyboard = new KeyboardState(key);
            Frame();
            _input.Keyboard = new KeyboardState();
            Frame();
        }
        /// <summary>Pages that are as wide as what's in them, with room to slide out of the pager.</summary>
        private void BuildWidths(params float[] widths) {
            _build = () => {
                Dock.Put(200f, 0f, 600f, 300f);
                _pager = Pager.Put(ref _selected, widths.Length, i => {
                    Block.Put(widths[i], 100f, id: 1);
                    Block.Pop();
                });
                _pager.ClipChildren = false;
                _pager.SwipeArea = SwipeArea.Screen;
            };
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
        private Horizontal _row = null!;
        private bool _scrolls = true;
        /// <summary>Between the buttons of the rows, at the start of their scroll.</summary>
        private readonly Vector2 _gap = new(200f, 50f);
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
