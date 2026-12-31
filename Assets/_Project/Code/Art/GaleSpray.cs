using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The sea breaking on what stands or floats in it, and the lamps its spray crosses.</b> At every wall, pile, shore,
    /// rock, buoy and hull in the picture the DRAWN sea is read each frame. Where its surface comes up through the still
    /// level and goes on rising, it breaks there, and only then; along a pier each post meets the crest in its turn. How
    /// high it is thrown is that wave's own: how high its crest stands and how fast it came up
    /// (<see cref="SplashMath.Throw"/>), how squarely it comes on, what it strikes. A low wave laps, a middle one slaps, a
    /// rare high one comes over. No clock and no wind decides it: the wind only leans it and carries the drops.
    ///
    /// <para><b>What is thrown up is alive</b> (<see cref="SplashWater"/>): pieces of water pushed up while the surface rises,
    /// joined into tongues, torn, falling, running down. It starts where the water meets the thing NOW: low on a wall at
    /// low water, round each pile where the sea runs under a pier. What is thrown no higher than the edge stands above the
    /// water (<see cref="SplashMath.Freeboard"/>) falls back; what clears it comes over, falls on the planks and lies there
    /// a moment.</para>
    ///
    /// <para>It is water, not sparks: cool, dim, never turned off the pixel grid. It sorts with the world, so a boat
    /// lying against the wall is in front of what breaks on it, and it is darkened and lit as the world is. None is
    /// drawn over a room whose roof is cut away, and it hangs still in a pause.</para>
    ///
    /// <para>A lamp on a fixed post does not swing, so in a gale its light is what moves. A lamp away from the water is
    /// left alone.</para>
    ///
    /// <para>A picture only: it reads the published sea, the wind, the water level and the ground, changes neither the sea
    /// nor its shader, and saves nothing. Fixed pools for every kind, no allocation once they are built.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]   // after the sea is published, and the hulls and buoys have been drawn where they lie this frame
    public sealed partial class GaleSpray : MonoBehaviour
    {
        /// <summary>A loose bit of wet: a run torn off down the wind, or a lump that comes over an edge.</summary>
        private struct Streak
        {
            public bool Alive;
            public Vector2 Ground;      // the point of the water it flies above, as drawn
            public Vector2 Velocity;    // over the water
            public float Up, Rising;    // metres above the water it was thrown from
            public float Gravity, Age, Life, Solid;
            // The edge it was thrown up against: which way is over it, how far over it has come, how high it stands.
            public Vector2 In;
            public float Past, Edge;
            public Meets At;
            public bool Over, Lies, Clears;   // Clears: thrown to come over, so it goes up before it goes in
            public int Order;

            public Vector2 Pos => new Vector2(Ground.x, Ground.y + Up * IsoGround.HeightScale);
            public Sprite Shape;
            public int Lump, Size;   // above 0: a lump, and which one; how much water it is
            public bool OverHer;     // thrown up over a rail: it may fly over a deck
        }

        /// <summary>What a drop comes up against: nothing, a wall, a pier's piles, or a wall that faces away and hides it.</summary>
        private enum Meets : byte { Nothing, Wall, Piles, FarSide }

        /// <summary>The surface of the sea at one spot, followed from frame to frame.</summary>
        private struct Swell
        {
            public bool Known, On;      // On: it has come up through the still level and rises yet
            public float H;             // how high it stands, as drawn
            public float Quick, Crest;  // of this rise: the fastest, and the highest so far
            public int Its;             // the number all chances of this strike come from
            public int Body;            // above 0: what it throws up
            public bool Let;            // it was looked at and lets this thing be
            public int Told;            // the last break in the time it knows of
        }

        /// <summary>How the sea runs in to a place: its shelter there, and how deep the water. Neither changes quickly.</summary>
        private struct Reach
        {
            public Vector2 At;          // the ground the water is drawn over where it meets the thing: its foot on the screen
            public Vector2 Out;         // where a sea has water enough to run in from; left empty, the same spot
            public float Floor, OutFloor, LookAgain;
            public float RunsUp;        // how much of a sea from there still comes on over the shallows, where the drawn surface lies down
            public bool Fresh;          // looked at this very step: the surface there may have moved without a wave
            public SplashSea.Shares Shares, OutShares;   // of the water at its foot; of that it runs in from
            public SplashSea.Shore Shore;
        }

        /// <summary>A stretch of the water's edge a yard and a half long, or one pile, that a sea can break on.</summary>
        private struct Place
        {
            public bool Known;
            public Vector2Int Cell;     // the square of ground it lies in: always the same place for the same water
            public Vector2 At, Along;   // on the edge, and the way the edge runs
            public Meets Edge;
            public IStruckDeck Deck;    // null on a shore
            public float DeckHigh, Round;   // how high it stands; half a pile's width, 0 along a wall
            public float Slope;         // a shore: 0 a beach, 1 a sheer cliff
            public float Corner;        // above 1: it stands out, and the sea is driven up it harder
            public Reach Sea;           // the water in front of it
            public Swell Swell;
            // As it is being struck: where the water is drawn, how high the edge stands above it, how high it is thrown.
            public Vector2 Water;
            public float Freeboard, Throw;
            public int Order;
            public Vector2 In => new Vector2(Along.y, -Along.x);
        }

        /// <summary>One sea on one thing, while anything of it is left.</summary>
        private struct Thrown
        {
            public Place From;
            public int Hull, Spot;      // below 0: not on a hull
            public float Share, Most;   // of a wave's throw, on this thing; and the highest it may go here
            public float TearDue, OverDue, Redraw;
            public int Strike;          // which one in the list
            public bool Large;
            public int Fed;             // for so many steps yet the sea is known to push
            public float Since, Crest;  // how long since its own turn; the highest its sea stood
            public Vector2 Off;         // on a hull: where its foot lies from her middle
            public bool Quiet;          // on a hull whose house is cut open: the wind takes none of it, it would be seen in the room
            public bool Near;           // on a hull: on the side toward us
            public float Shift;         // on a hull: so far from its spot along her, as a share of her: no two seas meet her at one place
            public bool Stays;          // its foot does not ride the surface: the picture of what it broke on is cut at one height for every wave
            public float Lift, LiftWas, Climbs;   // how high the surface carries its foot now; at its last turn, and how fast it goes
            public float Afloat;        // the lift its foot was found with: it lies on a thing that floats
            public Vector2 Foot => new Vector2(From.Water.x, From.Water.y + (Stays ? 0f : Lift - Afloat));
            public Vector2 Way;         // of the hull it is on
            public float Bow;           // 1 at her stem, where it comes up over her rail and blows aft
            public Color Wet, WetMiddle, WetDark, WetDeep;   // the foam and the water of that spot
            public Color Colour;
            public bool Lit;            // lamps pool on it: its colours are laid square by square
        }

        /// <summary>What broke lately (tests, plates).</summary>
        public struct Strike
        {
            public Vector2 At;          // where it was read
            public double When;
            public float Crest, Throw;  // the highest the surface came, and the highest it was thrown, in metres
            public int Kind;            // 0 an edge, 1 a hull, 2 a rock, 3 a buoy
        }

        private const float GamePixelsPerMetre = PixelPuffs.PixelsPerMetre;
        private static readonly float HeightPixels = PixelPuffs.PixelsPerMetre * IsoGround.HeightScale;
        private const float SlowTickSeconds = 0.5f;
        private const int MaxLamps = 24, MaxPlaces = 96, LooksPerTick = 3, MadePerTick = 24, FieldsPerTick = 4, ReachesPerTick = 3;
        private const float FarthestLook = 8f, CellMetres = 1.5f, SeaMargin = 4f, ReachSeconds = 3f;
        private const float JumpSeconds = 5f, LongestStep = 0.25f;
        // How hard it hits: a sea that only passes along, one square on, and how much more at a corner that stands out.
        private const float Glancing = 0.45f, SquareOn = 1.1f, AtACorner = 1.35f, CornerMetres = 1.1f;
        private const float CrestPerQuick = 0.35f;   // about how high a surface that comes up so fast will come
        private const float FacesAway = -0.3f;       // an edge whose dry side lies down the screen hides its own foot
        private const float LumpGravity = 7.8f, ShortestLife = 0.18f, UnderThePier = 0.3f, LeastRise = 0.06f, LeastThrow = 0.09f;
        private const float OffTheEdge = 0.6f, TallestDrawnWall = 8f, FullyOver = 1.5f, OverPerSecond = 38f;
        private const float LeanPerWind = 2.3f;      // pixels a second each second, for every metre a second of wind
        private const float PostHalf = 5f, StretchHalf = 21f, HullHalf = 34f, RedrawSeconds = 1f / 30f;
        private const float FewSharesTearing = 8f;   // about how many places tear at once in a gale
        // The runs, drawn once: every way a streak can lie, in a few lengths (shares of the longest).
        private const int Ways = 16;
        private const int DropPixels = 3;
        private static readonly float[] Lengths = { 0.35f, 0.5f, 0.75f, 1f };
        // What comes over an edge: solid lumps of wet, game pixels across, breaking up smaller as they go.
        private const int LumpCell = 18, LumpShapes = 3;
        private static readonly string[] Lumps =
        {
            // Lying on the planks: flat; and the last of it.
            "...#######...#../.############.../###############./..##########..##/.....####......", "....######..../.############./########..####/..######......", ".#..#####.../..#########./###########./...######.##",
            "##", "#", "#/#",
        };
        // In the air a bit of water is as long as it is quick, and round where it turns: its size is its own, its shape its speed's.
        private const int DropAxes = 8;
        private static readonly float[] DropHalf = { 0.5f, 1f, 1.6f, 2.4f }, DropLong = { 0f, 1.1f, 2.4f, 4.2f }, DropQuick = { 45f, 95f, 160f };
        private Streak[] _pool;
        private SpriteRenderer[] _renderers;
        private Sprite[] _runs;      // [way * Lengths + length], then one drop per way
        private Sprite[] _lumps, _drops;   // lying; and in the air [(size * lengths + length) * DropAxes + way]
        private Texture2D _sheet;
        private int _longest;
        private float _nextSlowTick;
        private float _seconds;      // its own running time: it stops when the game does
        private int _cursor, _salt, _look, _made, _alive;
        private double _was;         // the game's clock, a step ago
        private bool _seaInSight;

        // What is alive, and the fields it is set out in: a small one for each, large ones lent to what is thrown high.
        private const int LargeFields = 20;
        private readonly SplashWater _water = new SplashWater();
        private readonly Thrown[] _thrown = new Thrown[SplashWater.MaxBodies];
        private readonly SpriteRenderer[] _bodies = new SpriteRenderer[SplashWater.MaxBodies];
        private readonly Texture2D[] _fields = new Texture2D[SplashWater.MaxBodies + LargeFields];
        private readonly Sprite[] _shapes = new Sprite[SplashWater.MaxBodies + LargeFields];
        private readonly int[] _lent = new int[SplashWater.MaxBodies];   // the large field a body has, or below 0
        private readonly bool[] _out = new bool[LargeFields];
        private readonly RectInt[] _boxes = new RectInt[SplashWater.MaxBodies];
        private readonly RectInt[] _inked = new RectInt[SplashWater.MaxBodies + LargeFields];   // what each field holds now
        private readonly Color32[] _lit = new Color32[CellsAcross * CellsUp * SplashWater.Tones];   // the flat colours, square by square, where lamps pool
        private readonly Color[] _wet = new Color[CellsAcross * CellsUp];
        private int _madeFields;
        private const int LitCell = 12, CellsAcross = (SplashWater.LargeWide + LitCell - 1) / LitCell, CellsUp = (SplashWater.LargeHigh + LitCell - 1) / LitCell;

        // While the game runs quickly each thing has its turn every other step: half the work in each, and no beat to be seen.
        private const float QuickStep = 1f / 45f, SpentRedrawSeconds = 1f / 12f, ToTheHollow = 0.5f;
        private readonly float[] _since = new float[2];
        private int _turn;
        private bool _allTurn;
        private int _break;
        private bool Turns(int i) => _allTurn || (i & 1) == _turn;

        // The sea as it is drawn this frame.
        private PackedWaveField _field;
        private DisplacedSeaState _drawn;
        private bool _displaced;
        private Vector2 _seaWay;     // the way most of it runs
        private readonly float[] _waveWas = new float[WaveTrains.MaxTrains], _phaseWas = new float[WaveTrains.MaxTrains];   // each of its waves, and how far it had come
        private float _quickest;     // no surface made of these waves can come up faster than this
        private float _level;        // of the water, now
        private int _reaches;        // how many were looked at this step

        private readonly Strike[] _strikes = new Strike[64];

        // Lamps standing by the water, refreshed on the slow tick.
        private readonly SceneLight[] _lamps = new SceneLight[MaxLamps];
        private int _lampCount;

        private readonly Place[] _places = new Place[MaxPlaces];
        private ITidalTerrain _ground;   // of the region the places are in

        /// <summary>Places at the water's edge it can strike at now (tests, plates).</summary>
        public int PlaceCount { get; private set; }
        /// <summary>The last place on an edge to be struck: where the water is drawn there, how high the edge stands above
        /// it, and how high the sea was thrown (tests, plates).</summary>
        public Vector2 StruckAt { get; private set; }
        public float StruckFreeboard { get; private set; }
        public float StruckThrow { get; private set; }
        /// <summary>How many strikes there have been, and the last 64 of them by their number (tests, plates).</summary>
        public int StrikeCount { get; private set; }
        public Strike StrikeNumber(int n) => _strikes[n % _strikes.Length];
        /// <summary>What is on screen now: seas with anything left of them, and loose bits (tests, plates).</summary>
        public int Alive => _alive + _water.BodyCount;
        /// <summary>One sea on screen: where its foot lies, the box of what is drawn of it, and which strike it is (tests).</summary>
        public const int MostSeas = SplashWater.MaxBodies;
        public bool SeaAt(int i, out Vector2 foot, out Rect box, out int strike, out SpriteRenderer picture)
        {
            foot = default; box = default; strike = -1;
            picture = _bodies[i];
            if (picture == null || !picture.enabled) return false;
            const float pixel = 1f / GamePixelsPerMetre;
            foot = _thrown[i].Foot;
            strike = _thrown[i].Strike;
            box = new Rect((Vector2)picture.transform.position + new Vector2(_boxes[i].x, _boxes[i].y) * pixel, new Vector2(_boxes[i].width, _boxes[i].height) * pixel);
            return true;
        }
        /// <summary>How high the sea stands now under that one (tests).</summary>
        public float SeaUnder(int i) => _thrown[i].Lift;
        /// <summary>Everywhere the sea is read now, and how high it is held to stand there: at each edge and rock, and under each
        /// sea alive (then <paramref name="alive"/>). For holding it against the surface that is drawn (tests).</summary>
        public int WhereItReads(Vector2[] at, float[] lift, bool[] alive, float level)
        {
            int n = 0;
            void Add(in Reach sea, float high, bool lives)
            {
                if (n >= at.Length || sea.LookAgain <= 0f) return;
                at[n] = sea.At; lift[n] = high; alive[n++] = lives;
            }
            for (int i = 0; i < MaxPlaces; i++) if (_places[i].Known) Add(_places[i].Sea, Surface(_places[i].Sea, level, out _), false);
            for (int i = 0; i < _rockCount * RockSpots; i++) if (_rockSeas[i].LookAgain > 0f) Add(_rockSeas[i], Surface(_rockSeas[i], level, out _), false);
            for (int i = 0; i < SplashWater.MaxBodies; i++)
                if (_water.At(i).Alive && _thrown[i].Hull < 0) Add(_thrown[i].From.Sea, _thrown[i].Lift, true);
            return n;
        }
        /// <summary>Live pieces of water now (tests, plates).</summary>
        public int PieceCount => _water.Alive;
        /// <summary>Lamps the spray is crossing (tests, plates).</summary>
        public int LampCount => _lampCount;
        public SceneLight LampAt(int i) => i >= 0 && i < _lampCount ? _lamps[i] : null;

        private static bool _installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("GaleSpray") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<GaleSpray>();
        }

        private void OnEnable() => EventBus.Subscribe<RegionReported>(OnRegion);

        private void OnDisable()
        {
            EventBus.Unsubscribe<RegionReported>(OnRegion);
            ForgetThePlaces();
        }

        private void OnRegion(RegionReported _) => ForgetThePlaces();

        /// <summary>Another region: what was struck, and what flew there, is not here.</summary>
        private void ForgetThePlaces()
        {
            Still();
            _ground = null;
            ForgetTheThings();
        }

        private void OnDestroy()
        {
            ForgetTheRuns();
            for (int i = 0; i < _fields.Length; i++) { Drop(_shapes[i]); Drop(_fields[i]); }
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>One step. Public so a test can walk it without waiting on frames.</summary>
        public void Tick(float dt)
        {
            // In a pause the air stands with the sea; behind the title's own picture there is none of it at all.
            if (GameServices.Clock != null && GameServices.Clock.IsPaused)
            {
                if (ShellFlow.AtTitle && (Alive > 0 || _lampCount > 0 || PlaceCount > 0)) ForgetThePlaces();
                return;
            }

            GaleLookSettings look = GameServices.GaleLook;
            SplashSettings splash = GameServices.Splash;
            if (!PoolReady(Mathf.Max(1, look.StreakCount), Mathf.Clamp(look.StreakPixels, 4, 32))) return;   // built a few at a time, calm or not
            _seconds += dt;
            var env = GameServices.Environment;
            Camera cam = env != null && GameServices.Clock != null ? AmbientGlobals.ResolveCamera() : null;
            ITidalTerrain ground = GameServices.TidalTerrain;
            if (cam == null || ground == null || PlayerStorey.Indoors) { Rest(); return; }
            if (!ReferenceEquals(ground, _ground)) { ForgetThePlaces(); _ground = ground; }

            double now = GameServices.Clock.FlowSeconds;
            float passed = (float)(now - _was);
            _was = now;
            if (Mathf.Abs(passed) > JumpSeconds) Still();   // slept, or another day: what flew then is not here

            float level = _level = env.WaterLevelAt(GameServices.Clock.TotalSeconds);
            Vector2 centre = cam.transform.position;
            float halfHeight = cam.orthographic ? cam.orthographicSize : 8f;
            var half = new Vector2(halfHeight * cam.aspect, halfHeight);
            bool slow = _seconds >= _nextSlowTick;
            if (slow)
            {
                _nextSlowTick = _seconds + SlowTickSeconds;
                if (SplashSea.Follow()) LookAfreshEverywhere();
                _seaInSight = AnyWater(ground, level, centre, half + Vector2.one * SeaMargin);
            }
            if (!_seaInSight) { Rest(); return; }

            Vector2 wind = LocalWeather.Shade(env.Sample()).WindVector;
            float gale = look.Strength01(wind.magnitude);
            if (slow) { if (gale > 0f) FindLampsByTheWater(ground, level, look.LampWatersideMetres); else ForgetTheLamps(); }
            Vector2 dir = wind.normalized;
            for (int i = 0; i < _lampCount; i++)
            {
                SceneLight lamp = _lamps[i];
                if (lamp == null) continue;
                // The same gust reaches each lamp in its turn, down the wind.
                lamp.PassingSpray = look.LampSprayDim * gale * GaleBeat.Gust01(now - Vector2.Dot(lamp.WorldOrigin, dir) / 14f, GustSeed, look.GustSeconds);
            }

            for (int k = 0; k < LooksPerTick; k++) LookForAnEdge(splash, ground, level, centre, half);
            passed = ReadTheSea(passed);
            float step = passed > 1e-4f && passed <= LongestStep ? passed : 0f;
            if (passed > LongestStep || passed < -1e-3f)   // what a surface did meanwhile nobody saw: it is taken up afresh
            {
                _break++;
                _since[0] = _since[1] = 0f;
            }
            _allTurn = dt >= QuickStep;
            _turn ^= 1;
            _since[0] += step;
            _since[1] += step;
            for (int b = 0; b < SplashWater.MaxBodies; b++)
            {
                if (_thrown[b].Fed > 0) _thrown[b].Fed--;
                _water.At(b).Push = _thrown[b].Fed > 0 ? 1f : 0f;   // whoever still rises says so again in its turn
            }
            if (step > 0f) MeetTheEdges(splash, ground, level, centre, half, now, env.WorldSeed);
            MeetTheThings(splash, ground, level, centre, half, step, now, env.WorldSeed, dt);
            if (step > 0f) for (int i = 0; i < 2; i++) if (Turns(i)) _since[i] = 0f;

            DrawTheBodies(look, splash, level, wind, gale, centre, half, dt);
            DrawTheLoose(look, splash, dt);
        }

        private const int GustSeed = 71;

        /// <summary>A roof overhead, no sea to be seen: nothing is looked for and nothing drawn.</summary>
        private void Rest()
        {
            if (Alive == 0 && _lampCount == 0 && PlaceCount == 0) return;
            float next = _nextSlowTick;
            Still();
            _nextSlowTick = next;
        }

        /// <summary>Does the sea lie anywhere in this much of the world? Looked for on a coarse net.</summary>
        private static bool AnyWater(ITidalTerrain ground, float level, Vector2 centre, Vector2 half)
        {
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 11; x++)
                    if (ground.ElevationAt(centre + new Vector2((x / 5f - 1f) * half.x, (y / 3f - 1f) * half.y)) < level) return true;
            return false;
        }

        // ---- the sea as it is drawn --------------------------------------------------------------------

        /// <summary>Reads it, and answers how long it has run on since it was read last: by its own longest wave, for it is
        /// laid a moment before this and the frames are never even. Waves that are new are taken by the clock.</summary>
        private float ReadTheSea(float byTheClock)
        {
            _field = WaveFieldBridge.ReadPublishedField();
            _displaced = DisplacedSea.TryGet(out _drawn);
            _reaches = 0;
            Vector2 way = Vector2.zero;
            for (int i = 0; i < _field.Count; i++) { Vector4 t = _field.Train(i); way += new Vector2(t.x, t.y) * t.w; }
            _seaWay = way.sqrMagnitude > 1e-8f ? way.normalized : Vector2.zero;
            float longest = 0f, passed = byTheClock, most = 0f;
            for (int i = 0; i < _field.Count; i++)
            {
                Vector4 train = _field.Train(i);
                float phase = _field.Phase(i), turn = Mathf.Sqrt(WaveGravity * Mathf.Max(0f, train.z));
                most += train.w * turn;
                float turned = turn > 0f ? Mathf.Repeat(_phaseWas[i] - phase, 2f * Mathf.PI) / turn : 0f;
                // An old swell changes its length with the hour, and its phase with that: it tells no time.
                if (Mathf.Abs(train.z - _waveWas[i]) < 1e-6f && 1f / Mathf.Max(1e-4f, train.z) > longest && Mathf.Abs(turned - byTheClock) < LongestStep) { longest = 1f / train.z; passed = turned; }
                _waveWas[i] = train.z;
                _phaseWas[i] = phase;
            }
            _quickest = most * (_displaced ? _drawn.Exaggeration : 1f) * SharpCrests;
            _hullField = HullWaves.Field;
            HullWaveSettings hulls = _hullField != null && _hullField.Count > 0 ? GameServices.HullWaves : default;
            if (!hulls.Enabled || hulls.DrawnLift <= 0f) _hullField = null;
            _hullSpread = hulls.SpreadMetres;
            _hullLift = hulls.DrawnLift;
            return passed;
        }

        private HullWaveField _hullField;   // the waves the hulls have laid; null: none are drawn
        private float _hullSpread, _hullLift;

        /// <summary>How high the surface stands above the still level at a spot, in metres as it is drawn.</summary>
        private float Surface(in Reach at, float level, out Vector2 slope) => Surface(at, level, out slope, out _);

        /// <summary>The same, and what of it comes on: over shallows, where the drawn surface lies down flat, a sea from deeper
        /// water runs in yet.</summary>
        private float Surface(in Reach at, float level, out Vector2 slope, out float comes)
        {
            float raw = SplashSea.Height(at.At, in _field, _displaced ? _drawn.FreqScale : 1f, in at.Shares, in at.Shore, out slope);
            float fade = Fade(level - at.Floor), more = at.RunsUp > 0f ? Mathf.Max(fade, at.RunsUp * Fade(level - at.OutFloor)) : fade;
            float high = raw * (_displaced ? _drawn.Exaggeration : 1f), hulls = OfTheHulls(at.At, 0), drawn = (high + hulls) * fade;
            if (more > fade) high = SplashSea.Height(at.At, in _field, _displaced ? _drawn.FreqScale : 1f, in at.OutShares, in at.Shore, out _) * (_displaced ? _drawn.Exaggeration : 1f);
            comes = (high + hulls) * more;
            return drawn;
        }

        /// <summary>At a point of a hull: her shelter and depth, the point's own shore. Her own waves are no sea to her.</summary>
        private float Surface(Vector2 at, in Hull hull, float level)
        {
            SplashSea.Shore shore = hull.Sea.Shore.Metres < SplashSea.Reach + NearAShore ? SplashSea.ShoreAt(at) : hull.Sea.Shore;
            float raw = SplashSea.Height(at, in _field, _displaced ? _drawn.FreqScale : 1f, in hull.Sea.Shares, in shore, out _);
            float hulls = hull.Owner != 0 ? OfTheHulls(at, hull.Owner) : 0f;
            return (raw * (_displaced ? _drawn.Exaggeration : 1f) + hulls) * Fade(level - hull.Sea.Floor);
        }

        private float Fade(float depth) => _displaced ? ShoreFadeMath.Fade01(depth, _drawn.ShoreFadeBandMeters) : 1f;

        private float OfTheHulls(Vector2 at, int butHer) => _hullField == null ? 0f : _hullField.SampleHeight(at, _hullSpread, butHer) * _hullLift;

        private const float LeastOverTheCrest = 0.4f;   // of a throw is seen above the crest that made it, at the least
        private const float NearAShore = 20f;   // a hull's own length or so

        /// <summary>Looks at the shelter, the depth and the shore of a spot, now and then: a few a step, never all at once.</summary>
        private bool Look(ref Reach at, ITidalTerrain ground)
        {
            at.Fresh = false;
            if (_seconds < at.LookAgain) return true;
            if (_reaches >= ReachesPerTick) return at.LookAgain > 0f;   // what is known does a while longer
            _reaches++;
            Vector2 from = at.Out == Vector2.zero ? at.At : at.Out;
            at.Floor = ground.ElevationAt(at.At);
            at.OutFloor = ground.ElevationAt(from);
            // The sea drawn there has that spot's own shelter; what runs in over a shelf has that of the water it comes from.
            at.Shares = SplashSea.SharesOf(GameServices.FetchAt(at.At), in _field);
            at.OutShares = from == at.At ? at.Shares : SplashSea.SharesOf(GameServices.FetchAt(from), in _field);
            at.Shore = SplashSea.ShoreAt(at.At);
            at.Fresh = true;
            at.LookAgain = _seconds + ReachSeconds;
            return true;
        }

        /// <summary>Which way the sea comes there: the way most of it runs, and near land the way in.</summary>
        private Vector2 WayOfTheSea(in SplashSea.Shore shore) =>
            shore.Turned <= 0f || _seaWay == Vector2.zero ? _seaWay : (_seaWay * (1f - shore.Turned) - shore.Offshore * shore.Turned).normalized;

        private void LookAfreshEverywhere()
        {
            _break++;
            for (int i = 0; i < MaxPlaces; i++) _places[i].Sea.LookAgain = 0f;
            for (int i = 0; i < _rockSeas.Length; i++) _rockSeas[i].LookAgain = 0f;
            for (int i = 0; i < _floatSeas.Length; i++) _floatSeas[i].LookAgain = 0f;
            for (int i = 0; i < _hulls.Length; i++) _hulls[i].Sea.LookAgain = 0f;
        }
        /// <summary>Follows the surface at one spot. True while it is up through the still level and rising: that is a sea
        /// breaking there. A thing that moves of itself makes the height flicker: with some slack the sea is over only when it has
        /// fallen by that share of its crest.</summary>
        private bool Rises(ref Swell w, float h, bool fresh, float dt, int key, double now, float slack = 0f)
        {
            if (!w.Known) { w = new Swell { Known = true, H = h, Told = _break }; return false; }
            if (w.Told != _break) { w.Told = _break; w.H = h; if (h <= 0f) w.On = false; return w.On; }
            if (fresh && !(w.H <= 0f && h > 0f)) { w.H = h; return w.On; }
            float quick = fresh ? 0f : Mathf.Min((h - w.H) / dt, _quickest);
            bool under = w.H <= 0f;
            w.H = h;
            if (w.On)
            {
                if (slack > 0f ? h < w.Crest * (1f - slack) : quick <= 0f) w.On = false;
            }
            else if (under && h > 0f)
            {
                w.On = true;
                w.Quick = w.Crest = 0f;
                w.Body = 0;
                w.Let = false;
                w.Its = Mix(key, (int)((long)System.Math.Floor(now * 2.0) & 0x3fffffff));
            }
            if (!w.On) return false;
            w.Quick = Mathf.Max(w.Quick, quick);
            w.Crest = Mathf.Max(w.Crest, h);
            return true;
        }

        /// <summary>How high this sea is thrown by now up a sheer wall it meets square on, in metres.</summary>
        private static float ThrowOf(in Swell w, in SplashSettings splash) =>
            SplashMath.Throw(splash, Mathf.Max(w.Crest, w.Quick * CrestPerQuick), w.Quick, 1f);

        /// <summary>The sea goes on pushing at what it has thrown up.</summary>
        /// <param name="lift">How high the surface has carried the foot by now: so much less there is left to climb.</param>
        private void Feed(ref Swell w, float h, float up, float lift = 0f)
        {
            int b = w.Body - 1;
            if (b < 0 || !_water.At(b).Alive || _water.At(b).Its != w.Its) return;
            ref Thrown t = ref _thrown[b];
            float high = Mathf.Min(t.Most, up * t.Share);
            t.From.Throw = high;
            ref SplashWater.Body body = ref _water.At(b);
            body.Reach = Mathf.Max(high * HeightPixels - Mathf.Max(0f, lift) * GamePixelsPerMetre, LeastOverTheCrest * high * HeightPixels);
            body.Push = 1f;
            if (t.Hull >= 0) body.Shove = Mathf.Max(body.Shove, up * t.Share * HeightPixels);
            t.Fed = _allTurn ? 1 : 2;
            t.Crest = Mathf.Max(t.Crest, h);
            ref Strike s = ref _strikes[t.Strike % _strikes.Length];
            s.Crest = Mathf.Max(s.Crest, h);
            if (high <= s.Throw) return;
            s.Throw = high;
            if (s.Kind == 0) StruckThrow = high; else if (s.Kind == 1) HullThrow = high;
        }

        /// <summary>A sea begins to break: from here on it is alive. False: every body is in use, or it would lie over an open
        /// room.</summary>
        private bool Begin(ref Swell w, in Place from, int kind, int hull, int spot, float share, float most, float halfPixels, Vector2 outward, bool runsDown, Vector2 readAt, double now)
        {
            w.Let = true;
            float edge = from.Freeboard < 100f ? from.Freeboard * HeightPixels : 10000f;
            if (from.Round <= 0f && kind != 3) halfPixels *= Mathf.Lerp(0.7f, 1.2f, AmbientParticleMath.Hash01(w.Its, 23));   // one sea is broader than the next
            int b = _water.Begin(w.Its, Mathf.Min(halfPixels, kind == 1 ? HullHalf : StretchHalf), from.Round > 0f ? Vector2.right : from.Along, outward, runsDown, edge);
            if (b < 0) return false;
            if (_thrown[b].Large) GiveBack(b);   // it had only its foam left
            _water.At(b).Ring = kind == 3 || (kind == 0 && from.Edge != Meets.Nothing);   // on a shore and at its rocks the shore's own foam lies already
            _water.At(b).Shade = kind == 2;
            _water.At(b).Leaves = kind == 1;
            w.Body = b + 1;
            _thrown[b] = new Thrown { From = from, Hull = hull, Spot = spot, Share = share, Most = most, Strike = StrikeCount };
            if (hull < 0) _thrown[b].Lift = _thrown[b].LiftWas = Surface(from.Sea, _level, out _);
            WetOfTheSpot(ref _thrown[b], _level - (hull < 0 ? from.Sea.Floor : _hulls[hull].Sea.Floor));
            _strikes[StrikeCount % _strikes.Length] = new Strike { At = readAt, When = now, Kind = kind };
            StrikeCount++;
            if (kind == 0) { StruckAt = from.Water; StruckFreeboard = from.Freeboard; StruckThrow = 0f; }
            return true;
        }

        // ---- the water's edge --------------------------------------------------------------------------

        /// <summary>
        /// One look for a place a sea can break on: from a chance point on screen, some way or other to where water meets
        /// something standing. What is remembered is the square of ground it was met in, so it does not matter which look
        /// came upon it. Which of them the sea comes on at, the sea says.
        /// </summary>
        private void LookForAnEdge(in SplashSettings splash, ITidalTerrain ground, float level, Vector2 centre, Vector2 half)
        {
            int salt = _look = (_look + 1) & 0xffffff;
            Vector2 p = centre + new Vector2((AmbientParticleMath.Hash01(salt, 13) * 2f - 1f) * half.x,
                                             (AmbientParticleMath.Hash01(salt, 31) * 2f - 1f) * half.y);
            float turn = AmbientParticleMath.Hash01(salt, 47) * 2f * Mathf.PI;
            bool dry = Stands(ground, level, p);
            Vector2 step = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 0.5f, far = p;
            float gone = 0f;
            while (gone < FarthestLook && Stands(ground, level, far) == dry) { far += step; gone += 0.5f; }
            if (gone >= FarthestLook) return;
            Vector2 wet = dry ? far : far - step, on = dry ? far - step : far;
            for (int i = 0; i < 4; i++)
            {
                Vector2 mid = (wet + on) * 0.5f;
                if (Stands(ground, level, mid)) on = mid; else wet = mid;
            }
            Vector2Int cell = CellOf(on);
            if (Holds(cell)) return;
            var place = new Place { Cell = cell };
            if (!Find(ref place, splash, ground, level)) return;
            if (place.Round > 0f)
            {
                // A pile is met from all about it: it is known by the square it stands in.
                Vector2 pile = place.At;
                cell = CellOf(pile);
                if (cell != place.Cell)
                {
                    if (Holds(cell)) return;
                    place = new Place { Cell = cell };
                    if (!Find(ref place, splash, ground, level) || (place.At - pile).sqrMagnitude > 0.25f) return;
                }
                for (int i = 0; i < MaxPlaces; i++) if (_places[i].Known && (_places[i].At - pile).sqrMagnitude < 0.25f) return;
            }
            int free = -1;
            for (int i = 0; i < MaxPlaces && free < 0; i++) if (!_places[i].Known) free = i;
            for (int i = 0; i < MaxPlaces && free < 0; i++) if (!InSight(i, centre, half)) free = i;
            if (free < 0) return;
            _places[free] = place;
        }

        private static Vector2Int CellOf(Vector2 at) => new Vector2Int(Mathf.FloorToInt(at.x / CellMetres), Mathf.FloorToInt(at.y / CellMetres));
        private static int CellKey(Vector2Int cell) => Mix(cell.x, cell.y);

        private bool Holds(Vector2Int cell)
        {
            for (int i = 0; i < MaxPlaces; i++) if (_places[i].Known && _places[i].Cell == cell) return true;
            return false;
        }

        /// <summary>The water's edge in one square of ground, as it lies now. False where there is none (any more), or none
        /// a sea could be seen to break on.</summary>
        private static bool Find(ref Place place, in SplashSettings splash, ITidalTerrain ground, float level)
        {
            place.Known = false;
            Vector2 p = new Vector2(place.Cell.x + 0.5f, place.Cell.y + 0.5f) * CellMetres;
            bool dry = Stands(ground, level, p);
            float near = float.MaxValue;
            Vector2 on = p;
            for (int k = 0; k < 4; k++)
            {
                var way = new Vector2(k == 0 ? 1f : k == 1 ? -1f : 0f, k == 2 ? 1f : k == 3 ? -1f : 0f);
                float same = 0f, other = CellMetres * 0.5f + 0.1f;   // a little over its border: an edge may lie right on it
                if (Stands(ground, level, p + way * other) == dry) continue;
                for (int i = 0; i < 5; i++)
                {
                    float mid = (same + other) * 0.5f;
                    if (Stands(ground, level, p + way * mid) == dry) same = mid; else other = mid;
                }
                if (other >= near) continue;
                near = other;
                on = p + way * (dry ? same : other);
            }
            if (near == float.MaxValue) return false;
            place.At = on;
            place.Along = WayOfTheEdge(ground, level, on, out place.Corner);
            place.Edge = Meets.Nothing;
            place.Deck = null;
            place.Round = place.Slope = 0f;
            if (!WhatStandsThere(ref place, splash, ground, level)) return false;
            ReadTheSeaAtItsFoot(ref place, ground, level);
            return place.Known = true;
        }

        /// <summary>The sea that breaks on it is the one drawn at its foot: down the screen from its edge by as much as the water
        /// lies under that. Where nothing but dry ground is behind the picture there, a step out from it. Over a shore it is
        /// known by the sea that has water enough to run in.</summary>
        private static void ReadTheSeaAtItsFoot(ref Place place, ITidalTerrain ground, float level)
        {
            MeetTheWater(ref place, level);
            Vector2 at = place.Water - place.In * 0.1f, off = at;
            for (float outward = 0.5f; outward <= 6f && ground.ElevationAt(at) >= level; outward += 0.5f) at = off - place.In * outward;
            Vector2 run = at;
            if (place.Deck == null)
                for (float outward = 0.5f; outward <= 6f && ground.ElevationAt(run) > level - ShoreDepth; outward += 1.5f) run = at - place.In * outward;
            if ((at - place.Sea.At).sqrMagnitude <= 0.01f && place.Sea.LookAgain > 0f) return;
            place.Sea.At = at;
            place.Sea.Out = run;
            place.Sea.RunsUp = place.Deck == null ? 1f : 0f;
            if (place.Sea.LookAgain > 0f) place.Sea.LookAgain = 0.001f;   // soon; till then what is known of it holds
        }

        private const float WaveGravity = 9.81f, SharpCrests = 1.46f;
        private const float ShoreDepth = 0.8f, MostOfTheSea = 1.5f;   // the rest of the sea has a say in which way one wave of it comes

        /// <summary>Every place in the picture and the sea at it. It breaks where the surface comes up, as hard as that wave is,
        /// and as squarely as it comes on.</summary>
        private void MeetTheEdges(in SplashSettings splash, ITidalTerrain ground, float level, Vector2 centre, Vector2 half, double now, int seed)
        {
            PlaceCount = 0;
            for (int i = 0; i < MaxPlaces; i++)
            {
                ref Place place = ref _places[i];
                if (!InSight(i, centre, half)) { place.Swell.Known = place.Swell.On = false; continue; }
                PlaceCount++;
                if (!Turns(i)) continue;
                if (place.Sea.LookAgain > 0f && _seconds >= place.Sea.LookAgain) ReadTheSeaAtItsFoot(ref place, ground, level);
                if (!Look(ref place.Sea, ground)) continue;
                float lift = Surface(place.Sea, level, out Vector2 slope, out float h);
                if (!Rises(ref place.Swell, h, place.Sea.Fresh, _since[i & 1], Mix(seed, CellKey(place.Cell)), now)) continue;
                float up = ThrowOf(place.Swell, splash);
                if (!place.Swell.Let && up >= LeastThrow) TryToBreak(ref place, splash, ground, level, slope, up, now);
                Feed(ref place.Swell, h, up, place.Edge != Meets.Nothing ? 0f : lift);
            }
        }

        private void TryToBreak(ref Place place, in SplashSettings splash, ITidalTerrain ground, float level, Vector2 slope, float up, double now)
        {
            // The tide may have left it, or covered it, since it was found.
            Swell w = place.Swell;
            if (!Find(ref place, splash, ground, level)) return;
            place.Swell = w;
            // A rising surface climbs toward where the wave comes from.
            Vector2 most = WayOfTheSea(place.Sea.Shore), comes = slope.sqrMagnitude > 1e-8f ? (most * MostOfTheSea - slope.normalized).normalized : most;
            float square = Vector2.Dot(comes, place.In);
            if (square <= (place.Round > 0f ? -0.35f : 0.05f)) { place.Swell.Let = true; return; }   // it runs off, not on
            float share = (place.Round > 0f ? splash.OffAPost : Mathf.Lerp(Glancing, SquareOn, square) * (place.Edge == Meets.Nothing ? Mathf.Lerp(splash.OffAShore, 1f, place.Slope) : 1f)) * place.Corner;
            if (up * share < LeastThrow) return;   // not yet
            MeetTheWater(ref place, level);
            bool far = place.Edge == Meets.FarSide;
            if (far && up * share <= place.Freeboard) return;
            Vector2 outward = place.Round > 0f ? Vector2.zero : -place.In;
            if (Begin(ref place.Swell, place, 0, -1, 0, share, splash.HighestThrow, place.Round > 0f ? PostHalf : StretchHalf, outward, place.Edge != Meets.Nothing, place.Sea.At, now)
                && place.Edge != Meets.Nothing) _thrown[place.Swell.Body - 1].Stays = true;   // a wall and a post are seen to end where the still water stands
        }

        /// <summary>Where the surface stands on it at this moment, and how far the edge stands above that.</summary>
        private static void MeetTheWater(ref Place place, float level)
        {
            float edgeY = place.At.y, waterY = place.At.y;
            if (place.Deck != null)
            {
                edgeY = place.Deck.DrawnEdgeY(place.At);
                waterY = place.Deck.DrawnWaterY(place.At, level);
            }
            else if (place.Edge != Meets.Nothing) waterY += TidalRide.ScreenRise(level, place.DeckHigh);
            place.Water = new Vector2(place.At.x, waterY);
            place.Freeboard = place.Edge == Meets.Nothing ? float.MaxValue : SplashMath.Freeboard(place.DeckHigh, level, edgeY, waterY);
            place.Order = EffectSorting.OrderAt(SortedEffect.WindSpray, place.At.y);
        }

        /// <summary>What the sea meets there: a pier's nearest pile, a wall, or the ground. False: nothing is seen struck.</summary>
        private static bool WhatStandsThere(ref Place place, in SplashSettings splash, ITidalTerrain ground, float level)
        {
            Vector2 inward = place.In, on = place.At;
            bool stands = StandableSurfaces.TryGetStruckDeckNow(on + inward * 0.05f, out IStruckDeck deck, out float high)
                          || StandableSurfaces.TryGetStruckDeckNow(on, out deck, out high);
            if (!stands && BehindAWall(ref place.At, level, out deck, out high, out bool hidden))
            {
                if (hidden) return false;   // shore under the planks of a pier: nobody sees it struck
                // The ground there is hidden by the face of a quay: it is the quay that is struck.
                stands = true;
                place.Along = Vector2.left;
                inward = place.In;
                on = place.At;
            }
            if (stands)
            {
                // A gangway, which tells no edge of its own, hangs clear over the water: nothing breaks on it.
                if (deck == null) return false;
                place.Deck = deck;
                place.DeckHigh = high;
                place.Edge = inward.y < FacesAway ? Meets.FarSide : Meets.Wall;
                if (!deck.OnPiles) return true;
                PileRow piles = splash.PilesOf(deck.Id);
                place.At = piles.Nearest(deck.Extent, on, inward);
                place.Round = piles.Radius;
                WayOfTheEdge(ground, level, place.At + inward * 0.05f, out place.Corner);
                if (place.Edge == Meets.Wall) place.Edge = Meets.Piles;
                return true;
            }
            // How steeply the ground stands up behind the water's edge: two metres in one is a cliff.
            place.Slope = Mathf.Clamp01((ground.ElevationAt(on + inward) - ground.ElevationAt(on)) * 0.5f);
            return true;
        }

        /// <summary>Is a point of the shore drawn over by the face of a quay that stands up the screen from it? Then the
        /// foot of that quay's edge is given instead. Hidden: it lies under the planks themselves.</summary>
        private static bool BehindAWall(ref Vector2 at, float level, out IStruckDeck deck, out float high, out bool hidden)
        {
            hidden = false;
            for (float up = 0.25f; up <= TallestDrawnWall; up += 0.5f)
            {
                var edge = new Vector2(at.x, at.y + up);
                if (!StandableSurfaces.TryGetStruckDeckNow(edge, out deck, out high)) continue;
                float off = up - 0.5f, on = up;   // its edge to a centimetre
                for (int i = 0; i < 6; i++)
                {
                    float mid = (off + on) * 0.5f;
                    if (StandableSurfaces.TryGetStruckDeckNow(new Vector2(at.x, at.y + mid), out _, out _)) on = mid; else off = mid;
                }
                edge.y = at.y + on;
                StandableSurfaces.TryGetStruckDeckNow(edge, out deck, out high);
                if (deck == null || at.y < deck.DrawnWaterY(edge, level) - 0.1f) return false;
                hidden = deck.OnPiles || at.y > deck.DrawnEdgeY(edge);   // under a pier the beach runs on, and what rose from it would be drawn over the planks
                if (hidden) return true;
                at = edge;
                return true;
            }
            deck = null; high = 0f;
            return false;
        }

        /// <summary>Which way the edge runs at a point of it, square to where the dry lies, and how much harder a sea hits it
        /// there than along a straight one: a corner that stands out is driven up from two sides.</summary>
        public static Vector2 WayOfTheEdge(ITidalTerrain ground, float level, Vector2 at, out float corner)
        {
            Vector2 dry = Vector2.zero;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (Stands(ground, level, at + d * 0.4f)) dry += d;
            }
            dry = dry.sqrMagnitude > 1e-4f ? dry.normalized : Vector2.up;
            int about = 0;   // from just inside it: 5 of 8 on a straight edge
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                if (Stands(ground, level, at + dry * 0.15f + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * CornerMetres)) about++;
            }
            corner = about <= 3 ? AtACorner : 1f;
            return new Vector2(-dry.y, dry.x);
        }

        private static bool Stands(ITidalTerrain ground, float level, Vector2 p) =>
            ground.ElevationAt(p) > level || StandableSurfaces.TryGetDeckElevationNow(p, out _);

        /// <summary>Known, and on screen.</summary>
        private bool InSight(int i, Vector2 centre, Vector2 half) =>
            _places[i].Known && Mathf.Abs(_places[i].At.x - centre.x) <= half.x + 1f && Mathf.Abs(_places[i].At.y - centre.y) <= half.y + 1f;

        /// <summary>One number out of two, never below zero.</summary>
        private static int Mix(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
                h ^= h >> 15; h *= 0xC2B2AE3Du; h ^= h >> 13;
                return (int)(h & 0x3fffffff);
            }
        }

        // ---- what is loose -----------------------------------------------------------------------------

        /// <summary>The speed that carries a drop this high and no higher.</summary>
        private static float SpeedFor(float metres, float gravity) => Mathf.Sqrt(2f * gravity * Mathf.Max(0f, metres));

        /// <summary>A lump that clears the edge and comes down on the planks.</summary>
        private void ComeOver(in Place place, Vector2 dir, float windMs)
        {
            int salt = ++_salt;
            float a = AmbientParticleMath.Hash01(salt, 61) * 2f - 1f, b = AmbientParticleMath.Hash01(salt, 83), c = AmbientParticleMath.Hash01(salt, 97);
            Streak s = Off(place, a, b);
            s.Velocity = place.In * (0.5f + 1.3f * b) + place.Along * (a * 0.9f) + dir * (windMs * 0.05f * b);
            Rise(ref s, Mathf.Lerp(place.Freeboard, place.Throw, 0.1f + 0.7f * c), LumpGravity);
            s.Clears = true;
            s.Lump = 1 + salt % LumpShapes;
            float big = AmbientParticleMath.Hash01(salt, 101);
            s.Size = big < 0.45f ? 0 : big < 0.78f ? 1 : big < 0.94f ? 2 : 3;   // the small are many
            s.Shape = DropOf(s);
            s.Solid = 0.85f;
            Fly(s);
        }

        /// <summary>One run torn off it down the wind. Most are slow, heavy and gone by the edge; the few quick ones carry.</summary>
        private void TearOff(in GaleLookSettings look, in Place place, Vector2 dir, float windMs, bool overHer = false, bool overStone = false)
        {
            int salt = ++_salt;
            float a = AmbientParticleMath.Hash01(salt, 13) * 2f - 1f, b = AmbientParticleMath.Hash01(salt, 43),
                  quick = AmbientParticleMath.Hash01(salt, 89);
            quick *= quick;   // the slow are many
            float gravity = look.DropGravity / IsoGround.HeightScale;
            Streak s = Off(place, a * 0.8f, b);
            s.Velocity += dir * (windMs * (0.06f + 0.6f * quick));
            Rise(ref s, place.Throw * (0.1f + 0.5f * b) * (1f - quick), gravity);
            // Drawn out only as far as this wind draws it; over a deck and over dry stone it falls in drops.
            float drawn = quick * Mathf.Clamp01(windMs / DrawsOutFully);
            overHer &= place.Throw > HerRail;
            bool dot = overHer || overStone || drawn < 0.2f;
            var v = new Vector2(s.Velocity.x, s.Velocity.y + s.Rising * 0.5f * IsoGround.HeightScale);
            s.Shape = dot ? _runs[Ways * Lengths.Length + Way(v)]
                          : _runs[Way(v) * Lengths.Length + Mathf.Min(Lengths.Length - 1, (int)(drawn * Lengths.Length))];
            s.Solid = dot ? 1f : 0.85f;
            s.OverHer = overHer;
            if (s.OverHer)
            {
                s.Velocity *= 0.6f;   // it goes high and far: the heavy of it, not the quick
                s.Order += 3;         // she may be sorted higher before it is down
                Rise(ref s, place.Throw * (0.45f + 0.5f * b), gravity);
            }
            Fly(s);
        }

        /// <summary>A drop leaving what was struck, at the water: off a wall along its length, off a pile all round.</summary>
        private static Streak Off(in Place place, float a, float b)
        {
            var s = new Streak { In = place.In, At = place.Edge, Edge = place.Freeboard, Order = place.Order };
            if (place.Round > 0f)
            {
                float round = a * Mathf.PI;
                var way = new Vector2(Mathf.Cos(round), Mathf.Sin(round) * IsoGround.GroundDepthScale);
                s.Ground = place.Water + way * place.Round;
                s.Velocity = way * (0.35f + 0.9f * b);
            }
            else
            {
                s.Ground = place.Water + place.Along * (a * 0.7f);
                s.Velocity = place.In * -(0.15f + 0.5f * b) + place.Along * (a * 0.5f);
            }
            return s;
        }

        /// <summary>Up to so many metres, and down again to the water it came from.</summary>
        private static void Rise(ref Streak s, float metres, float gravity)
        {
            s.Gravity = gravity;
            s.Rising = SpeedFor(Mathf.Max(LeastRise, metres), gravity);
            s.Life = Mathf.Max(ShortestLife, 2.1f * s.Rising / gravity);
        }

        /// <summary>Into a free place in the pool; with none free it does not fly. What flies is never cut short.</summary>
        private void Fly(Streak s)
        {
            if (_alive >= _pool.Length) return;
            while (_pool[_cursor].Alive) _cursor = (_cursor + 1) % _pool.Length;
            s.Alive = true;
            _pool[_cursor] = s;
            _cursor = (_cursor + 1) % _pool.Length;
            _alive++;
        }

        private const float DrawsOutFully = 16f;   // m/s: a gale draws the longest runs
        private const float HerRail = 0.8f;   // so high above the water a drop is clear of her side

        /// <summary>A bit of water in the air, by its size and by how it flies now.</summary>
        private Sprite DropOf(in Streak s)
        {
            Vector2 v = new Vector2(s.Velocity.x, s.Velocity.y + s.Rising * IsoGround.HeightScale) * GamePixelsPerMetre;
            float quick = v.magnitude;
            int length = quick < DropQuick[0] ? 0 : quick < DropQuick[1] ? 1 : quick < DropQuick[2] ? 2 : 3;
            int way = ((Mathf.RoundToInt(Mathf.Atan2(v.y, v.x) / Mathf.PI * DropAxes) % DropAxes) + DropAxes) % DropAxes;
            return _drops[(s.Size * DropLong.Length + length) * DropAxes + way];
        }

        /// <summary>Which of the drawn ways a flight lies nearest to.</summary>
        private static int Way(Vector2 v)
        {
            int k = Mathf.RoundToInt(Mathf.Atan2(v.y, v.x) / Mathf.PI * Ways);
            return ((k % Ways) + Ways) % Ways;
        }

        /// <summary>Does any of it lie over a room whose roof is cut away?</summary>
        private static bool OverAnOpenRoom(Vector2 low, Vector2 size) =>
            ShownRoofedRooms.AnyCovers(low) || ShownRoofedRooms.AnyCovers(low + size) || ShownRoofedRooms.AnyCovers(low + size * 0.5f)
            || ShownRoofedRooms.AnyCovers(low + new Vector2(size.x, 0f)) || ShownRoofedRooms.AnyCovers(low + new Vector2(0f, size.y));

        // ---- drawing -----------------------------------------------------------------------------------

        /// <summary>The hour's own light on it, and never quite black: salt water is the last thing to go dark. The night is
        /// laid over it with the rest of the world, so it is drawn as much lighter as the night will take off it.</summary>
        private static Color WetIn(Color lift, in GaleLookSettings look, in SplashSettings splash, Color night, float inTheDark, Color byDay) =>
            UnderTheLamps(Within(byDay * night + look.WetInTheDark * inTheDark, byDay), night, lift, byDay, splash.BrightestByALamp * Mathf.Min(1f, look.WetByDay.maxColorComponent / byDay.maxColorComponent));   // foam or streak: by a lamp none is brighter than the other

        private const int PicturesPerStep = 12;   // sent to the card in one step at most; the rest wait for the next
        private int _sentFrom;

        /// <summary>Each sea that has broken, a step on: it follows what it broke on, throws up more while the surface rises,
        /// and is set out afresh in its turn. Out of sight it lives on and is not drawn.</summary>
        private void DrawTheBodies(in GaleLookSettings look, in SplashSettings splash, float level, Vector2 wind, float gale, Vector2 centre, Vector2 half, float dt)
        {
            Color night = AmbientGlobals.DayNightTint;
            float windMs = wind.magnitude;
            Vector2 dir = windMs > 0f ? wind / windMs : Vector2.zero;
            bool rooms = ShownRoofedRooms.Count > 0;
            int sent = 0;
            const float pixel = 1f / GamePixelsPerMetre, aside = SplashWater.LargeWide / 2 * pixel, above = (SplashWater.LargeHigh - SplashWater.Below) * pixel;
            _sentFrom = (_sentFrom + 1) % SplashWater.MaxBodies;
            for (int n = 0; n < SplashWater.MaxBodies; n++)
            {
                int b = (_sentFrom + n) % SplashWater.MaxBodies;   // another first each step: when many live, none is always the last
                if (!_water.At(b).Alive) continue;
                ref Thrown t = ref _thrown[b];
                ref SplashWater.Body body = ref _water.At(b);
                bool turn = Turns(b) || t.Since == 0f;
                if (t.Hull >= 0)
                {
                    if (turn)
                    {
                        t.Off = OnHer(_hulls[t.Hull], t.Spot, level, out float higher, out _, t.Shift) - _hulls[t.Hull].Middle;
                        body.Ceiling = CeilingOn(_hulls[t.Hull], t.Spot, t.Shift, t.Near, higher);
                    }
                    t.From.Order = OrderOn(_hulls[t.Hull], t.Near, level);   // she is sorted anew as she rises and falls
                    t.From.Water = _hulls[t.Hull].Middle + t.Off;
                }
                else if (!turn) t.Lift = t.LiftWas + t.Climbs * (t.Since + dt);
                if (body.Push > 0f)
                {
                    // It is thrown from the surface as it stands now: that much nearer the edge, that much less still to go.
                    float risen = t.Stays ? 0f : Mathf.Max(0f, t.Lift - t.Afloat) / IsoGround.HeightScale;
                    Place from = t.From;
                    from.Water = t.Foot;
                    from.Throw = Mathf.Max(LeastOverTheCrest * from.Throw, from.Throw - risen);
                    if (from.Freeboard < 100f) from.Freeboard = Mathf.Max(0f, from.Freeboard - risen);
                    // Over a hull under way the wind blows aft.
                    Vector2 blows = wind - t.Way;
                    float hard = blows.magnitude;
                    Vector2 down = hard > 0f ? blows / hard : dir;
                    // What clears the edge comes over; what the wind can take it tears off.
                    if (from.Throw > from.Freeboard)
                        for (t.OverDue += dt * OverPerSecond * Mathf.Clamp01((from.Throw - from.Freeboard) / FullyOver + 0.15f); t.OverDue >= 1f; t.OverDue--) ComeOver(from, dir, windMs);
                    if (!t.Quiet) for (t.TearDue += dt * Mathf.Max(gale, t.Bow * Mathf.Clamp01((hard - 4f) / 12f)) * (1f + 2f * t.Bow) * look.StreaksPerSecond / FewSharesTearing * Mathf.Clamp01(from.Throw * 0.4f); t.TearDue >= 1f; t.TearDue--) TearOff(look, from, down, hard, t.Bow > 0f, _water.At(b).Shade);
                }
                t.Since += dt;
                t.Redraw -= dt;
                Vector2 foot = t.Foot, off = foot - centre;
                bool seen = Mathf.Abs(off.x) < half.x + aside && off.y < half.y + 1f && off.y > -half.y - above;
                SpriteRenderer r = _bodies[b];
                if (turn)
                {
                    body.Lean = (wind.x - t.Way.x) * LeanPerWind;
                    if (seen && t.Hull < 0) FollowTheSea(ref t, ref body, level);
                    if (!_water.Step(b, t.Since)) { GiveBack(b); continue; }
                    t.Since = 1e-6f;
                    if (seen && t.Redraw <= 0f && sent < PicturesPerStep)
                    {
                        sent++;
                        t.Redraw = _water.IsSpent(b) ? SpentRedrawSeconds : Mathf.Max(0f, t.Redraw + RedrawSeconds);
                        SetOut(b, ref t, look, splash, night);
                    }
                }
                RectInt box = _boxes[b];
                foot = new Vector2(Mathf.Round(foot.x * GamePixelsPerMetre) * pixel, Mathf.Round(foot.y * GamePixelsPerMetre) * pixel);
                if (!seen || box.width == 0 || (rooms && OverAnOpenRoom(foot + new Vector2(box.x, box.y) * pixel, new Vector2(box.width, box.height) * pixel))) { if (r.enabled) r.enabled = false; continue; }
                r.transform.position = foot;
                if (r.sortingOrder != t.From.Order) r.sortingOrder = t.From.Order;
                r.color = t.Colour;
                if (!r.enabled) r.enabled = true;
            }
        }

        /// <summary>Its foot rides the surface; and how that lies there, and how far it has gone back into the next hollow.</summary>
        private void FollowTheSea(ref Thrown t, ref SplashWater.Body body, float level)
        {
            t.Lift = Surface(t.From.Sea, level, out Vector2 slope, out float comes);
            t.Climbs = t.Since > 1e-3f ? Mathf.Clamp((t.Lift - t.LiftWas) / t.Since, -_quickest, _quickest) : 0f;
            t.LiftWas = t.Lift;
            body.Slope = slope.x * (_displaced ? _drawn.Exaggeration : 1f) * Fade(level - t.From.Sea.Floor);
            if (t.From.Freeboard < 100f) body.Edge = t.From.Freeboard * HeightPixels - (t.Stays ? 0f : t.Lift * GamePixelsPerMetre);
            if (body.Push <= 0f) body.Ebb = Mathf.Max(body.Ebb, Mathf.Clamp01(-comes / (ToTheHollow * Mathf.Max(0.1f, t.Crest))));
        }

        /// <summary>It is the sea's own water: light as its freshest foam, dark as the water of that spot churned up, and behind it
        /// that water as it lies. All of it is told by the sea that is drawn, so another sea colours another splash.</summary>
        private static void WetOfTheSpot(ref Thrown t, float depth)
        {
            if (SeaPalette.TryGet(out SeaPaletteState sea))
            {
                t.Wet = sea.Foam;
                t.WetDeep = sea.BodyAt(depth);
                t.WetDark = WakeFoamAgeing.LiftOf(t.WetDeep, sea);
            }
            else
            {
                t.Wet = GameServices.Splash.Foam;
                t.WetDeep = t.Wet * new Color(0.15f, 0.3f, 0.5f);
                t.WetDark = t.Wet * new Color(0.42f, 0.5f, 0.62f);
            }
            t.WetMiddle = Color.Lerp(t.Wet, t.WetDark, 0.5f);
        }

        private readonly Color32[] _flat = new Color32[SplashWater.Tones];

        /// <summary>Its flat colours, as shares of the lightest: that one the picture is tinted with.</summary>
        private void FlatColours(in Thrown t)
        {
            Color lightest = t.Wet;
            Color32 Of(Color c) => new Color(Mathf.Clamp01(c.r / Mathf.Max(0.01f, lightest.r)), Mathf.Clamp01(c.g / Mathf.Max(0.01f, lightest.g)), Mathf.Clamp01(c.b / Mathf.Max(0.01f, lightest.b)), 1f);
            // White water. Where it is thin what stands behind it is seen through it.
            _flat[1] = Thin(Of(Color.Lerp(t.WetDark, lightest, 0.5f)), 0.72f);
            _flat[2] = Thin(Of(Color.Lerp(t.WetMiddle, lightest, 0.4f)), 0.9f);
            _flat[3] = Of(t.Wet);
            _flat[4] = Thin(Of(t.WetDeep), 0.5f);
            static Color32 Thin(Color32 c, float solid) { c.a = (byte)(255f * solid); return c; }
        }
        /// <summary>The body in whole pixels, in a small field while it fits one, and in the light it stands in.</summary>
        private void SetOut(int b, ref Thrown t, in GaleLookSettings look, in SplashSettings splash, Color night)
        {
            if (!t.Large && !_water.FitsSmall(b))
                for (int i = 0; i < LargeFields; i++)
                    if (!_out[i]) { _out[i] = true; _lent[b] = i; t.Large = true; break; }
            int hidden = t.From.Edge == Meets.FarSide ? Mathf.CeilToInt(t.From.Freeboard * HeightPixels - (t.Stays ? 0f : t.Lift * GamePixelsPerMetre)) : int.MinValue;
            int field = t.Large ? SplashWater.MaxBodies + _lent[b] : b;
            int wide = t.Large ? SplashWater.LargeWide : SplashWater.SmallWide, high = t.Large ? SplashWater.LargeHigh : SplashWater.SmallHigh;
            RectInt laid = _water.Lay(b, wide, high, hidden);
            _boxes[b] = new RectInt(laid.x - wide / 2, laid.y - SplashWater.Below, laid.width, laid.height);
            System.Span<Color32> ink = _fields[field].GetRawTextureData<Color32>().AsSpan();   // written where it lies, never copied
            FlatColours(t);
            Color32[] flat = _flat;
            if (InTheLampsLight(ref t, laid, wide, look, splash, night, t.Wet, flat)) _water.Ink(ink, _lit, ref _inked[field], LitCell);
            else _water.Ink(ink, flat, ref _inked[field]);
            t.Colour.a = look.StreakAlphaLit;
            // Out of play thousands of steps can fall within one drawn frame, and no card can be sent that many pictures.
            if (Application.isPlaying) _fields[field].Apply(false, false);
            if (!ReferenceEquals(_bodies[b].sprite, _shapes[field])) _bodies[b].sprite = _shapes[field];
        }

        /// <summary>Its colour; and where lamps pool on it, the light of each square of it by itself: what flies by a lamp takes
        /// that lamp's light, and what is out of it stays dark.</summary>
        private bool InTheLampsLight(ref Thrown t, RectInt laid, int wide, in GaleLookSettings look, in SplashSettings splash, Color night, Color byDay, Color32[] flat)
        {
            const float pixel = 1f / GamePixelsPerMetre;
            Vector2 corner = t.Foot - new Vector2(wide / 2, SplashWater.Below) * pixel, low = corner + new Vector2(laid.x, laid.y) * pixel;
            Color most = LampPoolSystem.AnyDrawn && laid.width > 0 ? LampPoolSystem.LiftOver(low, low + new Vector2(laid.width, laid.height) * pixel) : Color.white;
            t.Lit = most.maxColorComponent > 1.001f;
            if (!t.Lit) { t.Colour = WetIn(Color.white, look, splash, night, splash.InTheDark, byDay); return false; }
            int across = SplashWater.CellsAcross(wide, LitCell);
            most = Color.black;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = laid.yMin / LitCell; y <= (laid.yMax - 1) / LitCell; y++)
                    for (int x = laid.xMin / LitCell; x <= (laid.xMax - 1) / LitCell; x++)
                    {
                        int at = y * across + x;
                        if (pass == 0)
                        {
                            low = corner + new Vector2(x, y) * (LitCell * pixel);
                            Color wet = _wet[at] = WetIn(LampPoolSystem.LiftOver(low, low + Vector2.one * (LitCell * pixel)), look, splash, night, splash.InTheDark, byDay);
                            most = new Color(Mathf.Max(most.r, wet.r), Mathf.Max(most.g, wet.g), Mathf.Max(most.b, wet.b), 1f);
                            continue;
                        }
                        var share = new Color(_wet[at].r / most.r, _wet[at].g / most.g, _wet[at].b / most.b, 1f);
                        for (int tone = 1; tone < SplashWater.Tones; tone++) _lit[at * SplashWater.Tones + tone] = (Color)flat[tone] * share;
                    }
            }
            t.Colour = most;
            return true;
        }
        private void GiveBack(int b)
        {
            if (_thrown[b].Large) _out[_lent[b]] = false;
            _thrown[b] = default;
            if (_bodies[b] != null && _bodies[b].enabled) _bodies[b].enabled = false;
        }

        private void DrawTheLoose(in GaleLookSettings look, in SplashSettings splash, float dt)
        {
            if (_alive == 0) return;
            Color night = AmbientGlobals.DayNightTint, unlit = WetUnlit(look, night);
            Color foam = SeaPalette.TryGet(out SeaPaletteState sea) ? sea.Foam : splash.Foam;
            foam *= new Color(0.93f, 0.94f, 0.95f);
            bool rooms = ShownRoofedRooms.Count > 0;
            const float pixel = 1f / GamePixelsPerMetre;
            for (int i = 0; i < _pool.Length; i++)
            {
                ref Streak s = ref _pool[i];
                SpriteRenderer r = _renderers[i];
                if (!s.Alive) continue;
                s.Age += dt;
                if (s.Age >= s.Life || !Flies(ref s, splash, dt))
                {
                    s.Alive = false;
                    _alive--;
                    if (r.enabled) r.enabled = false;
                    continue;
                }
                if (s.Lump > 0) s.Shape = !s.Lies ? DropOf(s) : _lumps[s.Lump - 1 + (s.Age < s.Life - 0.3f * splash.LiesOnDeckSeconds ? 0 : LumpShapes)];
                Vector2 size = s.Shape.bounds.size;
                Vector2 pos = s.Pos;
                var low = new Vector2(Mathf.Round((pos.x - size.x * 0.5f) * GamePixelsPerMetre) * pixel, Mathf.Round((pos.y - size.y * 0.5f) * GamePixelsPerMetre) * pixel);
                // Behind a wharf that faces away it is seen only above the edge.
                if (s.At == Meets.FarSide && !s.Over && low.y < s.Ground.y + s.Edge * IsoGround.HeightScale)
                {
                    if (r.enabled) r.enabled = false;
                    continue;
                }
                if (rooms && OverAnOpenRoom(low, size))
                {
                    s.Alive = false;
                    _alive--;
                    r.enabled = false;
                    continue;
                }

                // Short and flat: whole on, a touch thinner in its last fifth, gone.
                float edge = s.Lump == 0 && s.Age > s.Life * 0.8f ? 0.5f : 1f;
                Color colour = LampPoolSystem.AnyDrawn || s.Lump > 0 ? WetIn(LampPoolSystem.AnyDrawn ? LampPoolSystem.LiftOver(low, low + size) : Color.white, look, splash, night, s.Lump > 0 ? splash.InTheDark : 1f, s.Lump > 0 ? foam : look.WetByDay) : unlit;
                colour.a = look.StreakAlphaLit * s.Solid * edge;

                r.transform.position = new Vector3(low.x, low.y, 0f);
                if (r.sortingOrder != s.Order) r.sortingOrder = s.Order;
                if (!ReferenceEquals(r.sprite, s.Shape)) r.sprite = s.Shape;
                r.color = colour;
                if (!r.enabled) r.enabled = true;
            }
        }

        private static Color WetUnlit(in GaleLookSettings look, Color night)
        {
            Color wet = Within(look.WetByDay * night + look.WetInTheDark, look.WetByDay);
            return new Color(wet.r / Mathf.Max(0.05f, night.r), wet.g / Mathf.Max(0.05f, night.g), wet.b / Mathf.Max(0.05f, night.b), 1f);
        }

        /// <summary>One step of its flight. A wall holds it back till it is above the edge; over the edge it falls on the
        /// planks and lies there; anything else is gone when it is back in the sea.</summary>
        private bool Flies(ref Streak s, in SplashSettings splash, float dt)
        {
            if (s.Lies) return true;
            s.Rising -= s.Gravity * dt;
            s.Up += s.Rising * dt;
            if (s.Clears && !s.Over && s.Up < s.Edge && s.Rising > 0f) return true;
            s.Ground += s.Velocity * dt;
            Vector2 over = s.Ground;
            bool inHer = KeepOutOfTheHulls(ref s.Ground);   // up a hull's side, never down into her
            if (inHer && !s.OverHer && s.Up >= HerRail) return false;   // blown in over her rail: gone
            if (s.OverHer && !inHer && s.Past > 0f) return false;   // blown right over her: gone against the sea beyond
            if (inHer && s.OverHer)
            {
                s.Past = 1f;
                if (s.Up < HerRail && s.Rising < 0f) return false;   // on her deck, and gone
                if (s.Up >= HerRail) s.Ground = over;
            }
            if (s.At != Meets.Nothing)
            {
                s.Past += Vector2.Dot(s.Velocity, s.In) * dt;
                if (!s.Over && s.Past > 0f)
                {
                    if (s.Up >= s.Edge) s.Over = true;
                    else if (s.At == Meets.Piles) { if (s.Past > UnderThePier) return false; }
                    else { s.Ground -= s.In * s.Past; s.Past = 0f; }
                }
                else if (s.Over && s.Past <= 0f) s.Over = false;
                if (s.Over && s.Up <= s.Edge)
                {
                    s.Up = s.Edge;
                    s.Lies = true;
                    s.Life = s.Age + splash.LiesOnDeckSeconds;
                    s.Order = EffectSorting.OrderAt(SortedEffect.WindSpray, s.Pos.y);
                    return true;
                }
            }
            return s.Up >= 0f || s.Rising > 0f;
        }

        /// <summary>The colour to draw it in where lamps pool, so that what is SEEN, with the night laid over it and the lamps'
        /// light over that, is the wet in that light and never more than a share of what it is by day. The frame is held in
        /// linear light, and a pool multiplies there.</summary>
        internal static Color UnderTheLamps(Color wet, Color night, Color lift, Color byDay, float brightest) =>
            new Color(Under(wet.r, night.r, lift.r, byDay.r, brightest), Under(wet.g, night.g, lift.g, byDay.g, brightest), Under(wet.b, night.b, lift.b, byDay.b, brightest), 1f);

        private static float Under(float wet, float night, float lift, float byDay, float brightest)
        {
            float up = Mathf.Pow(Mathf.Max(1f, lift), 1f / 2.2f), dark = Mathf.Max(0.05f, night);
            float seen = Mathf.Max(wet, byDay * Mathf.Min(brightest, night * up));
            return seen / (dark * up);
        }

        /// <summary>Never brighter than it is by day: nothing here may glow.</summary>
        private static Color Within(Color a, Color most) =>
            new Color(Mathf.Min(a.r, most.r), Mathf.Min(a.g, most.g), Mathf.Min(a.b, most.b), 1f);

        private void FindLampsByTheWater(ITidalTerrain ground, float level, float within)
        {
            for (int i = 0; i < _lampCount; i++) if (_lamps[i] != null) _lamps[i].PassingSpray = 0f;
            _lampCount = 0;
            var lights = LampShadowSystem.LiveLights;
            for (int i = 0; i < lights.Count && _lampCount < MaxLamps; i++)
            {
                SceneLight lamp = lights[i];
                if (lamp == null || lamp.Indoor || lamp.Shape != SceneLight.LightShape.Radial || !lamp.isActiveAndEnabled) continue;
                if (HasWaterNear(ground, level, lamp.WorldOrigin, within)) _lamps[_lampCount++] = lamp;
            }
        }

        /// <summary>True when the sea lies within <paramref name="metres"/> of a point on any of eight sides, or
        /// under it (a pier).</summary>
        public static bool HasWaterNear(ITidalTerrain ground, float level, Vector2 at, float metres)
        {
            if (ground.ElevationAt(at) < level) return true;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                if (ground.ElevationAt(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * metres) < level) return true;
            }
            return false;
        }

        /// <summary>The pools and their pictures, made a few at a time from the moment the game is up, so that no first sea has
        /// to wait for them. True once all of it stands.</summary>
        private bool PoolReady(int count, int longest)
        {
            if (_runs == null || _longest != longest) DrawTheRuns(longest);
            if (_pool == null || _pool.Length != count)
            {
                if (_renderers != null)
                    for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) Drop(_renderers[i].gameObject);
                _pool = new Streak[count];
                _renderers = new SpriteRenderer[count];
                _cursor = _alive = _made = 0;
            }
            for (int n = 0; n < MadePerTick && _made < count; n++, _made++) _renderers[_made] = NewRenderer("streak");
            for (int n = 0; n < FieldsPerTick && _madeFields < _fields.Length; n++, _madeFields++)
            {
                bool small = _madeFields < SplashWater.MaxBodies;
                int wide = small ? SplashWater.SmallWide : SplashWater.LargeWide, high = small ? SplashWater.SmallHigh : SplashWater.LargeHigh;
                var field = new Texture2D(wide, high, TextureFormat.RGBA32, false)
                {
                    name = "GaleSpray.Water", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
                field.GetRawTextureData<Color32>().AsSpan().Clear();
                _fields[_madeFields] = field;
                _inked[_madeFields] = default;
                _shapes[_madeFields] = Sprite.Create(field, new Rect(0, 0, wide, high), new Vector2(0.5f, SplashWater.Below / (float)high), GamePixelsPerMetre, 0, SpriteMeshType.FullRect);
                _shapes[_madeFields].hideFlags = HideFlags.HideAndDontSave;
                if (small) { _bodies[_madeFields] = NewRenderer("water"); _bodies[_madeFields].sprite = _shapes[_madeFields]; }
            }
            return _made == count && _madeFields == _fields.Length;
        }

        private SpriteRenderer NewRenderer(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.enabled = false;
            return r;
        }

        /// <summary>Draws every run once, as stepped lines of whole pixels: nothing is turned or stretched after.</summary>
        private void DrawTheRuns(int longest)
        {
            ForgetTheRuns();
            _longest = longest;
            int cell = longest + 2, kinds = Lengths.Length + 1;
            _sheet = new Texture2D(Mathf.Max(cell * Ways, LumpCell * DropAxes * DropLong.Length), cell * kinds + LumpCell * (1 + DropHalf.Length), TextureFormat.RGBA32, false)
            {
                name = "GaleSpray.Runs", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var ink = new Color32[_sheet.width * _sheet.height];
            _runs = new Sprite[Ways * kinds];
            for (int way = 0; way < Ways; way++)
                for (int kind = 0; kind < kinds; kind++)
                {
                    int length = kind < Lengths.Length ? Mathf.Max(DropPixels, Mathf.RoundToInt(longest * Lengths[kind])) : DropPixels;
                    float a = way * Mathf.PI / Ways, c = Mathf.Cos(a), s = Mathf.Sin(a);   // half a turn is enough: a run has no front
                    float major = Mathf.Max(Mathf.Abs(c), Mathf.Abs(s));
                    int steps = Mathf.Max(1, Mathf.RoundToInt((length - 1) * major));
                    int wide = Mathf.RoundToInt(Mathf.Abs(c) / major * steps) + 1, high = Mathf.RoundToInt(Mathf.Abs(s) / major * steps) + 1;
                    int x0 = way * cell, y0 = kind * cell;
                    for (int i = 0; i <= steps; i++)
                    {
                        int x = Mathf.RoundToInt(i / (float)steps * (wide - 1)), y = Mathf.RoundToInt(i / (float)steps * (high - 1));
                        if (c < 0f) x = wide - 1 - x;
                        ink[(y0 + y) * _sheet.width + x0 + x] = new Color32(255, 255, 255, 255);
                    }
                    int at = kind < Lengths.Length ? way * Lengths.Length + kind : Ways * Lengths.Length + way;
                    _runs[at] = Sprite.Create(_sheet, new Rect(x0, y0, wide, high), Vector2.zero, GamePixelsPerMetre, 0, SpriteMeshType.FullRect);
                    _runs[at].hideFlags = HideFlags.HideAndDontSave;
                }
            _lumps = new Sprite[Lumps.Length];
            for (int k = 0; k < Lumps.Length; k++)
            {
                string[] rows = Lumps[k].Split('/');
                int x0 = k * LumpCell, y0 = kinds * cell;
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        if (rows[y][x] == '#') ink[(y0 + rows.Length - 1 - y) * _sheet.width + x0 + x] = new Color32(255, 255, 255, 255);
                _lumps[k] = Sprite.Create(_sheet, new Rect(x0, y0, rows[0].Length, rows.Length), Vector2.zero, GamePixelsPerMetre, 0, SpriteMeshType.FullRect);
                _lumps[k].hideFlags = HideFlags.HideAndDontSave;
                _lumps[k].name = "drop";
            }
            _drops = new Sprite[DropHalf.Length * DropLong.Length * DropAxes];
            for (int k = 0; k < _drops.Length; k++)
            {
                int way = k % DropAxes, length = k / DropAxes % DropLong.Length, size = k / DropAxes / DropLong.Length;
                float a = way * Mathf.PI / DropAxes, r = DropHalf[size];
                Vector2 along = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * DropLong[length];
                int x0 = k % (DropAxes * DropLong.Length) * LumpCell, y0 = kinds * cell + LumpCell * (1 + size), wide = 0, high = 0;
                int left = LumpCell, low = LumpCell;
                for (int pass = 0; pass < 2; pass++)
                    for (int y = 0; y < LumpCell; y++)
                        for (int x = 0; x < LumpCell; x++)
                        {
                            Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - Vector2.one * (LumpCell * 0.5f + (size == 0 ? 0.5f : 0f));
                            float on = along.sqrMagnitude > 0f ? Mathf.Clamp(Vector2.Dot(p, along) / along.sqrMagnitude, -1f, 1f) : 0f;
                            if ((p - along * on).sqrMagnitude > r * r + 0.05f) continue;
                            if (pass == 0) { left = Mathf.Min(left, x); low = Mathf.Min(low, y); wide = Mathf.Max(wide, x); high = Mathf.Max(high, y); }
                            else ink[(y0 + y - low) * _sheet.width + x0 + x - left] = new Color32(255, 255, 255, 255);
                        }
                _drops[k] = Sprite.Create(_sheet, new Rect(x0, y0, wide - left + 1, high - low + 1), Vector2.zero, GamePixelsPerMetre, 0, SpriteMeshType.FullRect);
                _drops[k].hideFlags = HideFlags.HideAndDontSave;
                _drops[k].name = "drop";
            }
            _sheet.SetPixels32(ink);
            _sheet.Apply(false, true);
        }

        private void ForgetTheRuns()
        {
            if (_runs != null) foreach (Sprite old in _runs) Drop(old);
            if (_lumps != null) foreach (Sprite old in _lumps) Drop(old);
            Drop(_sheet);
            if (_drops != null) foreach (Sprite old in _drops) Drop(old);
            _runs = _lumps = _drops = null;
            _sheet = null;
        }

        private static void Drop(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        private void ForgetTheLamps()
        {
            for (int i = 0; i < _lampCount; i++)
            {
                if (_lamps[i] != null) _lamps[i].PassingSpray = 0f;
                _lamps[i] = null;
            }
            _lampCount = 0;
        }

        /// <summary>Nothing flying, nothing remembered of the edges, every lamp as it was.</summary>
        private void Still()
        {
            ForgetTheLamps();
            _nextSlowTick = 0f;
            System.Array.Clear(_places, 0, MaxPlaces);
            PlaceCount = 0;
            ForgetTheSwells();
            for (int b = 0; b < SplashWater.MaxBodies; b++) if (_water.At(b).Alive) GiveBack(b);
            _water.Clear();
            if (_pool == null) return;
            for (int i = 0; i < _pool.Length && _alive > 0; i++)
            {
                _pool[i].Alive = false;
                if (_renderers[i] != null) _renderers[i].enabled = false;
            }
            _alive = 0;
        }
    }
}
