using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The water a sea throws up, alive.</b> While the surface rises against a thing it climbs it as a thin sheet: many
    /// narrow columns, each with a height and a speed of its own, so the upper edge is ragged and never the same twice.
    /// The sheet is dark water with holes in it that go up with it, and light only along its edge. From the edge small
    /// pieces tear off and fly; the finest the wind carries away. When the surface stops rising the foot of the sheet
    /// lets go, the holes open, and what is left falls, or runs down what it climbed. At the foot a ring of foam spreads,
    /// breaks up, and is gone with the next hollow. Nothing of it was drawn beforehand: each picture is set out from
    /// where the water is, in whole game pixels and flat tones.
    ///
    /// <para>One fixed store of pieces and bodies; nothing is made once it stands. It knows no world: a body's own foot is
    /// its zero, and all is in game pixels, up the screen. A picture only.</para>
    /// </summary>
    internal sealed class SplashWater
    {
        public const int MaxBodies = 48, MaxPieces = 1400, MaxColumns = 44;
        /// <summary>The field a body is set out in: a small one for a lap, a large one for a sea thrown high. The foot stands
        /// in the middle, so many rows up.</summary>
        public const int SmallWide = 64, SmallHigh = 76, LargeWide = 96, LargeHigh = 204, Below = 44;
        private const float Gravity = 191f;          // 7.8 m a second each second, as height is drawn
        private const float RunsDownFrom = 45f, RunsDownTo = 95f;   // pixels a second down a wall
        private const float Prompt = 0.1f, LateReach = 2.5f;
        private const float LeastReach = 0.9f, Large = 1.7f, FineBelow = 0.8f;    // smaller than that a drop is the wind's
        private const float RingSeconds = 14f;    // longer than any hollow is in coming: the sea ends it, not this
        /// <summary>Nothing, dark, middle, light, and the shade round it.</summary>
        public const int Tones = 5;
        private const float ComesApart = 0.35f, OpensOut = 0.2f, OpensTo = 90f;   // seconds; of its height, up to so high
        private const float RunsAlong = 0.28f;        // seconds from the middle of the broadest thing to its end
        private const float ClearFrom = 14f;         // pixels: a lower sea laps at a side, and is not thrown off it
        private const float Slows = 3f;               // a second: white water running out over the sea
        private const float CutThinsOver = 6f;       // columns: over so many the sheet thins toward her stem or transom
        private const float WholeSide = 95f;         // pixels: so hard a sea wets all of the side it meets
        private const int Slender = 14;              // columns
        private const float Drains = 18f;            // pixels a second
        private const float Lap = 6f;                // pixels: lower than that it is no sheet yet
        private const int Net = 64;                  // the store of chance the holes are cut from

        private struct Piece
        {
            public bool Alive, Flat;
            public byte Tone;
            public short Next;        // of the same body
            public float X, Y, Low, Vx, Vy, Clear, Size, Age, Life;   // Clear: how fast it goes off the thing over the water, up the screen
        }

        private struct Column
        {
            public float Tip, Up, Foot, Low, X;   // where its edge stands and how fast it goes; where it has let go; where the thing meets the water
            public bool None, Runs, Wet;          // nothing stands there to climb; it holds to the thing and runs down it; it has been seen
        }

        /// <summary>One sea on one thing. The caller says each step how high it throws now and where its foot lies; the rest
        /// follows.</summary>
        public struct Body
        {
            public bool Alive;
            /// <summary>How high the sea throws now, and how hard it still pushes: 0 once the surface has stopped rising.</summary>
            public float Reach, Push;
            /// <summary>Half the length it is pushed up along, and the way that lies on the screen: a wall that runs up the
            /// screen has a foot that runs up it.</summary>
            public float Half;
            public Vector2 Along;
            /// <summary>Which way is off the thing, as drawn: (0,-1) in front of a wall, (0,0) all round a post.</summary>
            public Vector2 Out;
            /// <summary>What the wind does to it, across the screen; how steeply the surface climbs to the right.</summary>
            public float Lean, Slope;
            /// <summary>Something stands behind it that it can run down.</summary>
            public bool RunsDown;
            /// <summary>It has come up at the thing at all. A sea too small for that may still grow into one that does.</summary>
            public bool Begun;
            /// <summary>It leaves a ring of foam: not on a thing that sails away from it.</summary>
            public bool Ring;
            /// <summary>The surface breaks along its foot and is left behind: on a thing under way.</summary>
            public bool Leaves;
            /// <summary>How hard it is shoved aside, in pixels: however little may be seen above, over the sea there is room.</summary>
            public float Shove;
            /// <summary>It is seen against white water: a dark tone stands round it.</summary>
            public bool Shade;
            /// <summary>How far the surface has gone back into the next hollow: at 1 the ring is gone.</summary>
            public float Ebb;
            /// <summary>How high the thing stands: above it nothing holds the water back.</summary>
            public float Edge;
            /// <summary>Above this nothing of it is seen: a floor lies open there.</summary>
            public float Ceiling;
            public int Its;           // the number all its chances come from
            public float Age;
            internal short First;
            internal int Left, Columns;   // how many pieces have left it; how many columns it climbs in
            internal float Due, DueClear, DueAside, Flow, Loose;
            internal bool Stands;         // some of the sheet does
        }

        private readonly Piece[] _pieces = new Piece[MaxPieces];
        private readonly Body[] _bodies = new Body[MaxBodies];
        private readonly Column[] _columns = new Column[MaxBodies * MaxColumns];
        private readonly byte[] _tones = new byte[LargeWide * LargeHigh];
        private readonly float[] _mass = new float[LargeWide * LargeHigh];   // what lies together, before it is cut in tones; empty between two bodies
        private static readonly float[] Cloth = Woven();
        private Field _laid;
        private int _cursor;

        public int Alive { get; private set; }
        public int BodyCount { get; private set; }

        public ref Body At(int body) => ref _bodies[body];

        /// <summary>Only its ring is left: another sea may have its place.</summary>
        public bool IsSpent(int b) => _bodies[b].Alive && _bodies[b].Push <= 0f && !_bodies[b].Stands && _bodies[b].First < 0;

        public int Begin(int its, float half, Vector2 along, Vector2 outward, bool runsDown, float edge)
        {
            int b = -1;
            for (int i = 0; i < MaxBodies && b < 0; i++) if (!_bodies[i].Alive) b = i;
            if (b < 0)
            {
                for (int i = 0; i < MaxBodies; i++) if (IsSpent(i) && (b < 0 || _bodies[i].Age > _bodies[b].Age)) b = i;
                if (b < 0) return -1;
                End(b);
            }
            bool sideways = Mathf.Abs(along.x) < 0.3f;
            int n = Mathf.Clamp(Mathf.RoundToInt(2f * half * (sideways ? 0.3f : Mathf.Abs(along.x))), 3, MaxColumns);
            _bodies[b] = new Body { Alive = true, Its = its, Half = half, Along = along, Out = outward, RunsDown = runsDown, Edge = edge, Ceiling = float.MaxValue, First = -1, Columns = n, Ring = true };
            for (int c = 0; c < n; c++)
            {
                float on = Across(c, n) * half;
                _columns[b * MaxColumns + c] = new Column
                {
                    // Round a post the water meets it in a curve, nearest us at its middle.
                    Low = outward == Vector2.zero ? -0.6f * Mathf.Sqrt(Mathf.Max(0f, half * half - on * on)) : on * along.y,
                    // Beside a thing whose side runs up the screen it stands off it, never on it.
                    X = Mathf.Abs(outward.x) > 0.5f ? Beside(on, along, outward.x) + Mathf.Sign(outward.x) * (sideways ? (3f + 0.35f * half) * Chance(its, 400 + c) : 0f) : on * along.x,
                };
            }
            BodyCount++;
            return b;
        }

        private static float Beside(float on, Vector2 along, float outward) => on * along.x + Mathf.Sign(outward) * 1.2f;

        public int ColumnsOf(int b) => _bodies[b].Columns;

        /// <summary>The thing is no straight wall: there its foot lies so far beside the line it was begun on, or there is none.</summary>
        public void Bend(int b, int c, Vector2 beside, bool stands)
        {
            ref Column k = ref _columns[b * MaxColumns + c];
            k.X += beside.x;
            k.Low += beside.y;
            k.None = !stands;
        }

        /// <summary>How far from its middle a column was begun, in pixels along its foot.</summary>
        public float AlongAt(int b, int c) => Across(c, _bodies[b].Columns) * _bodies[b].Half;

        public float ColumnAt(int b, int c) => _columns[b * MaxColumns + c].X;

        /// <summary>Where the thing meets the water in one column, up the screen from the foot; where it does not stand there at
        /// all nothing climbs.</summary>
        public void SetFoot(int b, int c, float low, bool stands)
        {
            ref Column k = ref _columns[b * MaxColumns + c];
            k.Low = low;
            k.None = !stands;
        }

        public void Clear()
        {
            Array.Clear(_pieces, 0, MaxPieces);
            Array.Clear(_bodies, 0, MaxBodies);
            Alive = BodyCount = 0;
        }

        /// <summary>Takes a body and all of it away.</summary>
        public void End(int b)
        {
            if (!_bodies[b].Alive) return;
            for (int i = _bodies[b].First; i >= 0; i = _pieces[i].Next) { _pieces[i].Alive = false; Alive--; }
            _bodies[b] = default;
            BodyCount--;
        }

        /// <summary>One step of one body. False: nothing of it is left, and it is gone.</summary>
        public bool Step(int b, float dt)
        {
            ref Body body = ref _bodies[b];
            if (!body.Alive) return false;
            body.Age += dt;
            // One that comes up late has to be well over the least, or it stands there from nothing and is gone again at once;
            // and it starts from the water then, as any other.
            if (!body.Begun && body.Push > 0f && body.Reach >= (body.Age < Prompt ? LeastReach : LateReach)) { body.Begun = true; if (body.Age >= Prompt) body.Age = dt; }
            bool pushed = body.Begun && body.Push > 0f && body.Reach >= LeastReach;
            if (!pushed) body.Loose += dt;
            body.Flow += dt * (pushed ? 0.5f * Mathf.Sqrt(2f * Gravity * body.Reach) : -45f);
            if (pushed || body.Stands) Climb(b, ref body, pushed, dt);
            // What has been thrown goes to pieces as it falls, not as a sheet.
            if (pushed) { TearOff(b, ref body, dt, true); if (body.Leaves) { ThrowClear(b, ref body, dt); ShoveAside(b, ref body, dt); } }
            else if (body.Stands && body.Loose < ComesApart) TearOff(b, ref body, dt, false);
            short was = -1;
            for (short i = body.First; i >= 0;)
            {
                ref Piece p = ref _pieces[i];
                short next = p.Next;
                if (Move(ref p, body, dt)) was = i;
                else
                {
                    p.Alive = false;
                    Alive--;
                    if (was < 0) body.First = next; else _pieces[was].Next = next;
                }
                i = next;
            }
            if (body.First >= 0 || body.Push > 0f || body.Stands || (body.Ring && Fading(body) < 1f)) return true;
            _bodies[b] = default;
            BodyCount--;
            return false;
        }

        private static float Chance(int salt, int which) => AmbientParticleMath.Hash01(salt, which);
        /// <summary>Where along a broad thing the sea meets it first: near one end or the other, and from there it runs along.</summary>
        private int StartOf(int b, in Body body)
        {
            float t = Chance(body.Its, 27);
            int s = Mathf.Min(body.Columns - 1, (int)((t < 0.5f ? t * 0.7f : 1f - (1f - t) * 0.7f) * body.Columns));
            for (int d = 0; d < body.Columns; d++)
            {
                if (s - d >= 0 && !_columns[b * MaxColumns + s - d].None) return s - d;
                if (s + d < body.Columns && !_columns[b * MaxColumns + s + d].None) return s + d;
            }
            return s;
        }

        /// <summary>How many columns on the thing stops, four at most.</summary>
        private int ToTheEnd(int b, int c, int columns)
        {
            int at = b * MaxColumns;
            for (int d = 1; d < 4; d++)
                if ((c - d >= 0 && _columns[at + c - d].None) || (c + d < columns && _columns[at + c + d].None)) return d;
            return 4;
        }

        private static float Across(int c, int n) => (c + 0.5f) / n * 2f - 1f;
        private static float Fading(in Body body) => Mathf.Max(body.Ebb, body.Age / RingSeconds);

        /// <summary>Smooth chance, 0 to 1, that wraps: eight steps from one hill to the next.</summary>
        private static float[] Woven()
        {
            var all = new float[Net * Net];
            for (int y = 0; y < Net; y++)
                for (int x = 0; x < Net; x++)
                {
                    int x0 = x / 8, y0 = y / 8, x1 = (x0 + 1) % (Net / 8), y1 = (y0 + 1) % (Net / 8);
                    float u = Mathf.SmoothStep(0f, 1f, x % 8 / 8f), v = Mathf.SmoothStep(0f, 1f, y % 8 / 8f);
                    all[y * Net + x] = Mathf.Lerp(Mathf.Lerp(Chance(x0, 900 + y0), Chance(x1, 900 + y0), u), Mathf.Lerp(Chance(x0, 900 + y1), Chance(x1, 900 + y1), u), v);
                }
            return all;
        }

        /// <summary>At so many hills across and up.</summary>
        private static float ClothAt(float u, float v) => Cloth[((int)(v * 8f + 65536f) & (Net - 1)) * Net + ((int)(u * 8f + 65536f) & (Net - 1))];

        /// <summary>The edge of the sheet: pushed as high as the sea throws there, each column its own way, then let fall.</summary>
        private void Climb(int b, ref Body body, bool pushed, float dt)
        {
            body.Stands = false;
            bool broad = body.Columns >= Slender;
            float start = broad ? Across(StartOf(b, body), body.Columns) : 0f, covers = Mathf.Lerp(0.7f, 2.1f, Chance(body.Its, 31));
            if (body.Leaves) covers = Mathf.Lerp(0.25f, 2.3f, body.Shove / WholeSide) * (0.85f + 0.3f * Chance(body.Its, 31));   // along her side it wets as much as the sea is strong
            float middle = (Chance(body.Its, 11) - 0.5f) * 0.9f, seed = Chance(body.Its, 13) * 8f;   // it is not always the middle one that goes highest
            for (int c = 0; c < body.Columns; c++)
            {
                ref Column k = ref _columns[b * MaxColumns + c];
                if (k.None) continue;
                int own = body.Its * 31 + c * 7919;
                float h = Chance(own, 3);
                if (pushed)
                {
                    float q = Across(c, body.Columns), along = Mathf.Abs(q - start), since = broad ? body.Age - RunsAlong * body.Columns / MaxColumns * along : body.Age;
                    if (since < 0f) { body.Stands |= k.Tip > 0f; continue; }   // it has not come so far yet
                    float top = body.Reach * (1f - 0.6f * Mathf.Pow(Mathf.Min(1f, Mathf.Abs(q - middle)), 1.4f))
                                * Mathf.Lerp(broad || (body.RunsDown && body.Out != Vector2.zero) ? 0.12f : 0.3f, broad ? 1.15f : 1.05f, ClothAt(seed + c * (broad ? 0.21f : 0.55f), body.Age * 1.5f)) * Mathf.Lerp(0.86f, 1.04f, ClothAt(c * 0.77f, seed + body.Age * 3f));
                    top *= Mathf.Lerp(1f, 0.35f, Mathf.Clamp01((since - 0.25f) / 0.5f));   // thrown once: then it falls, though the sea still rises
                    if (broad) top *= Mathf.Min(1f, 0.25f + 3.5f * (1f - Mathf.Abs(q))) * Mathf.Clamp01(3f * (1f - along / covers));   // it thins out to its ends, and no sea wets the same length
                    else if (body.Leaves) top *= Mathf.Min(1f, 0.12f + (1.2f + 1.6f * ClothAt(seed + 3f, c * 0.4f)) * (1f - Mathf.Abs(q)));   // off a side it falls away to both ends, never in a straight edge
                    int end = ToTheEnd(b, c, body.Columns);
                    if (end < 4) top *= Mathf.Min(1f, (0.08f + 0.24f * end) * Mathf.Lerp(0.7f, 1.3f, Chance(own, 33)));   // where the thing ends it stands up as no post
                    if (top > k.Tip) k.Up = Mathf.Max(k.Up, Mathf.Sqrt(2f * Gravity * (top - k.Tip)));
                    k.Foot = -2.5f * Chance(own, 15);   // it leaves the water in no straight line
                }
                else k.Foot = Mathf.Max(0f, k.Foot) + dt * (12f + 60f * h) * Mathf.Min(1f, body.Loose * 4f) * Mathf.Clamp01(k.Tip / Lap);
                k.Up -= Gravity * dt;
                if (!pushed && k.Tip < Lap) k.Up = Mathf.Max(k.Up, -Drains);   // the last of it does not drop, it drains
                // Some of it holds to what it climbed, and runs down that.
                k.Runs = body.RunsDown && k.Tip < body.Edge && Chance(body.Its * 31 + c / 2 * 7919, 5) < 0.42f;   // two pixels broad
                if (k.Runs)
                {
                    float runs = Mathf.Lerp(RunsDownFrom, RunsDownTo, Chance(body.Its * 31 + c / 2 * 7919, 3));
                    if (k.Up < -runs) k.Up = -runs;
                    if (!pushed) k.Foot = Mathf.Min(k.Foot, Mathf.Max(0f, k.Tip - 5f - 13f * Chance(own, 7)));
                }
                k.Tip += k.Up * dt;
                float under = body.Ceiling - (body.Leaves ? 1f + 0.45f * Mathf.Min(40f, body.Ceiling) * ClothAt(seed + c * 0.3f, seed + body.Age * 2f) : 4f * h);   // held down, its top is still no straight line
                if (k.Tip > under) { k.Tip = Mathf.Max(0f, under); k.Up = Mathf.Min(0f, k.Up); }
                if (k.Tip <= 0f) { k.Tip = 0f; k.Up = Mathf.Max(0f, k.Up); }
                if (k.Tip > k.Foot && k.Tip > 0f) body.Stands = true;
                else if (!pushed) k.Tip = 0f;
            }
        }

        /// <summary>Small pieces off the edge: the higher and the harder it is thrown the more of them.</summary>
        private void TearOff(int b, ref Body body, float dt, bool pushed)
        {
            float across = Mathf.Abs(body.Along.x);
            body.Due += dt * (10f + body.Columns * (1.2f + 0.055f * body.Reach)) * (1f + 0.012f * body.Reach) * (pushed ? Mathf.Lerp(0.35f, 1f, body.Push) : 0.8f);
            for (int n = 0; n < 9 && body.Due >= 1f; n++)
            {
                body.Due -= 1f;
                int salt = body.Its * 131 + ++body.Left * 17, c = (int)(Chance(salt, 41) * body.Columns), other = (int)(Chance(salt, 109) * body.Columns);
                if (_columns[b * MaxColumns + other].Tip > _columns[b * MaxColumns + c].Tip) c = other;   // off the tongues, not all along it
                if (body.Columns >= Slender && _columns[b * MaxColumns + (other = (int)(Chance(salt, 127) * body.Columns))].Tip > _columns[b * MaxColumns + c].Tip) c = other;
                ref Column k = ref _columns[b * MaxColumns + c];
                if (k.None || (!pushed && k.Tip <= k.Foot)) continue;
                float e = Chance(salt, 43), a = Chance(salt, 47) * 2f - 1f, q = Across(c, body.Columns);
                float goes = body.Reach * (0.3f + 0.85f * Chance(salt, 53)) - k.Tip;
                float up = !pushed ? k.Up * (0.4f + 0.6f * e) + 25f * e : goes > 0f ? Mathf.Sqrt(2f * Gravity * goes) : 12f + 30f * e;
                bool fine = Chance(salt, 59) < (body.Leaves ? 0.12f : 0.5f);
                Put(ref body, new Piece
                {
                    X = Leans(k, body, q, k.Tip), Low = k.Low, Y = k.Tip, Size = fine ? 0.5f : Chance(salt, 113) < Mathf.Min(0.35f, 0.12f + 0.002f * body.Reach) ? Large + 0.9f * e : 0.85f + 0.7f * e * e, Tone = (byte)(Chance(salt, 61) < 0.35f ? 3 : fine ? 2 : 1 + (int)(Chance(salt, 67) * 1.99f)),
                    Vy = up, Vx = (q * (3f + Mathf.Abs(up) * 0.26f) + a * (2f + Mathf.Abs(up) * 0.13f)) * across + body.Out.x * (4f + up * 0.14f * e),
                    Life = 0.12f + (fine ? 0.4f : 0.6f) * Chance(salt, 71) + Mathf.Max(0f, up) / Gravity * 1.2f,
                });
            }
            if (!body.Leaves || !pushed) return;
            // Nothing stays with a thing under way: the surface breaks along its foot, flat, and is left behind.
            if (Chance(body.Its + (int)(body.Age * 30f), 73) > 0.45f) return;
            int s = body.Its * 131 + ++body.Left * 17;
            float u = Chance(s, 79) * 2f - 1f;
            Put(ref body, new Piece
            {
                Flat = true, Tone = (byte)(Chance(s, 83) < 0.3f ? 2 : 1), Size = 0.4f + 0.7f * Chance(s, 89), X = u * body.Half * body.Along.x * 1.1f + body.Out.x * 2f, Low = u * body.Half * body.Along.y,
                Y = -2f * Chance(s, 97) + Mathf.Min(0f, body.Out.y), Vx = (u * across + body.Out.x) * (5f + 13f * Chance(s, 101)), Vy = (body.Out.y - 0.3f) * 6f * Chance(s, 103), Life = 0.25f + 0.4f * Chance(s, 107),
            });
        }

        /// <summary>A side that flares throws the sea off again: out over the water, where it falls clear of her.</summary>
        private void ThrowClear(int b, ref Body body, float dt)
        {
            if (body.Reach < ClearFrom) return;
            body.DueClear += dt * body.Columns * 0.2f * (body.Reach - ClearFrom) * body.Push;
            for (int n = 0; n < 6 && body.DueClear >= 1f; n++)
            {
                body.DueClear -= 1f;
                int salt = body.Its * 173 + ++body.Left * 19, c = (int)(Chance(salt, 41) * body.Columns);
                ref Column k = ref _columns[b * MaxColumns + c];
                if (k.None || k.Tip <= 1f) continue;
                float rises = Mathf.Min(body.Reach * (0.25f + 0.75f * Chance(salt, 53)), body.Ceiling - 8f) - k.Tip;   // never seen over an open floor, not on its way either
                if (rises <= 0f) continue;
                float up = Mathf.Sqrt(2f * Gravity * rises), flies = (up + Mathf.Sqrt(2f * Gravity * (rises + k.Tip))) / Gravity, e = Chance(salt, 43);
                float goes = Mathf.Max(body.Reach, 0.6f * body.Shove) * (0.25f + 0.6f * Chance(salt, 71)), down = Mathf.Abs(body.Out.y) * 0.8f, room = Below - 4f + Mathf.Min(0f, k.Low);
                if (goes * down > room) goes = Mathf.Max(0f, room) * (0.45f + 0.55f * Chance(salt, 79)) / down;   // as far as there is picture, and not all in one line
                Put(ref body, new Piece
                {
                    X = Leans(k, body, Across(c, body.Columns), k.Tip), Low = k.Low, Y = k.Tip, Vy = up, Vx = (body.Out.x * goes + (Chance(salt, 47) * 2f - 1f) * 0.2f * body.Reach) / flies, Clear = body.Out.y * 0.8f * goes / flies,
                    Size = Chance(salt, 113) < 0.2f + 0.008f * body.Reach ? Large + 0.8f * e : 0.85f + 0.7f * e * e, Tone = (byte)(Chance(salt, 61) < 0.4f ? 3 : 2), Life = flies + 1f,
                });
            }
        }

        /// <summary>What does not climb goes aside: white water that runs out from her foot over the sea, slows and breaks up.</summary>
        private void ShoveAside(int b, ref Body body, float dt)
        {
            if (body.Shove < ClearFrom) return;
            body.DueAside += dt * body.Columns * 0.11f * (body.Shove - ClearFrom);
            for (int n = 0; n < 10 && body.DueAside >= 1f; n++)
            {
                body.DueAside -= 1f;
                int salt = body.Its * 197 + ++body.Left * 23, c = (int)(Chance(salt, 41) * body.Columns);
                ref Column k = ref _columns[b * MaxColumns + c];
                if (k.None) continue;
                float e = Chance(salt, 43), tongue = 0.35f + 1.3f * ClothAt(c * 0.17f, Chance(body.Its, 39) * 8f), runs = Mathf.Min(body.Shove * tongue * (0.15f + 0.45f * Chance(salt, 53)), Mathf.Min((Below - 14f + Mathf.Min(0f, k.Low)) / Mathf.Max(0.3f, 0.8f * Mathf.Abs(body.Out.y)), (LargeWide / 2 - 12f - Mathf.Abs(k.X)) / Mathf.Max(0.3f, Mathf.Abs(body.Out.x))));   // as far as there is picture
                if (runs <= 0f) continue;
                Put(ref body, new Piece
                {
                    Flat = true, X = k.X, Low = k.Low, Y = -1f, Vx = (body.Out.x + (Chance(salt, 47) - 0.5f) * 0.7f) * runs * Slows, Vy = Mathf.Min(-0.1f, body.Out.y) * 0.8f * runs * Slows,
                    Size = 1.4f + 1.6f * e * Mathf.Min(1.8f, body.Shove / 50f), Tone = (byte)(Chance(salt, 61) < 0.45f ? 3 : 2), Life = 0.45f + 0.6f * Chance(salt, 71),
                });
            }
        }

        private void Put(ref Body body, Piece p)
        {
            if (Alive >= MaxPieces) return;
            while (_pieces[_cursor].Alive) _cursor = (_cursor + 1) % MaxPieces;
            p.Alive = true;
            p.Next = body.First;
            _pieces[_cursor] = p;
            body.First = (short)_cursor;
            _cursor = (_cursor + 1) % MaxPieces;
            Alive++;
        }

        private static bool Move(ref Piece p, in Body body, float dt)
        {
            p.Age += dt;
            if (p.Age >= p.Life) return false;
            if (!p.Flat)
            {
                bool fine = p.Size < FineBelow;
                p.Vy -= Gravity * (fine ? 0.55f : 1f) * dt;
                if (fine) p.Vy -= p.Vy * Mathf.Min(1f, 1.6f * dt);
                // The thin of it is taken by the wind, the thick hardly.
                p.Vx += (body.Lean * (fine ? 2.6f : 0.8f) - p.Vx * 0.7f) * dt;
            }
            else if (p.Size > 1.3f) { float held = Mathf.Max(0f, 1f - Slows * dt); p.Vx *= held; p.Vy *= held; }
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Low += p.Clear * dt;
            if (p.Clear != 0f && p.Vy < 20f && p.Size > 1f) p.Size = Mathf.Max(1f, p.Size - 5f * dt);   // a lump goes to pieces as it falls
            if (p.Clear != 0f && p.Y <= 0f && p.Vy < 0f)
            {
                // It has fallen in the sea, and is a fleck of foam there a moment.
                p.Flat = true; p.Tone = 1; p.Size = Mathf.Min(1.2f, p.Size); p.Y = p.Vx = p.Vy = p.Clear = p.Age = 0f; p.Life = 0.35f;
            }
            // Held off the side of a thing it stands beside, till it is above it.
            if (Mathf.Abs(body.Out.x) > 0.5f && p.Y < body.Edge)
            {
                float side = Mathf.Sign(body.Out.x), line = p.Size * (p.Flat ? 1.5f : 0.9f) + (Mathf.Abs(body.Along.y) > 0.3f ? p.Low / body.Along.y * body.Along.x * side : 0f);
                if (p.X * side < line) { p.X = side * line; p.Vx = Mathf.Max(0f, p.Vx * side) * side; }
            }
            if (Mathf.Abs(p.X) + p.Size > LargeWide / 2 - 2) return false;   // out of the field
            return p.Flat || p.Y > 0f || p.Vy > 0f;
        }

        // ---- the picture -------------------------------------------------------------------------------

        /// <summary>The sheet opens out as it climbs, and leans down the wind.</summary>
        private static float Leans(in Column k, in Body body, float q, float up)
        {
            if (Mathf.Abs(body.Out.x) > 0.5f && up < body.Edge) return k.X + body.Out.x * up * 0.05f;
            return k.X + q * Mathf.Min(up, OpensTo) * OpensOut * Mathf.Abs(body.Along.x) + body.Lean * up * 0.0011f;
        }

        /// <summary>Does it still fit the small field?</summary>
        public bool FitsSmall(int b)
        {
            ref Body body = ref _bodies[b];
            if (body.Half * Mathf.Abs(body.Along.x) > SmallWide / 2 - 9) return false;
            const float high = SmallHigh - Below - 2, wide = SmallWide / 2 - 2;
            for (int c = 0; c < body.Columns; c++)
            {
                ref Column k = ref _columns[b * MaxColumns + c];
                if (!k.None && (k.Tip + k.Low >= high || Mathf.Abs(Leans(k, body, Across(c, body.Columns), k.Tip)) >= wide)) return false;
            }
            for (int i = body.First; i >= 0; i = _pieces[i].Next)
            {
                ref Piece p = ref _pieces[i];
                if (p.Y + p.Low + 3f >= high || Mathf.Abs(p.X) + (p.Flat ? 5f : 2f) >= wide) return false;
            }
            return true;
        }

        private struct Field
        {
            public int Wide, High, From, X0, Y0, X1, Y1;
        }

        /// <summary>Sets a body out in whole pixels, in a field so wide and high. Pixels under <paramref name="hidden"/> rows above
        /// the foot are left out: something stands before them. Answers the box of it in the field; an empty one where nothing
        /// shows. <see cref="Ink"/> comes after, always.</summary>
        public RectInt Lay(int b, int wide, int high, int hidden = int.MinValue)
        {
            var f = new Field { Wide = wide, High = high, From = hidden == int.MinValue ? 1 : Mathf.Max(1, hidden + Below), X0 = wide, Y0 = high, X1 = -1, Y1 = -1 };
            ref Body body = ref _bodies[b];
            if (body.Ring && Fading(body) < 1f) LayTheRing(b, body, ref f);
            if (body.Leaves) LayTogether(b, body, ref f);
            else if (body.Stands) LayTheSheet(b, body, ref f);
            if (body.Shade && f.X1 >= 0) Darken(ref f);
            if (!body.Leaves) for (int i = body.First; i >= 0; i = _pieces[i].Next) LayAPiece(_pieces[i], body, ref f);
            _laid = f;
            return f.X1 < 0 ? default : new RectInt(f.X0, f.Y0, f.X1 - f.X0 + 1, f.Y1 - f.Y0 + 1);
        }

        /// <summary>Puts what was laid into a picture of that size, in the flat colours; what is empty is clear.
        /// <paramref name="inked"/> is what was put there before, and is wiped. The colours lie five to a set, by tone. With a
        /// <paramref name="cell"/> the field is cut in squares so many pixels wide, each with a set of its own, row by row.</summary>
        public void Ink(Span<Color32> into, ReadOnlySpan<Color32> colours, ref RectInt inked, int cell = 0)
        {
            int wide = _laid.Wide, across = cell > 0 ? CellsAcross(wide, cell) : 0;
            for (int y = inked.yMin; y < inked.yMax; y++) into.Slice(y * wide + inked.xMin, inked.width).Clear();
            inked = default;
            if (_laid.X1 < 0) return;
            for (int y = _laid.Y0; y <= _laid.Y1; y++)
            {
                int row = y * wide, set = cell > 0 ? y / cell * across : 0;
                for (int x = _laid.X0; x <= _laid.X1; x++)
                {
                    byte tone = _tones[row + x];
                    if (tone == 0) continue;
                    into[row + x] = colours[(cell > 0 ? (set + x / cell) * Tones : 0) + tone];
                    _tones[row + x] = 0;
                }
            }
            inked = new RectInt(_laid.X0, _laid.Y0, _laid.X1 - _laid.X0 + 1, _laid.Y1 - _laid.Y0 + 1);
        }

        public static int CellsAcross(int wide, int cell) => (wide + cell - 1) / cell;
        private void Dot(int x, int y, byte tone, ref Field f)
        {
            if (x < 1 || x >= f.Wide - 1 || y < f.From || y >= f.High - 1) return;
            ref byte was = ref _tones[y * f.Wide + x];
            if (tone > was || was == 4) was = tone;
            if (x < f.X0) f.X0 = x;
            if (x > f.X1) f.X1 = x;
            if (y < f.Y0) f.Y0 = y;
            if (y > f.Y1) f.Y1 = y;
        }

        private void LayTheSheet(int b, in Body body, ref Field f)
        {
            float seed = Chance(body.Its, 17) * 8f, torn = body.Columns < Slender ? 0.48f : 0.45f, open = torn + body.Loose * 0.7f;   // up a post it is no wall of water
            bool broad = body.Columns >= Slender;
            int first = broad ? StartOf(b, body) : (int)(Chance(body.Its, 25) * body.Columns);   // there it is seen from the first moment
            for (int c = 0; c < body.Columns; c++)
            {
                ref Column k = ref _columns[b * MaxColumns + c];
                if (k.None || k.Tip <= k.Foot) continue;
                if (!k.Wet && k.Tip < Lap && Mathf.Abs(c - first) > 1 && ClothAt(seed + c * 0.31f, seed + 11f) < 0.62f - 0.05f * k.Tip) continue;   // a lap wets a thing here and there, in no line
                k.Wet = true;   // and what is once seen stays till it has run off
                float q = Across(c, body.Columns);
                bool lee = body.Shade && q + 0.25f * Chance(body.Its * 31 + c, 21) > 0.3f;   // against white water it stands by its dark side
                bool peak = (c == 0 || _columns[b * MaxColumns + c - 1].Tip <= k.Tip) && (c == body.Columns - 1 || _columns[b * MaxColumns + c + 1].Tip <= k.Tip);
                // The higher it is thrown the whiter it is beaten.
                float beaten = Mathf.Clamp01(k.Tip / 60f);
                int edge = peak ? 2 : 1, under = edge + 1 + (int)((2.5f + 5f * beaten) * Chance(body.Its * 31 + c * 7919, 9)), low = Mathf.RoundToInt(k.Low) + Below;
                bool rises = k.Up > -60f, on = c + 1 < body.Columns && !_columns[b * MaxColumns + c + 1].None;
                float threads = seed * 3f + c * 0.45f, parts = broad ? 0.33f + 0.2f * ClothAt(seed + c * 0.12f, seed + 9f) : 0f, wanders = 0f;
                int wandersAt = int.MinValue;
                for (int y = (int)k.Foot; y <= (int)k.Tip; y++)
                {
                    int d = (int)k.Tip - y;
                    float weave = ClothAt(seed + c * (body.Columns < Slender ? 0.6f : 0.3f), seed + (y - body.Flow) * 0.085f);
                    // Closed where it leaves the water, open toward its edge; the edge itself holds longest.
                    if (d >= edge && weave < (k.Runs && body.Loose > 0f ? 0.3f : open) * Mathf.Lerp(0.55f, 1.15f, Mathf.Min(1f, y / (k.Tip + 1f)))) continue;
                    // A broad one is no wall: it is torn into threads, and they run with it.
                    if (broad && d >= edge && y > 1)
                    {
                        if (wandersAt != y >> 2) { wandersAt = y >> 2; wanders = 1.6f * ClothAt(seed + 2f, (y - body.Flow) * 0.06f + c * 0.05f); }
                        if (ClothAt(threads + wanders, seed + 5f + (y - body.Flow) * 0.07f) < parts) continue;
                    }
                    byte tone = d < edge && rises ? (byte)(lee && !peak ? 2 : 3) : lee ? (byte)1 : d < under || weave > Mathf.Lerp(0.74f, 0.64f, beaten) ? (byte)2 : (byte)1;
                    // Opened out, its columns stand apart: the water between them is drawn out thin, and tears.
                    int from = Mathf.FloorToInt(Leans(k, body, q, y)), to = on ? Mathf.Clamp(Mathf.FloorToInt(Leans(_columns[b * MaxColumns + c + 1], body, Across(c + 1, body.Columns), y)) - 1, from, from + 2) : from;
                    for (int x = from; x <= to; x++) Dot(x + f.Wide / 2, low + y, tone, ref f);
                }
            }
            // Its columns lean over one another: what was an edge and has water before it now takes no light.
            for (int y = Mathf.Max(0, f.Y0); y <= f.Y1 && y < f.High - 2; y++)
                for (int x = Mathf.Max(0, f.X0); x <= f.X1; x++)
                {
                    int at = y * f.Wide + x;
                    if (_tones[at] == 3 && _tones[at + f.Wide] != 0 && _tones[at + 2 * f.Wide] != 0) _tones[at] = 2;
                }
        }

        /// <summary>What a hull throws off lies together: all of it is heaped up first and then cut in flat tones, so that it is
        /// one white water where it is thick, tears where it thins, and only what has got clear stands alone.</summary>
        private void LayTogether(int b, in Body body, ref Field f)
        {
            int x0 = f.Wide, x1 = -1, y0 = f.High, y1 = -1;
            float seed = Chance(body.Its, 37) * 8f, lies = Mathf.Clamp(body.Along.y / Mathf.Max(0.35f, Mathf.Abs(body.Along.x)) * Mathf.Sign(body.Along.x), -1.5f, 1.5f);
            // Where her side ends before the sheet does, at her stem or her transom, the sheet ends there too: it thins
            // toward that end and its edge is torn, no cut down through it.
            int starts = 0, stops = body.Columns - 1;
            while (body.Stands && starts < stops && _columns[b * MaxColumns + starts].None) starts++;
            while (body.Stands && stops > starts && _columns[b * MaxColumns + stops].None) stops--;
            // The sheet that climbs her is in it too: thin at its edge, thinner as it falls.
            for (int c = 0; body.Stands && c < body.Columns; c++)
            {
                ref Column k = ref _columns[b * MaxColumns + c];
                if (k.None || k.Tip <= k.Foot) continue;
                float q = Across(c, body.Columns), holds = (0.95f + 0.45f * Mathf.Min(1f, body.Shove / WholeSide)) / (1f + (1.6f + 2.5f * Mathf.Abs(body.Out.x)) * body.Loose);
                // It does not stand on her paint: it is thrown off her, lies out over the sea at its foot, and goes out as it falls.
                float room = Below - 14f + Mathf.Min(0f, k.Low), off = Mathf.Min(k.Tip * 0.3f * (1f + 0.4f * ClothAt(seed + c * 0.4f, 5f)) + 60f * body.Loose, Mathf.Max(0f, room));
                int low = Mathf.RoundToInt(k.Low + Mathf.Min(0f, body.Out.y) * 60f * body.Loose * 0.8f) + Below, aside = (int)(body.Out.x * 60f * body.Loose * ClothAt(seed + c * 0.45f, 3f));
                bool on = c + 1 < body.Columns && !_columns[b * MaxColumns + c + 1].None;
                float toItsEnd = Mathf.Min(starts > 0 ? c - starts : CutThinsOver, stops < body.Columns - 1 ? stops - c : CutThinsOver);
                for (int y = (int)(k.Foot + Mathf.Min(0f, body.Out.y) * Mathf.Min(off, k.Tip * 0.45f)); y <= (int)k.Tip; y++)
                {
                    int from = Mathf.FloorToInt(Leans(k, body, q, y)), to = on ? Mathf.Clamp(Mathf.FloorToInt(Leans(_columns[b * MaxColumns + c + 1], body, Across(c + 1, body.Columns), y)) - 1, from, from + 2) : from, at = low + y;
                    if (at < f.From || at >= f.High - 1) continue;
                    float whole = toItsEnd >= CutThinsOver ? 1f : Mathf.Clamp01((toItsEnd + 1f) / CutThinsOver * 1.5f - 0.9f * ClothAt(seed + c * 0.3f, seed + (y - body.Flow) * 0.17f));
                    if (whole <= 0f) continue;
                    // Thick and thin run up through it with the water, and it is thinnest at its two ends.
                    float thick = (0.15f + 1.9f * ClothAt(seed + c * 0.42f, seed + (y - body.Flow) * 0.1f)) * Mathf.Min(1f, 0.3f + 2.4f * (1f - Mathf.Abs(q))) * whole;
                    int leans = aside + (int)(body.Out.x * Mathf.Max(0, y) * 0.55f * ClothAt(seed + y * 0.11f, seed + c * 0.3f));   // off her stem it flares, and not evenly
                    for (int x = Mathf.Max(1, from + leans + f.Wide / 2); x <= to + 1 + leans + f.Wide / 2 && x < f.Wide - 1; x++)
                    {
                        ref float m = ref _mass[at * f.Wide + x];
                        m = Mathf.Max(m, holds * thick * Mathf.Min(1f, 0.35f + 0.3f * (k.Tip - y)));   // one sheet: where its columns cross it is no thicker
                        if (x < x0) x0 = x;
                        if (x > x1) x1 = x;
                    }
                    if (at < y0) y0 = at;
                    if (at > y1) y1 = at;
                }
            }
            for (int n = body.First; n >= 0; n = _pieces[n].Next)
            {
                ref Piece p = ref _pieces[n];
                if (p.Size < FineBelow) { LayAPiece(p, body, ref f); continue; }
                float left = 1f - p.Age / p.Life, broad, tall, heavy, slant = 0f;
                if (p.Flat && p.Size > 1.3f) { broad = 1.5f * p.Size + 0.5f; tall = 0.9f * p.Size + 0.6f; heavy = 0.8f * Mathf.Min(1f, 1.6f * left); slant = lies; }
                else if (p.Flat) { broad = 1.8f; tall = 1.1f; heavy = 0.6f * left; }
                else { broad = 1.3f + 0.8f * p.Size; tall = broad + Mathf.Abs(p.Vy) * 0.012f; heavy = (p.Tone == 3 ? 1.05f : 0.8f) * Mathf.Min(1f, 0.4f + 1.5f * left); }
                if (p.Y + tall + 2f > body.Ceiling) continue;   // all of it
                float cx = p.X + f.Wide / 2, cy = p.Y + p.Low + (p.Flat ? p.X * body.Slope - 0.5f * tall : 0f) + Below, reach = tall + Mathf.Abs(slant) * broad;
                int ax = Mathf.Max(1, Mathf.CeilToInt(cx - broad)), bx = Mathf.Min(f.Wide - 2, (int)(cx + broad)), ay = Mathf.Max(f.From, Mathf.CeilToInt(cy - reach)), by = Mathf.Min(f.High - 2, (int)(cy + reach));
                if (ax > bx || ay > by) continue;
                for (int y = ay; y <= by; y++)
                    for (int x = ax; x <= bx; x++)
                    {
                        float u = (x - cx) / broad, v = (y - cy - (x - cx) * slant) / tall, off = 1f - u * u - v * v;
                        if (off > 0f) _mass[y * f.Wide + x] += heavy * off * off;
                    }
                if (ax < x0) x0 = ax;
                if (bx > x1) x1 = bx;
                if (ay < y0) y0 = ay;
                if (by > y1) y1 = by;
            }
            float opens = body.Age * 0.5f;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float m = _mass[y * f.Wide + x];
                    if (m == 0f) continue;
                    _mass[y * f.Wide + x] = 0f;
                    float takes = 0.2f + 0.65f * ClothAt(seed + x * 0.2f, seed + opens + (y - x * lies) * 0.27f);   // it tears along the side
                    if (m > takes) Dot(x, y, m > takes + 1.25f ? (byte)3 : m > takes + 0.35f ? (byte)2 : (byte)1, ref f);
                }
        }

        private void LayAPiece(in Piece p, in Body body, ref Field f)
        {
            if (p.Y + 2f + Mathf.Abs(p.Vy) * 0.035f > body.Ceiling) return;   // all its length
            float left = 1f - p.Age / p.Life;
            int x = Mathf.FloorToInt(p.X) + f.Wide / 2, y = Mathf.FloorToInt(p.Y + p.Low + (p.Flat ? p.X * body.Slope : 0f)) + Below;
            if (p.Flat)
            {
                int half = (int)(p.Size * (0.6f + left));
                for (int i = -half; i <= half; i++) Dot(x + i, y, p.Tone, ref f);
                return;
            }
            // Before the sheet itself it takes no light: only an edge and what flies free of it does.
            bool before = p.Tone == 3 && x > 0 && x < f.Wide && y >= 0 && y < f.High - 2 && _tones[(y + 1) * f.Wide + x] != 0 && _tones[(y + 2) * f.Wide + x] != 0;
            if (p.Size < Large || left <= 0.3f) Dot(x, y, before ? (byte)2 : p.Tone, ref f);
            if (p.Size < FineBelow) return;
            // Drawn out along its flight, the larger of them two pixels broad while they are young.
            int tall = Mathf.Abs(p.Vy) > 55f ? 2 : 1, back = p.Vy > 0f ? -1 : 1;
            byte tail = (byte)Mathf.Max(1, p.Tone - 1);
            if (p.Size >= Large && left > 0.3f)
            {
                // The few large ones: a lump with a light head, as long as it is quick.
                int half = p.Size > 2.2f ? 2 : 1, behind = 1 + (int)(Mathf.Abs(p.Vy) * 0.035f);
                for (int j = 0; j <= behind; j++)
                    for (int i = 0; i <= half; i++)
                        if (j < behind || (i > 0 && i < half) || half == 1 && i == 0) Dot(x + i - (int)(p.Vx * 0.012f * j), y + back * j, j == (back < 0 ? 0 : behind) && i == half / 2 ? p.Tone : tail, ref f);   // light along its top
                return;
            }
            for (int i = 1; i <= tall; i++) Dot(x - (int)(p.Vx * 0.012f * i), y + back * i, tail, ref f);
            if (p.Size * (0.5f + 0.5f * left) > 1.05f) { Dot(x + 1, y, tail, ref f); Dot(x + 1, y + back, tail, ref f); }
        }

        /// <summary>The foam it leaves on the water: an edge that goes outward and slows, breaks into arcs, and is gone.</summary>
        private void LayTheRing(int b, in Body body, ref Field f)
        {
            float fades = Fading(body), out_ = 1f + 6.5f * Mathf.Sqrt(body.Age) * Mathf.Min(1f, 0.5f + body.Half * 0.05f), seed = Chance(body.Its, 19) * 8f, gone = (body.Shade ? 0.52f : 0.5f) + 0.55f * fades;
            byte young = fades < 0.45f ? (byte)2 : (byte)1;
            if (body.Out == Vector2.zero)
            {
                float wide = body.Half + out_;
                int steps = Mathf.CeilToInt(wide * 6.5f);
                for (int i = 0; i < steps; i++)
                {
                    float turn = i * 2f * Mathf.PI / steps, along = turn * 1.2732f;   // eight hills round it
                    if (ClothAt(seed + along, seed + body.Age * 0.35f) < gone || ClothAt(seed * 2f + along * 1.6f, seed + 7f) < 0.5f + 0.2f * fades) continue;   // never a whole ring
                    float r = wide * (0.84f + 0.32f * ClothAt(along, seed + 3f)), x = Mathf.Cos(turn) * r, y = Mathf.Sin(turn) * r * 0.6f;
                    if (y > 0f && Mathf.Abs(x) < body.Half + 1f) continue;   // the thing stands before it
                    Dot(Mathf.FloorToInt(x) + f.Wide / 2, Mathf.FloorToInt(y + x * body.Slope) + Below, young, ref f);
                    if (ClothAt(seed + along, seed + body.Age * 0.35f) > gone + 0.12f) Dot(Mathf.FloorToInt(x * 0.92f) + f.Wide / 2, Mathf.FloorToInt(y * 0.92f + x * body.Slope) + Below, young, ref f);
                    if (ClothAt(seed + along * 2f, seed + body.Age * 0.35f) > gone + 0.25f) Dot(Mathf.FloorToInt(x * 0.78f) + f.Wide / 2, Mathf.FloorToInt(y * 0.78f + x * body.Slope) + Below, 1, ref f);
                }
                return;
            }
            for (int c = 0; c < body.Columns; c++)
            {
                ref Column k = ref _columns[b * MaxColumns + c];
                if (k.None) continue;
                float weave = ClothAt(seed + c * 0.17f, seed + body.Age * 0.35f);
                if (weave < gone) continue;
                float far = out_ * (0.4f + 0.8f * ClothAt(c * 0.23f, seed + 5f));
                int x = Mathf.FloorToInt(k.X + body.Out.x * far) + f.Wide / 2, y = Mathf.FloorToInt(k.Low + Mathf.Min(0f, body.Out.y) * far * 0.8f + k.X * body.Slope) + Below;
                Dot(x, y, young, ref f);
                if (body.Shade) continue;   // in the surf it is one white more
                if (weave > gone + 0.1f) Dot(x, y + 1, young, ref f);
                if (weave > gone + 0.22f) Dot(x, y + 2, 1, ref f);
            }
        }

        /// <summary>A dark tone round it, one pixel over and beside and two under, where nothing of it is.</summary>
        private void Darken(ref Field f)
        {
            const byte dark = 4, new_ = 5;
            int x0 = Mathf.Max(1, f.X0 - 1), x1 = Mathf.Min(f.Wide - 2, f.X1 + 1), y0 = Mathf.Max(f.From, f.Y0 - 2), y1 = Mathf.Min(f.High - 2, f.Y1 + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int at = y * f.Wide + x;
                    if (_tones[at] != 0) continue;
                    if (Is(at - 1) || Is(at + 1) || Is(at - f.Wide) || Is(at + f.Wide) || (y + 2 < f.High && Is(at + 2 * f.Wide))) _tones[at] = new_;
                }
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (_tones[y * f.Wide + x] == new_) _tones[y * f.Wide + x] = dark;
            f.X0 = x0; f.X1 = x1; f.Y0 = y0; f.Y1 = y1;
            bool Is(int at) => _tones[at] >= 1 && _tones[at] <= 3;
        }
    }
}