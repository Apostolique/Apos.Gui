using System;
using System.Linq;
using Apos.Gui;
using Apos.Shapes;
using Apos.Tweens;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace GameProject {
    public partial class GameRoot {
        private void ShipHud() {
            Transition stage = PushScreen(_screen == Screen.Ship, 700, 220);
            if (stage.IsVisible) {
                float middle = _ui.Width / 2f;

                Dock.Put(middle - 500f, 0f, middle + 500f, 130f);
                Appear.Put(stage.At(0, 500), new Vector2(0f, -40f));
                Canvas.Put(1000f, 130f, DrawGauges);

                Dock.Put(middle - 260f, _ui.Height - 150f, middle + 260f, _ui.Height);
                Appear.Put(stage.At(150, 500), new Vector2(0f, 60f));
                Horizontal.Push().Align = CrossAlign.Center;
                GameButton logbook = GameButton.Put("Logbook", new Vector2(110f, 110f), b => Looks.DrawRound(b, Icons.Book));
                if (stage.JustOpened) _ui.GrabFocus(logbook);
                if (logbook.Clicked) _screen = Screen.Logbook;
                Canvas.Put(300f, 110f, DrawMood);
                GameButton leave = GameButton.Put("Main menu", new Vector2(110f, 110f), b => Looks.DrawRound(b, Icons.Anchor));
                if (leave.Clicked) WipeTo(false);
                Horizontal.Pop();

                if (stage.IsOpen && !_quitOpen && _ui.Bindings.Back.Pressed()) WipeTo(false);
            }
            Transition.Pop();
        }

        /// <summary>
        /// The window with everything in it. Each part has its own spot on the timeline of the transition: the page, then the rows one by one,
        /// then the bookmarks and the title that come out from behind the page. Closing plays all of it backward, faster.
        /// </summary>
        private void Logbook() {
            Transition stage = PushScreen(_screen == Screen.Logbook, 1000, 300);
            if (stage.IsVisible) {
                Vector2 size = new(1400f, 800f);
                Vector2 at = _ui.Size / 2f - size / 2f + new Vector2(20f, 36f);

                for (int i = 0; i < _pages.Length; i++) {
                    // The dock ends where the page starts, so the bookmark slides out from behind it.
                    float y = at.Y + 130f + i * 82f;
                    Dock.Put(at.X - 96f, y, at.X, y + 68f, id: i).Fill = true;
                    Appear.Put(stage.At(300 + i * 70, 260), new Vector2(96f, 0f), fades: false, id: i);
                    GameButton b = GameButton.Put(_pages[i].Name, new Vector2(80f, 68f), DrawBookmark(_pages[i].Tint, _pages[i].Icon), id: i);
                    b.IsSelected = i == _page;
                    if (b.Clicked) OpenPage(i);
                }

                Dock.Put(at.X + 200f, at.Y - 110f, at.X + size.X - 200f, at.Y).Fill = true;
                Appear.Put(stage.At(340, 340), new Vector2(0f, 90f), fades: false);
                Canvas.Put(0f, 0f, c => Looks.DrawBanner(c, "Logbook", stage.At(420, 420)));

                Dock.Put(at.X + size.X - 200f, at.Y - 70f, at.X + size.X, at.Y);
                Appear.Put(stage.At(480, 300), new Vector2(0f, 70f), fades: false);
                if (GameButton.Put("Close", new Vector2(150f, 46f), Looks.DrawTag).Clicked) _screen = Screen.Ship;

                Dock.Put(at.X - 130f, at.Y - 130f, at.X + size.X + 130f, at.Y + size.Y + 20f).Fill = true;
                Appear.Put(stage.At(0, 300), new Vector2(0f, -34f));
                Block.Put(size.X + 260f, size.Y + 150f);
                Canvas.Put(size.X, size.Y + 110f, c => {
                    c.Bounds = new(at + new Vector2(0f, c.Y - (at.Y - 130f + 20f)), size);
                    Looks.DrawPage(c, stage.At(380, 520));
                });

                (string name, _, _, Station[] posts) = _pages[_page];
                float page = _pageIn.Value;
                Dock.Put(at.X + 50f, at.Y + 34f, at.X + 960f, at.Y + 138f);
                Appear.Put(stage.At(160, 280), new Vector2(0f, -14f));
                Canvas.Put(890f, 104f, c => DrawTableHeader(c, name));
                Dock.Put(at.X + 50f, at.Y + 138f, at.X + 960f, at.Y + size.Y - 62f);
                Appear.Put(stage.At(200, 300), Vector2.Zero);
                Vertical.Push();
                for (int i = 0; i < posts.Length; i++) {
                    // Opening the logbook and changing the page both bring the rows in one by one.
                    float t = stage.At(240 + i * 45, 260) * Easing.QuadOut(Paint.Part(page, i * 0.06f, i * 0.06f + 0.4f));
                    _ui.PushId(_page * 100 + i);
                    Appear.Put(t, new Vector2(0f, 12f));
                    CrewRow row = CrewRow.Put(posts[i], stage.Progress > 0.5f && t > 0.6f);
                    // The row that had focus is gone after a page change, so the first one gets it.
                    if (i == 0 && (stage.JustOpened || stage.IsOpen && _ui.Focused == null)) _ui.GrabFocus(row);
                    _ui.PopId();
                }
                Vertical.Pop();

                Dock.Put(at.X + 1010f, at.Y + 34f, at.X + size.X - 50f, at.Y + size.Y - 40f);
                Appear.Put(stage.At(260, 320), new Vector2(18f, 0f));
                Canvas.Put(340f, 700f, DrawSummary);

                if (stage.IsOpen && _ui.Bindings.Back.Pressed()) _screen = Screen.Ship;
                if (stage.IsOpen && _ui.Bindings.NextPage.Pressed()) OpenPage((_page + 1) % _pages.Length);
                if (stage.IsOpen && _ui.Bindings.PrevPage.Pressed()) OpenPage((_page + _pages.Length - 1) % _pages.Length);
            }
            Transition.Pop();
        }
        private void OpenPage(int page) {
            if (page == _page) return;
            _page = page;
            _pageIn.Snap(0f);
            _pageIn.Target = 1f;
        }

        private static Action<GameButton> DrawBookmark(Color tint, Action<Vector2, Color> icon) => b => Looks.DrawBookmark(b, tint, icon);

        private static void DrawTableHeader(Canvas c, string name) {
            Looks.DrawSectionTitle(new RectangleF(c.X + 220f, c.Y, 450f, 62f), name);
            ShapeBatch sb = GuiHelper.ShapeBatch;
            float y = c.Bottom - 20f;
            (string, float)[] columns = [("Post", 44f), ("Crew", 400f), ("Hull", 560f), ("How it's going", 735f)];
            foreach (var (text, x) in columns) sb.DrawCentered(Looks.Italic, text, new Vector2(c.X + x, y), 25f, 0f, Paint.Sepia);
            sb.FillLine(new Vector2(c.X, c.Bottom - 2f), new Vector2(c.Right, c.Bottom - 2f), 1.1f, Paint.Ink);
        }
        private void DrawSummary(Canvas c) {
            ShapeBatch sb = GuiHelper.ShapeBatch;
            Looks.DrawSectionTitle(new RectangleF(c.X, c.Y, c.Width, 62f), "Today");
            sb.FillLine(new Vector2(c.X - 30f, c.Y + 6f), new Vector2(c.X - 30f, c.Bottom - 16f), 0.8f, new Color(Paint.Ink, 0.6f), dash: new DashStyle(12f, 7f));

            Station[] all = [.. _pages.SelectMany(p => p.Posts)];
            int working = all.Sum(p => p.Crew);
            int leaks = all.Count(p => p.IsLeaking);
            (string, string, Color, Action<Vector2, Color>)[] lines = [
                ($"{working}", "on duty", Paint.Teal, Icons.Person),
                ($"{Sailors - working}", "asleep in a hammock", Paint.Ochre, Icons.Hammock),
                ($"{leaks}", "leaks", Paint.Red, Icons.Drop),
            ];
            float y = c.Y + 130f;
            foreach (var (count, text, color, icon) in lines) {
                Vector2 at = new(c.X + 38f, y);
                sb.FillEllipseBlurred(at, 27f, 25f, new Color(color, 0.9f), 5f);
                icon(at, Color.White);
                sb.DrawSpaced(GuiHelper.Font, count, new Vector2(c.X + 88f, y - 46f), 52f, 0f, Paint.Ink);
                sb.DrawSpaced(Looks.Italic, text, new Vector2(c.X + 88f, y + 12f), 26f, 0f, Paint.Ink);
                sb.FadedLine(new Vector2(c.Center.X, y + 62f), 150f, 0.7f, Paint.Sepia, 0.7f);
                y += 134f;
            }
            float speed = Speed;
            sb.DrawCentered(Looks.Italic, "Will we see land tomorrow?", new Vector2(c.Center.X, y + 8f), 27f, 0f, Paint.Sepia);
            sb.DrawCentered(GuiHelper.Font, speed > 0.66f ? "Before breakfast" : speed > 0.4f ? "If the wind holds" : "Not like this", new Vector2(c.Center.X, y + 48f), 36f, 0.5f, speed > 0.4f ? Paint.Ink : Paint.Red);
        }

        private void DrawGauges(Canvas c) {
            ShapeBatch sb = GuiHelper.ShapeBatch;
            Vector2 center = new(c.Center.X, c.Y + 46f);
            // A strip of paper with a compass on it.
            Vector2 strip = new(c.X + 20f, c.Y - 20f);
            sb.FillRectangleBlurred(strip + new Vector2(4f, 10f), new Vector2(c.Width - 40f, 72f), new Color(16, 44, 56, 130), 12f);
            sb.DrawRectangle(strip, new Vector2(c.Width - 40f, 72f), new Gradient(center, new Color(248, 238, 216), center + new Vector2(480f, 0f), new Color(230, 212, 178), Gradient.Shape.Bilinear), Paint.Ink, 1.6f, 5f);
            sb.FillCircle(center, 88f, new Color(16, 44, 56, 90));
            sb.DrawCircle(center, 84f, new Gradient(center, new Color(252, 244, 226), center + new Vector2(84f, 0f), new Color(232, 214, 180), Gradient.Shape.Radial), Paint.Ink, 3f);
            sb.BorderCircle(center, 76f, Paint.Ink, 7f, dash: new DashStyle(1.6f, 8.35f));
            (string, Vector2)[] points = [("N", new(0f, -54f)), ("E", new(56f, 0f)), ("S", new(0f, 54f)), ("W", new(-56f, 0f))];
            foreach (var (text, at) in points) sb.DrawCentered(GuiHelper.Font, text, center + at, 25f, 0f, text == "N" ? Paint.Red : Paint.Ink);
            // It never points quite where it should.
            float angle = 1.25f + 0.07f * MathF.Sin(_time * 1.3f) + 0.05f * MathF.Sin(_time * 3.1f);
            Vector2 way = Vector2.Rotate(new Vector2(0f, -44f), angle), side = Vector2.Rotate(new Vector2(8f, 0f), angle);
            sb.DrawTriangle(center + way, center + side, center - side, Paint.Red, Paint.Ink, 1.2f);
            sb.DrawTriangle(center - way, center + side, center - side, Paint.Paper, Paint.Ink, 1.2f);
            sb.FillCircle(center, 4f, Paint.Ink);

            (Action<Vector2, Color>, string)[] goods = [(Icons.Drop, "38"), (Icons.Bowl, "61"), (Icons.Barrel, "14")];
            for (int i = 0; i < goods.Length; i++) {
                Vector2 at = new(c.X + 74f + i * 108f, c.Y + 22f);
                goods[i].Item1(at, Paint.Ink);
                sb.DrawSpaced(GuiHelper.Font, goods[i].Item2, at + new Vector2(25f, -18f), 30f, 0f, Paint.Ink);
            }
            sb.DrawSpaced(GuiHelper.Font, "Day 22", new Vector2(center.X + 124f, c.Y + 5f), 28f, 0f, Paint.Ink);
            sb.DrawSpaced(Looks.Italic, _unit == 0 ? "310 miles to Marrow Head" : "574 km to Marrow Head", new Vector2(center.X + 214f, c.Y + 6f), 26f, 0f, Paint.Red);
        }
        private void DrawMood(Canvas c) {
            DrawBar(new Vector2(c.X + 10f, c.Y + 26f), c.Width - 20f, "Speed", Speed, Paint.Teal);
            DrawBar(new Vector2(c.X + 10f, c.Y + 62f), c.Width - 20f, "Grumbling", 0.7f - 0.5f * Speed, Paint.Ochre);

            static void DrawBar(Vector2 xy, float width, string text, float value, Color color) {
                ShapeBatch sb = GuiHelper.ShapeBatch;
                sb.DrawRectangle(xy, new Vector2(width, 30f), Paint.Paper, Paint.Ink, 1.6f, 4f);
                sb.Brush(xy + new Vector2(12f, 15f), xy + new Vector2(width - 6f, 15f), 11f, new Color(color, 0.6f), value);
                sb.DrawCentered(Looks.Italic, text, xy + new Vector2(width / 2f, 15f), 24f, 0f, Paint.Ink);
            }
        }

        private float Speed => _pages[0].Posts.Average(p => p.Efficiency);

        private const int Sailors = 176;
        private int _page;
        private EasedValue<float> _pageIn = null!;
        private readonly (string Name, Color Tint, Action<Vector2, Color> Icon, Station[] Posts)[] _pages = [
            ("On deck", new(188, 62, 46), Icons.Sail, [
                new("The wheel", 2, 2, false), new("Main sail", 8, 10, false), new("Fore sail", 5, 8, false), new("Mizzen sail", 0, 6, false),
                new("Crow's nest", 1, 1, false), new("Port rail", 7, 12, true), new("Starboard rail", 4, 12, true), new("Anchor", 3, 4, false),
                new("Bowsprit", 2, 2, false), new("Longboat", 2, 6, false), new("Swabbing", 1, 5, true), new("Ship's cat", 1, 1, false),
            ]),
            ("In the hold", new(66, 104, 128), Icons.Barrel, [
                new("Pumps", 10, 10, false), new("Bilge", 6, 10, true), new("Water barrels", 9, 10, true), new("Rope locker", 2, 5, false),
                new("Rats", 4, 5, false),
            ]),
            ("Galley", new(204, 146, 62), Icons.Bowl, [
                new("Stove", 5, 5, false), new("Fishing lines", 10, 15, false), new("Peeling", 15, 15, false), new("Chickens", 8, 10, false),
                new("Ship's biscuit", 2, 5, false), new("Rum", 1, 5, true),
            ]),
            ("Repairs", new(92, 124, 78), Icons.Hammer, [
                new("Carpenter", 5, 5, false), new("Hull patches", 5, 5, true), new("Sail mending", 3, 5, false), new("Tar", 0, 5, true),
            ]),
        ];
    }
}
