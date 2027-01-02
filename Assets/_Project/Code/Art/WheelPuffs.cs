using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>Draws what a wheel throws up (<see cref="WheelThrew"/>) with the puffs the chimneys use: dust that hangs
    /// and spreads, spatter that falls back. A fixed pool, no chance in it. The dirt loop's region brings one,
    /// and it draws for every machine in it, on the track or off.</summary>
    public sealed class WheelPuffs : MonoBehaviour
    {
        [Serializable]
        public struct Look
        {
            [Min(1)] public int Pool;
            [Min(1)] public int PuffsAThrow;
            [Min(0.05f)] public float DustSeconds, SpatterSeconds;
            [Tooltip("Pixels across, new and old.")]
            public Vector2 DustPixels, SpatterPixels;
            [Min(0f)] public float DustRise, SpatterThrow, SpatterFall;
            [Tooltip("Metres a puff may start off the wheel.")]
            [Min(0f)] public float Scatter;

            public static Look Default => new Look
            {
                Pool = 96, PuffsAThrow = 3, DustSeconds = 0.9f, SpatterSeconds = 0.6f, DustPixels = new Vector2(6f, 18f),
                SpatterPixels = new Vector2(8f, 5f), DustRise = 0.35f, SpatterThrow = 2.2f, SpatterFall = 7f, Scatter = 0.25f,
            };
        }

        private struct Puff { public Vector2 At, Going; public float Height, Up, Age, Lives; public bool Wet; public Color Tint; public int Shape; }

        [SerializeField] private Look _look = Look.Default;
        private Puff[] _puffs;
        private SpriteRenderer[] _drawn;
        private int _next;

        /// <summary>How many are in the air now.</summary>
        public int Flying
        {
            get
            {
                int flying = 0;
                foreach (SpriteRenderer one in _drawn) if (one.enabled) flying++;
                return flying;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            EventBus.Unsubscribe<LoopRunPutUp>(OnPutUp);
            EventBus.Subscribe<LoopRunPutUp>(OnPutUp);
        }

        private static void OnPutUp(LoopRunPutUp e)
        {
            if (!(e.Run is Component loop) || loop.GetComponentInChildren<WheelPuffs>(true) != null) return;
            new GameObject("WheelPuffs").AddComponent<WheelPuffs>().transform.SetParent(loop.transform, false);
        }

        private void Awake()
        {
            _puffs = new Puff[_look.Pool];
            _drawn = new SpriteRenderer[_look.Pool];
            for (int i = 0; i < _look.Pool; i++)
            {
                _drawn[i] = new GameObject("wheel puff").AddComponent<SpriteRenderer>();
                _drawn[i].transform.SetParent(transform, false);
                _drawn[i].enabled = false;
            }
        }

        private void OnEnable() => EventBus.Subscribe<WheelThrew>(OnThrew);
        private void OnDisable() => EventBus.Unsubscribe<WheelThrew>(OnThrew);

        private void OnThrew(WheelThrew e)
        {
            int many = Mathf.Max(1, Mathf.RoundToInt(_look.PuffsAThrow * Mathf.Lerp(0.5f, 1.5f, e.Amount01)));
            for (int i = 0; i < many; i++)
            {
                int n = _next++;
                float a = Mathf.Repeat(n * 0.618034f, 1f) * 2f - 1f, b = Mathf.Repeat(n * 0.754878f, 1f) * 2f - 1f;
                _puffs[n % _puffs.Length] = new Puff
                {
                    At = e.Position + new Vector2(a, b) * _look.Scatter, Going = e.Velocity * (0.6f + 0.2f * a), Wet = e.Wet, Tint = e.Tint, Shape = n,
                    Up = e.Wet ? _look.SpatterThrow * (1f + 0.4f * b) : _look.DustRise, Lives = e.Wet ? _look.SpatterSeconds : _look.DustSeconds,
                };
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _puffs.Length; i++)
            {
                ref Puff p = ref _puffs[i];
                if (p.Lives <= 0f) continue;
                p.Age += Time.deltaTime;
                if (p.Age >= p.Lives || (p.Wet && p.Height < 0f)) { p.Lives = 0f; _drawn[i].enabled = false; continue; }
                float life = p.Age / p.Lives;
                p.At += p.Going * (Time.deltaTime * (p.Wet ? 1f : 1f - life));
                if (p.Wet) p.Up -= _look.SpatterFall * Time.deltaTime;
                p.Height += p.Up * Time.deltaTime;
                Vector2 size = p.Wet ? _look.SpatterPixels : _look.DustPixels;
                int wide = PixelPuffs.WidthOf(Mathf.Lerp(size.x, size.y, life));
                SpriteRenderer d = _drawn[i];
                d.sprite = PixelPuffs.Flat(wide, p.Shape);
                d.transform.position = PixelPuffs.Snap(p.At + Vector2.up * p.Height, wide);
                Color c = p.Tint;
                c.a *= p.Wet ? 1f : 1f - life;
                d.color = c;
                d.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - p.At.y * SortingBands.OrdersPerMetre),
                    SortingBands.DecorFloor, SortingBands.DecorCeiling);
                d.enabled = true;
            }
        }
    }
}
