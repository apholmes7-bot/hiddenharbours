using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The round things a sea breaks on: rocks and ledges, buoys, and every hull, lying or under way. Each is struck in
    /// its own time at its own waterline. A rock is known from its own picture of heights where it has one, so the ring
    /// the sea breaks on is the ring the tide has cut it at; from the ground it sits on and its size where it has none.
    /// A buoy tells its waterline itself. Which hulls lie in the water her foam tells
    /// (<see cref="HullFootprintRegistry"/>); the line it breaks on is her own, as she is drawn that frame
    /// (<see cref="HullWaterline"/>), so what breaks on her goes where she goes.
    /// </summary>
    public sealed partial class GaleSpray
    {
        private struct Rock
        {
            public float Shade;       // so high above the water the lowest picture of it ends: the stone is seen down to there, the dark wet band under its top too
            public SpriteRenderer Picture, Top;   // Top: a second picture of it, laid over the first
            public Transform At;
            public Texture2D Heights;    // null: known by the ground and its size
            public Vector3 Decode;
            public Vector4 Ink;          // what is drawn of it, from where it stands: the picture has an empty margin
            public int Key;              // where it stands, as a number
            // As the water cuts it, found again now and then as the tide moves.
            public float KnownAt, KnownTill, Tallest;
            public Vector2 Wide;         // its picture's own west and east side, from where it stands
            public bool Awash, Cut;      // Cut: afresh, a moment ago
            public Vector2 Middle, Half;
        }

        private struct Hull
        {
            public bool WasFresh;        // her water was looked at anew a step ago: half her spots have yet to hear of it
            public Vector2 Middle, Way;  // where her waterline is drawn amidships, and how she moves
            public Vector2 Across, Ahead;   // one of her line's own measures to starboard, and ahead, as drawn
            public HullWaterline Line;
            public IsoFacetHullRenderer Hers;   // null: drawn from a sheet
            public int Key, Owner;       // Owner: whose waves are her own; 0: nobody could say
            public Reach Sea;            // the water she lies in
            public float Lift;           // of the sea's surface amidships, in her drawn place already
        }

        private const int MaxRocks = 96, MaxFloats = 64;
        private const int ThingsPerStep = 120, PointsPerStep = 3000, TrianglesPerStep = 1500;   // of the scenery, a rock's picture, a hull
        private const float SameHullMetres = 2f, HullKeyMetres = 4f, RockLookSeconds = 3f, AwashBand = 0.12f, HighestStone = 3f, BroadRock = 0.8f;
        private const float WaveMetresPerSecond = 5f;   // about how fast a sea comes on, for what a moving hull meets
        // Where a hull is looked at: five places up each side and her transom. She lifts with the sea she lies in, so what
        // strikes her is how far the water stands above her own line there, and a part of the wave itself.
        private const int HullSpots = 11, RockSpots = 5;   // of a rock the last two lie round the corner from the sea
        private const float SteepestSea = 3f, OfTheWaveItself = 0.7f, OnABuoy = 0.6f;
        private const int RungsBehindHer = 4;       // as many as she may lose, sailing up the screen, while it falls
        private const float OverTheShelf = 0.7f;   // of a sea, comes in to a rock over water too shallow for a drawn one
        private const float BehindHer = 3f, HerFlicker = 0.25f, LeastOfTheWave = 0.7f, MostOfTheWave = 1.3f;   // as she rides over it, or drops into it
        private static readonly float[] UpHerSide = { 0.08f, 0.3f, 0.52f, 0.74f, 0.93f };
        private const int HeightStep = 2, CutLevels = 28, Feet = 48;
        private const float LowestCut = -2.7f, CutStep = 0.2f;

        private readonly Rock[] _rocks = new Rock[MaxRocks];
        private readonly Vector4[] _cuts = new Vector4[MaxRocks * CutLevels];   // of each rock at each height: left, right, low, high
        private readonly float[] _line = new float[MaxRocks * Feet];   // where each column of a rock ends at the water as it stands
        private readonly float[] _feet = new float[MaxRocks * CutLevels * Feet];   // and how low its foot lies there, column by column
        private readonly List<Transform> _walk = new List<Transform>(4096);   // of the scenery, still to be looked at
        private readonly List<GameObject> _roots = new List<GameObject>(512);
        private int _sceneNow, _reading = -1, _partRow;   // the rock whose picture is being read, and how far
        private Rect _part;
        private int _work;
        private int _struckRock = -1;
        private int _rockCount;
        private float _lookForRocksAt;
        private int _rockLooks;
        private const int MaxHulls = HullFootprintRegistry.MaxHulls;
        private readonly Hull[] _hulls = new Hull[MaxHulls], _hullsWere = new Hull[MaxHulls];
        private readonly Vector4[] _hullA = new Vector4[MaxHulls], _hullB = new Vector4[MaxHulls];
        private readonly int[] _hullNow = new int[MaxHulls];   // where each of last frame's hulls is now
        private int _hullCount;
        private readonly Swell[] _rockSwells = new Swell[MaxRocks * RockSpots], _floatSwells = new Swell[MaxFloats];
        private readonly Swell[] _hullSwells = new Swell[MaxHulls * HullSpots], _hullSwellsWere = new Swell[MaxHulls * HullSpots];
        private readonly Reach[] _floatSeas = new Reach[MaxFloats], _rockSeas = new Reach[MaxRocks * RockSpots];
        private readonly float[] _floatLifts = new float[MaxFloats];

        /// <summary>Rocks known in this region, and hulls and buoys on hand now (tests, plates).</summary>
        public int RockCount => _rockCount;
        public int HullCount => _hullCount;
        /// <summary>How much scenery, picture and hull the last step read: never more than a little (tests).</summary>
        public int WorkInAStep => _work;
        /// <summary>Everything there is to learn of the region is learnt (tests, plates).</summary>
        public bool KnowsTheThings => _rockLooks >= 2 && _reading < 0;
        /// <summary>Where a hull on hand lies as drawn, how she moves, and how high the last sea on one was thrown (tests, plates).</summary>
        public Vector2 HullAt(int i) => _hulls[i].Middle;
        public Vector2 HullWay(int i) => _hulls[i].Way;
        public float HullThrow { get; private set; }

        private void ForgetTheThings()
        {
            System.Array.Clear(_rocks, 0, _rockCount);
            _rockCount = _hullCount = 0;
            _walk.Clear();
            _sceneNow = 0;
            _reading = -1;
            _lookForRocksAt = 0f;
            _rockLooks = 0;
        }

        private void ForgetTheSwells()
        {
            System.Array.Clear(_rockSwells, 0, _rockSwells.Length);
            System.Array.Clear(_floatSwells, 0, MaxFloats);
            System.Array.Clear(_floatSeas, 0, MaxFloats);
            System.Array.Clear(_rockSeas, 0, _rockSeas.Length);
            System.Array.Clear(_floatLifts, 0, MaxFloats);
            System.Array.Clear(_hullSwells, 0, _hullSwells.Length);
            _hullCount = 0;
        }

        private static int KeyOf(Vector2 at, float metres) => Mix(Mathf.RoundToInt(at.x / metres), Mathf.RoundToInt(at.y / metres));

        private static bool Seen(Vector2 at, Vector2 centre, Vector2 half) => Mathf.Abs(at.x - centre.x) <= half.x + 3f && Mathf.Abs(at.y - centre.y) <= half.y + 3f;

        /// <summary>The same for all that is not an edge: each is struck by its own wave where it stands.</summary>
        private void MeetTheThings(in SplashSettings splash, ITidalTerrain ground, float level, Vector2 centre, Vector2 half, float step, double now, int seed, float dt)
        {
            _work = 0;
            FollowTheHulls(ground, level, dt);
            LookForRocks(splash, ground, level, _seconds);
            if (step <= 0f) return;
            for (int i = 0; i < _hullCount; i++)
                if (_hulls[i].Line != null && _hulls[i].Line.Known && Seen(_hulls[i].Middle, centre, half)) MeetAHull(splash, level, i, now, Mix(seed, _hulls[i].Key));
            for (int i = 0; i < _rockCount; i++)
                if (Turns(i) && i != _reading && _rocks[i].At != null && Seen(_rocks[i].At.position, centre, half)) MeetARock(splash, ground, level, i, _since[i & 1], now, Mix(seed, _rocks[i].Key));
            for (int i = 0; i < StruckFloats.Count && i < MaxFloats; i++)
                if (Turns(i) && StruckFloats.At(i).TryGetWaterline(out Vector2 at, out float radius, out float sortY) && Seen(at, centre, half)) MeetAFloat(splash, ground, level, i, at, radius, sortY, _since[i & 1], now, Mix(seed, 5000 + i));
        }

        // ---- rocks -------------------------------------------------------------------------------------

        /// <summary>The scenery of the regions that are in, walked root by root, so many things a step: never a whole region in
        /// one frame. Twice after a region comes in, for a scene that lays its last things late; never again while there.</summary>
        private void LookForRocks(in SplashSettings splash, ITidalTerrain ground, float level, float seconds)
        {
            if (_reading >= 0) { ReadOnItsCuts(); return; }   // one picture at a time
            if (_walk.Count == 0)
            {
                if (_rockLooks >= 2 || seconds < _lookForRocksAt) return;
                if (_sceneNow >= SceneManager.sceneCount)
                {
                    _sceneNow = 0;
                    _rockLooks++;
                    _lookForRocksAt = seconds + 4f;
                    return;
                }
                Scene region = SceneManager.GetSceneAt(_sceneNow++);
                if (!region.isLoaded) return;
                region.GetRootGameObjects(_roots);
                for (int i = 0; i < _roots.Count; i++) _walk.Add(_roots[i].transform);
                _roots.Clear();
                return;
            }
            for (int n = 0; n < ThingsPerStep && _walk.Count > 0 && _reading < 0; n++)
            {
                Transform at = _walk[_walk.Count - 1];
                _walk.RemoveAt(_walk.Count - 1);
                _work++;
                if (at == null || !at.gameObject.activeInHierarchy) continue;
                for (int i = at.childCount - 1; i >= 0; i--) _walk.Add(at.GetChild(i));
                if (_rockCount >= MaxRocks || !at.TryGetComponent(out SpriteRenderer picture)) continue;
                if (at.TryGetComponent(out TidalFaceWaterline face)) AddTold(face, picture);
                else if (picture.sprite != null && ground.ElevationAt(at.position) < level + HighestStone && Named(picture.name, splash.ThingNames) && !Known(at))
                    _rocks[_rockCount++] = new Rock { Picture = picture, At = at, Ink = InkOf(picture.sprite), Key = KeyOf(at.position, 0.25f) };
            }
        }

        /// <summary>A rock with a height picture.</summary>
        private void AddTold(TidalFaceWaterline face, SpriteRenderer picture)
        {
            if (face.HeightTexture == null || !face.HeightTexture.isReadable || face.HangsFromItsLip) return;
            if (BytesOf(face.HeightTexture) == 0 || picture.sprite == null || Known(face.transform)) return;
            if (CarriesADeck(picture.bounds)) return;   // a wharf has such a picture too, and is struck as a wharf
            for (int i = 0; i < _rockCount; i++)   // its wet foot, and its top laid over it: struck once, over both
                if (_rocks[i].Heights == face.HeightTexture && _rocks[i].At != null && ((Vector2)(_rocks[i].At.position - face.transform.position)).sqrMagnitude < 0.01f)
                {
                    _rocks[i].Top = picture;
                    _rocks[i].Shade = Mathf.Min(_rocks[i].Shade, Mathf.Max(0f, face.HeightDecode.z));
                    _rocks[i].KnownTill = 0f;
                    return;
                }
            _reading = _rockCount;
            _rocks[_rockCount++] = new Rock { Picture = picture, At = face.transform, Heights = face.HeightTexture, Decode = face.HeightDecode, Shade = Mathf.Max(0f, face.HeightDecode.z), Key = KeyOf(face.transform.position, 0.25f) };
            BeginItsCuts(_reading);
        }

        /// <summary>A deck lies somewhere up the middle of the picture: its planks are the upper part of it, its piles the lower.</summary>
        private static bool CarriesADeck(Bounds drawn)
        {
            for (int k = 1; k < 10; k++)
                if (StandableSurfaces.TryGetDeckElevationNow(new Vector2(drawn.center.x, Mathf.Lerp(drawn.min.y, drawn.max.y, k * 0.1f)), out _)) return true;
            return false;
        }

        private static bool Named(string name, string[] starts)
        {
            if (starts == null) return false;
            for (int i = 0; i < starts.Length; i++)
                if (!string.IsNullOrEmpty(starts[i]) && name.StartsWith(starts[i], System.StringComparison.Ordinal)) return true;
            return false;
        }

        private bool Known(Transform at)
        {
            for (int i = 0; i < _rockCount; i++) if (ReferenceEquals(_rocks[i].At, at)) return true;
            return false;
        }


        /// <summary>A sea on a rock breaks on the side it comes from; round a broad one on its shoulders too, each when the crest is
        /// there.</summary>
        private void MeetARock(in SplashSettings splash, ITidalTerrain ground, float level, int i, float dt, double now, int key)
        {
            ref Rock rock = ref _rocks[i];
            if (_seconds >= rock.KnownTill || Mathf.Abs(level - rock.KnownAt) > AwashBand) CutByTheWater(ref rock, i, ground, level, _seconds);
            if (!rock.Awash || rock.Picture == null || !rock.Picture.enabled || !rock.Picture.gameObject.activeInHierarchy) return;
            if (_seaWay == Vector2.zero) return;
            if (rock.Cut)
            {
                rock.Cut = false;
                for (int k = 0; k < RockSpots; k++) if (_rockSeas[i * RockSpots + k].LookAgain > 0f) _rockSeas[i * RockSpots + k].LookAgain = 0.001f;
            }
            Vector2 comes = WayOfTheSea(_rockSeas[i * RockSpots].Shore);
            int spots = rock.Half.x > BroadRock ? RockSpots : 1;
            for (int k = 0; k < spots; k++)
            {
                ref Swell w = ref _rockSwells[i * RockSpots + k];
                ref Reach sea = ref _rockSeas[i * RockSpots + k];
                float turn = Mathf.Atan2(-comes.y, -comes.x) + (k == 0 ? 0f : (k < 3 ? 0.95f : 2.1f) * (k % 2 == 1 ? 1f : -1f));
                var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                if (_seconds >= sea.LookAgain)
                {
                    // The sea drawn at its foot. On a rock itself there is none: there it is a step out; and it may stand on a shelf
                    // where the drawn sea lies all but flat: a part of what comes in over that breaks on it yet.
                    _struckRock = rock.Heights != null ? i : -1;
                    Vector2 at = rock.Middle + Round(way, rock.Half);
                    _struckRock = -1;
                    for (int n = 0; n < 8 && ground.ElevationAt(at) >= level; n++) at += way * 0.4f;
                    Vector2 run = at;
                    for (int n = 0; n < 5 && ground.ElevationAt(run) > level - ShoreDepth; n++) run -= comes * 1.5f;
                    sea.At = at;
                    sea.Out = run;
                    sea.RunsUp = OverTheShelf;
                }
                if (!Look(ref sea, ground)) continue;
                float lift = Surface(sea, level, out _, out float h);
                if (!Rises(ref w, h, sea.Fresh, dt, Mix(key, k), now)) continue;
                float up = ThrowOf(w, splash), share = splash.OffARock * (k == 0 ? SquareOn : k < 3 ? 0.7f : 0.25f);   // round the corner it only washes at the foot
                if (!w.Let && up * share >= LeastThrow)
                {
                    _struckRock = rock.Heights != null ? i : -1;
                    float other = turn + (AmbientParticleMath.Hash01(w.Its, 29) - 0.5f) * 0.7f;   // never twice on one spot
                    way = new Vector2(Mathf.Cos(other), Mathf.Sin(other));
                    Vector2 off = Round(way, rock.Half);
                    if (_struckRock >= 0 && StandsOnStone(i, rock.Middle + off)) { _struckRock = -1; w.Let = true; continue; }   // no side of it is in the water
                    // In front of it where it is struck on the side toward us, behind it on the far one.
                    bool beyond = off.y > 0f && _struckRock < 0;
                    float y = rock.At.position.y + (beyond ? rock.Half.y + 0.3f : -0.3f);
                    int order = EffectSorting.OrderAt(SortedEffect.WindSpray, y);
                    if (!beyond) order = Mathf.Max(order, Mathf.Max(LayerOf(rock.Picture), LayerOf(rock.Top)) + 1);   // it climbs its face: over every picture of it
                    _struckRock = -1;
                    var along = new Vector2(-way.y, way.x * IsoGround.GroundDepthScale).normalized;
                    if (along.x < 0f) along = -along;
                    var from = new Place { Water = rock.Middle + off, Along = rock.Heights != null ? Vector2.right : Mathf.Abs(way.x) > 0.95f ? new Vector2(0.4f, 0.92f) : along, Edge = Meets.Nothing, Freeboard = float.MaxValue, Order = order, Sea = sea };
                    if (Begin(ref w, from, 2, -1, 0, share, splash.HighestThrow, Mathf.Clamp(rock.Half.x * 0.55f, 0.16f, 0.85f) * GamePixelsPerMetre, new Vector2(way.x * 0.45f, Mathf.Min(0f, way.y)), true, sea.At, now) && rock.Heights != null)
                    {
                        _thrown[w.Body - 1].Stays = true;
                        ClimbItsOutline(w.Body - 1, i, from.Water);
                    }
                }
                Feed(ref w, h, up, rock.Heights != null ? 0f : lift);
            }
        }

        /// <summary>The sheet starts on the line the rock is drawn to meet the water at, column by column; beside the rock
        /// nothing climbs.</summary>
        private void ClimbItsOutline(int body, int i, Vector2 water)
        {
            ref Rock r = ref _rocks[i];
            float per = Feet / Mathf.Max(0.01f, r.Wide.y - r.Wide.x);
            for (int c = 0; c < _water.ColumnsOf(body); c++)
            {
                float x = (water.x + _water.ColumnAt(body, c) / GamePixelsPerMetre - r.At.position.x - r.Wide.x) * per;
                bool stands = FootOf(i, Mathf.FloorToInt(x), out float here);
                if (stands && StandsOnStone(i, new Vector2(water.x + _water.ColumnAt(body, c) / GamePixelsPerMetre, r.At.position.y + here))) stands = false;
                if (!stands) { _water.SetFoot(body, c, 0f, false); continue; }
                float one = per / GamePixelsPerMetre;   // up a side as good as sheer nothing stands: it would be a thread
                float broad = 0f;
                if (FootOf(i, Mathf.FloorToInt(x - 2f * one), out float west)) broad += 2f; else west = here;
                if (FootOf(i, Mathf.FloorToInt(x + 2f * one), out float east)) broad += 2f; else east = here;
                if (Mathf.Abs(east - west) * GamePixelsPerMetre > broad * Sheer) { _water.SetFoot(body, c, 0f, false); continue; }
                int cell = Mathf.FloorToInt(x);   // where one stone ends beside a lower one: the higher has its own foot, the lower one's side is as good as sheer
                if ((FootOf(i, cell - 1, out float left) && (left - here) * GamePixelsPerMetre > AStep) || (FootOf(i, cell + 1, out float right) && (right - here) * GamePixelsPerMetre > AStep)) { _water.SetFoot(body, c, 0f, false); continue; }
                int next = x - Mathf.Floor(x) < 0.5f ? Mathf.FloorToInt(x) - 1 : Mathf.FloorToInt(x) + 1;
                if (FootOf(i, next, out float there) && Mathf.Abs(there - here) * GamePixelsPerMetre <= AStep) here = Mathf.Lerp(here, there, Mathf.Abs(x - Mathf.Floor(x) - 0.5f));
                float low = (r.At.position.y + here - water.y) * GamePixelsPerMetre;
                _water.SetFoot(body, c, low, low > 2 - SplashWater.Below && low < SplashWater.Below + 12);
            }
        }

        private const float Sheer = 2f;   // rows up for a column along
        private const float AStep = 6f;   // rows from one place of its line to the next: there two stones meet

        private bool FootOf(int rock, int column, out float foot)
        {
            foot = column < 0 || column >= Feet ? float.MaxValue : _line[rock * Feet + column];
            return foot != float.MaxValue;
        }

        /// <summary>Column by column the lowest of it that stands as high as the water: there the stone is seen to end. What is
        /// remembered of its heights says where to begin; from there up its picture is read itself, for on a ledge a hand of
        /// height is a metre of picture.</summary>
        private void LineOfTheWater(in Rock r, int i)
        {
            Sprite shape = r.Picture != null ? r.Picture.sprite : null;
            float level = r.KnownAt + r.Shade;
            int k = Mathf.FloorToInt((level - LowestCut) / CutStep);
            bool known = shape != null && k >= 0 && k + 1 < CutLevels;
            bool own = known && shape.texture != null && shape.texture.width == r.Heights.width && shape.texture.height == r.Heights.height;
            Rect part = own ? shape.rect : new Rect(0f, 0f, r.Heights.width, r.Heights.height);
            int each = BytesOf(r.Heights), top = (int)part.yMax;
            Unity.Collections.NativeArray<byte> heights = r.Heights.GetPixelData<byte>(0);
            for (int c = 0; c < Feet; c++)
            {
                ref float line = ref _line[i * Feet + c];
                line = float.MaxValue;
                if (!known || Mathf.Min(_feet[(i * CutLevels + k) * Feet + c], _feet[(i * CutLevels + k + 1) * Feet + c]) == float.MaxValue) continue;   // it does not stand in the water there
                float from = float.MaxValue;
                for (int over = k; over < CutLevels; over++) from = Mathf.Min(from, _feet[(i * CutLevels + over) * Feet + c]);
                int x = (int)(part.xMin + (c + 0.5f) / Feet * part.width);
                for (int y = Mathf.Max((int)part.yMin, Mathf.RoundToInt(from * shape.pixelsPerUnit + shape.pivot.y + part.yMin) - HeightStep); y < top; y++, _work++)
                {
                    int p = (y * r.Heights.width + x) * each;
                    byte h = heights[p];
                    if (h == 0 || (each == 4 && heights[p + 3] < 128) || r.Decode.x + h / 255f * r.Decode.y < level) continue;
                    line = (y - part.yMin - shape.pivot.y) / shape.pixelsPerUnit;
                    break;
                }
            }
        }

        /// <summary>The ring the water cuts it at now. Covered, or standing dry, it has none.</summary>
        private void CutByTheWater(ref Rock rock, int i, ITidalTerrain ground, float level, float seconds)
        {
            rock.KnownAt = level;
            rock.Cut = true;
            rock.KnownTill = seconds + RockLookSeconds;
            rock.Awash = rock.Heights != null ? FromItsHeights(ref rock, i, level) : FromItsSize(ref rock, ground, level);
            if (rock.Heights != null && rock.Awash) LineOfTheWater(rock, i);
        }

        /// <summary>How many bytes one point of a height picture takes, the first of them its height; 0: not such a picture.</summary>
        private static int BytesOf(Texture2D heights) =>
            heights.format == TextureFormat.R8 || heights.format == TextureFormat.Alpha8 ? 1 : heights.format == TextureFormat.RGBA32 ? 4 : 0;

        private void BeginItsCuts(int rock)
        {
            ref Rock r = ref _rocks[rock];
            Sprite shape = r.Picture.sprite;
            for (int k = 0; k < CutLevels; k++) _cuts[rock * CutLevels + k] = new Vector4(float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
            for (int k = 0; k < CutLevels * Feet; k++) _feet[rock * CutLevels * Feet + k] = float.MaxValue;
            r.Tallest = float.MinValue;
            // One sheet holds several rocks: only its own part of it is its own.
            bool own = shape.texture != null && shape.texture.width == r.Heights.width && shape.texture.height == r.Heights.height;
            _part = own ? shape.rect : new Rect(0f, 0f, r.Heights.width, r.Heights.height);
            _partRow = (int)_part.yMin;
            r.Wide = new Vector2(-shape.pivot.x, _part.width - shape.pivot.x) / shape.pixelsPerUnit;
        }

        /// <summary>Reads on, some rows a step, till it has the box the water cuts out of its picture at each height, in metres
        /// from where it stands. The picture is looked at where it lies, never copied; where it is empty nothing stands.</summary>
        private void ReadOnItsCuts()
        {
            int rock = _reading;
            ref Rock r = ref _rocks[rock];
            Sprite shape = r.Picture != null ? r.Picture.sprite : null;
            if (shape == null || r.Heights == null) { _reading = -1; return; }
            Unity.Collections.NativeArray<byte> heights = r.Heights.GetPixelData<byte>(0);
            int each = BytesOf(r.Heights), wide = r.Heights.width;
            float unit = 1f / shape.pixelsPerUnit;
            for (int done = 0; _partRow < (int)_part.yMax; _partRow += HeightStep)
            {
                if (done >= PointsPerStep) return;
                int y = _partRow;
                for (int x = (int)_part.xMin; x < (int)_part.xMax; x += HeightStep, done++, _work++)
                {
                    int at = (y * wide + x) * each;
                    byte c = heights[at];
                    if (c == 0 || (each == 4 && heights[at + 3] < 128)) continue;
                    // Its height as it stands: the last of the decode is only what a layer laid over it adds.
                    float z = r.Decode.x + c / 255f * r.Decode.y;
                    r.Tallest = Mathf.Max(r.Tallest, z);
                    int k = Mathf.RoundToInt((z - LowestCut) / CutStep);
                    if (k < 0 || k >= CutLevels) continue;
                    ref Vector4 cut = ref _cuts[rock * CutLevels + k];
                    float px = (x - _part.xMin - shape.pivot.x) * unit, py = (y - _part.yMin - shape.pivot.y) * unit;
                    ref float foot = ref _feet[(rock * CutLevels + k) * Feet + Mathf.Min(Feet - 1, (int)((x - _part.xMin) / _part.width * Feet))];
                    foot = Mathf.Min(foot, py);
                    cut = new Vector4(Mathf.Min(cut.x, px), Mathf.Max(cut.y, px), Mathf.Min(cut.z, py), Mathf.Max(cut.w, py));
                }
            }
            r.KnownTill = 0f;
            _reading = -1;
        }

        /// <summary>Where a sea from that way meets the thing: round it, or, on a rock whose foot is known, on that foot.</summary>
        private Vector2 Round(Vector2 way, Vector2 half)
        {
            var off = new Vector2(way.x * half.x, way.y * half.y);
            if (_struckRock < 0) return off;
            ref Rock r = ref _rocks[_struckRock];
            // Struck from behind, it is seen only past its ends.
            if (way.y > 0f) off.x = half.x * (Mathf.Abs(_seaWay.x) > 0.2f ? -Mathf.Sign(_seaWay.x) : Mathf.Sign(way.x));   // the end the sea comes to
            off.x = Mathf.Clamp(off.x, -0.8f * half.x, 0.8f * half.x);   // on the body of it: its very ends are slivers at the water
            float x = r.Middle.x + off.x - r.At.position.x;
            int col = Mathf.Clamp((int)((x - r.Wide.x) / Mathf.Max(0.01f, r.Wide.y - r.Wide.x) * Feet), 0, Feet - 1);
            for (int aside = 0; aside < Feet; aside++)   // the nearest column of it that stands in the water
                for (int s = -1; s <= 1; s += 2)
                {
                    int c = col + aside * s;
                    if (!FootOf(_struckRock, c, out float y)) continue;
                    float along = aside > 0 ? Mathf.Lerp(r.Wide.x, r.Wide.y, (c + 0.5f) / Feet) : x;
                    if (StandsOnStone(_struckRock, new Vector2(r.At.position.x + along, r.At.position.y + y))) continue;
                    x = along;
                    return new Vector2(r.At.position.x + x, r.At.position.y + y) - r.Middle;
                }
            return off;
        }

        /// <summary>A rock may be drawn in pieces laid one before another: where the next piece goes on right under the foot of this
        /// one no water meets it, and nothing breaks there. The piece in front has its own seas.</summary>
        private bool StandsOnStone(int rock, Vector2 foot)
        {
            foot.y -= UnderAFoot;
            float level = _rocks[rock].KnownAt;
            for (int i = 0; i < _rockCount; i++)
            {
                ref Rock r = ref _rocks[i];
                if (i == rock || r.Heights == null || r.Picture == null || !r.Picture.enabled || r.Tallest < level + r.Shade) continue;
                Sprite shape = r.Picture.sprite;
                if (shape == null) continue;
                Vector2 at = (foot - (Vector2)r.At.position) * shape.pixelsPerUnit + shape.pivot;
                bool own = shape.texture != null && shape.texture.width == r.Heights.width && shape.texture.height == r.Heights.height;
                Rect part = own ? shape.rect : new Rect(0f, 0f, r.Heights.width, r.Heights.height);
                if (at.x < 0f || at.y < 0f || at.x >= part.width || at.y >= part.height) continue;
                int each = BytesOf(r.Heights), p = (((int)(at.y + part.yMin)) * r.Heights.width + (int)(at.x + part.xMin)) * each;
                Unity.Collections.NativeArray<byte> heights = r.Heights.GetPixelData<byte>(0);
                byte c = heights[p];
                if (c == 0 || (each == 4 && heights[p + 3] < 128)) continue;
                if (r.Decode.x + c / 255f * r.Decode.y >= level + r.Shade) return true;
            }
            return false;
        }

        private const float UnderAFoot = 0.15f;   // metres down the screen

        /// <summary>The layer a picture is sorted by: its outermost group's, or its own.</summary>
        private static int LayerOf(SpriteRenderer picture)
        {
            if (picture == null) return int.MinValue / 2;
            int layer = picture.sortingOrder;
            for (Transform up = picture.transform; up != null; up = up.parent)
                if (up.TryGetComponent(out SortingGroup g)) layer = g.sortingOrder;
            return layer;
        }

        private bool FromItsHeights(ref Rock rock, int i, float level)
        {
            level += rock.Shade;
            if (level > rock.Tallest - AwashBand) return false;   // covered
            float at = (level - LowestCut) / CutStep;
            int k = Mathf.FloorToInt(at);
            if (k < 0 || k + 1 >= CutLevels) return false;
            Vector4 under = _cuts[i * CutLevels + k], over = _cuts[i * CutLevels + k + 1];
            bool hasUnder = under.y > under.x, hasOver = over.y > over.x;
            if (!hasUnder && !hasOver) return false;   // dry: the water does not reach its foot
            Vector4 cut = !hasUnder ? over : !hasOver ? under : Vector4.Lerp(under, over, at - k);
            rock.Middle = (Vector2)rock.At.position + new Vector2(cut.x + cut.y, cut.z + cut.w) * 0.5f;
            rock.Half = new Vector2(Mathf.Max(0.15f, (cut.y - cut.x) * 0.5f), Mathf.Max(0.1f, (cut.w - cut.z) * 0.5f));
            return true;
        }
        private static bool FromItsSize(ref Rock rock, ITidalTerrain ground, float level)
        {
            if (rock.Picture == null) return false;
            Bounds drawn = Drawn(rock);
            float wide = drawn.extents.x * 0.85f, deep = Mathf.Min(wide * IsoGround.GroundDepthScale, drawn.extents.y * 0.6f);
            float tall = (drawn.size.y - deep) / IsoGround.HeightScale;
            float under = level - ground.ElevationAt(rock.At.position);
            if (under <= 0f || under >= tall) return false;   // dry on the shore, or covered
            float share = Mathf.Sqrt(1f - under / tall);      // it narrows toward its top
            rock.Middle = new Vector2(drawn.center.x, drawn.min.y + deep + under * IsoGround.HeightScale);
            rock.Half = new Vector2(wide, deep) * Mathf.Max(0.3f, share);
            return true;
        }

        /// <summary>The box round what is inked of a picture, by its own cut-out shape; a stone of the shore sheets has none
        /// and cannot be read in play, but they all leave the same margin (measured on them).</summary>
        private static Vector4 InkOf(Sprite shape)
        {
            if (shape.vertices.Length <= 4 && shape.pivot.y > 0f && shape.pivot.y < 0.5f * shape.rect.height)
            {
                float unit = 1f / shape.pixelsPerUnit, wide = shape.rect.width, tall = shape.rect.height;
                return new Vector4(0.15f * wide - shape.pivot.x, 0.06f * tall - shape.pivot.y, 0.9f * wide - shape.pivot.x, 0.3f * tall) * unit;
            }
            var ink = new Vector4(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            foreach (Vector2 v in shape.vertices) ink = new Vector4(Mathf.Min(ink.x, v.x), Mathf.Min(ink.y, v.y), Mathf.Max(ink.z, v.x), Mathf.Max(ink.w, v.y));
            return ink;
        }

        private static Bounds Drawn(in Rock rock)
        {
            Vector2 one = rock.At.TransformPoint(new Vector2(rock.Ink.x, rock.Ink.y)), two = rock.At.TransformPoint(new Vector2(rock.Ink.z, rock.Ink.w));
            return new Bounds((one + two) * 0.5f, new Vector2(Mathf.Abs(two.x - one.x), Mathf.Abs(two.y - one.y)));
        }

        // ---- buoys -------------------------------------------------------------------------------------

        /// <summary>A buoy rides the sea it lies in: only a part of each wave is left to strike it.</summary>
        private void MeetAFloat(in SplashSettings splash, ITidalTerrain ground, float level, int i, Vector2 at, float radius, float sortY, float dt, double now, int key)
        {
            ref Reach sea = ref _floatSeas[i];
            var lies = new Vector2(at.x, at.y - _floatLifts[i]);   // the water it is drawn in, before that is lifted
            if ((lies - sea.At).sqrMagnitude > 1f) { sea = new Reach { At = lies }; _floatSwells[i].Known = _floatSwells[i].On = false; }
            if (!Look(ref sea, ground) || sea.Floor >= level) return;   // lying on the flats
            float lift = _floatLifts[i] = Surface(sea, level, out _), h = lift * OnABuoy;
            ref Swell w = ref _floatSwells[i];
            if (!Rises(ref w, h, sea.Fresh, dt, key, now)) return;
            float up = ThrowOf(w, splash);
            if (!w.Let && up * splash.OffABuoy >= LeastThrow)
            {
                var from = new Place { Water = at + new Vector2(-0.4f * _seaWay.x * radius, -0.6f * radius), Along = Vector2.right, Round = radius, Edge = Meets.Nothing, Freeboard = float.MaxValue, Order = EffectSorting.OrderAt(SortedEffect.WindSpray, sortY - 0.3f), Sea = sea };
                if (Begin(ref w, from, 3, -1, 0, splash.OffABuoy, splash.HighestOffABuoy, Mathf.Clamp(radius * 0.9f, 0.12f, 0.5f) * GamePixelsPerMetre, Vector2.zero, false, sea.At, now)) _thrown[w.Body - 1].Afloat = lift;
            }
            Feed(ref w, h, up);
        }

        // ---- hulls -------------------------------------------------------------------------------------

        /// <summary>Every hull whose waterline is laid this frame, matched to where she was, so her way is known. Her line in
        /// the water is her own, as she is drawn (<see cref="HullWaterline"/>).</summary>
        private void FollowTheHulls(ITidalTerrain ground, float level, float dt)
        {
            int before = _hullCount;
            System.Array.Copy(_hulls, _hullsWere, before);
            System.Array.Copy(_hullSwells, _hullSwellsWere, before * HullSpots);
            _hullCount = HullFootprintRegistry.Read(_hullA, _hullB);
            for (int k = 0; k < before; k++) _hullNow[k] = -1;
            for (int i = 0; i < _hullCount; i++)
            {
                // Her outline is laid under the surface's own lift, for the water to add: she is drawn with it.
                var laid = new Vector2(_hullA[i].x, _hullA[i].y);
                int was = -1;
                float near = SameHullMetres * SameHullMetres;
                for (int k = 0; k < before; k++)
                {
                    float d = (_hullsWere[k].Middle - Vector2.up * _hullsWere[k].Lift - laid).sqrMagnitude;
                    if (d < near && _hullNow[k] < 0) { near = d; was = k; }
                }
                var hull = new Hull { Sea = was >= 0 ? _hullsWere[was].Sea : default };
                if (was < 0 || (hull.Sea.At - laid).sqrMagnitude > 9f) { hull.Sea.At = laid; hull.Sea.LookAgain = Mathf.Min(hull.Sea.LookAgain, 0.001f); }
                bool looked = Look(ref hull.Sea, ground);
                if (was >= 0) hull.Owner = _hullsWere[was].Owner;
                hull.Lift = looked ? Surface(laid, hull, level) : 0f;
                hull.Middle = new Vector2(laid.x, laid.y + hull.Lift);
                if (looked && !AsDrawn(ref hull)) FromHerOutline(ref hull, _hullB[i], laid, level);
                if (was >= 0)
                {
                    hull.Key = _hullsWere[was].Key;
                    if (dt > 1e-4f) hull.Way = Vector2.Lerp(_hullsWere[was].Way, (hull.Middle - _hullsWere[was].Middle) / dt, 0.2f);
                    _hullNow[was] = i;
                    System.Array.Copy(_hullSwellsWere, was * HullSpots, _hullSwells, i * HullSpots, HullSpots);
                }
                else
                {
                    hull.Key = KeyOf(laid, HullKeyMetres);
                    System.Array.Clear(_hullSwells, i * HullSpots, HullSpots);
                }
                _hulls[i] = hull;
            }
            // What breaks on a hull goes with her.
            for (int b = 0; b < SplashWater.MaxBodies; b++)
                if (_water.At(b).Alive && _thrown[b].Hull >= 0) _thrown[b].Hull = _thrown[b].Hull < before ? _hullNow[_thrown[b].Hull] : -1;
        }

        /// <summary>From the picture of her itself: where her own waterline is drawn, and the way she lies.</summary>
        private bool AsDrawn(ref Hull hull)
        {
            IsoFacetHullRenderer hers = null;
            float near = SameHullMetres * SameHullMetres;
            Vector2 middle = default;
            for (int k = 0; k < HullMeshReflection.Count; k++)
            {
                IsoFacetHullRenderer r = HullMeshReflection.HullAt(k);
                if (r == null || r.WaterlineMeters <= 0f || r.PosedMesh == null) continue;
                Vector2 at = r.PosedMesh.TransformPoint(new Vector3(0f, 0f, r.WaterlineMeters));
                float d = (at - hull.Middle).sqrMagnitude;
                if (d >= near) continue;
                near = d; hers = r; middle = at;
            }
            if (hers == null) return false;
            HullWaterline line = HullWaterline.Of(hers.ReflectionMesh, hers.WaterlineMeters);
            if (line == null) return false;
            if (!line.Known) _work += line.ReadOn(TrianglesPerStep);
            Matrix4x4 level = IsoFacetMath.RigToWorld(hers.HeadingDirUnits, hers.ReflectionElevation, 0.0, 0.0);
            hull.Middle = middle;
            hull.Lift = middle.y - hers.transform.position.y;
            hull.Across = new Vector2(level.m00, level.m10);
            hull.Ahead = new Vector2(level.m01, level.m11);
            hull.Line = line;
            hull.Hers = hers;
            if (hull.Owner == 0) hull.Owner = OwnerOf(hers);
            return true;
        }

        /// <summary>A hull drawn from a sheet: the egg her foam parts round. It is laid point by point under the surface's
        /// own lift.</summary>
        private void FromHerOutline(ref Hull hull, Vector4 shape, Vector2 laid, float level)
        {
            float det = shape.x * shape.w - shape.y * shape.z;
            if (Mathf.Abs(det) < 1e-6f) return;
            // Her own lines as they are drawn: the lift each end was laid under, given back.
            Vector2 beam = new Vector2(shape.w, -shape.z) / det, stem = new Vector2(-shape.y, shape.x) / det;
            beam.y += Surface(laid + beam, hull, level) - hull.Lift;
            stem.y += Surface(laid + stem, hull, level) - hull.Lift;
            hull.Across = beam;
            hull.Ahead = stem;
            hull.Line = HullWaterline.Egg;
        }

        /// <summary>Under whose name her waves are laid (<see cref="FoamInjector"/>): the body she moves with, or that itself.</summary>
        private static int OwnerOf(Component hers)
        {
            Rigidbody2D body = hers.GetComponentInParent<Rigidbody2D>();
            if (body != null) return HullWaves.OwnerOf(body.gameObject);
            FoamInjector foam = hers.GetComponentInParent<FoamInjector>();
            return foam != null ? HullWaves.OwnerOf(foam.gameObject) : 0;
        }

        /// <summary>One of the places she is looked at: how far ahead of amidships, and on which side; her transom is the last.</summary>
        private static void SpotOf(in Hull hull, int spot, float shift, out float y, out float side)
        {
            if (spot == HullSpots - 1) { y = hull.Line.Aft; side = 0f; return; }
            y = Mathf.Lerp(hull.Line.Aft, hull.Line.Fore, Mathf.Clamp(UpHerSide[spot / 2] + shift, 0.05f, 0.94f));
            side = spot % 2 == 0 ? 1f : -1f;
        }

        /// <summary>A point of the line the water draws round her, and how far the water stands above her own line there: the
        /// surface stands at another height at her bow than amidships, and she pitches and rolls in it. Where it stands
        /// higher on her than at rest, her side stands farther out.</summary>
        private Vector2 OnHer(in Hull hull, int spot, float level, out float higher, out float surface, float shift = 0f)
        {
            SpotOf(hull, spot, shift, out float y, out float side);
            higher = surface = 0f;
            Vector2 at = hull.Middle;
            if (hull.Hers != null)
            {
                // Where the sea cuts her as she is drawn. She rides heavily, not as the water stands, and is set down in it; and
                // of every metre the water stands higher it climbs her planking by the gain of the two pictures laid one on
                // the other (HullSettleMath, whose law this is: change them together).
                float e = hull.Hers.ReflectionElevation * Mathf.Deg2Rad, cos = Mathf.Cos(e), gain = Mathf.Sin(e) * (cos + Mathf.Sin(e));
                float rest = hull.Hers.WaterlineMeters, ride = hull.Hers.ReflectionHeave, held = hull.Hers.ReflectionDepthHeave, z = rest;
                Vector2 stands = hull.Hers.transform.position;
                Transform posed = hull.Hers.PosedMesh;
                for (int pass = 0; pass < 2; pass++)
                {
                    float x = hull.Line.Half(y, z - rest) * side;
                    Vector2 ground = stands + hull.Across * x + hull.Ahead * y;
                    surface = Surface(ground, hull, level);
                    float tilt = posed.TransformPoint(new Vector3(x, y, z)).y - (ground.y + ride + z * cos);   // as she pitches and rolls
                    z = Mathf.Max(0f, gain * (surface - tilt) - Mathf.Sin(e) * (Mathf.Sin(e) * ride + cos * held));
                }
                higher = (z - rest) * cos;
                z = Mathf.Min(z, rest + hull.Line.Rail(y));   // gone over her rail it stands on that
                at = posed.TransformPoint(new Vector3(hull.Line.Half(y, z - rest) * side, y, z));
                return at;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                float x = hull.Line.Half(y, higher / IsoGround.HeightScale) * side;
                at = hull.Middle + hull.Across * x + hull.Ahead * y;
                float rise = Surface(new Vector2(at.x, at.y - hull.Lift), hull, level) - hull.Lift;
                at.y += rise;
                surface = hull.Lift + rise;
                if (pass == 1) higher = 0.5f * rise;   // no lean of hers is known: she follows it by half
            }
            return at;
        }

        /// <summary>By her own place in the drawing: before her where her side faces us, behind her where it faces away: only what
        /// is thrown up over her rail shows there.</summary>
        private static int OrderOn(in Hull hull, bool near, float level)
        {
            float y = hull.Middle.y - StandableOutline.Lift(level);
            int order = EffectSorting.OrderAt(SortedEffect.WindSpray, y + (near ? -0.5f : BehindHer));
            if (hull.Hers == null) return order;
            SortingGroup hers = null;
            for (Transform up = hull.Hers.transform; up != null; up = up.parent)
                if (up.TryGetComponent(out SortingGroup g)) hers = g;   // the outermost is the one she is sorted by
            if (hers == null) return order;
            return near ? Mathf.Max(order, hers.sortingOrder + 1) : Mathf.Min(order, hers.sortingOrder - RungsBehindHer);
        }
        private static bool LiesOpen(in Hull hull) => hull.Hers != null && hull.Hers.CutawayShown.Opens;

        /// <summary>With her house cut open to look into, how far water may climb her near side there before it lies over her
        /// floor. Forward of the house her own rail holds it, and at her bow a little comes over.</summary>
        private static float RoomUnderHerFloor(in Hull hull, float y, float bow, float higher)
        {
            float rail = Mathf.Min(hull.Line.Rail(y), HullWaterline.ReadUpTo), floor = Mathf.Min(rail, hull.Line.Sheer - FloorUnderHerRail);
            return Mathf.Lerp(floor, rail, bow) + 0.8f * bow - higher / Mathf.Cos(hull.Hers.ReflectionElevation * Mathf.Deg2Rad);
        }

        private static float TowardHerBow(in Hull hull, float y) => Mathf.InverseLerp(0.75f, 0.92f, (y - hull.Line.Aft) / Mathf.Max(0.01f, hull.Line.Fore - hull.Line.Aft));

        /// <summary>The same for what is on its way: the sea goes on rising under it, and she goes down to meet it.</summary>
        private static float CeilingOn(in Hull hull, int spot, float shift, bool near, float higher)
        {
            if (!near || !LiesOpen(hull)) return float.MaxValue;
            SpotOf(hull, spot, shift, out float y, out _);
            return RoomUnderHerFloor(hull, y, spot == HullSpots - 1 ? 0f : TowardHerBow(hull, y), higher) * HeightPixels;
        }

        private void MeetAHull(in SplashSettings splash, float level, int i, double now, int key)
        {
            ref Hull hull = ref _hulls[i];
            // What meets her is the sea less her own way: running into it she takes it on the bow and harder, running
            // before it hardly at all.
            Vector2 meets = WayOfTheSea(hull.Sea.Shore) * WaveMetresPerSecond - hull.Way;
            float hard = Mathf.Clamp(meets.magnitude / WaveMetresPerSecond, 0f, 1.8f);
            Vector2 from = meets.normalized;
            float aft = hull.Line.Aft, fore = hull.Line.Fore, reach = (fore - aft) * 0.03f;
            float beam = Mathf.Min(2f * hull.Line.Half(0f, 0f) * hull.Across.magnitude, (fore - aft) * hull.Ahead.magnitude);
            for (int spot = 0; spot < HullSpots; spot++)
            {
                if (!Turns(spot)) continue;
                ref Swell w = ref _hullSwells[i * HullSpots + spot];
                Vector2 at = OnHer(hull, spot, level, out float higher, out float surface);
                // It is the wave that breaks on her. Her own riding and plunging makes it softer or harder, and breaks nothing alone.
                float h = surface > 0f ? Mathf.Clamp(higher + OfTheWaveItself * surface, LeastOfTheWave * surface, MostOfTheWave * surface) : surface;
                if (!Rises(ref w, h, hull.Sea.Fresh || hull.WasFresh, _since[spot & 1], Mix(key, spot), now, HerFlicker)) continue;
                // She pitches and rolls quickly in the least of seas: that alone throws nothing up, only water that rises on her.
                float up = SplashMath.Throw(splash, w.Crest, Mathf.Min(w.Quick, SteepestSea * w.Crest), 1f);
                if (!w.Let && up >= LeastThrow)
                {
                    float shift = (AmbientParticleMath.Hash01(w.Its, 29) - 0.5f) * 0.22f;
                    at = OnHer(hull, spot, level, out higher, out _, shift);
                    SpotOf(hull, spot, shift, out float y, out float side);
                    bool stern = spot == HullSpots - 1;
                    // Square off her there.
                    Vector2 runs = stern ? hull.Across : hull.Ahead * (2f * reach) + hull.Across * (side * (hull.Line.Half(y + reach, 0f) - hull.Line.Half(y - reach, 0f)));
                    float ahead = stern ? 0f : 2f * reach / Mathf.Max(1e-4f, runs.magnitude);   // of every metre along her side so much is along her
                    runs = runs.normalized;
                    var way = new Vector2(-runs.y, runs.x);
                    if (Vector2.Dot(way, stern ? -hull.Ahead : hull.Across * side) < 0f) way = -way;
                    float square = -Vector2.Dot(way, from), share = splash.OffAHull * hard * Mathf.Lerp(Glancing, SquareOn, square);
                    if (square <= 0.1f) w.Let = true;   // her lee
                    else if (hull.Hers != null && StandsClear(hull, y, higher / Mathf.Cos(hull.Hers.ReflectionElevation * Mathf.Deg2Rad))) { }   // nothing of her side is there to break on
                    else if (up * share >= LeastThrow)
                    {
                        if (runs.x < 0f) { runs = -runs; ahead = -ahead; }
                        // Toward us or behind her is how her side faces there, not where it lies: with her bow to us her far bow lies low too.
                        bool near = way.y < 0f;
                        // On the side toward us it stands in front of her: never higher than her side. Right ahead
                        // or astern of her, and beyond her, nothing of her deck lies behind it.
                        float most = beam * splash.HullNearSidePerBeam * (near ? Mathf.Lerp(1f, 2.2f, Mathf.InverseLerp(0.75f, 0.95f, Mathf.Abs(Vector2.Dot(way, hull.Ahead.normalized)))) : 3f);
                        // At her bow nothing holds it under the rail: there it comes up over her, and blows aft.
                        float bow = stern ? 0f : TowardHerBow(hull, y);
                        most *= Mathf.Lerp(1f, splash.BowTimesSide, near ? bow : 0f);
                        // With her house cut open to look into, none of it comes over her rail: it would fall in the room.
                        bool open = LiesOpen(hull);
                        float ends = open ? 0f : Mathf.Min(hull.Line.Rail(y), HullWaterline.ReadUpTo), over = 0.2f + 4f * bow;
                        if (near && hull.Hers != null) most = Mathf.Min(most, open ? Mathf.Max(LeastThrow, RoomUnderHerFloor(hull, y, bow, higher)) : Mathf.Max(LeastThrow, ends - higher / Mathf.Cos(hull.Hers.ReflectionElevation * Mathf.Deg2Rad)) + over);
                        float opens = (1f + bow) * Mathf.Lerp(0.8f, 1.5f, AmbientParticleMath.Hash01(w.Its, 37));   // how much of that it takes the sea says as it comes on: now it only begins
                        if (open) bow = 0f;
                        var place = new Place { Water = at, Along = runs, Edge = Meets.Nothing, Freeboard = float.MaxValue, Sea = hull.Sea, Order = OrderOn(hull, near, level) };
                        // Where her side runs up the screen only a short piece of it: the rest of her foot there lies under her flare.
                        float width = (stern ? 0.8f * hull.Line.Half(aft, 0f) * hull.Across.magnitude : 0.1f * (fore - aft) * hull.Ahead.magnitude) * GamePixelsPerMetre * opens;
                        if (Begin(ref w, place, 1, i, spot, share, Mathf.Min(most, splash.HighestThrow), Mathf.Clamp(Mathf.Min(width, 22f / Mathf.Max(0.05f, Mathf.Abs(runs.y))), 3f, HullHalf), way, near, at, now)) { if (!stern) AlongHer(w.Body - 1, hull, y, side, ahead, runs); _thrown[w.Body - 1].Near = near; _thrown[w.Body - 1].Quiet = open; _thrown[w.Body - 1].Shift = shift; _thrown[w.Body - 1].Bow = bow; _thrown[w.Body - 1].Way = hull.Way; }
                    }
                }
                Feed(ref w, h, up);
            }
            hull.WasFresh = hull.Sea.Fresh;
        }

        /// <summary>Her side is no straight wall: the foot of what is thrown up follows it, and ends where she ends.</summary>
        private void AlongHer(int body, in Hull hull, float y, float side, float ahead, Vector2 runs)
        {
            float here = hull.Line.Half(y, 0f);
            for (int c = 0; c < _water.At(body).Columns; c++)
            {
                float along = _water.AlongAt(body, c) / GamePixelsPerMetre, there = y + along * ahead;
                bool stands = there > hull.Line.Aft && there < hull.Line.Fore;
                Vector2 lies = hull.Ahead * (there - y) + hull.Across * (side * (hull.Line.Half(there, 0f) - here));
                _water.Bend(body, c, stands ? (lies - runs * along) * GamePixelsPerMetre : Vector2.zero, stands);
            }
        }

        private const float FloorUnderHerRail = 0.45f;   // metres: so much lower the floor of an open house ends
        private const float AsGoodAsUnder = 0.1f;   // metres: so near her rail the next lap is over it, and her side is read no finer
        private const float OutOfTheWater = 0.08f;   // metres: half her width where the water stands

        /// <summary>That end of her is lifted out of the water, or the water has gone over her rail there.</summary>
        private static bool StandsClear(in Hull hull, float y, float higher) =>
            higher > hull.Line.Rail(y) - AsGoodAsUnder || hull.Line.Half(y, higher) < Mathf.Max(OutOfTheWater, 0.5f * hull.Line.Half(y, 0f));   // the edge of her stem is no side

        /// <summary>A drop the wind drives at a hull goes up her side: it is held at her waterline, and moves with it.</summary>
        private bool KeepOutOfTheHulls(ref Vector2 at)
        {
            for (int i = 0; i < _hullCount; i++)
            {
                ref Hull hull = ref _hulls[i];
                if (hull.Line == null || !hull.Line.Known) continue;
                Vector2 d = at - hull.Middle;
                float det = hull.Across.x * hull.Ahead.y - hull.Across.y * hull.Ahead.x;
                if (Mathf.Abs(det) < 1e-6f) continue;
                float x = (d.x * hull.Ahead.y - d.y * hull.Ahead.x) / det, y = (hull.Across.x * d.y - hull.Across.y * d.x) / det;
                if (y <= hull.Line.Aft || y >= hull.Line.Fore) continue;
                float half = hull.Line.Half(y, 0f), side = x < 0f ? -1f : 1f;
                if (x * side >= half) continue;
                // Out the nearest way: over her side, or off her transom.
                if ((half - x * side) * hull.Across.magnitude <= (y - hull.Line.Aft) * hull.Ahead.magnitude) x = half * side; else y = hull.Line.Aft;
                at = hull.Middle + hull.Across * x + hull.Ahead * y;
                return true;
            }
            return false;
        }
    }
}
