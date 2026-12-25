using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// A DROP-ON chimney smoke column — a thin plume of pooled puffs that rises from this transform (placed at
    /// a cottage chimney) and BENDS + drifts DOWNWIND on the SAME shared wind the grass/water/mist read, so the
    /// whole coast leans together. Unlike the ambient effects this is the one POSITIONED thing: it is dropped at
    /// the chimney and wired into <c>StPetersBuilder</c> at the cottage so a "Build St Peters" re-run shows
    /// hearth smoke (Pillar 3: a lived-in, inhabited coast).
    ///
    /// <para><b>Shared signals, seam discipline (rule 4) &amp; determinism (rule 5).</b> The downwind bend reads
    /// the shared global wind <c>_WindWorld</c> (<see cref="AmbientGlobals.Wind"/>); it stands thinner at night by the
    /// global day/night tint <c>_DayNightTint</c> — both READ-ONLY. Per-puff variation is the deterministic
    /// <see cref="AmbientParticleMath.Hash01(int,int)"/>, not <see cref="System.Random"/>. It drives no sim and
    /// saves nothing. <b>Performance (rule 7):</b> a fixed recycled pool, one shared sprite/material (batched),
    /// throttled tick — a single thin column is a handful of sprites.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChimneySmoke : MonoBehaviour
    {
        [Tooltip("Every knob of the smoke — pool, emission, rise/bend, look, day/night fade. Tune to taste; " +
                 "defaults are a thin cosy hearth plume that bends downwind.")]
        [SerializeField] private ChimneySmokeConfig _config = ChimneySmokeConfig.Default;

        [Tooltip("Local offset (m) from this transform to the actual flue mouth the smoke leaves from.")]
        [SerializeField] private Vector2 _chimneyOffset = new Vector2(0f, 0.5f);

        [Tooltip("Sorting order for the plume RELATIVE to the building it rises from — the SpriteRenderer on " +
                 "this object, else the nearest one up the parent chain. +1 reads just above the roof. " +
                 "⚠ Relative, not absolute: the building Y-SORTS, so a fixed number would sink underneath " +
                 "it (ADR 0032 re-based the decor band from 2…40 to 2…2402). With no renderer anywhere " +
                 "above, it is used as an absolute order.")]
        [SerializeField] private int _sortingOrder = 1;

        [Tooltip("How often (Hz) the smoke ticks. A slow plume reads fine at a handful of Hz.")]
        [Min(2f)] [SerializeField] private float _tickHz = 20f;

        private const float PuffPixelsPerSize = 20f;  // game pixels across for a puff of size 1
        private const float PuffsToAWisp = 2f;        // so many follow for each one asked for, or solid puffs rise like beads
        private const float EdgeLighter = 0.45f;      // how far the step around a puff goes toward white
        private const float BehindTheBodies = 0.05f;  // every edge lies further off than any body

        private struct Puff
        {
            public bool Alive;
            public Vector2 Origin;
            public float Age;
            public float Lifetime;
            public float SizeJit;
            public float Seed;
        }

        /// <summary>One puff on screen: its shaded body, and behind it the paler step that shows around it.</summary>
        private struct Drawn
        {
            public SpriteRenderer Body, Edge;

            public void Show(bool body, bool edge)
            {
                if (Body.gameObject.activeSelf != body) Body.gameObject.SetActive(body);
                if (Edge.gameObject.activeSelf != edge) Edge.gameObject.SetActive(edge);
            }
        }

        private Puff[] _pool;
        private Drawn[] _renderers;
        private SpriteRenderer _reference;   // the building the plume rises from (may be null)
        private int _appliedOrder = int.MinValue;
        private float _tickTimer;
        private float _emitCarry;
        private int _emitCursor;
        private int _emitCounter;

        private void Awake()
        {
            // The building this plume belongs to. Searched from THIS object upward, so the atmosphere
            // test's chimney block (which carries its own renderer) resolves to itself and the island
            // cottage's bare chimney pivot resolves to the cottage. The pooled puffs are CHILDREN, so
            // they can never be picked up as our own reference.
            _reference = GetComponentInParent<SpriteRenderer>();
            BuildPool();
        }

        /// <summary>
        /// Keep the plume sitting just above the building it rises from. Re-checked on the tick rather
        /// than resolved once, because the building's order is written by a <c>YSortSprite</c> in its own
        /// <c>OnEnable</c> — and nothing orders that against this component's <c>Awake</c>. One int compare
        /// per tick when nothing has moved, which at a handful of Hz is free (rule 7).
        /// </summary>
        private void SyncSortingOrder()
        {
            int want = (_reference != null ? _reference.sortingOrder : 0) + _sortingOrder;
            if (want == _appliedOrder) return;
            _appliedOrder = want;
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i].Body != null) _renderers[i].Body.sortingOrder = _renderers[i].Edge.sortingOrder = want;
        }

        private void OnEnable() => _tickTimer = 0f;

        private void BuildPool()
        {
            // Enough for the close-following puffs of a full gale as well as an ordinary day's.
            GaleLookSettings look = GameServices.GaleLook;
            float most = _config.EmitPerSecond * Mathf.Max(PuffsToAWisp, 1f + look.SmokeCrowd) * _config.Lifetime / (1f + look.SmokeHurry);
            int n = Mathf.Max(1, Mathf.Max(_config.MaxPuffs, Mathf.CeilToInt(most) + 1));
            _pool = new Puff[n];
            _renderers = new Drawn[n];
            for (int i = 0; i < n; i++) _renderers[i] = new Drawn { Body = Hidden("puff"), Edge = Hidden("puff edge") };
            SyncSortingOrder();   // seed it now; the tick keeps it right if the building sorts later
        }

        private SpriteRenderer Hidden(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            go.SetActive(false);
            return sr;
        }

        /// <summary>
        /// How wide a puff is at a moment of its life, and how much of that is its body: game pixels, both even.
        /// It swells as it rises and shrinks away to its end, and the paler edge takes up more and more of it till
        /// the body is gone. Smoke thins this way and by puffs ending (each at its own time), never by fading.
        /// </summary>
        /// <param name="thick01">How thick the whole plume stands: the hour, the wind, the smoke itself.</param>
        /// <param name="body">0 when only the paler step is left.</param>
        public static int WidthAt(in ChimneySmokeConfig config, float sizeJitter, float life01, float thick01, out int body)
        {
            float grown = config.StartSize * sizeJitter * Mathf.Lerp(1f, Mathf.Max(1f, config.Spread), life01) * PuffPixelsPerSize;
            float left = AmbientParticleMath.LifeEnvelope(life01, config.FadeIn, config.FadeOut);
            bool going = life01 > config.FadeIn;
            float full = grown * Mathf.Lerp(0.75f, 1f, thick01);
            int width = PixelPuffs.WidthOf(full * Mathf.Lerp(going ? 0.2f : 0.6f, 1f, going ? Mathf.Sqrt(left) : left));
            body = width - 2 * Mathf.Max(1, Mathf.RoundToInt(going ? 0.6f * width * (1f - left) : 0f));
            if (body < PixelPuffs.Narrowest || (going && body * 2 < width)) body = going ? 0 : width;   // whole at the flue; no small eye at the end
            return width;
        }

        /// <summary>The share of the longest life the n-th puff gets: all of them reach well along the plume, every other
        /// one its end. They drop out evenly, so none is left to fly far off by itself. In a gale all
        /// last: the wind draws them apart as it is.</summary>
        public static float ShareOfLife(int n) => Mathf.Min(1f, 0.75f + 0.5f * Mathf.Repeat(n % 1000 * 0.618034f, 1f));

        private void Update()
        {
            if (AmbientGlobals.GameHeld) return;   // it hangs still in a pause and goes on from there
            _tickTimer -= Time.deltaTime;
            if (_tickTimer > 0f) return;
            float step = _tickHz > 0f ? 1f / _tickHz : 0.05f;
            _tickTimer = step;
            Tick(step);
        }

        /// <summary>
        /// Whether the plume draws at all. It rises from a building's roof, so it shows only while that
        /// building's own picture does: when a building interior cuts the shell away to show the rooms
        /// (BuildingInterior disables the shell renderer), smoke drawn over the open room reads as smoke
        /// INSIDE the house (pass 4 at Ginny's: it hung in the upstairs bedroom). With no building above
        /// it (the atmosphere demo's bare chimney) it always shows.
        /// </summary>
        public static bool PlumeShows(SpriteRenderer building) => building == null || building.enabled;

        private void Tick(float dt)
        {
            SyncSortingOrder();
            bool shows = PlumeShows(_reference);
            Vector2 flue = (Vector2)transform.position + _chimneyOffset;
            // The shared wind stops growing at a stiff breeze; a gale tears the plume flatter still.
            Vector2 wind = AmbientGlobals.Wind * (1f + AmbientGlobals.Gale01 * GameServices.GaleLook.SmokeBend);
            float brightness = AmbientParticleMath.DayNightBrightness(AmbientGlobals.DayNightTint);
            float dayOpacity = AmbientParticleMath.DayNightOpacity(brightness, _config.NightFade);

            // In a gale it is torn off faster and lies flat and thick down the wind.
            // Steam the wind does not reach (a pot indoors) stands as it always does.
            float gale = _config.WindResponse > 0f ? AmbientGlobals.Gale01 : 0f, hurry = 1f + gale * GameServices.GaleLook.SmokeHurry;
            dayOpacity = Mathf.Lerp(dayOpacity, 1f, gale);

            // --- emit (steady rate, integrated carry; recycle round-robin) ---
            _emitCarry += Mathf.Max(0f, _config.EmitPerSecond) * Mathf.Max(PuffsToAWisp, 1f + gale * GameServices.GaleLook.SmokeCrowd) * dt;
            int toEmit = Mathf.FloorToInt(_emitCarry);
            if (toEmit > 0) _emitCarry -= toEmit;
            for (int k = 0; k < toEmit; k++) Emit(flue, gale);

            float thick = _config.MaxAlpha * Mathf.Lerp(1f, GameServices.GaleLook.SmokeThickness, gale) * dayOpacity;
            // The night's shade lies over the whole picture and darkens it once; its own colour stays smoke's.
            Color shade = _config.Color, pale = Color.Lerp(_config.Color, Color.white, EdgeLighter);
            shade.a = pale.a = 1f;

            // --- age + place each puff on the bent plume + render ---
            for (int i = 0; i < _pool.Length; i++)
            {
                ref Puff p = ref _pool[i];
                ref Drawn sr = ref _renderers[i];
                if (!p.Alive)
                {
                    sr.Show(false, false);
                    continue;
                }

                p.Age += dt;
                if (p.Age * hurry >= p.Lifetime) { p.Alive = false; sr.Show(false, false); continue; }

                Vector2 pos = AmbientParticleMath.SmokePosition(
                    p.Origin, p.Age, _config.RiseSpeed, wind, _config.WindResponse, _config.SwayAmp, p.Seed);

                float life = AmbientParticleMath.Life01(p.Age * hurry, p.Lifetime);
                // It thins by its puffs, whole ones getting smaller and fewer, with a paler step around them. Solid
                // tones: puffs that cross stay one plume and show no seam.
                int width = WidthAt(in _config, p.SizeJit, life, thick, out int body);
                sr.Show(shows && body > 0, shows);
                if (!shows) continue;
                Vector2 low = PixelPuffs.Snap(pos, width);
                float far = p.Age * 0.001f;   // the young in front of the old
                Put(sr.Edge, PixelPuffs.Flat(width, i), low, far + BehindTheBodies, pale);
                if (body > 0) Put(sr.Body, PixelPuffs.Of(body, i), low + Vector2.one * ((width - body) / 2 / PixelPuffs.PixelsPerMetre), far, shade);
            }
        }

        private static void Put(SpriteRenderer r, Sprite puff, Vector2 low, float far, Color colour)
        {
            if (!ReferenceEquals(r.sprite, puff)) r.sprite = puff;
            r.transform.position = new Vector3(low.x, low.y, far);
            r.color = colour;
        }
        private void Emit(Vector2 flue, float gale)
        {
            int i = _emitCursor;
            _emitCursor = (_emitCursor + 1) % _pool.Length;

            int salt = _emitCounter++;
            float hj = AmbientParticleMath.Hash01(salt, 13);
            float hx = AmbientParticleMath.Hash01(salt, 41);
            float hseed = AmbientParticleMath.Hash01(salt, 67);

            // a touch of horizontal jitter at the flue so the base isn't a single pixel column
            Vector2 origin = flue + new Vector2((hx - 0.5f) * 0.15f, 0f);

            _pool[i] = new Puff
            {
                Alive = true,
                Origin = origin,
                Age = 0f,
                Lifetime = Mathf.Max(0.1f, _config.Lifetime * Mathf.Lerp(ShareOfLife(salt), 1f, gale)),
                SizeJit = 1f + (hj - 0.5f) * 2f * _config.SizeJitter,
                Seed = hseed,
            };
        }
    }
}
