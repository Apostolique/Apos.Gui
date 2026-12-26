using System;
using System.Runtime.CompilerServices;
using Apos.Gui;
using Apos.Shapes;
using Apos.Tweens;
using Microsoft.Xna.Framework;

namespace GameProject {
    public partial class GameRoot {
        /// <summary>
        /// A screen that takes time to open and to close. It doesn't fade as a whole, each thing in it has its own way in.
        /// The arrows stay in the screen they're in.
        /// </summary>
        private static Transition PushScreen(bool isOpen, double openDuration, double closeDuration, [CallerLineNumber] int id = 0, [CallerFilePath] string file = "") {
            Transition t = Transition.Push(isOpen, openDuration, closeDuration, id, file: file);
            t.Fades = false;
            t.Easing = Easing.QuartOut;
            t.IsFocusScope = true;
            return t;
        }

        private void MainMenu() {
            Transition stage = PushScreen(_screen == Screen.Main, 1900, 600);
            if (stage.IsVisible || _mainInk.Spill.IsWet) {
                InkPanel.Push(_mainInk, stage.IsOpen, _camera.Value).Spacing = 6f;
                if (MenuItem(stage, 0, "Set sail")) WipeTo(true);
                MenuItem(stage, 1, "Continue", isDisabled: true);
                if (MenuItem(stage, 2, "Voyages")) _screen = Screen.Voyages;
                if (MenuItem(stage, 3, "Settings")) _screen = Screen.Settings;
                if (MenuItem(stage, 4, "Credits")) _screen = Screen.Credits;
                if (MenuItem(stage, 5, "Leave") || stage.IsOpen && !_quitOpen && _ui.Bindings.Back.Pressed()) OpenQuit();
                InkPanel.Pop();
            }
            Transition.Pop();
        }
        private bool MenuItem(Transition stage, int index, string text, bool isDisabled = false) {
            GameButton b = GameButton.Put(text, new Vector2(420f, 62f), Looks.DrawMenuItem, id: index);
            b.IsDisabled = isDisabled;
            // Coming back to the menu lands on the item that left it.
            if (stage.JustOpened && index == _mainItem) _ui.GrabFocus(b);
            if (b.IsFocused) _mainItem = index;
            return b.Clicked;
        }

        private void Settings() {
            Transition stage = PushScreen(_screen == Screen.Settings, 1900, 600);
            if (stage.IsVisible || _settingsInk.Spill.IsWet) {
                InkPanel.Push(_settingsInk, stage.IsOpen, _camera.Value).Spacing = 12f;
                Canvas.Put(640f, 116f, c => Looks.DrawHeading(c, "Settings", Paint.Foam, stage.At(300, 1100), _time));

                string[] tabs = ["General", "Weather", "Audio", "Controls"];
                Horizontal.Push().Spacing = 14f;
                for (int i = 0; i < tabs.Length; i++) {
                    TabButton t = TabButton.Put(tabs[i], 29, id: i);
                    if (t.Clicked) _tab = i;
                    t.IsSelected = i == _tab;
                    // Turning the page with the shoulder buttons brings the focus along.
                    if (t.IsSelected && (stage.JustOpened || _tab != _oldTab && _selectedTab?.IsFocused == true)) _ui.GrabFocus(t);
                    if (t.IsSelected) _selectedTab = t;
                }
                _oldTab = _tab;
                Horizontal.Pop();
                Canvas.Put(680f, 44f, DrawTabLine);

                Pager pages = Pager.Put(ref _tab, tabs.Length, page => {
                    Vertical.Push();
                    switch (page) {
                        case 0: GeneralPage(); break;
                        case 1: WeatherPage(); break;
                        case 2: AudioPage(); break;
                        case 3: ControlsPage(); break;
                    }
                    Vertical.Pop();
                });
                pages.FadePages = true;
                pages.SwipeArea = SwipeArea.Window;

                if (BackItem(stage, Looks.DrawInkItem, false)) _screen = Screen.Main;
                InkPanel.Pop();
            }
            Transition.Pop();
        }
        private void GeneralPage() {
            OptionRow.Put("Language");
            Selector.Put(ref _language, ["English", "Français", "Español"]);
            OptionRow.Put("Distances");
            Selector.Put(ref _unit, _units);
            OptionRow.Put("Difficulty");
            Selector.Put(ref _difficulty, ["Calm waters", "Open sea", "Storm season"]);
            OptionRow.Put("Tutorials");
            Selector.Put(ref _tutorials, _offOn);
        }
        private void WeatherPage() {
            // The weather outside of the menu follows these.
            OptionRow.Put("Clouds");
            Volume(ref _clouds);
            OptionRow.Put("Wind");
            Volume(ref _wind);
            OptionRow.Put("Waves");
            Volume(ref _waves);
            OptionRow.Put("Gulls");
            Selector.Put(ref _gulls, _offOn);
        }
        private void AudioPage() {
            OptionRow.Put("Master");
            Volume(ref _master);
            OptionRow.Put("Music");
            Volume(ref _music);
            OptionRow.Put("Effects");
            Volume(ref _effects);
            OptionRow.Put("Subtitles");
            Selector.Put(ref _subtitles, _offOn);
        }
        private static void ControlsPage() {
            (string, string)[] keys = [("Move", "Arrows, d-pad, left stick"), ("Pick", "Space, Enter, A"), ("Next page", "Page down, right shoulder"), ("Go back", "Escape, B")];
            for (int i = 0; i < keys.Length; i++) {
                OptionRow.Put(keys[i].Item1, id: i);
                Label.Put(keys[i].Item2, 25, id: i);
            }
        }
        private static void Volume(ref float value, [CallerLineNumber] int id = 0) {
            Slider.Put(ref value, 0f, 1f, 0.05f, id: id).BarSize = new Vector2(300f, 44f);
        }
        private void DrawTabLine(Canvas c) {
            if (_selectedTab is not TabButton t) return;

            // The tabs have their place by now. The boat starts there the first time, then it sails.
            float x = t.X + t.Width / 2f - c.X;
            if (_boat.Target == 0f) _boat.Snap(x);
            _boat.Target = x;
            Looks.DrawTabLine(c, c.X + _boat.Value, x - _boat.Value, _time);
        }

        /// <summary>A sheet of paper slides over the chart. The place that has focus gets painted in.</summary>
        private void Voyages(float seconds) {
            Transition stage = PushScreen(_screen == Screen.Voyages, 1300, 420);
            if (stage.IsVisible) {
                float slide = stage.At(0, 750);
                Vector2 below = new(0f, _ui.Height + 60f);
                Dock.Put(0f, 0f, _ui.Width, _ui.Height).Fill = true;
                Appear.Put(slide, below, fades: false);
                Canvas.Put(0f, 0f, DrawSheet);
                Dock.Put(0f, 0f, _ui.Width, _ui.Height).Fill = true;
                Appear.Put(slide, below, fades: false);
                Vertical.Push().Align = CrossAlign.Center;
                Canvas.Put(10f, MathF.Max((_ui.Height - 1010f) / 2f, 0f), _ => { });
                Canvas.Put(640f, 120f, c => Looks.DrawHeading(c, "Voyages", Paint.Ink, stage.At(400, 900), _time));

                Horizontal.Push().Spacing = 20f;
                for (int i = 0; i < _voyages.Length; i++) {
                    int island = i;
                    Canvas.Put(560f, 560f, c => DrawPlace(c, island), id: i);
                }
                Horizontal.Pop();
                Horizontal.Push().Spacing = 20f;
                for (int i = 0; i < _voyages.Length; i++) {
                    var (name, story) = _voyages[i];
                    Color tint = Islands.Tints[i];
                    GameButton b = GameButton.Put(name, new Vector2(560f, 180f), c => Looks.DrawVoyage(c, story, tint), id: i);
                    if (stage.JustOpened && i == _voyage) _ui.GrabFocus(b);
                    if (b.IsFocused) _voyage = i;
                    // It waits for the sheet before it paints.
                    _washes[i].Update(seconds, stage.IsOpen && b.IsFocused && stage.At(450, 1) >= 1f);
                    if (b.Clicked) WipeTo(true);
                }
                Horizontal.Pop();

                if (BackItem(stage, Looks.DrawPaperItem, false)) _screen = Screen.Main;
                Vertical.Pop();
            }
            Transition.Pop();
        }
        private void DrawSheet(Canvas sheet) {
            ShapeBatch sb = GuiHelper.ShapeBatch;
            sb.FillRectangleBlurred(sheet.XY - new Vector2(60f, 16f), sheet.Size + new Vector2(120f), new Color(60, 40, 20, 150), 22f);
            _chart.DrawPaper(sb, sheet.Size, 480f);
            sb.FillRectangle(sheet.XY, new Vector2(sheet.Width, 2f), new Color(255, 252, 240));
        }
        private void DrawPlace(Canvas c, int island) {
            ShapeBatch sb = GuiHelper.ShapeBatch;
            Vector2 waterline = c.Center + new Vector2(0f, 130f);
            Islands.Draw(sb, island, waterline, false, _time);
            Spill wash = _washes[island];
            if (!wash.IsWet) return;
            sb.PushMask();
            wash.Draw(sb, c.Center, Color.White);
            sb.ApplyMask();
            Islands.Draw(sb, island, waterline, true, _time);
            sb.PopMask();
            wash.DrawRim(sb, c.Center, new Color(Color.Lerp(Islands.Tints[island], Paint.Ink, 0.45f), 0.5f));
        }

        private void Credits() {
            Transition stage = PushScreen(_screen == Screen.Credits, 1900, 600);
            if (stage.IsVisible || _creditsInk.Spill.IsWet) {
                InkPanel.Push(_creditsInk, stage.IsOpen, _camera.Value).Spacing = 6f;
                Canvas.Put(640f, 120f, c => Looks.DrawHeading(c, "Credits", Paint.Foam, stage.At(300, 1100), _time));
                (string, string)[] credits = [("Menus", "Apos.Gui"), ("Drawings", "Apos.Shapes"), ("Animations", "Apos.Tweens"), ("Input", "Apos.Input"), ("Typeface", "Cormorant Garamond")];
                for (int i = 0; i < credits.Length; i++) {
                    float t = stage.At(550 + i * 110, 600);
                    Appear.Put(t, new Vector2(0f, 16f), id: i);
                    Vertical.Push(id: i).Align = CrossAlign.Center;
                    Canvas.Put(400f, 28f, DrawCredit(Looks.Italic, credits[i].Item1, 25f, Paint.Coral));
                    Canvas.Put(400f, 44f, DrawCredit(GuiHelper.Font, credits[i].Item2, 34f, Paint.Foam));
                    Vertical.Pop();
                }
                Canvas.Put(10f, 10f, _ => { });
                if (BackItem(stage, Looks.DrawInkItem, true)) _screen = Screen.Main;
                InkPanel.Pop();
            }
            Transition.Pop();

            static Action<Canvas> DrawCredit(ShapeFont font, string text, float size, Color color) => c => GuiHelper.ShapeBatch.DrawCentered(font, text, c.Center, size, 1f, color);
        }

        private bool BackItem(Transition stage, Action<GameButton> look, bool grabsFocus) {
            GameButton b = GameButton.Put("Back", new Vector2(220f, 50f), look);
            if (stage.JustOpened && grabsFocus) _ui.GrabFocus(b);
            return b.Clicked || stage.IsOpen && !_quitOpen && _ui.Bindings.Back.Pressed();
        }

        private void OpenQuit() {
            _quitOpen = true;
            _quitJustOpened = true;
            _quitIn = new(0f, 900, Easing.Linear, GuiHelper.Clock) { Target = 1f };
        }
        private void QuitPopup() {
            if (!_quitOpen) return;

            // A normal popup from Apos.Gui with a look of its own. It already keeps the focus and the mouse inside.
            Popup p = Popup.Push(ref _quitOpen, modal: true);
            p.ClipChildren = false;
            p.Align = CrossAlign.Center;
            p.Look = _ => DrawQuitInk();
            Appear.Put(Paint.Part(_quitIn!.Value, 0.25f, 0.6f), Vector2.Zero);
            Vertical.Push().Align = CrossAlign.Center;
            Canvas.Put(560f, 110f, c => Looks.DrawHeading(c, "Put the pen down?", Paint.Foam, Easing.QuartOut(_quitIn.Value), _time));
            Horizontal.Push().Spacing = 20f;
            if (GameButton.Put("Leave", new Vector2(200f, 60f), Looks.DrawInkItem).Clicked) Exit();
            GameButton stay = GameButton.Put("Stay", new Vector2(200f, 60f), Looks.DrawInkItem);
            if (stay.Clicked) _quitOpen = false;
            Horizontal.Pop();
            Vertical.Pop();
            Popup.Pop();

            if (_quitJustOpened) {
                _ui.GrabFocus(stay);
                _quitJustOpened = false;
            }
        }

        private void DrawQuitInk() {
            _quitSpill.Draw(GuiHelper.ShapeBatch, _ui.Size / 2f, QuitColor);
            _quitSpill.DrawRim(GuiHelper.ShapeBatch, _ui.Size / 2f, Color.Lerp(QuitColor, Color.Black, 0.5f));
        }

        private int _mainItem;

        private int _tab;
        private int _oldTab;
        private TabButton? _selectedTab;
        private EasedValue<float> _boat = null!;
        private readonly string[] _offOn = ["Off", "On"];
        private readonly string[] _units = ["Nautical miles", "Kilometers"];
        private int _language;
        private int _unit;
        private int _difficulty = 1;
        private int _tutorials = 1;
        private int _gulls = 1;
        private int _subtitles;
        private float _clouds = 0.5f;
        private float _wind = 0.45f;
        private float _waves = 0.5f;
        private float _master = 0.8f;
        private float _music = 0.65f;
        private float _effects = 0.75f;

        private readonly InkSpot _mainInk = new(new Spill(new(500f, 410f), new(385f, -335f), 3), new(0.69f, 0.52f), 0f, new Color(30, 44, 92), Depths.Life.Whale, 2.35f);
        private readonly InkSpot _settingsInk = new(new Spill(new(620f, 500f), new(-400f, 385f), 8), new(0.35f, 0.52f), 1700f, new Color(16, 74, 82), Depths.Life.Fish, -0.75f);
        private readonly InkSpot _creditsInk = new(new Spill(new(520f, 480f), new(400f, -360f), 14), new(0.66f, 0.52f), -1700f, new Color(122, 34, 54), Depths.Life.Jellies, 2.35f);

        private readonly (string Name, string Story)[] _voyages = [
            ("The Kettle", "It has smoked for as long as anyone remembers.\nThe goats don't seem to mind."),
            ("Wherever Bess Is", "A good map says where a town is.\nThis one swims."),
            ("Orchard Reef", "One tree, every kind of fruit.\nBring a ladder."),
        ];
        private int _voyage;
        private readonly Spill[] _washes = [
            new(new(236f, 214f), new(-20f, -90f), 21, drops: 8) { PourDuration = 1.3f, DrainDuration = 0.45f },
            new(new(236f, 214f), new(-90f, 40f), 25, drops: 8) { PourDuration = 1.3f, DrainDuration = 0.45f },
            new(new(236f, 214f), new(30f, -60f), 29, drops: 8) { PourDuration = 1.3f, DrainDuration = 0.45f },
        ];

        private bool _quitOpen;
        private bool _quitJustOpened;
        private EasedValue<float>? _quitIn;
        private readonly Spill _quitSpill = new(new(450f, 250f), new(0f, -30f), 44, drops: 9) { PourDuration = 1.2f, DrainDuration = 0.4f };
    }
}
