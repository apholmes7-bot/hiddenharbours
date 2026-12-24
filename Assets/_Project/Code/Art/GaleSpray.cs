using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Blown wet, and the lamps it crosses.</b> In a hard wind the edge of the sea comes ashore: a few short,
    /// flat, hard-edged streaks fly with the wind across the shore line and through the light of the lamps that
    /// stand by the water, in gusts, and each gust takes a share of those lamps' light as it goes by.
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
            public float Speed, Fall, Age, Life, Length, Solid;
        }

        private const float GamePixelsPerMetre = 32f;
        private const float SlowTickSeconds = 0.5f;
        private const int TriesPerStreak = 5;
        private const int MaxLamps = 24;
        private const float CameraZOffset = 1f;
        private const float UnlitFloor = 0.2f;
        private const float LampTint = 0.16f;     // more of the lamp than this and the wet reads as sparks

        private Streak[] _pool;
        private SpriteRenderer[] _renderers;
        private SortingGroup _group;
        private Sprite _pixel;
        private float _carry, _nextSlowTick;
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
            // Above the night's shade: a streak carries its own light, as a snowflake does. Under it, a lit streak
            // would come out darker than the lamp it flies through.
            _group.sortingOrder = SortingBands.SunShade + 1;
        }

        private void OnDisable() => Still();

        private void Update() => Tick(Time.deltaTime);

        /// <summary>One step. Public so a test can walk it without waiting on frames.</summary>
        public void Tick(float dt)
        {
            _seconds += dt;
            float seconds = _seconds;
            var env = GameServices.Environment;
            GaleLookSettings look = GameServices.GaleLook;
            Vector2 wind = env != null && GameServices.Clock != null ? env.Sample().WindVector : Vector2.zero;
            float gale = look.Strength01(wind.magnitude);
            if (gale <= 0f)
            {
                if (_alive > 0 || _lampCount > 0) Still();
                return;
            }

            Camera cam = AmbientGlobals.ResolveCamera();
            ITidalTerrain ground = GameServices.TidalTerrain;
            if (cam == null || ground == null) { Still(); return; }
            EnsurePool(Mathf.Max(1, look.StreakCount));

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

            _carry += look.StreaksPerSecond * gale * (0.25f + 1.5f * gust) * dt;
            int spawn = Mathf.Min(8, Mathf.FloorToInt(_carry));
            _carry = Mathf.Min(_carry - spawn, 1f);
            for (int k = 0; k < spawn; k++) Spawn(look, ground, level, centre, half, dir, wind.magnitude);

            Draw(look, dt, dir, gale, centre, half);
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

                int i = _cursor;
                _cursor = (_cursor + 1) % _pool.Length;
                float size = AmbientParticleMath.Hash01(salt, 89);
                if (!_pool[i].Alive) _alive++;
                _pool[i] = new Streak
                {
                    Alive = true,
                    Pos = at,
                    Speed = windMs * (0.7f + 0.5f * size),
                    Fall = 0.6f + 1.6f * AmbientParticleMath.Hash01(salt, 43),
                    Life = 0.35f + 0.4f * AmbientParticleMath.Hash01(salt, 23),
                    Length = Mathf.Max(3f, Mathf.Round(look.StreakPixels * (0.35f + 0.65f * size))),
                    Solid = 0.55f + 0.45f * size,
                };
                return;
            }
        }

        /// <summary>The edge of the sea: shallow or barely dry ground here, and water up the wind of it.</summary>
        private static bool TornOffTheShore(ITidalTerrain ground, float level, Vector2 at, Vector2 dir)
        {
            float here = ground.ElevationAt(at) - level;
            return here > -1.2f && here < 1.5f && ground.ElevationAt(at - dir * 5f) < level;
        }

        private void Draw(in GaleLookSettings look, float dt, Vector2 dir, float gale, Vector2 centre, Vector2 half)
        {
            Color night = AmbientGlobals.DayNightTint;
            var wet = new Color(0.86f, 0.93f, 0.96f);
            // Salt water in the air is the last thing to go dark: it never falls below a dim grey.
            night = new Color(Mathf.Max(night.r, UnlitFloor), Mathf.Max(night.g, UnlitFloor), Mathf.Max(night.b, UnlitFloor * 1.15f));
            float pixel = 1f / GamePixelsPerMetre;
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
                Vector2 v = dir * s.Speed + Vector2.down * s.Fall;
                s.Pos += v * dt;

                float lit = 0f;
                Color colour = wet * night;
                for (int k = 0; k < _lampCount; k++)
                {
                    SceneLight lamp = _lamps[k];
                    if (lamp == null) continue;
                    float reach = Mathf.Max(0.5f, lamp.ReachMetres);
                    float near = 1f - Mathf.Clamp01((s.Pos - lamp.WorldOrigin).magnitude / reach);
                    if (near <= lit) continue;
                    lit = near;
                    colour = Color.Lerp(wet, lamp.Color, LampTint);
                }
                float lamplight = lit <= 0f ? 0f : (lit > 0.35f ? 1f : 0.6f);   // flat steps, no glow
                if (lit > 0f) colour = Color.Lerp(wet * night, colour, lamplight);
                // Short and flat: whole on, a touch thinner in its last fifth, gone.
                float edge = s.Age > s.Life * 0.8f ? 0.5f : 1f;
                colour.a = Mathf.Lerp(look.StreakAlphaUnlit, look.StreakAlphaLit, lamplight) * s.Solid * edge
                           * Mathf.Lerp(0.6f, 1f, gale);

                Transform t = r.transform;
                t.SetPositionAndRotation(
                    new Vector3(Mathf.Round(s.Pos.x * GamePixelsPerMetre) * pixel,
                                Mathf.Round(s.Pos.y * GamePixelsPerMetre) * pixel, -CameraZOffset),
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg));
                t.localScale = new Vector3(s.Length * pixel, pixel, 1f);
                r.color = colour;
                if (!r.enabled) r.enabled = true;
            }
        }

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

        private void EnsurePool(int count)
        {
            if (_pool != null && _pool.Length == count) return;
            if (_renderers != null)
                for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) Destroy(_renderers[i].gameObject);
            if (_pixel == null)
                _pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1, 0,
                                       SpriteMeshType.FullRect);
            _pool = new Streak[count];
            _renderers = new SpriteRenderer[count];
            _cursor = _alive = 0;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("streak");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = _pixel;
                r.sortingOrder = SortingBands.SunShade + 1;
                r.enabled = false;
                _renderers[i] = r;
            }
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