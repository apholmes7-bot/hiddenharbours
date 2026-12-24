using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Blown wet, and the lamps it crosses.</b> In a hard wind the edge of the sea comes ashore: a few short,
    /// flat runs of whole pixels fly with the wind across the shore line and through the light of the lamps that
    /// stand by the water, in gusts, and each gust takes a share of those lamps' light as it goes by. In the
    /// hardest gusts a few drops jump low over a pier's edge.
    ///
    /// <para>It is water, not sparks: cool, dim, never turned off the pixel grid. None is drawn over a room whose
    /// roof is cut away, and it hangs still in a pause.</para>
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
        }

        private const float GamePixelsPerMetre = 32f;
        private const float SlowTickSeconds = 0.5f;
        private const int TriesPerStreak = 5;
        private const int MaxLamps = 24;
        private const float DepthOffset = 0.01f;   // nearer the camera than any lamp's quad, for the tie in order
        // The runs, drawn once: every way a streak can lie, in a few lengths (shares of the longest).
        private const int Ways = 16;
        private const int DropPixels = 3;
        private static readonly float[] Lengths = { 0.2f, 0.35f, 0.55f, 0.75f, 1f };
        // A sea against the pier.
        private const float SlapGust = 0.3f, SlapEverySeconds = 1.3f, DropGravity = 7f;
        private const int SlapSeed = 133, EdgeTries = 24;

        private Streak[] _pool;
        private SpriteRenderer[] _renderers;
        private SortingGroup _group;
        private Sprite[] _runs;      // [way * Lengths + length], then one drop per way
        private Texture2D _sheet;
        private int _longest;
        private float _carry, _nextSlowTick, _nextSlap;
        private float _seconds;      // its own running time: it stops when the game does
        private int _cursor, _salt, _alive;

        // Lamps standing by the water, refreshed on the slow tick.
        private readonly SceneLight[] _lamps = new SceneLight[MaxLamps];
        private int _lampCount;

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
            float gust = GaleBeat.Gust01(seconds, 71);
            for (int i = 0; i < _lampCount; i++)
            {
                SceneLight lamp = _lamps[i];
                if (lamp == null) continue;
                // The same gust reaches each lamp in its turn, down the wind.
                float at = seconds - Vector2.Dot(lamp.WorldOrigin, dir) / 14f;
                lamp.PassingSpray = look.LampSprayDim * gale * GaleBeat.Gust01(at, 71);
            }

            Vector2 centre = cam.transform.position;
            float halfHeight = cam.orthographic ? cam.orthographicSize : 8f;
            var half = new Vector2(halfHeight * cam.aspect, halfHeight);

            _carry += look.StreaksPerSecond * gale * (0.5f + 1.25f * gust) * dt;
            int spawn = Mathf.Min(8, Mathf.FloorToInt(_carry));
            _carry = Mathf.Min(_carry - spawn, 1f);
            for (int k = 0; k < spawn; k++) Spawn(look, ground, level, centre, half, dir, wind.magnitude);

            if (seconds >= _nextSlap && GaleBeat.Gust01(seconds, SlapSeed) * gale > SlapGust)
            {
                _nextSlap = seconds + SlapEverySeconds;
                Slap(look, ground, level, centre, half, dir, wind.magnitude);
            }

            Draw(look, dt, gale, LightMath.CameraDepthZ(cam.transform.position.z, cam.transform.forward.z, cam.nearClipPlane, DepthOffset));
        }

        private void Spawn(in GaleLookSettings look, ITidalTerrain ground, float level, Vector2 centre, Vector2 half,
                           Vector2 dir, float windMs)
        {
            for (int attempt = 0; attempt < TriesPerStreak; attempt++)
            {
                int salt = ++_salt;
                float a = AmbientParticleMath.Hash01(salt, 13), b = AmbientParticleMath.Hash01(salt, 31);
                Vector2 at;
                if (_lampCount > 0 && AmbientParticleMath.Hash01(salt, 7) < 0.6f)
                {
                    // Up the wind of a lamp by the water, so it flies through the light.
                    SceneLight lamp = _lamps[(int)(AmbientParticleMath.Hash01(salt, 57) * _lampCount) % _lampCount];
                    if (lamp == null) continue;
                    float reach = Mathf.Max(2f, lamp.ReachMetres);
                    var across = new Vector2(-dir.y, dir.x);
                    at = lamp.WorldOrigin - dir * (reach * (0.2f + a)) + across * ((b * 2f - 1f) * reach);
                }
                else
                {
                    at = centre + new Vector2((a * 2f - 1f) * half.x, (b * 2f - 1f) * half.y);
                    if (!TornOffTheShore(ground, level, at, dir)) continue;
                }
                if (Mathf.Abs(at.x - centre.x) > half.x + 4f || Mathf.Abs(at.y - centre.y) > half.y + 4f) continue;

                float size = AmbientParticleMath.Hash01(salt, 89);
                Vector2 v = dir * (windMs * (0.7f + 0.5f * size)) + Vector2.down * (windMs * (0.1f + 0.3f * AmbientParticleMath.Hash01(salt, 43)));
                Fly(new Streak
                {
                    Pos = at,
                    Velocity = v,
                    Life = 0.35f + 0.4f * AmbientParticleMath.Hash01(salt, 23),
                    Shape = _runs[Way(v) * Lengths.Length + Mathf.Min(Lengths.Length - 1, (int)(size * Lengths.Length))],
                    Solid = 0.7f + 0.3f * size,
                });
                return;
            }
        }

        private void Fly(Streak s)
        {
            int i = _cursor;
            _cursor = (_cursor + 1) % _pool.Length;
            if (!_pool[i].Alive) _alive++;
            s.Alive = true;
            _pool[i] = s;
        }

        /// <summary>A sea against the pier: a few drops jump low over an edge the wind comes in at, and are gone.</summary>
        private void Slap(in GaleLookSettings look, ITidalTerrain ground, float level, Vector2 centre, Vector2 half,
                          Vector2 dir, float windMs)
        {
            for (int attempt = 0; attempt < EdgeTries; attempt++)
            {
                int salt = ++_salt;
                Vector2 on = centre + new Vector2((AmbientParticleMath.Hash01(salt, 5) * 2f - 1f) * half.x,
                                                  (AmbientParticleMath.Hash01(salt, 17) * 2f - 1f) * half.y);
                if (!StandableSurfaces.TryGetDeckElevationNow(on, out _)) continue;
                for (int side = 0; side < 4; side++)
                {
                    Vector2 outward = side == 0 ? Vector2.up : side == 1 ? Vector2.left : side == 2 ? Vector2.right : Vector2.down;
                    if (Vector2.Dot(outward, -dir) < 0.05f) continue;
                    // Out from here to where the deck ends, if the sea is there.
                    for (float d = 0.25f; d <= 1.5f; d += 0.25f)
                    {
                        Vector2 p = on + outward * d;
                        if (StandableSurfaces.TryGetDeckElevationNow(p, out _)) continue;
                        if (ground.ElevationAt(p) >= level) break;
                        var along = new Vector2(-outward.y, outward.x);
                        for (int k = 0; k < look.DropsPerSlap; k++)
                        {
                            float a = AmbientParticleMath.Hash01(salt + k, 61), b = AmbientParticleMath.Hash01(salt + k, 83);
                            Vector2 v = dir * (windMs * (0.12f + 0.12f * a)) + Vector2.up * (1.2f + 1.3f * b);
                            Fly(new Streak
                            {
                                Pos = p - outward * 0.15f + along * ((a * 2f - 1f) * 0.9f),
                                Velocity = v,
                                Gravity = DropGravity,
                                Life = 0.3f + 0.25f * b,
                                Shape = _runs[Ways * Lengths.Length + Way(v)],
                                Solid = 1f,
                            });
                        }
                        return;
                    }
                }
            }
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

        /// <summary>The edge of the sea: shallow or barely dry ground here, and water up the wind of it.</summary>
        private static bool TornOffTheShore(ITidalTerrain ground, float level, Vector2 at, Vector2 dir)
        {
            float here = ground.ElevationAt(at) - level;
            return here > -1.2f && here < 1.5f && ground.ElevationAt(at - dir * 5f) < level;
        }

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
                float edge = s.Age > s.Life * 0.8f ? 0.5f : 1f;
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
            _sheet = new Texture2D(cell * Ways, cell * kinds, TextureFormat.RGBA32, false)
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
            _sheet.SetPixels32(ink);
            _sheet.Apply(false, true);
        }

        private void ForgetTheRuns()
        {
            if (_runs != null) foreach (Sprite old in _runs) Drop(old);
            Drop(_sheet);
            _runs = null;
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