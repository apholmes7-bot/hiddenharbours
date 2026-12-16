using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>A sprite that changes with the calendar's season</b>: the tavern street's apple tree. It holds one picture per
    /// <see cref="Season"/> (indexed by the enum) and shows today's. The St Peters trees keep their summer leaf all year
    /// (only the snow bridge reaches them), so a season with no picture of its own draws the HighSummer one, as they do.
    ///
    /// <para><b>The slow tick, never per frame (rule 7)</b>: it applies when it enables and on <see cref="DayStarted"/>,
    /// <see cref="SeasonChanged"/> and <see cref="GameLoaded"/> (a restore seeks the clock without replaying the day
    /// events). <b>Recomputed, never saved (rule 5)</b>: the season comes from the clock through
    /// <see cref="GameServices"/>; with no clock (EditMode, an art scene) it draws HighSummer. A sprite swap is what
    /// <see cref="SpriteShadow"/> already follows, so the shadow is the new shape.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SeasonSprite : MonoBehaviour
    {
        [Tooltip("One picture per season, in the Season enum's order: EarlySpring, HighSummer, TheTurn, HardWinter. " +
                 "An empty slot draws the HighSummer picture.")]
        [SerializeField] private Sprite[] _bySeason = new Sprite[4];

        private static readonly List<SeasonSprite> s_live = new List<SeasonSprite>();
        private static bool _overridden;
        private static Season _override;
        private SpriteRenderer _renderer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_live.Clear();
            _overridden = false;
        }

        /// <summary>The pictures, for the builder and tests.</summary>
        public Sprite[] BySeason => _bySeason;

        public void SetPictures(Sprite[] bySeason) => _bySeason = bySeason;

        /// <summary>The picture drawn in <paramref name="season"/>: its own, or HighSummer's when it has none.</summary>
        public Sprite PictureFor(Season season)
        {
            int i = (int)season;
            Sprite own = _bySeason != null && i >= 0 && i < _bySeason.Length ? _bySeason[i] : null;
            if (own != null) return own;
            int summer = (int)Season.HighSummer;
            return _bySeason != null && summer < _bySeason.Length ? _bySeason[summer] : null;
        }

        /// <summary>The season drawn now: the pinned one, the clock's, or HighSummer with no clock.</summary>
        public static Season Today()
        {
            if (_overridden) return _override;
            IGameClock clock = GameServices.Clock;
            return clock != null ? clock.Season : Season.HighSummer;
        }

        /// <summary>Pin a season for a plate or a test; applies now.</summary>
        public static void OverrideSeason(Season season)
        {
            _overridden = true;
            _override = season;
            ApplyAll();
        }

        public static void ClearOverride()
        {
            _overridden = false;
            ApplyAll();
        }

        private void OnEnable()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (!s_live.Contains(this)) s_live.Add(this);
            if (s_live.Count == 1)
            {
                EventBus.Subscribe<DayStarted>(OnDayStarted);
                EventBus.Subscribe<SeasonChanged>(OnSeasonChanged);
                EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            }
            Apply();
        }

        private void OnDisable()
        {
            s_live.Remove(this);
            if (s_live.Count == 0)
            {
                EventBus.Unsubscribe<DayStarted>(OnDayStarted);
                EventBus.Unsubscribe<SeasonChanged>(OnSeasonChanged);
                EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            }
        }

        private static void OnDayStarted(DayStarted _) => ApplyAll();
        private static void OnSeasonChanged(SeasonChanged _) => ApplyAll();
        private static void OnGameLoaded(GameLoaded _) => ApplyAll();

        private static void ApplyAll()
        {
            for (int i = s_live.Count - 1; i >= 0; i--)
            {
                if (s_live[i] == null) { s_live.RemoveAt(i); continue; }
                s_live[i].Apply();
            }
        }

        public void Apply()
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            Sprite want = PictureFor(Today());
            if (want != null && _renderer.sprite != want) _renderer.sprite = want;
        }
    }
}
