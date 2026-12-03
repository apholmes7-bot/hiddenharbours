using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// The pooled one-shot <b>splash burst</b> for the trap loop — the haul-break flipbook played once at a
    /// world point on the water: when a pot breaks the surface at haul-end (<see cref="TrapHaulController"/>, beside
    /// the hull at the hauler, <see cref="WaterBreak.BesideTheHauler"/>), when a fresh set hits the water
    /// (<see cref="PlacedTrapService"/>), and for the NPC pot boats. The caller says where on the water; this
    /// puts it on the sheet's pixel grid. WHAT plays is data on the trap
    /// (<see cref="TrapDef.SplashBurstFrames"/> / <see cref="TrapDef.SplashBurstFps"/> — rules 2+6);
    /// this is only the pooled player.
    ///
    /// <para><b>Pattern.</b> The <c>WadeSplashEmitter</c> pooled-burst convention, minus the signal
    /// subscription: both trigger moments live in THIS module (Fishing), so the publishers call
    /// <see cref="Play"/> directly — no new Core signal, no cross-module reach. The host self-creates on
    /// first use (hidden, DDOL — the visual-scaffold rule: drives no sim, saves nothing, authored scenes
    /// untouched). Rule 7: a fixed round-robin pool of renderers built once; <see cref="Update"/>
    /// early-outs when nothing is live and allocates nothing.</para>
    ///
    /// <para><b>Sorting.</b> A SortingGroup ("sort as 2D") + a small camera-ward z nudge so the sprites
    /// reliably clear the water MeshRenderer (the #134 quirk the wade splashes solved). Each burst carries
    /// its own group, sorted where it breaks one rung in front of the band's Y-sort there, and the buoy
    /// sorts on that rung's anchor, so the burst wraps the buoy it breaks around (<see cref="EffectSorting"/>,
    /// ADR 0059 step 2).</para>
    ///
    /// <para><b>Determinism (rule 5).</b> Purely cosmetic: frame stepping uses render time via the pure
    /// <see cref="FlipbookMath"/>, and nothing here reads or writes sim/saved state.</para>
    /// </summary>
    public sealed class TrapSplashFx : MonoBehaviour
    {
        // How many bursts can be airborne at once (round-robin; the oldest is stolen past this). A pool
        // bound, not a balance number — haul-end and a re-set are seconds apart, so 4 is generous.
        private const int PoolSize = 4;
        // Metres toward the camera (−z) so the sprite clears the water plane's MeshRenderer — kept small,
        // the WadeSplashEmitter convention. A render-layering constant, not a balance number.
        private const float CameraZOffset = 0.25f;

        private struct Burst
        {
            public bool Alive;
            public Sprite[] Frames;
            public float Fps;
            public float Age;
        }

        private static TrapSplashFx _instance;

        private readonly Burst[] _pool = new Burst[PoolSize];
        private SpriteRenderer[] _renderers;
        private SortingGroup[] _groups;   // one per burst: its order is set where it breaks
        private int _cursor;
        private int _liveCount;

        /// <summary>Live bursts right now (tests / diagnostics).</summary>
        public int ActiveCount => _liveCount;

        /// <summary>Where the last burst was put, on its sheet's pixel grid (tests / diagnostics). Null before any.</summary>
        public static Vector2? LastAt { get; private set; }

        /// <summary>
        /// Play a one-shot splash flipbook at <paramref name="at"/>. Null/empty <paramref name="frames"/>
        /// or a non-positive <paramref name="fps"/> is a silent no-op — the greybox (no splash authored)
        /// behaviour, the empty-art-slot rule everywhere in the trap arc. Event-time only, never per frame.
        /// </summary>
        public static void Play(Sprite[] frames, float fps, Vector2 at)
        {
            if (frames == null || frames.Length == 0 || fps <= 0f) return;
            if (!Application.isPlaying) return;   // EditMode tests build Defs; no FX host outside play

            if (_instance == null) Install();
            _instance.Emit(frames, fps, at);
        }

        private static void Install()
        {
            var host = new GameObject("[TrapSplashFx]") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<TrapSplashFx>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;

            _renderers = new SpriteRenderer[PoolSize];
            _groups = new SortingGroup[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("splash");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                // "Sort as 2D" so the burst sorts by order against sprite content instead of world-z —
                // without it a MeshRenderer water plane wins (the URP-2D quirk the wade splashes document).
                // Its order is set where it breaks (Emit).
                _groups[i] = go.AddComponent<SortingGroup>();
                sr.enabled = false;
                _renderers[i] = sr;
            }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Emit(Sprite[] frames, float fps, Vector2 at)
        {
            int slot = _cursor;
            _cursor = (_cursor + 1) % PoolSize;

            if (!_pool[slot].Alive) _liveCount++;
            _pool[slot] = new Burst { Alive = true, Frames = frames, Fps = fps, Age = 0f };

            // On the sheet's own pixel grid (the water's, at its pixels per metre), so the burst's pixels land on the
            // water's and never between them: one pixel size on screen. Every cell of a sheet shares its grid.
            at = WaterBreak.SnapToArtGrid(at, frames[0] != null ? frames[0].pixelsPerUnit : 0f);
            LastAt = at;

            SpriteRenderer sr = _renderers[slot];
            _groups[slot].sortingOrder = EffectSorting.OrderAt(SortedEffect.TrapSplash, at.y);   // ADR 0059 step 2
            sr.transform.position = new Vector3(at.x, at.y, -CameraZOffset);
            sr.sprite = frames[0];
            sr.enabled = true;
        }

        private void Update()
        {
            if (_liveCount == 0) return;   // idle pool costs one branch (rule 7)

            float dt = Time.deltaTime;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_pool[i].Alive) continue;
                _pool[i].Age += dt;

                int frame = FlipbookMath.OneShotFrame(_pool[i].Age, _pool[i].Fps, _pool[i].Frames.Length);
                if (frame < 0)
                {
                    _pool[i].Alive = false;
                    _pool[i].Frames = null;
                    _liveCount--;
                    _renderers[i].enabled = false;
                }
                else
                {
                    _renderers[i].sprite = _pool[i].Frames[frame];
                }
            }
        }
    }
}
