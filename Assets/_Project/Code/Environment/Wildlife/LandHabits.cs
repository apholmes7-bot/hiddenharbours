using System;
using static System.Math;

namespace HiddenHarbours.Environment
{
    [Serializable]
    public struct LandWeather
    {
        public double wind, sea01, rain, snow, visibility;
    }

    [Serializable]
    public sealed class LandHabits
    {
        [Serializable] public struct Window
        {
            public double start, end;
            public bool Contains(double h) => start <= end ? h >= start && h < end : h >= start || h < end;
        }

        [Serializable] public struct Travel { public string near, far; public double farMetres; }
        [Serializable] public struct Bask { public Window hours; public int beats; public double share; }
        [Serializable] public struct Book { public string kind, filler; public Phrase[] phrases; }
        [Serializable] public struct Phrase { public Act[] items; }
        [Serializable] public struct Act
        {
            public string state;
            public double min, max;
            public int turn;
            public bool free, reverse;
        }
        [Serializable] public struct Motion
        {
            public string state, camera, moment;
            public int firstColumn, frames, startFrame, endFrame;
            public double ms, v, travel;
            public bool loop;

            public int Frame(double seconds)
            {
                int f = (int)Floor(seconds * 1000 / ms + 1e-6);
                return loop ? f % frames : Min(frames - 1, f);
            }
        }

        public string idle;
        public bool winterCoat;
        public double beatSeconds;
        public Travel travel;
        public Window[] outings, momentHours;
        public Bask bask;
        public LandWeather staysHome;
        public LandReaction react;
        public Book[] books;
        public int columns;
        public Motion[] motions;

        public Motion Clip(string state)
        {
            foreach (var m in motions) if (m.state == state) return m;
            throw new ArgumentException("Unknown motion " + state);
        }

        public Book Actions(string kind)
        {
            foreach (var b in books) if (b.kind == kind) return b;
            throw new ArgumentException("Unknown activity " + kind);
        }

        public bool Shelter(LandWeather w) => w.wind >= staysHome.wind || w.sea01 >= staysHome.sea01 ||
            w.rain >= staysHome.rain || w.snow >= staysHome.snow || w.visibility < staysHome.visibility;
    }

    public struct LandSample
    {
        public bool Present;
        public LandPoint At;
        public int Heading, Frame;
        public LandHabits.Motion Motion;
        public string Coat;
    }

    /// <summary>Port of land-animals-1/habits.js for the two terrestrial species. Neither range
    /// has a tidal cutoff, swim legs or a carrying state. Each query needs only two beats.</summary>
    public sealed class LandSchedule
    {
        // The game's calendar. The defaults are the ones the recorded answers were made with.
        public double DaySeconds = 1800;
        public int SeasonDays = 28;
        private const uint Phase = 0x71, Lookout = 0x73, Spot = 0x74, Roam = 0x75, Bask = 0x76,
            Heading = 0x77, Length = 0x78, Action = 0x79;
        private readonly LandRoutes _routes;
        private readonly LandRange _place;
        private readonly LandHabits _habits;
        private readonly uint _species, _placeHash, _individual;
        private readonly int _slot;
        private readonly double[] _lengths;
        // Whoever has a lower number at the same place chooses first.
        private readonly LandSchedule[] _first;

        public LandSchedule(LandHabits habits, LandRoutes routes, string species, string place, string slot)
        {
            _habits = habits;
            _routes = routes;
            _place = routes.Range;
            _slot = Max(0, Array.IndexOf(_place.slots, slot));
            _species = SealHash.Id(species);
            _placeHash = SealHash.Id(place);
            _individual = SealHash.Mix(_species ^ SealHash.Id(slot));
            int longest = 0;
            foreach (var book in habits.books)
                foreach (var phrase in book.phrases) longest = Max(longest, phrase.items.Length);
            _lengths = new double[longest];
            _first = new LandSchedule[_place.apart > 0 ? _slot : 0];
            for (int i = 0; i < _first.Length; i++)
                _first[i] = new LandSchedule(habits, routes, species, place, _place.slots[i]);
        }

        private double Unit(int seed, long k, uint salt) => SealHash.Unit(seed, _placeHash, _individual, k, salt);
        private double Shared(int seed, long k, uint salt) => SealHash.Unit(seed, _placeHash, _species, k, salt);
        private static int Mod(long n, int length) => (int)((n % length + length) % length);
        public static int Facing(double dx, double dy) => Mod((long)Floor(Atan2(dx, dy) / (PI / 4) + 0.5), 8);

        // The timetable of the kit, moved on to the next spot while somebody who chose first stands on it.
        private (string node, string kind, int season) Plan(int seed, long k, double start, int today, int season)
        {
            var plan = Choose(seed, k, start, today, season, 0);
            for (int next = 1; Taken(plan.node, plan.kind, seed, k, start, today, season); next++)
            {
                if (next > _place.nodes.Length) return (_place.den, "home", plan.season);
                plan = Choose(seed, k, start, today, season, next);
            }
            return plan;
        }

        private bool Taken(string node, string kind, int seed, long k, double start, int today, int season)
        {
            if (kind == "home") return false;
            double beat = _habits.beatSeconds;
            var at = _place.nodes[_place.Index(node)];
            foreach (var other in _first)
            {
                other.DaySeconds = DaySeconds;
                other.SeasonDays = SeasonDays;
                // Their beats start at different moments, so his one touches two of the other's.
                double ahead = (Unit(seed, 0, Phase) - other.Unit(seed, 0, Phase)) * beat;
                long from = k + (long)Floor(ahead / beat);
                for (long j = from; j <= from + 1; j++)
                {
                    var plan = other.Plan(seed, j, start + (j - k) * beat - ahead, today, season);
                    if (plan.kind != "home" && at.Distance(_place.nodes[_place.Index(plan.node)]) < _place.apart) return true;
                }
            }
            return false;
        }

        private (string node, string kind, int season) Choose(int seed, long k, double start, int today, int season, int next)
        {
            long day = (long)Floor(start / DaySeconds);
            double hour = ((start % DaySeconds + DaySeconds) % DaySeconds) / (DaySeconds / 24);
            if (day < today && today % SeasonDays == 0) season = Mod(season - 1, 4);
            bool outside = false;
            foreach (var w in _habits.outings) outside |= w.Contains(hour);
            if (!outside)
            {
                var b = _habits.bask;
                if (b.beats > 0 && b.hours.Contains(hour) && _place.bask.Length > 0)
                {
                    long block = (long)Floor((double)k / b.beats);
                    if (Unit(seed, block, Bask) < b.share)
                        return (_place.bask[((int)(Unit(seed, block, Spot) * _place.bask.Length) + next) % _place.bask.Length], "bask", season);
                }
                return (_place.den, "home", season);
            }

            for (int i = 0; i < _habits.momentHours.Length && _place.lookouts.Length > 0; i++)
            {
                var w = _habits.momentHours[i];
                if (!w.Contains(hour)) continue;
                long night = day - (w.start > w.end && hour < w.end ? 1 : 0);
                int n = _place.lookouts.Length;
                int choice = (int)(Shared(seed, night * 4 + i, Lookout) * n);
                var points = _place.lookouts[(choice + _slot) % n].nodes;
                for (; next >= points.Length; next -= points.Length) points = _place.lookouts[(++choice + _slot) % n].nodes;
                return (points[Mod(k + next, points.Length)], "moment", season);
            }

            int count = 0, mask = 1 << season;
            foreach (var r in _place.roam) if ((r.seasons & mask) != 0) count++;
            int pick = ((int)(Shared(seed, k, Roam) * count) + _slot + next) % count;
            foreach (var r in _place.roam)
                if ((r.seasons & mask) != 0 && pick-- == 0) return (r.node, "roam", season);
            throw new InvalidOperationException("No seasonal food");
        }

        public LandSample Schedule(int seed, double total, double flow, int day, int season, LandWeather weather)
        {
            double beat = _habits.beatSeconds, phase = Unit(seed, 0, Phase) * beat;
            long k = (long)Floor((flow - phase) / beat);
            double t = flow - phase - k * beat;
            var plan = Plan(seed, k, total - (flow - (k * beat + phase)), day, season);
            var result = new LandSample
            {
                At = _place.nodes[_place.Index(_place.den)], Motion = _habits.Clip(_habits.idle), Heading = _place.heading,
                Coat = !string.IsNullOrEmpty(_place.coat) ? _place.coat : _habits.winterCoat && plan.season == 3 ? "winter" : "summer"
            };
            if (_habits.Shelter(weather)) return result;
            var before = Plan(seed, k - 1, total - (flow - ((k - 1) * beat + phase)), day, season);
            if (before.kind == "home" && plan.kind == "home") return result;

            var path = _routes.Route(before.node, plan.node);
            var travel = _habits.travel;
            var clip = _habits.Clip(path.Metres > travel.farMetres ? travel.far : travel.near);
            double go = 0;
            for (int i = 1; i < path.Points.Length; i++)
            {
                var a = path.Points[i - 1];
                var b = path.Points[i];
                double duration = a.Distance(b) / clip.v;
                if (t < go + duration)
                {
                    result.Present = true;
                    result.At = a.Towards(b, Min(1, (t - go) / duration));
                    result.Heading = Facing(b.x - a.x, b.y - a.y);
                    result.Motion = clip;
                    result.Frame = clip.Frame(t);
                    return result;
                }
                go += duration;
            }
            if (plan.kind == "home") return result;
            result.Present = true;
            result.At = _place.nodes[_place.Index(plan.node)];
            Act(ref result, seed, k, _habits.Actions(plan.kind), beat - go, t - go);
            return result;
        }

        // Only play complete phrases. Random duration draws are indexed within the beat,
        // so a seek directly into a pounce has the same pivot and frame as continuous play.
        private void Act(ref LandSample result, int seed, long k, LandHabits.Book book, double room, double q)
        {
            int heading = (int)(Unit(seed, k, Heading) * 8), n = 0;
            int order = book.kind == "moment" ? 0 : (int)(Unit(seed, k, Action) * book.phrases.Length);
            result.Heading = heading;
            double t = 0;
            for (int repeat = 0; repeat < 12; repeat++)
            {
                var items = book.phrases[(order + repeat) % book.phrases.Length].items;
                double sum = 0;
                for (int i = 0; i < items.Length; i++)
                {
                    var item = items[i];
                    var m = _habits.Clip(item.state);
                    _lengths[i] = item.max > 0 ? item.min + Unit(seed, k * 64 + n++, Length) * (item.max - item.min)
                        : m.frames * m.ms / 1000;
                    sum += _lengths[i];
                }
                if (t + sum > room - 0.05) break;
                for (int i = 0; i < items.Length; i++)
                {
                    var item = items[i];
                    var m = _habits.Clip(item.state);
                    result.Heading = Mod(heading + item.turn + (item.free ? repeat : 0), 8);
                    double seconds = q - t;
                    t += _lengths[i];
                    if (m.travel != 0)
                    {
                        double f = seconds * 1000 / m.ms;
                        double d = m.travel * Max(0, Min(1, (f - m.startFrame) / (m.endFrame - m.startFrame)));
                        result.At.x += Sin(result.Heading * PI / 4) * d;
                        result.At.y += Cos(result.Heading * PI / 4) * d;
                    }
                    if (q >= t) continue;
                    result.Motion = m;
                    int frame = m.Frame(seconds);
                    result.Frame = item.reverse ? m.frames - 1 - frame : frame;
                    return;
                }
            }
            result.Motion = _habits.Clip(book.filler);
            result.Frame = result.Motion.Frame(q - t);
        }
    }
}
