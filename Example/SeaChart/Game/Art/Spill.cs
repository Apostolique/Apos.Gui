using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Apos.Shapes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;

namespace GameProject {
    /// <summary>
    /// Ink that's spilled on paper. It runs along the fibers, goes around the spots that don't soak it up and joins the drops around it.
    /// When it loads, it works out once at what time the ink reaches each pixel. To animate it, each pixel only has to compare that time with the current one.
    /// </summary>
    public class Spill {
        /// <param name="radius">About how far the ink goes from its center, in UI units.</param>
        /// <param name="source">Where the ink comes from, relative to the center.</param>
        /// <param name="drops">How many drops land around the source.</param>
        /// <param name="cell">The size of a pixel in UI units.</param>
        public Spill(Vector2 radius, Vector2 source, int seed, int drops = 14, float cell = 2.5f) {
            _radius = radius;
            _source = source;
            _seed = seed;
            _drops = drops;
            _cell = cell;
            _width = (int)(radius.X * 2.7f / cell);
            _height = (int)(radius.Y * 2.7f / cell);
        }

        public Vector2 Radius => _radius;
        public Vector2 Source => _source;
        /// <summary>In seconds.</summary>
        public float PourDuration { get; set; } = 1.9f;
        /// <summary>In seconds.</summary>
        public float DrainDuration { get; set; } = 0.55f;
        /// <summary>True while there's ink on the paper.</summary>
        public bool IsWet => _poured > 0f;
        public bool IsFull => _poured >= 1f && _drained <= 0f;

        /// <summary>Soaks the paper. It's slow, so it does all of them at the same time.</summary>
        public static void Load(GraphicsDevice graphicsDevice, params Spill[] spills) {
            Parallel.ForEach(spills, s => s.Soak());
            foreach (Spill s in spills) {
                s._body = new Texture2D(graphicsDevice, s._width, s._height);
                s._rim = new Texture2D(graphicsDevice, s._width, s._height);
            }
        }

        /// <summary>
        /// Pours the ink while it's open. After that the paper drinks it, starting from where it was poured.
        /// Call it from Update since it writes to a texture.
        /// </summary>
        public void Update(float seconds, bool isOpen) {
            if (isOpen) {
                _poured = MathF.Min(_poured + seconds / PourDuration, 1f);
                _drained = MathF.Max(_drained - seconds / 0.2f, 0f);
            } else if (_poured > 0f) {
                _drained += seconds / DrainDuration;
                if (_drained >= 1f) {
                    _poured = 0f;
                    _drained = 0f;
                }
            }
            if (_poured > 0f && (_poured != _shownPoured || _drained != _shownDrained)) {
                _shownPoured = _poured;
                _shownDrained = _drained;
                Paint();
            }
        }
        public void Clear() {
            _poured = 0f;
            _drained = 0f;
        }

        /// <summary>The shape of the ink. It works as a mask.</summary>
        public void Draw(ShapeBatch sb, Vector2 center, Color c, Vector2? scale = null) => Draw(sb, _body, center, c, scale);
        /// <summary>The pigment that gathers at the edge, and the water that runs ahead of it. Draw it over the ink.</summary>
        public void DrawRim(ShapeBatch sb, Vector2 center, Color c, Vector2? scale = null) => Draw(sb, _rim, center, c, scale);

        private void Draw(ShapeBatch sb, Texture2D texture, Vector2 center, Color c, Vector2? scale) {
            if (!IsWet) return;
            Vector2 size = new Vector2(_width, _height) * _cell * (scale ?? Vector2.One);
            sb.Draw(texture, Matrix3x2.CreateScale(size.X, size.Y) * Matrix3x2.CreateTranslation(center - size / 2f), mask: Color.FromNonPremultiplied(c.ToVector4()));
        }

        private void Paint() {
            // The same amount of ink comes out every second at first, then it runs dry.
            float front = TimeOf(1f - MathF.Pow(1f - _poured, 1.9f));
            float back = _drained > 0f ? TimeOf(_drained * _drained) : float.MinValue;
            Parallel.For(0, _height, y => {
                for (int i = y * _width; i < (y + 1) * _width; i++) {
                    // How many pixels the front is past this one.
                    float past = front - _arrival[i];
                    past *= past > 0f ? _speed[i] : MathF.Max(_speed[i], 0.2f);
                    if (past < -6f) {
                        _bodyPixels[i] = default;
                        _rimPixels[i] = default;
                        continue;
                    }
                    float body = GameProject.Paint.Clamp01(past * 0.7f + 0.5f);
                    float rim = past < 0f ? 0.3f * (1f + past / 6f) : 0.3f + 0.7f * GameProject.Paint.Clamp01(1f - past / 9f) * MathF.Min(past, 1f) - 0.3f * MathF.Min(past / 9f, 1f);
                    if (back != float.MinValue) {
                        float left = (_arrival[i] - back) * _speed[i];
                        float kept = GameProject.Paint.Clamp01(left * 0.7f + 0.5f);
                        body *= kept;
                        rim = MathF.Max(rim, body * GameProject.Paint.Clamp01(1f - MathF.Abs(left) / 9f)) * kept;
                    }
                    _bodyPixels[i] = White(body);
                    _rimPixels[i] = White(rim);
                }
            });
            _body.SetData(_bodyPixels);
            _rim.SetData(_rimPixels);

            static Color White(float alpha) {
                byte v = (byte)(alpha * 255f);
                return new Color(v, v, v, v);
            }
        }
        /// <summary>The time when a part of the area is covered, from 0 to 1.</summary>
        private float TimeOf(float area) {
            float at = area * (_times.Length - 1);
            int i = Math.Min((int)at, _times.Length - 2);
            return MathHelper.Lerp(_times[i], _times[i + 1], at - i);
        }

        private void Soak() {
            int count = _width * _height;
            _arrival = new float[count];
            _speed = new float[count];
            _bodyPixels = new Color[count];
            _rimPixels = new Color[count];
            Array.Fill(_arrival, float.MaxValue);

            for (int y = 0; y < _height; y++) {
                for (int x = 0; x < _width; x++) {
                    Vector2 p = PositionOf(x, y);
                    float s = _seed * 13.7f;
                    float lobes = Noise.At(p.X / 150f + s, p.Y / 150f) * 0.65f + Noise.At(p.X / 55f, p.Y / 55f + s) * 0.35f;
                    // Creases that ink runs along.
                    float creases = MathF.Abs(Noise.At(p.X / 74f + s, p.Y / 74f + 9f) * 2f - 1f);
                    creases = MathF.Pow(1f - creases, 7f);
                    float veins = MathF.Pow(1f - MathF.Abs(Noise.At(p.X / 27f, p.Y / 21f + s) * 2f - 1f), 6f);
                    // The fibers of the paper mostly go sideways.
                    float fibers = Noise.At((p.X + p.Y * 0.3f) / 34f, p.Y / 5.5f + s);
                    float grain = Noise.At(p.X / 6f + s, p.Y / 6f);
                    float speed = MathF.Exp((lobes - 0.5f) * 3.4f + (fibers - 0.5f) * 1.3f + (grain - 0.5f) * 1.1f) * (1f + 3f * creases + 1.6f * veins);
                    // There's only so much ink, so it slows down as it gets far from the center.
                    float distance = (p / _radius).Length();
                    speed *= MathF.Exp(-MathF.Max(distance - 0.7f, 0f) * (9f - 4f * creases - 3f * veins));
                    _speed[y * _width + x] = MathF.Max(speed, distance < 0.65f ? 0.3f : 0.0004f);
                }
            }

            // Fast marching. It always settles the pixel that the ink reaches next, then works out when it gets to the ones around it.
            PriorityQueue<int, float> next = new(count / 4);
            bool[] isSettled = new bool[count];
            Random r = new(_seed);
            AddDrop(_source, 14f, 0f);
            float reach = MathF.Max(_radius.X, _radius.Y) / _cell;
            for (int i = 0; i < _drops; i++) {
                float angle = r.NextSingle() * MathHelper.TwoPi;
                float distance = 0.35f + 0.85f * r.NextSingle();
                Vector2 at = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance * _radius;
                AddDrop(at, 2f + 9f * MathF.Pow(r.NextSingle(), 3f), reach * 0.55f * (0.3f + r.NextSingle()) * (0.4f + distance));
            }
            while (next.TryDequeue(out int i, out float _)) {
                if (isSettled[i]) continue;
                isSettled[i] = true;
                int x = i % _width, y = i / _width;
                if (x > 0) Reach(i - 1);
                if (x < _width - 1) Reach(i + 1);
                if (y > 0) Reach(i - _width);
                if (y < _height - 1) Reach(i + _width);
            }

            float[] sorted = [.. _arrival];
            Array.Sort(sorted);
            int covered = Math.Min((int)(MathF.PI * _radius.X * _radius.Y / (_cell * _cell) * 0.97f), count - 1);
            // Dry spots in the middle fill up before the ink runs out, since there's text there.
            float late = sorted[covered * 3 / 4], last = sorted[covered];
            for (int i = 0; i < count; i++) {
                if (_arrival[i] > late && (PositionOf(i % _width, i / _width) / _radius).Length() < 0.72f) _arrival[i] = late + (last - late) * 0.8f * (1f - MathF.Exp((late - _arrival[i]) / (last - late)));
            }
            for (int i = 0; i < _times.Length; i++) _times[i] = sorted[covered * i / (_times.Length - 1)];

            void AddDrop(Vector2 at, float radius, float time) {
                int reachX = (int)(radius / _cell) + 1;
                int cx = (int)(at.X / _cell + _width / 2f), cy = (int)(at.Y / _cell + _height / 2f);
                for (int y = Math.Max(cy - reachX, 0); y <= Math.Min(cy + reachX, _height - 1); y++) {
                    for (int x = Math.Max(cx - reachX, 0); x <= Math.Min(cx + reachX, _width - 1); x++) {
                        float d = (PositionOf(x, y) - at).Length();
                        if (d > radius) continue;
                        int i = y * _width + x;
                        // A drop lands fast wherever it lands.
                        _speed[i] = MathF.Max(_speed[i], 1f);
                        float t = time + d / _cell;
                        if (t >= _arrival[i]) continue;
                        _arrival[i] = t;
                        next.Enqueue(i, t);
                    }
                }
            }
            void Reach(int i) {
                if (isSettled[i]) return;
                int x = i % _width, y = i / _width;
                float a = MathF.Min(x > 0 ? _arrival[i - 1] : float.MaxValue, x < _width - 1 ? _arrival[i + 1] : float.MaxValue);
                float b = MathF.Min(y > 0 ? _arrival[i - _width] : float.MaxValue, y < _height - 1 ? _arrival[i + _width] : float.MaxValue);
                float cost = 1f / _speed[i];
                float t = MathF.Abs(a - b) >= cost ? MathF.Min(a, b) + cost : (a + b + MathF.Sqrt(2f * cost * cost - (a - b) * (a - b))) / 2f;
                if (t >= _arrival[i]) return;
                _arrival[i] = t;
                next.Enqueue(i, t);
            }
        }
        private Vector2 PositionOf(int x, int y) => new Vector2(x + 0.5f - _width / 2f, y + 0.5f - _height / 2f) * _cell;

        private readonly Vector2 _radius;
        private readonly Vector2 _source;
        private readonly int _seed;
        private readonly int _drops;
        private readonly float _cell;
        private readonly int _width;
        private readonly int _height;

        private float[] _arrival = null!;
        /// <summary>In pixels per unit of time.</summary>
        private float[] _speed = null!;
        private readonly float[] _times = new float[257];
        private Color[] _bodyPixels = null!;
        private Color[] _rimPixels = null!;
        private Texture2D _body = null!;
        private Texture2D _rim = null!;

        private float _poured;
        private float _drained;
        private float _shownPoured;
        private float _shownDrained;
    }

    public static class Noise {
        /// <summary>Smooth noise from 0 to 1.</summary>
        public static float At(float x, float y) {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return MathHelper.Lerp(
                MathHelper.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx),
                MathHelper.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
        }
        private static float Hash(int x, int y) {
            unchecked {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
