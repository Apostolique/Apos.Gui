using System;
using Apos.Gui;
using Apos.Shapes;
using Apos.Tweens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace GameProject {
    /// <summary>
    /// A game's menus, from the title screen to a window in the game. MainMenus.cs has the ones made of ink, ShipMenus.cs has the ones
    /// that slide in piece by piece.
    /// </summary>
    public partial class GameRoot : Game {
        public GameRoot() {
            _graphics = new GraphicsDeviceManager(this) {
                GraphicsProfile = GraphicsProfile.HiDef,
                PreferredBackBufferWidth = 1600,
                PreferredBackBufferHeight = 900,
            };
            IsMouseVisible = true;
            Content.RootDirectory = "Content";
        }

        protected override void Initialize() {
            Window.AllowUserResizing = true;
            Window.Title = "Landfall";
            base.Initialize();
        }

        protected override void LoadContent() {
            using var font = TitleContainer.OpenStream($"{Content.RootDirectory}/cormorant-garamond-semibold.ttf");
            using var italic = TitleContainer.OpenStream($"{Content.RootDirectory}/cormorant-garamond-semibold-italic.ttf");
            GuiHelper.Setup(this, new ShapeFont(font));
            Looks.Italic = new ShapeFont(italic);
            // The menus use a bit of everything. This way no screen stutters the first time it opens.
            GuiHelper.ShapeBatch.Warmup(ShapeFeatures.All);
            Looks.SetTheme();
            Spill.Load(GraphicsDevice, [_mainInk.Spill, _settingsInk.Spill, _creditsInk.Spill, _wipe, _quitSpill, .. _washes]);
            _chart = new Chart(GraphicsDevice);
            _ui = new IMGUI();

            _camera = new(0f, 1700, Easing.QuartOut, GuiHelper.Clock) { Smooth = true };
            _seaBlur = new(0f, (from, to) => to > from ? 420 : 240, Easing.QuadOut, GuiHelper.Clock);
            _boat = new(0f, 700, Easing.QuadInOut, GuiHelper.Clock);
            _pageIn = new(1f, 420, Easing.Linear, GuiHelper.Clock);
        }

        protected override void Update(GameTime gameTime) {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            GuiHelper.UpdateSetup(gameTime);

            // The menus are made for a 1080p screen.
            _ui.Scale = MathF.Min(GraphicsDevice.Viewport.Width / 1920f, GraphicsDevice.Viewport.Height / 1080f);
            _ui.UpdateStart(gameTime);
            if (_isAtSea) {
                ShipHud();
                Logbook();
            } else {
                MainMenu();
                Settings();
                Voyages(seconds);
                Credits();
            }
            QuitPopup();
            _ui.UpdateEnd(gameTime);

            _quitSpill.Update(seconds, _quitOpen);
            UpdateWipe(seconds);
            _camera.Target = _screen switch {
                Screen.Settings => _settingsInk.Camera,
                Screen.Credits => _creditsInk.Camera,
                _ => _mainInk.Camera,
            };
            _seaBlur.Target = _screen == Screen.Logbook ? 1f : 0f;
            _chart.Waves = _waves;
            _chart.Update(seconds);
            _sea.Waves = _waves;
            _sea.Wind = _wind;
            _sea.Update(seconds);
            _sky.Clouds = _clouds;
            _sky.Wind = _wind;
            _sky.HasGulls = _gulls == 1;
            _sky.Update(seconds);
            _time += seconds;

            GuiHelper.UpdateCleanup();
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime) {
            GraphicsDevice.Clear(Color.Black);

            ShapeBatch sb = GuiHelper.ShapeBatch;
            Vector2 size = new(GraphicsDevice.Viewport.Width / _ui.Scale, GraphicsDevice.Viewport.Height / _ui.Scale);
            sb.Begin(_ui.Matrix);
            if (_isAtSea) {
                _sea.Draw(sb, size, 1.1f + 0.06f * _seaBlur.Value, 8f * _seaBlur.Value);
                _sky.DrawClouds(sb, size, 0f);
            } else {
                float camera = _camera.Value;
                _chart.Draw(sb, size, camera);
                DrawTitle(sb, size, camera);
                foreach (InkSpot spot in (ReadOnlySpan<InkSpot>)[_mainInk, _settingsInk, _creditsInk]) {
                    Bottle.Draw(sb, spot.CenterOn(size, camera) + spot.Spill.Source, spot.BottleAngle, spot.Color);
                }
                _sky.DrawClouds(sb, size, camera);
            }
            _sky.DrawGulls(sb, size);
            if (_seaBlur.Value > 0f) sb.FillRectangle(Vector2.Zero, size, new Color(16, 44, 56, (int)(110f * _seaBlur.Value)));
            sb.End();

            _ui.Draw(gameTime);

            sb.Begin(_ui.Matrix);
            // The popup is gone right away, but its ink takes time to dry.
            if (!_quitOpen) DrawQuitInk();
            DrawWipe(sb, size);
            sb.End();

            base.Draw(gameTime);
        }
        private static void DrawTitle(ShapeBatch sb, Vector2 size, float camera) {
            Vector2 at = size / 2f + new Vector2(-470f - camera, -215f);
            sb.DrawCentered(GuiHelper.Font, "Landfall", at, 212f, 0f, Paint.Ink);
            sb.DrawCentered(Looks.Italic, "or, how to draw the edge of the world", at + new Vector2(8f, 104f), 38f, 0f, Paint.Red);
        }

        /// <summary>Spills ink all over the screen, swaps what's behind it, then lets it dry.</summary>
        private void WipeTo(bool isAtSea) {
            _screen = Screen.None;
            _goesToSea = isAtSea;
            _wipe.Clear();
        }
        private void UpdateWipe(float seconds) {
            _wipe.Update(seconds, _goesToSea != null);
            if (_goesToSea is not bool isAtSea || !_wipe.IsFull) return;

            _isAtSea = isAtSea;
            _screen = isAtSea ? Screen.Ship : Screen.Main;
            _goesToSea = null;
            foreach (Spill s in (ReadOnlySpan<Spill>)[_mainInk.Spill, .. _washes]) s.Clear();
        }
        private void DrawWipe(ShapeBatch sb, Vector2 size) {
            if (!_wipe.IsWet) return;

            Vector2 scale = size * 0.92f / _wipe.Radius;
            _wipe.Draw(sb, size / 2f, _mainInk.Color, scale);
            _wipe.DrawRim(sb, size / 2f, _mainInk.Dark, scale);
        }

        private enum Screen {
            /// <summary>Nothing is open while the ink covers the screen.</summary>
            None,
            Main,
            Settings,
            Voyages,
            Credits,
            Ship,
            Logbook,
        }

        private readonly GraphicsDeviceManager _graphics;
        private IMGUI _ui = null!;
        private Screen _screen = Screen.Main;
        private float _time;

        private Chart _chart = null!;
        private readonly Sea _sea = new();
        private readonly Sky _sky = new();
        private EasedValue<float> _camera = null!;
        private EasedValue<float> _seaBlur = null!;

        private static readonly Color QuitColor = new(38, 32, 46);
        private readonly Spill _wipe = new(new(1080f, 640f), new(-560f, -260f), 99, drops: 24, cell: 4f) { PourDuration = 1.25f, DrainDuration = 0.95f };
        private bool? _goesToSea;
        private bool _isAtSea;
    }
}
