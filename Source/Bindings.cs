using System.Collections.Generic;
using Apos.Input;
using Microsoft.Xna.Framework.Input;
using Track = Apos.Input.Track;

namespace Apos.Gui {
    /// <summary>
    /// The inputs a UI listens to. Each <see cref="IMGUI"/> has its own, so split screen players can each drive their own UI.
    /// Any property can be replaced with your own condition.
    /// </summary>
    public class Bindings {
        /// <summary>Keyboard, mouse, touch and every gamepad.</summary>
        public Bindings() : this(null, true) { }
        private Bindings(int? gamePad, bool usesGamePads) {
            _gamePad = gamePad;
            _usesGamePads = usesGamePads;
            bool desktop = gamePad == null;

            MouseInteraction = new Track.MouseCondition(MouseButton.LeftButton);
            ButtonInteraction = Any(Key(Keys.Space), Key(Keys.Enter), Pad(GamePadButton.A));
            FocusPrev = Any(desktop ? new AllCondition(Shift(), new Track.KeyboardCondition(Keys.Tab)) : null);
            FocusNext = Any(Key(Keys.Tab));
            MoveLeft = Repeat(Any(Key(Keys.Left), Pad(GamePadButton.Left), Pad(GamePadButton.LeftThumbstickLeft)));
            MoveRight = Repeat(Any(Key(Keys.Right), Pad(GamePadButton.Right), Pad(GamePadButton.LeftThumbstickRight)));
            MoveUp = Repeat(Any(Key(Keys.Up), Pad(GamePadButton.Up), Pad(GamePadButton.LeftThumbstickUp)));
            MoveDown = Repeat(Any(Key(Keys.Down), Pad(GamePadButton.Down), Pad(GamePadButton.LeftThumbstickDown)));
            PrevPage = Any(Key(Keys.PageUp), Pad(GamePadButton.LeftShoulder));
            NextPage = Any(Key(Keys.PageDown), Pad(GamePadButton.RightShoulder));
            OpenKeyboard = Any(Pad(GamePadButton.A));
            Back = Any(Key(Keys.Escape), Pad(GamePadButton.B), Pad(GamePadButton.Back), desktop ? new Track.MouseCondition(MouseButton.XButton2) : null);

            ExtendSelection = Shift();
            ByWord = Any(new KeyboardCondition(Keys.LeftControl), new KeyboardCondition(Keys.RightControl));
            LineStart = new Track.KeyboardCondition(Keys.Home);
            LineEnd = new Track.KeyboardCondition(Keys.End);
            SelectAll = Shortcut(Keys.A);
            Copy = Shortcut(Keys.C);
            Cut = Shortcut(Keys.X);
            Paste = Shortcut(Keys.V);
        }

        /// <summary>
        /// Only the given gamepad. The keyboard, mouse and touch don't reach the UI.
        /// For split screen, where each player has a UI.
        /// </summary>
        /// <param name="index">The gamepad's index, from 0.</param>
        public static Bindings ForGamePad(int index) => new(index, true) { UsesPointer = false };
        /// <summary>
        /// Keyboard, mouse and touch, without gamepads.
        /// For a UI that shares the screen with split screen UIs, so it doesn't take their gamepads' presses.
        /// </summary>
        public static Bindings ForKeyboardAndMouse() => new(null, false);

        /// <summary>Whether the mouse and touch can hover and press components in this UI.</summary>
        public bool UsesPointer { get; set; } = true;

        /// <summary>Presses components with the mouse. Defaults to the left button.</summary>
        public ICondition MouseInteraction { get; set; }
        /// <summary>Presses the focused component. Defaults to space, enter, and A on a gamepad.</summary>
        public ICondition ButtonInteraction { get; set; }
        /// <summary>Moves the focus to the previous component in the order they were put.</summary>
        public ICondition FocusPrev { get; set; }
        /// <summary>Moves the focus to the next component in the order they were put.</summary>
        public ICondition FocusNext { get; set; }
        /// <summary>
        /// Moves the focus, or whatever the focused component does with it, like a slider or a textbox's cursor.
        /// Repeats while held. Wrap your own condition in a <see cref="RepeatCondition"/> to keep that.
        /// </summary>
        public ICondition MoveLeft { get; set; }
        /// <summary>Repeats while held. Wrap your own condition in a <see cref="RepeatCondition"/> to keep that.</summary>
        public ICondition MoveRight { get; set; }
        /// <summary>Repeats while held. Wrap your own condition in a <see cref="RepeatCondition"/> to keep that.</summary>
        public ICondition MoveUp { get; set; }
        /// <summary>Repeats while held. Wrap your own condition in a <see cref="RepeatCondition"/> to keep that.</summary>
        public ICondition MoveDown { get; set; }
        /// <summary>Goes to the previous page of a <see cref="Pager"/>. Defaults to page up, and the left shoulder button on a gamepad.</summary>
        public ICondition PrevPage { get; set; }
        /// <summary>Goes to the next page of a <see cref="Pager"/>. Defaults to page down, and the right shoulder button on a gamepad.</summary>
        public ICondition NextPage { get; set; }
        /// <summary>Closes popups, and floating windows that have a close button. Defaults to escape, B or back on a gamepad, and a side mouse button.</summary>
        public ICondition Back { get; set; }
        /// <summary>Opens <see cref="GuiHelper.OnScreenKeyboard"/> on the focused textbox.</summary>
        public ICondition OpenKeyboard { get; set; }

        /// <summary>Held to grow the selection while moving the cursor in a textbox.</summary>
        public ICondition ExtendSelection { get; set; }
        /// <summary>Held to move or delete a word at a time in a textbox.</summary>
        public ICondition ByWord { get; set; }
        /// <summary>Moves a textbox's cursor to the start of the line, or to the start of the text while <see cref="ByWord"/> is held. Defaults to home.</summary>
        public ICondition LineStart { get; set; }
        /// <summary>Moves a textbox's cursor to the end of the line, or to the end of the text while <see cref="ByWord"/> is held. Defaults to end.</summary>
        public ICondition LineEnd { get; set; }
        /// <summary>Selects all the text in the focused textbox. Defaults to ctrl+A.</summary>
        public ICondition SelectAll { get; set; }
        /// <summary>Copies a textbox's selection to <see cref="GuiHelper.Clipboard"/>. Defaults to ctrl+C.</summary>
        public ICondition Copy { get; set; }
        /// <summary>Copies a textbox's selection to <see cref="GuiHelper.Clipboard"/>, then deletes it. Defaults to ctrl+X.</summary>
        public ICondition Cut { get; set; }
        /// <summary>Inserts the text from <see cref="GuiHelper.Clipboard"/> into the focused textbox. Defaults to ctrl+V.</summary>
        public ICondition Paste { get; set; }

        private ICondition? Key(Keys key) => _gamePad == null ? new Track.KeyboardCondition(key) : null;
        private ICondition? Pad(GamePadButton button) {
            if (!_usesGamePads) {
                return null;
            }
            if (_gamePad is int index) {
                return new Track.GamePadCondition(button, index);
            }
            var pads = new ICondition[GamePad.MaximumGamePadCount];
            for (int i = 0; i < pads.Length; i++) {
                pads[i] = new Track.GamePadCondition(button, i);
            }
            return new AnyCondition(pads);
        }
        private static ICondition Any(params ICondition?[] conditions) {
            var result = new List<ICondition>();
            foreach (ICondition? c in conditions) {
                if (c != null) result.Add(c);
            }
            return new AnyCondition([.. result]);
        }
        private static ICondition Repeat(ICondition c) => new RepeatCondition(c, 400, 50);
        private static ICondition Shift() => new AnyCondition(new KeyboardCondition(Keys.LeftShift), new KeyboardCondition(Keys.RightShift));
        private static ICondition Shortcut(Keys key) =>
            new AllCondition(
                new AnyCondition(
                    new KeyboardCondition(Keys.LeftControl),
                    new KeyboardCondition(Keys.RightControl)
                ),
                new Track.KeyboardCondition(key)
            );

        private readonly int? _gamePad;
        private readonly bool _usesGamePads;
    }
}
