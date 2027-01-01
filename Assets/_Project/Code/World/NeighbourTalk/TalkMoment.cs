using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// A moment of the game, asked whether a <see cref="TalkAsk"/> is true of it. Everything is worked out from
    /// the world number and the clock through Core, never kept, so the same moment always answers the same.
    /// It allocates nothing. A question the services cannot answer is answered no: a line that is missing is
    /// better than a line that is false.
    /// </summary>
    public readonly struct TalkMoment
    {
        const float HoursPerDay = RoutineSchedule.HoursPerDay;
        const double SlopeHours = 0.1;   // the water is compared with itself this far on, to see which way it goes

        public readonly int Seed, Day;
        public readonly Weekday Weekday;
        public readonly Season Season;
        public readonly float Hour;
        /// <summary>The game second this is.</summary>
        public double Now => _now;
        readonly double _now, _perHour;
        readonly IEnvironmentService _env;
        readonly NeighbourTalkSettings _set;

        public TalkMoment(IGameClock clock, IEnvironmentService env, float secondsPerDay, NeighbourTalkSettings settings)
        {
            Seed = env.WorldSeed;
            Day = clock.DayIndex;
            Weekday = clock.Weekday;
            Season = clock.Season;
            Hour = clock.HourOfDay;
            _now = clock.TotalSeconds;
            _perHour = secondsPerDay / HoursPerDay;
            _env = env;
            _set = settings;
        }

        public bool Fits(in TalkAsk ask)
        {
            if (ask.Days != 0 && ((int)ask.Days & (1 << (int)Weekday)) == 0) return false;
            if (ask.Seasons != 0 && ((int)ask.Seasons & (1 << (int)Season)) == 0) return false;
            if (ask.FirstDay > 0 && Day + 1 < ask.FirstDay) return false;
            if (ask.LastDay > 0 && Day + 1 > ask.LastDay) return false;
            if (ask.AsksHours && !InHours(ask.FromHour, ask.ToHour)) return false;

            bool more = ask.Tide != 0 || ask.Sky != 0 || ask.Wind != 0 || ask.AsksFogEarlier || ask.FogGoneBy > 0f;
            if (!more) return true;
            if (_set == null || _perHour <= 0.0) return false;
            return (ask.Tide == 0 || TideIs(ask.Tide)) && (ask.Sky == 0 || SkyIs(ask.Sky))
                && (!ask.AsksFogEarlier || FogEarlier(ask.FogEarlierFrom, ask.FogEarlierTo))
                && (ask.FogGoneBy <= 0f || FogGoneBy(ask.FogGoneBy))
                && (ask.Wind == 0 || WindIs(ask.Wind));
        }

        bool InHours(float from, float to) => from <= to ? Hour >= from && Hour <= to : Hour >= from || Hour <= to;

        double At(double hoursFromNow) => _now + hoursFromNow * _perHour;

        // ---- tide ---------------------------------------------------------------------------------

        bool Rising(double hoursFromNow)
            => _env.TideHeightAt(At(hoursFromNow + SlopeHours)) > _env.TideHeightAt(At(hoursFromNow));

        bool TideIs(TalkTide t)
        {
            float near = _set.NearTurnHours;
            if ((t & TalkTide.Rising) != 0 && !Rising(0)) return false;
            if ((t & TalkTide.Falling) != 0 && Rising(0)) return false;
            if ((t & TalkTide.NearLow) != 0 && (Rising(-near) || !Rising(near))) return false;
            if ((t & TalkTide.NearHigh) != 0 && (!Rising(-near) || Rising(near))) return false;
            if ((t & TalkTide.Bare) != 0 && _env.TideHeightAt(_now) > _set.BareAtMetres) return false;
            if ((t & TalkTide.Covered) != 0 && _env.TideHeightAt(_now) <= _set.BareAtMetres) return false;
            if ((t & (TalkTide.Shrinking | TalkTide.Growing)) != 0)
            {
                if (Day < 1) return false;   // there was no yesterday
                float change = LowestOn(Day) - LowestOn(Day - 1);
                if ((t & TalkTide.Shrinking) != 0 && change <= 0f) return false;
                if ((t & TalkTide.Growing) != 0 && change >= 0f) return false;
            }
            return true;
        }

        float LowestOn(int day)
        {
            float lowest = float.MaxValue;
            double midnight = day * HoursPerDay * _perHour;
            int n = Mathf.CeilToInt(HoursPerDay / _set.LowSearchStepHours);
            for (int i = 0; i < n; i++)
                lowest = Mathf.Min(lowest, _env.TideHeightAt(midnight + i * _set.LowSearchStepHours * _perHour));
            return lowest;
        }

        // ---- sky ----------------------------------------------------------------------------------

        bool TryView(double seconds, out float view)
        {
            view = 1f;
            if (!(_env is IVisibilitySource sky)) return false;
            view = sky.VisibilityAt(Math.Max(0.0, seconds));
            return true;
        }

        bool SkyIs(TalkSky s)
        {
            if (!TryView(_now, out float view)) return false;
            if ((s & TalkSky.Fog) != 0 && view >= _set.FogBelow) return false;
            if ((s & TalkSky.NoFog) != 0 && view < _set.FogBelow) return false;
            if ((s & TalkSky.Clear) != 0 && Mathf.Min(view, AirAt(_now)) < _set.ClearFrom) return false;
            if ((s & (TalkSky.Rain | TalkSky.DryToday)) != 0 && !(_env is IWaveWindSource)) return false;
            if ((s & TalkSky.Rain) != 0 && RainAt(_now) < _set.RainFrom) return false;
            if ((s & TalkSky.DryToday) != 0)
            {
                if (RainAt(_now) >= _set.DryBelow) return false;
                for (float h = 0f; h < Hour; h += _set.LookStepHours)
                    if (RainAt(At(h - Hour)) >= _set.DryBelow) return false;
            }
            return true;
        }

        /// <summary>How hard it rains, 0 to 1, by the two gates the rain on screen is drawn from.</summary>
        float AirAt(double seconds) => _env is IVisibilitySource sky ? sky.AirClarityAt(Math.Max(0.0, seconds)) : 1f;

        float RainAt(double seconds)
        {
            if (!(_env is IWaveWindSource wind) || !(_env is IVisibilitySource)) return 0f;
            float view = AirAt(seconds);
            float sea = wind.WaveWindAt(Math.Max(0.0, seconds)).SeaState01;
            return Gate(_set.RainSeaFrom, _set.RainSeaFull, sea) * (1f - Gate(_set.RainViewFull, _set.RainViewNone, view));
        }

        static float Gate(float from, float full, float v)
        {
            float t = Mathf.InverseLerp(from, full, v);
            return t * t * (3f - 2f * t);
        }

        bool FogEarlier(float from, float to)
        {
            if (Hour < to) return false;   // that while is not over yet
            for (float h = from; h <= to; h += _set.LookStepHours)
                if (TryView(At(h - Hour), out float view) && view < _set.FogBelow) return true;
            return false;
        }

        bool FogGoneBy(float hour)
            => Hour < hour && TryView(At(hour - Hour), out float view) && view >= _set.FogBelow;

        // ---- wind ---------------------------------------------------------------------------------

        /// <summary>The wind round a moment, averaged as Basil's weather read averages it.</summary>
        float WindRound(IWaveWindSource wind, double seconds)
        {
            int n = Mathf.Max(1, _set.WindLookSamples);
            if (n == 1) return wind.WaveWindAt(Math.Max(0.0, seconds)).Wind.magnitude;
            double span = _set.WindLookHours * _perHour;
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < n; i++)
                sum += wind.WaveWindAt(Math.Max(0.0, seconds - span * 0.5 + span * i / (n - 1))).Wind;
            return (sum / n).magnitude;
        }

        bool WindIs(TalkWind w)
        {
            if (!(_env is IWaveWindSource wind)) return false;
            float now = WindRound(wind, _now);
            if ((w & TalkWind.Easy) != 0 && (now >= _set.EasyBelow || wind.WaveWindAt(_now).Wind.magnitude >= _set.EasyBelow)) return false;
            if ((w & TalkWind.Blowing) != 0 && now < _set.TooMuchFrom) return false;
            if ((w & TalkWind.BlowComing) != 0 &&
                (now >= _set.TooMuchFrom || !Reaches(wind, 0.0, _set.BlowComingHours, _set.TooMuchFrom))) return false;
            if ((w & TalkWind.BlewLastNight) != 0 &&
                (Day < 1 || Hour < _set.NightTo || now >= _set.TooMuchFrom ||
                 !Reaches(wind, _set.NightFrom - HoursPerDay - Hour, _set.NightTo - Hour, _set.GaleFrom))) return false;
            return true;
        }

        bool Reaches(IWaveWindSource wind, double fromHours, double toHours, float strength)
        {
            for (double h = fromHours; h <= toHours; h += _set.LookStepHours)
                if (WindRound(wind, At(h)) >= strength) return true;
            return false;
        }
    }
}
