using System;
using System.Runtime.CompilerServices;
using Apos.Gui;
using Apos.Shapes;
using Apos.Tweens;
using Microsoft.Xna.Framework;

namespace GameProject {
    public class Station(string name, int crew, int spots, bool isLeaking) {
        public string Name { get; } = name;
        public int Crew { get; set; } = crew;
        public int Spots { get; } = spots;
        public bool IsLeaking { get; } = isLeaking;
        public float Efficiency => Crew / (float)Spots * (IsLeaking ? 0.6f : 1f);
    }

    /// <summary>A line of the logbook. Left and right send crew there and back, and so do its two buttons.</summary>
    public class CrewRow : Component {
        public CrewRow(long id, Station post) : base(id) {
            Post = post;
            _glow = new(0f, 180, Easing.QuadOut, GuiHelper.Clock);
            _bar = new(0f, 500, Easing.QuartOut, GuiHelper.Clock);
        }

        public Station Post { get; set; }
        /// <summary>Set it from outside the row, that way the bars fill up when the row shows up.</summary>
        public bool ShowsBar { get; set; }
        public Interaction Interaction { get; } = new();
        public override bool IsFocusable { get; set; } = true;

        public override void UpdateInput(GameTime gameTime) {
            Interaction.UpdateInput(this);
            GameButton.FollowMouse(this, Interaction);

            if (Interaction.Clicked) {
                float x = Interaction.Position.X - X;
                if (MathF.Abs(x - Less) < 24f) Send(-1);
                else if (MathF.Abs(x - More) < 24f) Send(1);
            }
            if (IsFocused) {
                if (Root.Bindings.MoveLeft.Pressed()) Send(-1);
                if (Root.Bindings.MoveRight.Pressed()) Send(1);
            }
        }
        public override void Update(GameTime gameTime) {
            _glow.Target = IsFocused ? 1f : 0f;
            _bar.Target = ShowsBar ? Post.Efficiency : 0f;
        }
        public override void UpdatePrefSize(GameTime gameTime) {
            PrefSize = new Vector2(890f, 58f);
        }

        public override void Draw(GameTime gameTime) {
            ShapeBatch sb = GuiHelper.ShapeBatch;
            float glow = _glow.Value;
            float y = Y + Height / 2f;
            sb.Brush(new Vector2(X + 16f, y + 1f), new Vector2(Right - 26f, y), 24f, new Color(Paint.Ochre, 0.5f), glow);
            sb.FillLine(new Vector2(X, Bottom - 1f), new Vector2(Right, Bottom - 1f), 0.6f, new Color(Paint.Sepia, 0.55f));
            sb.DrawSpaced(GuiHelper.Font, Post.Name, new Vector2(X + 22f, y - GuiHelper.Font.LineHeight * 14f), 28f, 0.3f, Paint.Ink);

            DrawSign(sb, new Vector2(X + Less, y), Post.Crew > 0, false, glow);
            DrawSign(sb, new Vector2(X + More, y), Post.Crew < Post.Spots, true, glow);
            sb.DrawCentered(GuiHelper.Font, $"{Post.Crew} / {Post.Spots}", new Vector2(X + (Less + More) / 2f, y), 28f, 0f, Post.Crew == 0 ? Paint.Red : Paint.Ink);

            Vector2 status = new(X + 560f, y);
            if (Post.IsLeaking) Icons.Drop(status, Paint.Red);
            else sb.FillPath([status + new Vector2(-8f, 0f), status + new Vector2(-2f, 7f), status + new Vector2(10f, -8f)], [1.4f, 2.6f, 1f], new Color(84, 122, 70));

            // The bar is painted in by hand, so it doesn't fill its box all the way.
            float bar = _bar.Value;
            Vector2 at = new(X + 640f, y - 9f);
            sb.DrawRectangle(at, new Vector2(160f, 18f), new Color(255, 250, 236, 150), Paint.Ink, 1.3f, 2f);
            if (bar > 0.03f) sb.Brush(at + new Vector2(8f, 9f), at + new Vector2(154f, 9f), 6.5f, Post.IsLeaking ? new Color(206, 104, 78) : Paint.Teal, bar);
            sb.DrawSpaced(Looks.Italic, $"{MathF.Round(bar * 100f)}", new Vector2(X + 814f, y - GuiHelper.Font.LineHeight * 13f), 26f, 0f, Paint.Ink);
        }

        private static void DrawSign(ShapeBatch sb, Vector2 at, bool isEnabled, bool isPlus, float glow) {
            Color c = new(Color.Lerp(Paint.Ink, Paint.Red, glow), isEnabled ? 1f : 0.25f);
            sb.BorderCircle(at, 14f, c, 1.6f);
            sb.FillLine(at - new Vector2(5.5f, 0f), at + new Vector2(5.5f, 0f), 1.2f, c);
            if (isPlus) sb.FillLine(at - new Vector2(0f, 5.5f), at + new Vector2(0f, 5.5f), 1.2f, c);
        }

        private void Send(int count) {
            Post.Crew = Math.Clamp(Post.Crew + count, 0, Post.Spots);
        }

        private const float Less = 340f;
        private const float More = 460f;
        private readonly EasedValue<float> _glow;
        private readonly EasedValue<float> _bar;

        public static CrewRow Put(Station post, bool showsBar, [CallerLineNumber] int id = 0, bool isAbsoluteId = false, [CallerFilePath] string file = "") {
            CrewRow r = IMGUI.Put(id, isAbsoluteId, file, id => new CrewRow(id, post));
            r.Post = post;
            r.ShowsBar = showsBar;
            return r;
        }
    }
}
