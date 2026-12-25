using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Spray struck off the pier and the shore, and the lamps it crosses.</b> Each hard puff strikes at a few
    /// places along the pier's weather side and the shore line: solid lumps of wet jump up at the edge, drops
    /// jump, and short flat runs of whole pixels are torn off it down the wind, thick and low by the edge and few
    /// further off. Then the air settles till the next. Nothing starts over open water. Each gust takes a share of
    /// the waterside lamps' light as it goes by.
    ///
    /// <para>It is water, not sparks: cool, dim, never turned off the pixel grid. None is drawn over a room whose
    /// roof is cut away, it hangs still in a pause, and nothing flying is ever taken out of the air for something
    /// new.</para>
    ///
    /// <para>A lamp on a fixed post does not swing, so its light is what moves. A lamp away from the water is left
    /// alone. Under <see cref="GaleLookSettings.StartsAtWind"/> nothing here draws and no lamp is touched.</para>
    ///
    /// <para>A picture only: it reads the live wind, the water level and the ground, changes neither the sea nor
    /// its shader, and saves nothing. One fixed pool, no allocation once it is built.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GaleSpray : MonoBehaviour
    {
        private struct Streak
        {
            public bool Alive;
            public Vector2 Pos;
            public Vector2 Velocity;
            public float Gravity, Age, Life, Solid;
            public Sprite Shape;
            public int Lump;   // above 0: a lump of the strike's body, and which one
        }

        /// <summary>A place at the water's edge the wind comes in at, and whether a puff is striking it.</summary>
        private struct Place
        {
            public Vector2 At, Along;   // on the edge, and the way the edge runs
            public float Until;      // known good till then: the tide and the view move on
            public float StrikesAt, Struck;
        }

        private const float GamePixelsPerMetre = PixelPuffs.PixelsPerMetre;
        private const float SlowTickSeconds = 0.5f;
        private const int MaxLamps = 24, MaxPlaces = 48, LooksPerTick = 3, MostAtOnce = 24;
        private const float KeepAPlaceSeconds = 6f, FarthestLook = 8f;
        private const int GustSeed = 71;
        private const float DepthOffset = 0.01f;   // nearer the camera than any lamp's quad, for the tie in order
        // The runs, drawn once: every way a streak can lie, in a few lengths (shares of the longest).
        private const int Ways = 16;
        private const int DropPixels = 3;
        private static readonly float[] Lengths = { 0.35f, 0.5f, 0.75f, 1f };
        // The body of a strike: solid lumps of wet, game pixels across, breaking up smaller as they go.
        private const int LumpSteps = 4, LumpShapes = 3, LumpsPerPlace = 8;
        private static readonly string[] Lumps =
        {
            ".##.../#####./######/.####./..##..", ".###../######/#####./..###.", "..##../.#####/######/###...",
            ".###./#####/.####", "###./####/.###/..#.", "..##/####/##..",
            "##/#.", ".#/##", "###/.#.",
            "##", "#", "#/#",
        };

        private Streak[] _pool;
        private SpriteRenderer[] _renderers;
        private SortingGroup _group;
        private Sprite[] _runs;      // [way * Lengths + length], then one drop per way
        private Sprite[] _lumps;     // [step * LumpShapes + shape]
        private Texture2D _sheet;
        private int _longest;
        private float _carry, _nextSlowTick, _nextStrike;
        private float _seconds;      // its own running time: it stops when the game does
        private int _cursor, _salt, _alive;

        // Lamps standing by the water, refreshed on the slow tick.
        private readonly SceneLight[] _lamps = new SceneLight[MaxLamps];
        private int _lampCount;

        private readonly Place[] _places = new Place[MaxPlaces];
        private int _placeCursor;

        /// <summary>Places at the water's edge it can strike at now (tests, plates).</summary>
        public int PlaceCount { get; private set; }
        /// <summary>Streaks on screen now (tests, plates).</summary>
        public int Alive => _alive;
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

        private void Awake()
        {
            _group = gameObject.AddComponent<SortingGroup>();
            // Above the night's shade and over the lamps' own light too, so its colour is just what is chosen for it:
            // under them a lamp made it four times brighter, and it flew by like sparks.
            _group.sortingOrder = SceneLight.MaxSortingOrder;
            _group.sortAtRoot = true;
        }

        private void OnDisable() => Still();

        private void OnDestroy() => ForgetTheRuns();

        private void Update() => Tick(Time.deltaTime);

        /// <summary>One step. Public so a test can walk it without waiting on frames.</summary>
        public void Tick(float dt)
        {
            // In a pause the air stands with the sea; behind the title's own picture there is none of it at all.
            if (GameServices.Clock != null && GameServices.Clock.IsPaused)
            {
                if (ShellFlow.AtTitle && (_alive > 0 || _lampCount > 0)) Still();
                return;
            }

            _seconds += dt;
            float seconds = _seconds;
            var env = GameServices.Environment;
            GaleLookSettings look = GameServices.GaleLook;
            Vector2 wind = env != null && GameServices.Clock != null ? LocalWeather.Shade(env.Sample()).WindVector : Vector2.zero;
            float gale = look.Strength01(wind.magnitude);
            if (gale <= 0f)
            {
                if (_alive > 0 || _lampCount > 0) Still();
                return;
            }

            Camera cam = AmbientGlobals.ResolveCamera();
            ITidalTerrain ground = GameServices.TidalTerrain;
            if (cam == null || ground == null) { Still(); return; }
            EnsurePool(Mathf.Max(1, look.StreakCount), Mathf.Clamp(look.StreakPixels, 4, 32));

            float level = env.WaterLevelAt(GameServices.Clock.TotalSeconds);
            if (seconds >= _nextSlowTick)
            {
                _nextSlowTick = seconds + SlowTickSeconds;
                FindLampsByTheWater(ground, level, look.LampWatersideMetres);
            }

            Vector2 dir = wind.normalized;
            float gust = GaleBeat.Gust01(seconds, GustSeed, look.GustSeconds);
            for (int i = 0; i < _lampCount; i++)
            {
                SceneLight lamp = _lamps[i];
                if (lamp == null) continue;
                // The same gust reaches each lamp in its turn, down the wind.
                float at = seconds - Vector2.Dot(lamp.WorldOrigin, dir) / 14f;
                lamp.PassingSpray = look.LampSprayDim * gale * GaleBeat.Gust01(at, GustSeed, look.GustSeconds);
            }

            Vector2 centre = cam.transform.position;
            float halfHeight = cam.orthographic ? cam.orthographicSize : 8f;
            var half = new Vector2(halfHeight * cam.aspect, halfHeight);

            for (int k = 0; k < LooksPerTick; k++) LookForAnEdge(ground, level, centre, half, dir, seconds);
            CountThePlaces(centre, half, seconds);
            if (PlaceCount > 0 && seconds >= _nextStrike && gust * gale >= look.SlapGust)
            {
                _nextStrike = seconds + look.SlapSeconds + look.SlapEverySeconds;
                Strike(look, centre, half, dir, seconds);
            }
            Throw(look, dir, wind.magnitude, gale, seconds, dt);

            Draw(look, dt, gale, LightMath.CameraDepthZ(cam.transform.position.z, cam.transform.forward.z, cam.nearClipPlane, DepthOffset));
        }

        /// <summary>
        /// One look for a place the wind drives the sea against: from a chance point on screen, along the wind to
        /// where water meets something standing. A pier's lee side and open water never answer.
        /// </summary>
        private void LookForAnEdge(ITidalTerrain ground, float level, Vector2 centre, Vector2 half, Vector2 dir, float seconds)
        {
            int salt = ++_salt;
            Vector2 p = centre + new Vector2((AmbientParticleMath.Hash01(salt, 13) * 2f - 1f) * half.x,
                                             (AmbientParticleMath.Hash01(salt, 31) * 2f - 1f) * half.y);
            bool dry = Stands(ground, level, p);
            Vector2 step = dir * (dry ? -0.5f : 0.5f), far = p;
            float gone = 0f;
            while (gone < FarthestLook && Stands(ground, level, far) == dry) { far += step; gone += 0.5f; }
            if (gone >= FarthestLook) return;
            Vector2 wet = dry ? far : far - step, on = dry ? far - step : far;
            for (int i = 0; i < 4; i++)
            {
                Vector2 mid = (wet + on) * 0.5f;
                if (Stands(ground, level, mid)) on = mid; else wet = mid;
            }
            _places[_placeCursor] = new Place { At = on, Along = WayOfTheEdge(ground, level, on, dir), Until = seconds + KeepAPlaceSeconds, StrikesAt = float.MaxValue };
            _placeCursor = (_placeCursor + 1) % MaxPlaces;
        }

        /// <summary>Which way the edge runs at a point of it: square to where the dry lies.</summary>
        private static Vector2 WayOfTheEdge(ITidalTerrain ground, float level, Vector2 at, Vector2 dir)
        {
            Vector2 dry = Vector2.zero;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (Stands(ground, level, at + d * 0.4f)) dry += d;
            }
            dry = dry.sqrMagnitude > 1e-4f ? dry.normalized : dir;
            return new Vector2(-dry.y, dry.x);
        }

        private static bool Stands(ITidalTerrain ground, float level, Vector2 p) =>
            ground.ElevationAt(p) > level || StandableSurfaces.TryGetDeckElevationNow(p, out _);

        private void CountThePlaces(Vector2 centre, Vector2 half, float seconds)
        {
            PlaceCount = 0;
            for (int i = 0; i < MaxPlaces; i++) if (InSight(i, centre, half, seconds)) PlaceCount++;
        }

        private bool InSight(int i, Vector2 centre, Vector2 half, float seconds) =>
            _places[i].Until > seconds && Mathf.Abs(_places[i].At.x - centre.x) <= half.x + 1f
                                       && Mathf.Abs(_places[i].At.y - centre.y) <= half.y + 1f;

        /// <summary>A hard puff: it reaches a few of the places, the ones up the wind first.</summary>
        private void Strike(in GaleLookSettings look, Vector2 centre, Vector2 half, Vector2 dir, float seconds)
        {
            int want = Mathf.Min(look.SlapPlaces, PlaceCount), at = (int)(AmbientParticleMath.Hash01(++_salt, 5) * MaxPlaces);
            for (int n = 0; n < MaxPlaces && want > 0; n++)
            {
                int i = (at + n * 7) % MaxPlaces;
                if (!InSight(i, centre, half, seconds)) continue;
                want--;
                float reach = Vector2.Dot(_places[i].At - centre, dir) / Mathf.Max(half.x, half.y);   // -1 up the wind .. 1 down it
                _places[i].StrikesAt = seconds + 0.15f * (1f + Mathf.Clamp(reach, -1f, 1f));
                _places[i].Struck = 0f;
                _places[i].Until = seconds + KeepAPlaceSeconds;
            }
        }

        /// <summary>What the struck places throw up in this step.</summary>
        private void Throw(in GaleLookSettings look, Vector2 dir, float windMs, float gale, float seconds, float dt)
        {
            int striking = 0;
            for (int i = 0; i < MaxPlaces; i++)
            {
                ref Place place = ref _places[i];
                if (!Struck(place, look, seconds)) continue;
                striking++;
                if (place.Struck > 0f) continue;
                place.Struck = 1f;
                for (int k = 0; k < Mathf.CeilToInt(LumpsPerPlace * gale); k++) StandUp(place, dir, windMs);
                for (int k = 0; k < look.DropsPerSlap; k++) TearOff(look, place, dir, windMs, drop: true);
            }
            if (striking == 0) { _carry = 0f; return; }

            _carry += look.StreaksPerSecond * gale * dt;
            int throws = Mathf.Min(MostAtOnce, Mathf.FloorToInt(_carry));
            _carry = Mathf.Min(_carry - throws, 1f);
            for (int k = 0; k < throws; k++)
            {
                int which = (int)(AmbientParticleMath.Hash01(++_salt, 57) * striking);
                for (int i = 0; i < MaxPlaces; i++)
                {
                    if (!Struck(_places[i], look, seconds) || which-- > 0) continue;
                    if (k % 5 < 2) StandUp(_places[i], dir, windMs); else TearOff(look, _places[i], dir, windMs, drop: false);
                    break;
                }
            }
        }

        private static bool Struck(in Place place, in GaleLookSettings look, float seconds) =>
            place.Until > seconds && seconds >= place.StrikesAt && seconds < place.StrikesAt + look.SlapSeconds;

        /// <summary>The body of it: lumps of wet that jump up along the edge and lean off down the wind.</summary>
        private void StandUp(in Place edge, Vector2 dir, float windMs)
        {
            int salt = ++_salt;
            float a = AmbientParticleMath.Hash01(salt, 61) * 2f - 1f, b = AmbientParticleMath.Hash01(salt, 83), c = AmbientParticleMath.Hash01(salt, 97);
            Fly(new Streak
            {
                Pos = edge.At + edge.Along * (a * 1.1f),
                // The highest in the middle, like any splash.
                Velocity = dir * (windMs * (0.08f + 0.2f * b)) + Vector2.up * ((0.5f + 3.6f * c * c) * (1f - 0.6f * a * a)),
                Gravity = 6f,
                Life = 0.32f + 0.38f * c,
                Shape = _lumps[salt % LumpShapes],
                Lump = 1 + salt % LumpShapes,
                Solid = 0.85f,
            });
        }

        /// <summary>One drop or run torn off it. Most are slow, heavy and gone by the edge; the few quick ones carry.</summary>
        private void TearOff(in GaleLookSettings look, in Place edge, Vector2 dir, float windMs, bool drop)
        {
            int salt = ++_salt;
            float a = AmbientParticleMath.Hash01(salt, 13) * 2f - 1f, b = AmbientParticleMath.Hash01(salt, 43),
                  quick = AmbientParticleMath.Hash01(salt, 89);
            quick *= drop ? 0.25f : quick;   // squared: the slow are many
            Vector2 v = dir * (windMs * (0.12f + 0.8f * quick)) + Vector2.up * ((drop ? 1.4f : 0.5f) + 1.6f * b * (1f - quick));
            bool dot = drop || quick < 0.35f;
            Fly(new Streak
            {
                Pos = edge.At + edge.Along * (a * 0.9f),
                Velocity = v,
                Gravity = look.DropGravity * (dot ? 1f : 0.6f),
                Life = 0.22f + 0.3f * b + 0.2f * quick,
                Shape = dot ? _runs[Ways * Lengths.Length + Way(v)]
                            : _runs[Way(v) * Lengths.Length + Mathf.Min(Lengths.Length - 1, (int)(quick * Lengths.Length))],
                Solid = dot ? 1f : 0.85f,
            });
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

        private void Draw(in GaleLookSettings look, float dt, float gale, float depth)
        {
            transform.position = new Vector3(0f, 0f, depth);
            Color night = AmbientGlobals.DayNightTint;
            // The hour's own light on it, and never quite black: salt water is the last thing to go dark.
            Color dark = Within(look.WetByDay * night + look.WetInTheDark, look.WetByDay);
            bool rooms = ShownRoofedRooms.Count > 0;
            const float pixel = 1f / GamePixelsPerMetre;
            for (int i = 0; i < _pool.Length; i++)
            {
                ref Streak s = ref _pool[i];
                SpriteRenderer r = _renderers[i];
                if (!s.Alive) continue;
                s.Age += dt;
                if (s.Age >= s.Life)
                {
                    s.Alive = false;
                    _alive--;
                    if (r.enabled) r.enabled = false;
                    continue;
                }
                s.Velocity.y -= s.Gravity * dt;
                s.Pos += s.Velocity * dt;
                if (s.Lump > 0)
                    s.Shape = _lumps[Mathf.Min(LumpSteps - 1, (int)(s.Age / s.Life * LumpSteps)) * LumpShapes + s.Lump - 1];
                Vector2 size = s.Shape.bounds.size;
                var low = new Vector2(Mathf.Round((s.Pos.x - size.x * 0.5f) * GamePixelsPerMetre) * pixel,
                                      Mathf.Round((s.Pos.y - size.y * 0.5f) * GamePixelsPerMetre) * pixel);
                if (rooms && OverAnOpenRoom(low, size))
                {
                    s.Alive = false;
                    _alive--;
                    r.enabled = false;
                    continue;
                }

                float lit = 0f;
                var lampColour = Color.clear;
                for (int k = 0; k < _lampCount; k++)
                {
                    SceneLight lamp = _lamps[k];
                    if (lamp == null) continue;
                    float reach = Mathf.Max(0.5f, lamp.ReachMetres);
                    float near = 1f - Mathf.Clamp01((s.Pos - lamp.WorldOrigin).magnitude / reach);
                    if (near <= lit) continue;
                    lit = near;
                    lampColour = Color.Lerp(look.WetByLamp, lamp.Color * look.WetByLamp.maxColorComponent, look.WetLampTint);
                }
                float lamplight = lit <= 0f ? 0f : (lit > 0.35f ? 1f : 0.6f);   // flat steps, no glow
                Color colour = Within(dark + lampColour * lamplight, look.WetByDay);
                // Short and flat: whole on, a touch thinner in its last fifth, gone.
                float edge = s.Lump == 0 && s.Age > s.Life * 0.8f ? 0.5f : 1f;
                colour.a = Mathf.Lerp(look.StreakAlphaUnlit, look.StreakAlphaLit, lamplight) * s.Solid * edge
                           * Mathf.Lerp(0.6f, 1f, gale);

                r.transform.position = new Vector3(low.x, low.y, depth);
                if (!ReferenceEquals(r.sprite, s.Shape)) r.sprite = s.Shape;
                r.color = colour;
                if (!r.enabled) r.enabled = true;
            }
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

        private void EnsurePool(int count, int longest)
        {
            if (_runs == null || _longest != longest) DrawTheRuns(longest);
            if (_pool != null && _pool.Length == count) return;
            if (_renderers != null)
                for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) Destroy(_renderers[i].gameObject);
            _pool = new Streak[count];
            _renderers = new SpriteRenderer[count];
            _cursor = _alive = 0;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("streak");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sortingOrder = SceneLight.MaxSortingOrder;
                r.enabled = false;
                _renderers[i] = r;
            }
        }

        /// <summary>Draws every run once, as stepped lines of whole pixels: nothing is turned or stretched after.</summary>
        private void DrawTheRuns(int longest)
        {
            Still();
            ForgetTheRuns();
            _longest = longest;
            int cell = longest + 2, kinds = Lengths.Length + 1;
            _sheet = new Texture2D(cell * Ways, cell * (kinds + 1), TextureFormat.RGBA32, false)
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
                int x0 = k * cell, y0 = kinds * cell;
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        if (rows[y][x] == '#') ink[(y0 + rows.Length - 1 - y) * _sheet.width + x0 + x] = new Color32(255, 255, 255, 255);
                _lumps[k] = Sprite.Create(_sheet, new Rect(x0, y0, rows[0].Length, rows.Length), Vector2.zero, GamePixelsPerMetre, 0, SpriteMeshType.FullRect);
                _lumps[k].hideFlags = HideFlags.HideAndDontSave;
            }
            _sheet.SetPixels32(ink);
            _sheet.Apply(false, true);
        }

        private void ForgetTheRuns()
        {
            if (_runs != null) foreach (Sprite old in _runs) Drop(old);
            if (_lumps != null) foreach (Sprite old in _lumps) Drop(old);
            Drop(_sheet);
            _runs = _lumps = null;
            _sheet = null;
        }

        private static void Drop(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        /// <summary>The wind has dropped: nothing flying, every lamp as it was.</summary>
        private void Still()
        {
            for (int i = 0; i < _lampCount; i++)
            {
                if (_lamps[i] != null) _lamps[i].PassingSpray = 0f;
                _lamps[i] = null;
            }
            _lampCount = 0;
            _carry = 0f;
            _nextSlowTick = 0f;
            for (int i = 0; i < MaxPlaces; i++) _places[i] = default;
            PlaceCount = 0;
            if (_pool == null) return;
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i].Alive = false;
                if (_renderers[i] != null) _renderers[i].enabled = false;
            }
            _alive = 0;
        }
    }
}