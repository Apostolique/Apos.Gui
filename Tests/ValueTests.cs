using System;
using System.IO;
using Apos.Input;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using Xunit;

namespace Apos.Gui.Tests {
    /// <summary>Who wins between a component and the variable it edits.</summary>
    public class ValueTests {
        public ValueTests() {
            GuiHelper.Font = _font;
            InputHelper.Setup(_input);
            _ui = new IMGUI { Area = new RectangleF(0, 0, 800, 480) };
        }

        [Fact]
        public void AFocusedSliderTakesYourChange() {
            float value = 80f, max = 100f;
            Slider s = null!;
            void Build() => s = Slider.Put(ref value, 0f, max, 1f);
            Focus(Build, () => s);

            value = 10f;
            max = 50f;
            Frame(Build);

            Assert.Equal(10f, value);
            Assert.Equal(10f, s.Value);
            Assert.Equal(50f, s.Max);
            Assert.False(s.Changed);

            value = 90f;
            Frame(Build);
            Assert.Equal(90f, value);
            Assert.Equal(1f, s.Percent);
        }

        [Fact]
        public void ChangedIsTrueForOneFrame() {
            float value = 5f;
            int changes = 0;
            Slider s = null!;
            void Build() {
                s = Slider.Put(ref value, 0f, 10f, 1f);
                if (s.Changed) changes++;
            }
            Focus(Build, () => s);
            Assert.Equal(0, changes);

            Tap(Build, Keys.Right);
            Frame(Build);
            Assert.Equal(6f, value);
            Assert.Equal(1, changes);

            value = 2f;
            Frame(Build);
            Frame(Build);
            Assert.Equal(1, changes);
        }

        [Fact]
        public void SmallStepsAddUpWhenYourCodeRounds() {
            int stored = 33;
            Slider s = null!;
            void Build() {
                float value = stored;
                s = Slider.Put(ref value, 0f, 100f, 0.4f);
                stored = (int)value;
            }
            Focus(Build, () => s);
            for (int i = 0; i < 6; i++) {
                Tap(Build, Keys.Right);
                Frame(Build);
            }
            Assert.Equal(35, stored);

            stored = 80;
            Frame(Build);
            Frame(Build);
            Assert.Equal(80, stored);
            Assert.Equal(80f, s.Value);
        }

        [Fact]
        public void AFocusedCheckboxTakesYourChange() {
            bool isChecked = false;
            Checkbox c = null!;
            void Build() => c = Checkbox.Put(ref isChecked, "Music");
            Focus(Build, () => c);

            isChecked = true;
            Frame(Build);
            Assert.True(isChecked);
            Assert.True(c.IsChecked);

            bool changed = false;
            Tap(() => { Build(); changed |= c.Changed; }, Keys.Enter);
            Assert.False(isChecked);
            Assert.True(changed);
        }

        [Fact]
        public void HalfTypedNumbersStayInTheTextbox() {
            int number = 1;
            Textbox t = null!;
            void Build() {
                string text = number.ToString();
                t = Textbox.Put(ref text);
                if (t.Changed && int.TryParse(text, out int n)) number = n;
            }
            Focus(Build, () => t);
            t.Select(0, 1);

            Type(Build, "-");
            Assert.Equal("-", t.Text);
            Assert.Equal(1, number);
            Type(Build, "2");
            Type(Build, "5");
            Assert.Equal("-25", t.Text);
            Assert.Equal(-25, number);

            number = 7;
            Frame(Build);
            Frame(Build);
            Assert.Equal("7", t.Text);
            Assert.Equal(7, number);
        }

        [Fact]
        public void AMovingValueLeavesTheTypingAlone() {
            float position = 0f;
            string text = "";
            bool isEditing = false;
            Textbox t = null!;
            void Build() {
                position += 1f;
                if (!isEditing) text = position.ToString();
                t = Textbox.Put(ref text);
                if (t.Changed && float.TryParse(text, out float x)) position = x;
                isEditing = t.IsFocused;
            }
            Focus(Build, () => t);
            t.Select(0, t.Text.Length);
            Type(Build, "5");
            Type(Build, "0");
            Type(Build, "0");
            Frame(Build);
            Assert.Equal("500", t.Text);
            Assert.InRange(position, 500f, 510f);

            _ui.GrabFocus(null);
            Frame(Build);
            Frame(Build);
            Assert.Equal(position.ToString(), t.Text);
        }

        [Fact]
        public void AFocusedTextboxCanBeCleared() {
            string message = "";
            Textbox t = null!;
            void Build() => t = Textbox.Put(ref message);
            Focus(Build, () => t);
            Type(Build, "hello");
            Assert.Equal("hello", message);

            message = "";
            Frame(Build);
            Assert.Equal("", t.Text);
            Type(Build, "a");
            Assert.Equal("a", message);
        }

        [Fact]
        public void NullTextIsNotAChange() {
            string message = null!;
            bool changed = false;
            Textbox t = null!;
            void Build() {
                t = Textbox.Put(ref message);
                changed |= t.Changed;
            }
            Focus(Build, () => t);
            Frame(Build);

            Assert.Null(message);
            Assert.False(changed);
        }

        [Fact]
        public void PickingAnOptionIsAChange() {
            int option = 0, radio = 0;
            int dropdowns = 0, radios = 0;
            Dropdown d = null!;
            RadioButton r = null!;
            void Build() {
                Vertical.Push();
                d = Dropdown.Put(ref option, ["A", "B"]);
                r = RadioButton.Put(ref radio, 1, "B");
                Vertical.Pop();
                if (d.Changed) dropdowns++;
                if (r.Changed) radios++;
            }
            Focus(Build, () => d);
            Tap(Build, Keys.Enter);
            Tap(Build, Keys.Down);
            Tap(Build, Keys.Enter);
            Frame(Build);
            Assert.Equal(1, option);
            Assert.Equal(1, dropdowns);

            _ui.GrabFocus(r);
            Tap(Build, Keys.Enter);
            Tap(Build, Keys.Enter);
            Assert.Equal(1, radio);
            Assert.Equal(1, radios);
        }

        private void Focus(Action build, Func<IComponent> get) {
            Frame(build);
            _ui.GrabFocus(get());
            Frame(build);
        }
        private void Type(Action build, string text) {
            _input.Type(text);
            Frame(build);
            Frame(build);
        }
        private void Tap(Action build, Keys key) {
            _input.Keyboard = new KeyboardState(key);
            Frame(build);
            _input.Keyboard = new KeyboardState();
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

        private readonly SimulatedInput _input = new();
        private readonly IMGUI _ui;
        private TimeSpan _time = TimeSpan.Zero;

        private static readonly ShapeFont _font = new(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "source-code-pro-medium.ttf")));
    }
}
