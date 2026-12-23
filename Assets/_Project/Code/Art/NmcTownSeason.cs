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
        [SerializeField] Mount[] _mounts;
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

        void OnEnable() { _last = null; LateUpdate(); }

        void LateUpdate()
        {
            var clock = GameServices.Clock;
            if (clock == null || _mounts == null) return;
            bool snow = FoliageSnowBridge.Published > 0;
            bool night = WatchFaceState.NightAt(clock.HourOfDay);
            var state = (clock.Season, snow, GameServices.Festive, night);
            if (_last == state) return;
            _last = state;
            foreach (var m in _mounts)
                m.Target.SetActive(Visible(m.Season, clock.Season, snow, state.Item3, night));
        }
    }
}
