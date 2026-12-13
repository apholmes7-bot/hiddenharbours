using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Environment
{
    /// <summary>
    /// Advances and exposes the master clock, and publishes day/season rollovers on the
    /// <see cref="EventBus"/>. Implements <see cref="IGameClock"/>; registered into
    /// <see cref="GameServices"/> by the composition root.
    /// </summary>
    public class GameClock : MonoBehaviour, IGameClock
    {
        [SerializeField] private GameConfig _config;
        // Legacy scene YAML may still contain _startHour. There is no field to deserialize it into;
        // GameConfig.StartHour is the only Inspector control and the only value read.

        private double _t;
        private double _flow;
        private int _lastTotalDays = -1;
        private Season _lastSeason;

        /// <summary>The shared config this clock runs on — read by the composition root to wire
        /// <see cref="GameServices.Config"/> (the clock always has it; no scene re-wiring needed).</summary>
        public GameConfig Config => _config;

        public double TotalSeconds => _t;
        public double FlowSeconds => _flow;
        public bool IsHeld { get; set; }
        /// <summary>The authored new-game instant, also used by the opening's hour hold.</summary>
        public double StartSeconds => _config != null ? _config.SecondsPerDay * (_config.StartHour / 24d) : 0d;
        public GameTime Now => new GameTime(_t);
        public bool IsPaused { get; set; }
        public float TimeScale { get; set; } = 1f;

        private int TotalDays => _config != null ? (int)(_t / _config.SecondsPerDay) : 0;

        /// <summary>0-based absolute day since a new game began (the save's dayIndex). See
        /// <see cref="IGameClock.DayIndex"/>.</summary>
        public int DayIndex => TotalDays;

        private CalendarDate Calendar => GameCalendar.AtSeconds(_t, _config);
        public Season Season => Calendar.Season;
        public int Year => Calendar.Year;
        public int DayOfSeason => Calendar.DayOfSeason;
        public Weekday Weekday => _config != null ? (Weekday)(TotalDays % _config.DaysPerWeek) : Weekday.Monday;
        public bool IsMarketDay => _config != null && (int)Weekday == _config.MarketDayIndex;

        public float DayFraction => _config != null ? (float)(_t % _config.SecondsPerDay / _config.SecondsPerDay) : 0f;
        public float HourOfDay => DayFraction * 24f;

        private void Awake()
        {
            if (_config == null)
            {
                Debug.LogError("[GameClock] No GameConfig assigned. Clock will not run.", this);
                enabled = false;
                return;
            }
            _t = StartSeconds;
            _flow = _t;
            _lastTotalDays = TotalDays;
            _lastSeason = Season;
            // Body slice 2: the work the game announces (fights, hauls, deck work, driving) counts as effort.
            ActivitySignalListener.Install();
        }

        private void OnDestroy() => ActivitySignalListener.Uninstall();

        /// <summary>
        /// Seek the master clock to an absolute game-time (<see cref="IGameClock.SeekTo"/>): how a loaded
        /// save resumes at the saved instant. We re-baseline the day/season rollover trackers to the new
        /// time so the next <see cref="Update"/> does NOT spuriously fire a DayStarted/SeasonChanged for
        /// the jumped span — a restore lands you on the day you saved, it isn't a fast-forward through it.
        /// Negative input clamps to 0 (time never runs before the start of the game).
        /// </summary>
        public void SeekTo(double totalSeconds)
        {
            _t = totalSeconds < 0d ? 0d : totalSeconds;
            _flow = _t;
            // A seek is a restore, not time passing: hunger and tiredness hold (needs slice 1).
            NeedsMath.Rebase(GameServices.Save?.Current?.PlayerNeeds, _t);
            BodyMath.Rebase(GameServices.Save?.Current?.PlayerBody, _t);   // body slice 1: mass and stomach hold too
            CleanlinessMath.Rebase(GameServices.Save?.Current?.PlayerCleanliness, _t);   // and the dirt
            _needsTickAccum = 0d;
            // Keep the rollover guards in step with where we landed (only meaningful once configured).
            if (_config != null)
            {
                _lastTotalDays = TotalDays;
                _lastSeason = Season;
            }
        }

        /// <summary>
        /// Fast-forward to a later game-time as time PASSING (<see cref="IGameClock.FastForwardTo"/>): how
        /// a night's rest brings the morning. Unlike <see cref="SeekTo"/>, every midnight crossed
        /// publishes <see cref="DayStarted"/> once, in order, and <see cref="SeasonChanged"/> where a
        /// season turns, exactly as <see cref="Advance"/> would have had the hours been waited out.
        ///
        /// <para><b>Each day is announced from its own first instant.</b> The clock stands at that
        /// day's midnight while its <see cref="DayStarted"/> is out, so a subscriber that reads the clock
        /// inside its handler sees the day it is being told about, as it does on a waited rollover. The
        /// payload is taken from the day's index, not re-derived from seconds, so it cannot be off by a
        /// rounding of the very boundary it stands on.</para>
        ///
        /// <para><b>Flow moves with the hour.</b> <see cref="FlowSeconds"/> advances by the same span:
        /// the world ran through the night too, and whatever a held span had put between the two
        /// readings stays between them.</para>
        ///
        /// <para>Refused (false, nothing changed, nothing published) with no config, while the hour is
        /// held (<see cref="IsHeld"/>: the holder owns the hour), or for a target that is not later than
        /// now. <see cref="IsPaused"/> does not refuse: a pause stops the flow of frames, and this is
        /// not a frame.</para>
        /// </summary>
        public bool FastForwardTo(double totalSeconds)
        {
            if (_config == null || IsHeld) return false;
            double dayLength = _config.SecondsPerDay;
            if (!(dayLength > 0d) || !(totalSeconds > _t)) return false;

            double span = totalSeconds - _t;
            int lastDay = (int)(totalSeconds / dayLength);
            for (int day = _lastTotalDays + 1; day <= lastDay; day++)
            {
                _t = day * dayLength;
                _lastTotalDays = day;
                CalendarDate date = GameCalendar.AtDay(day, _config.DaysPerSeason, _config.StartDayOfYear);
                EventBus.Publish(new DayStarted(date.DayOfSeason, date.Season, date.Year));
                if (date.Season != _lastSeason)
                {
                    _lastSeason = date.Season;
                    EventBus.Publish(new SeasonChanged(date.Season, date.Year));
                }
            }

            _t = totalSeconds;
            _flow += span;
            return true;
        }

        /// <summary>
        /// The clock reads WALL time, never <c>Time.timeScale</c> (rule 5; lead-architect ruling 2026-09-09).
        /// <c>Time.timeScale</c> is a FEEL channel (the landing hit-stop dips it); the world's time is
        /// <c>(seed, gameTime)</c> and a feel dip must not slow the tide. <see cref="IsPaused"/> is the only
        /// pause and <see cref="TimeScale"/> the only rate (<c>ShellPause</c>: "there is no second clock").
        /// </summary>
        /// <remarks>Under a fixed-rate capture the wall time a frame stands for is the capture step
        /// (<see cref="WallFrame"/>), so a recording's day runs at the video's pace, not the render's.</remarks>
        private void Update() => Advance(WallFrame.DeltaSeconds);

        /// <summary>
        /// Integrate <paramref name="wallSeconds"/> of real time at <see cref="TimeScale"/> and fire the
        /// day/season rollovers. Public so a test can drive the clock without a frame; a game passes
        /// <see cref="WallFrame.DeltaSeconds"/> (the unscaled delta, or a fixed-rate capture's step) and
        /// nothing else.
        /// </summary>
        public void Advance(float wallSeconds)
        {
            if (_config == null || IsPaused) return;
            double step = wallSeconds * Mathf.Max(0f, TimeScale);
            _flow += step;
            if (!IsHeld)
            {
                _t += step;
                TickNeeds(step);
            }

            int today = TotalDays;
            if (today != _lastTotalDays)
            {
                _lastTotalDays = today;
                EventBus.Publish(new DayStarted(DayOfSeason, Season, Year));
                if (Season != _lastSeason)
                {
                    _lastSeason = Season;
                    EventBus.Publish(new SeasonChanged(Season, Year));
                }
            }
        }

        /// <summary>
        /// The needs' slow tick (needs slice 1): every <see cref="GameServices.NeedsTickGameSeconds"/> of
        /// game time that actually passed, ask <see cref="INeedsService.Tick"/> whether hunger or tiredness
        /// crossed a stage. Never per frame (rule 7), and only a stage announcement waits on it: the levels
        /// themselves are read off this clock on demand, so the cadence cannot change them (rule 5). A held
        /// hour passes no game time and so ticks nothing.
        /// </summary>
        private void TickNeeds(double gameStep)
        {
            _needsTickAccum += gameStep;
            if (_needsTickAccum < GameServices.NeedsTickGameSeconds) return;
            _needsTickAccum = 0d;
            GameServices.Needs.Tick();
            // The food stores share the needs' slow cadence (kitchens slice 1): it only notices a cooler's
            // ice running out and a fridge's power changing; contents settle on read, so a sleep straight
            // past the melt lands on the same numbers as these ticks would.
            KitchenStores.Tick();
        }

        private double _needsTickAccum;
    }
}
