using System;
using HiddenHarbours.Core;
using static System.Math;

namespace HiddenHarbours.Environment
{
    public struct SwimPose
    {
        public SwimPoint Position;
        public double Heading, Depth, Speed, Left, Run;
        /// <summary>0 is seen as drawn, 1 is lost in the deep.</summary>
        public double Faint;
        public bool Present, Changing, Moment;
        public SwimStroke Stroke;
        public int Frame, Mark;
        public bool Surface => Stroke == SwimStroke.Roll || Stroke == SwimStroke.Dive;
    }

    /// <summary>Measured once per place. No mutable cursor, including across sleep and load.
    /// Each porpoise mark is a single stroke. Neither a hidden stroke nor a missing
    /// group changes the distance travelled or the phase of the next pass.</summary>
    public sealed class SwimRoute
    {
        readonly SwimPlaceDef _place;
        readonly SeaMammalDef _animal;
        readonly double[] _distance;
        readonly double _length;
        readonly Piece[] _pieces;
        readonly uint _placeHash;
        readonly GameConfig _config;

        struct Piece
        {
            public double Start, End, From, To;
            public int Mark;
            public bool Long;
        }

        public SwimRoute(SwimPlaceDef place, GameConfig config)
        {
            _place = place;
            _placeHash = SealHash.Id(place.Id);
            _config = config;
            _animal = place.Species;
            int n = place.Loop.Length;
            _distance = new double[n + 1];
            for (int i = 0; i < n; i++)
                _distance[i+1] = _distance[i] + (place.Loop[(i+1)%n] - place.Loop[i]).Length;
            _length = _distance[n];
            _pieces = new Piece[2 * place.Marks.Length + 1];
            BuildPieces();
        }

        void BuildPieces()
        {
            // The first, last and long submerged legs share the time left over.
            double s = _place.Start, fixedTime = 0, flexible = 0;
            for (int i = 0; i <= _place.Marks.Length; i++)
            {
                bool tail = i == _place.Marks.Length;
                double end = tail ? _place.Start + _length : _place.Marks[i].Distance;
                double gap = end - s;
                bool stretch = tail || i == 0 || gap > _animal.Cruise * 28;
                if (stretch) flexible += gap;
                else fixedTime += gap / _animal.Cruise;
                _pieces[2*i] = new Piece { From = s, To = end, Mark = -1, Long = stretch };
                if (tail) break;
                SwimClip clip = _animal.Clip(_place.Marks[i].Stroke);
                fixedTime += clip.Seconds;
                s = end + clip.Seconds * clip.Speed;
                _pieces[2*i+1] = new Piece { From = end, To = s, Mark = i, End = clip.Seconds };
            }
            double speed = flexible / (_place.Seconds - fixedTime), t = 0;
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref Piece p = ref _pieces[i];
                p.Start = t;
                t += p.Mark >= 0 ? p.End : (p.To - p.From) / (p.Long ? speed : _animal.Cruise);
                p.End = t;
            }
        }

        public static double Mod(double a, double n) => a - n * Floor(a / n);
        public static double Smooth(double x)
        {
            double u = Clamp(x, 0, 1);
            return u * u * (3 - 2 * u);
        }

        SwimPoint At(double s, out double bed)
        {
            s = Mod(s, _length);
            int a = 0, b = _place.Loop.Length;
            while (b - a > 1)
            {
                int m = (a + b) / 2;
                if (_distance[m] <= s) a = m;
                else b = m;
            }
            double t = (s - _distance[a]) / (_distance[b] - _distance[a]);
            b %= _place.Loop.Length;
            bed = _place.Bed[a] + (_place.Bed[b] - _place.Bed[a]) * t;
            return SwimPoint.Blend(_place.Loop[a], _place.Loop[b], t);
        }

        SwimPoint Low(double e)
        {
            int n = _place.LowWater.Length - 1;
            double t = Clamp(e / (2 * _place.Reach), 0, 1) * n;
            int i = Min(n - 1, (int)t);
            return SwimPoint.Blend(_place.LowWater[i], _place.LowWater[i+1], t - i);
        }

        double Offset(double s) => Mod(s + _length / 2, _length) - _length / 2;
        SwimPoint Blend(double e, double w) => SwimPoint.Blend(At(e - _place.Reach, out _), Low(e), w);

        double Locate(double s, double lateral, double level, ref SwimPose pose)
        {
            SwimPoint p = At(s, out double bed);
            SwimPoint dir = (At(s + 1.5, out _) - At(s - 1.5, out _)).Unit;
            SwimPoint side = dir.Right;
            double q = Offset(s), reach = _place.Reach;
            if (Abs(q) < reach && level < _place.Open)
            {
                double w = 1 - Smooth((level - _place.Shut) / (_place.Open - _place.Shut));
                double e = q + reach, a = Max(0, e - 1.5), b = Min(2 * reach, e + 1.5);
                double edge = reach - Abs(q), near = Smooth(edge / 5);
                // Blend the normals independently so followers don't swap sides in the bend.
                double tight = 1 - 3.2 * w * (1 - w) * Smooth(edge / 12);
                side = SwimPoint.Blend(side, (Low(b) - Low(a)).Unit.Right, w * near) * tight;
                dir = SwimPoint.Blend(dir, (Blend(b, w) - Blend(a, w)).Unit, near).Unit;
                p = Blend(e, w);
                pose.Changing = w > .02 && w < .98;
            }
            pose.Position = p + side * lateral;
            pose.Heading = dir.Bearing;
            return Max(.4, level - bed - _animal.Belly - .3);
        }

        double Under(int index, double t, double bottom)
        {
            Piece p = _pieces[index];
            double want = p.Long ? _animal.Deep : _animal.Travel.Depth[0];
            double start = want, end = want;
            if (index > 0)
            {
                double[] depths = _animal.Clip(_place.Marks[_pieces[index-1].Mark].Stroke).Depth;
                start = Min(_animal.Deep, depths[depths.Length - 1]);
            }
            if (index + 1 < _pieces.Length)
                end = Min(_animal.Travel.Depth[0], _animal.Clip(_place.Marks[_pieces[index+1].Mark].Stroke).Depth[0]);
            // On the first instant of a lap the clock can round to a hair before it.
            double d = _animal.Sink * Max(0, t - p.Start);
            return Max(0, Min(Min(Clamp(want, start - d, start + d), bottom), end + _animal.Sink * (p.End - t)));
        }

        int Size(int seed, uint group, long day)
        {
            int count = _animal.Slots.Length - _animal.MinGroup + 1;
            return _animal.MinGroup + (int)(SealHash.Unit(seed, _placeHash, group, day, 0xA1) * count);
        }

        // Settled once for a whole pass, at its start.
        bool Here(int seed, uint group, int animal, long lap, double phase, double calendarOffset)
        {
            double day = _config.SecondsPerDay, born = lap * _place.Seconds - phase + calendarOffset;
            long date = (long)Floor(born / day);
            double hour = (born / day - date) * 24;
            Season season = GameCalendar.AtDay(date, _config.DaysPerSeason, _config.StartDayOfYear).Season;
            return animal < Size(seed, group, date) && season >= _animal.FirstSeason && season <= _animal.LastSeason
                && hour >= _animal.FromHour && hour < _animal.UntilHour
                && SealHash.Unit(seed, _placeHash, group, lap, 0xA2) < _place.LapShare;
        }

        /// <summary>The tide and the sea are asked for at the moment a rise begins, so that a change of
        /// weather half way through a roll neither cuts it short nor starts one in the middle.</summary>
        public int Sample(int seed, SwimGroup group, double flow, double game, double level,
            Func<double, double> seaStateAt, Func<double, double> waterLevelAt, SwimPose[] output)
        {
            double lap = _place.Seconds, day = _config.SecondsPerDay, phase = group.Phase * lap;
            uint gh = SealHash.Id(group.Id);
            // Translate the absolute lap start back to calendar time. Avoid subtracting
            // a large nearly equal remainder at the midnight and opening-hour boundaries.
            double calendarOffset = game - flow;
            double start = Floor((flow + phase) / lap) * lap - phase + calendarOffset;
            int size = Size(seed, gh, (long)Floor(start / day));
            for (int i = 0; i < size; i++)
            {
                double lag = i == 0 ? 0 : _animal.MinLag + (_animal.MaxLag - _animal.MinLag)
                    * SealHash.Unit(seed, _placeHash, gh, i, 0xA7) + (i - 1) * _animal.MinLag * .8;
                double tt = flow + phase - lag;
                long k = (long)Floor(tt / lap);
                double tau = tt - k * lap;
                int j = 0;
                while (j + 1 < _pieces.Length && tau >= _pieces[j].End) j++;
                Piece p = _pieces[j];
                double elapsed = tau - p.Start, speed = (p.To - p.From) / (p.End - p.Start);
                double along = p.From + speed * elapsed, shift = _animal.Slots[i].X * _animal.Length;
                var pose = new SwimPose
                {
                    Speed = speed, Mark = p.Mark, Left = p.End - tau,
                    Present = Here(seed, gh, i, k, phase, calendarOffset)
                };
                double edge = Min(tau, lap - tau);
                if (pose.Present && edge < _animal.FadeSeconds &&
                    !Here(seed, gh, i, tau < lap / 2 ? k - 1 : k + 1, phase, calendarOffset))
                    pose.Faint = 1 - edge / _animal.FadeSeconds;
                double bottom = Locate(along + shift, _animal.Slots[i].Y * _animal.Length * group.Side, level, ref pose);
                if (p.Mark >= 0 && pose.Present &&
                    SealHash.Unit(seed, _placeHash, gh, k * 64 + p.Mark, 0xA3) < _place.Marks[p.Mark].Chance &&
                    (Abs(Offset(p.From + shift)) >= _place.Reach || waterLevelAt(game - elapsed) >= _place.Open) &&
                    SealHash.Unit(seed, _placeHash, gh, k * 1024 + p.Mark * 8 + i, 0xA8) <
                        1 - Clamp((seaStateAt(game - elapsed) - _animal.Calm) / (_animal.Rough - _animal.Calm), 0, 1))
                {
                    pose.Stroke = _place.Marks[p.Mark].Stroke;
                    SwimClip clip = _animal.Clip(pose.Stroke);
                    pose.Frame = clip.Frame(elapsed);
                    pose.Depth = clip.Depth[pose.Frame];
                    pose.Moment = pose.Frame >= clip.FirstPhoto && pose.Frame <= clip.LastPhoto;
                    pose.Run = p.To - along;
                }
                else
                {
                    pose.Depth = p.Mark >= 0 ? Min(bottom, _animal.Travel.Depth[0]) : Under(j, tau, bottom);
                    pose.Frame = (int)Mod(tt * 1000 / _animal.Travel.Milliseconds, _animal.Travel.Depth.Length);
                }
                output[i] = pose;
            }
            return size;
        }
    }
}
