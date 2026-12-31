using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    public static class IslandErrands
    {
        static IslandErrandDef[] _all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => _all = null;

        static IslandErrandDef[] All
        {
            get
            {
                if (_all != null) return _all;
                _all = Resources.LoadAll<IslandErrandDef>("IslandErrands");
                System.Array.Sort(_all, (a, b) => a.Offer.FromHour.CompareTo(b.Offer.FromHour));
                return _all;
            }
        }

        // True when this talk gives or closes an errand.
        // The speaker must actually have reached the named stop, even on a day with a visit or a late walk.
        public static bool AddTo(Interactable speaker, ref string[] lines, ref List<DialogueOption> rows)
        {
            var save = GameServices.Save;
            var clock = GameServices.Clock;
            if (clock == null || !IslandWeekStart.Begun(save)) return false;
            foreach (var job in All)
            {
                if (!job.Available(save, clock.DayIndex + 1)) continue;
                bool returning = job.Accepted(save);
                var visit = returning ? job.Delivery : job.Offer;
                if (!visit.Matches(speaker, clock.HourOfDay)) continue;

                if (!returning)
                {
                    lines ??= System.Array.Empty<string>();
                    var spoken = new string[lines.Length + 1];
                    spoken[0] = job.Invitation;
                    lines.CopyTo(spoken, 1);
                    lines = spoken;
                }
                if (job.Arrangement != null) return true; // UnderLicenceTalk has already supplied the row.

                rows ??= new List<DialogueOption> { DialogueOption.Close };
                rows.Insert(0, new DialogueOption
                {
                    Id = visit.OptionId,
                    Label = visit.Label,
                    ReplyAtPick = () => Pick(job, returning, save, GameServices.Wallet, SlipDoryStory.HostHere)
                });
                return true;
            }
            return false;
        }

        public static string[] Pick(IslandErrandDef job, bool returning, ISaveService save, IWallet wallet, bool host)
        {
            if (!host || job.Arrangement != null || !job.Available(save, (GameServices.Clock?.DayIndex ?? 0) + 1)
                || job.Accepted(save) != returning) return null;
            if (!returning)
            {
                save.SetFlag(job.AcceptedFlag, true);
                return new[] { job.Offer.Reply };
            }

            if (job.RewardMoney > 0 && wallet == null) return null;
            if (job.RewardMoney > 0) wallet.Add(job.RewardMoney);
            save.SetFlag(job.DoneFlag, true);
            return new[] { job.Delivery.Reply.Replace(DialogueOption.PayoutToken,
                job.RewardMoney.ToString(System.Globalization.CultureInfo.InvariantCulture)) };
        }

        // Recheck the small set of flags every frame so picking a row changes the note immediately.
        // Build the text only when a line changes.
        public sealed class TaskList
        {
            string[] _lines;
            string _text;

            public string Read(ISaveService save, int day, string reminder, int room)
            {
                if (!IslandWeekStart.Begun(save)) return reminder;
                var jobs = All;
                _lines ??= new string[jobs.Length + 1];
                bool changed = false;
                int count = 0;
                foreach (var job in jobs)
                {
                    if (count >= room) break;
                    if (!job.Available(save, day)) continue;
                    string line = job.Accepted(save) ? job.DeliveryNote : job.OfferNote;
                    changed |= _lines[count] != line;
                    _lines[count++] = line;
                }
                changed |= _lines[count] != reminder;
                _lines[count++] = reminder;
                if (changed) _text = string.Join("\n", _lines, 0, count);
                return _text;
            }
        }
    }
}
