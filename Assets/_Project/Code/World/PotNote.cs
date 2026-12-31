using System;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    // One glance at the oldest set in Tasks. At the bed there is room for each pot's time.
    public sealed class PotNote
    {
        int _free = -1;
        double _first, _check;
        bool _ready;
        string _text;

        public static string Stamp(double time, double day, bool roundUp = false, bool nearest = false)
        {
            double minutes = time / day * (24 * 60);
            long whole = (long)(roundUp ? Math.Ceiling(minutes - 1e-9) : nearest ? Math.Round(minutes) : Math.Floor(minutes + 1e-9));
            int week = GameServices.Config != null ? GameServices.Config.DaysPerWeek : (int)Weekday.Sunday + 1;
            var weekday = (Weekday)(whole / (24 * 60) % week);
            return $"{weekday.ToString().Substring(0, 3)} {whole / 60 % 24:00}:{whole % 60:00}";
        }

        public string Read(ISaveService save, double now, double day, bool detail = false)
        {
            foreach (var job in IslandErrands.All)
            {
                var deal = job.Arrangement;
                if (deal == null || !(job.Pot is IPotTiming pot) || !save.GetFlag(deal.PotsGivenFlag)) continue;
                var data = save.Current;
                int owned = PotLocker.OwnedCount(data, pot.PotId);
                if (owned <= 0 || deal.Pots == null || deal.Pots.Length == 0) continue;
                int free = Math.Min(owned - PotLocker.DeployedCount(data, pot.PotId), deal.Pots[0].Count);
                double first = double.PositiveInfinity;
                foreach (var row in data.PlacedTraps)
                    if (row.TrapDefId == pot.PotId && row.Region == deal.RegionId)
                        first = Math.Min(first, row.PlacementGameTimeSeconds);

                double span = pot.SoakSeconds(day);
                double check = first + span;
                bool ready = now >= check;
                if (!detail && free == _free && first == _first && check == _check && ready == _ready)
                    return _text;

                string set = free <= 0 ? null : free == 1 ? job.LastToSet : string.Format(job.ToSet, free);
                string Haul(double at) => now >= at + span
                    ? string.Format(job.CheckNow, Stamp(at, day))
                    : string.Format(job.CheckAt, Stamp(at, day), Stamp(at + span, day, true));

                if (detail)
                {
                    foreach (var row in data.PlacedTraps)
                        if (row.TrapDefId == pot.PotId && row.Region == deal.RegionId)
                            set = (set == null ? "" : set + "\n") + Haul(row.PlacementGameTimeSeconds);
                    return set;
                }

                _free = free;
                _first = first;
                _check = check;
                _ready = ready;
                return _text = ready || free <= 0 && !double.IsInfinity(first) ? Haul(first) : set;
            }
            return null;
        }
    }
}
