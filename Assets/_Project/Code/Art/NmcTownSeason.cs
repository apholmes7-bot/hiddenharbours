using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>One clock observer for the street and deck. A piece's collider follows its picture.</summary>
    public sealed class NmcTownSeason : MonoBehaviour
    {
        [Serializable]
        public struct Mount
        {
            public GameObject Target;
            public string Season;
        }
        [Serializable]
        public struct Fixture
        {
            public Transform Host;
            public Vector2 Offset;
            public float Height, Range, Strength, Flicker;
            public string Colour;
        }
        [SerializeField] Fixture[] _fixtures;
        [SerializeField] Mount[] _mounts;
        [SerializeField] GameObject[] _fronts;
        [SerializeField] Vector2 _windowRange;
        [SerializeField] int _darkEvery;
        [SerializeField] GameObject _streetPosts;
        [SerializeField] float _postPoolLimit, _frontPoolLimit, _fittingWidth;

        public static float GlassGain(int seed, int index, int darkEvery, Vector2 range)
        {
            uint phase = unchecked((uint)seed + (uint)index);
            if (phase % darkEvery == 0) return 0;
            uint bits = unchecked(phase * 2654435761u);
            return Mathf.Lerp(range.x, range.y, (bits >> 16) / 65535f);
        }
        (Season, bool, bool, bool)? _last;

        public static bool Visible(string period, Season season, bool snow, bool festive, bool night)
        {
            return period switch
            {
                "bare" => !snow,
                "summer" => !snow && season == Season.HighSummer,
                "shoulder" => !snow && season != Season.HighSummer,
                "autumn" => !snow && season == Season.TheTurn,
                "winter" => snow,
                "parade" => snow && festive && night,
                _ => period == "always"
            };
        }

        void Awake()
        {
            foreach (var post in _streetPosts.GetComponentsInChildren<SceneLight>(true))
                post.PoolMaxGain = _postPoolLimit;
            foreach (var front in _fronts)
                foreach (var lamp in front.GetComponentsInChildren<SceneLight>(true))
                    lamp.PoolMaxGain = _frontPoolLimit;
            foreach (var f in _fixtures)
            {
                var pivot = new GameObject("Fitting");
                pivot.transform.SetParent(f.Host, false);
                pivot.transform.localPosition = f.Offset;
                var light = pivot.AddComponent<SceneLight>();
                light.Shape = SceneLight.LightShape.Radial;
                light.Range = LightPresets.BloomForFitting(_fittingWidth);
                light.ReachMetres = f.Range;
                light.LampHeightMeters = f.Height;
                light.BloomLiftMetres = f.Height * IsoGround.HeightScale;
                light.Intensity = f.Strength;
                light.FlickerAmount = f.Flicker;
                light.PoolFlickers = f.Flicker > 0;
                if (ColorUtility.TryParseHtmlString(f.Colour, out var colour)) light.Color = colour;
            }
        }

        void OnEnable() { _last = null; LateUpdate(); }

        void LateUpdate()
        {
            var clock = GameServices.Clock;
            if (clock == null || _mounts == null) return;
            bool snow = FoliageSnowBridge.SnowOnGround;
            bool night = WatchFaceState.NightAt(clock.HourOfDay);
            var state = (clock.Season, snow, GameServices.Festive, night);
            if (_last == state) return;
            _last = state;
            int seed = GameServices.Environment?.WorldSeed ?? 0;
            for (int i = 0; i < _fronts.Length; i++)
            {
                var glass = _fronts[i].GetComponentInChildren<NightGlass>(true);
                if (glass == null || !glass.Glass) continue;
                float gain = GlassGain(seed, i, _darkEvery, _windowRange);
                glass.Glass.color = new Color(gain, gain, gain, gain > 0 ? 1 : 0);
            }
            foreach (var m in _mounts)
                m.Target.SetActive(Visible(m.Season, clock.Season, snow, state.Item3, night));
        }
    }
}
