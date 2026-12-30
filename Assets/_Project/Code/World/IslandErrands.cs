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

        internal static IslandErrandDef[] All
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
        public static bool AddTo(Interactable speaker, InteractActor actor, ref string[] lines, ref List<DialogueOption> rows)
        {
            var save = GameServices.Save;
            var clock = GameServices.Clock;
            if (clock == null || !IslandWeekStart.Begun(save)) return false;
            foreach (var job in All)
            {
                if (!job.Available(save, clock.DayIndex + 1)) continue;
                bool returning = job.Accepted(save);
                if (!returning && job.HighWaterOnly && !job.HighWaterNow(clock, GameServices.Environment)) continue;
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

                if (!new SinglePlayerActorServices().TryResolve(actor, out var services)) return true;
                rows ??= new List<DialogueOption> { DialogueOption.Close };
                rows.Insert(0, new DialogueOption
                {
                    Id = visit.OptionId,
                    Label = visit.Label,
                    ReplyAtPick = () => visit.Matches(speaker, clock.HourOfDay)
                        ? Pick(job, returning, save, services.Purse, SlipDoryStory.HostHere, services.BagHands) : null
                });
                return true;
            }
            return false;
        }

        public static string[] Pick(IslandErrandDef job, bool returning, ISaveService save, IWallet wallet, bool host,
                                    IShoppingBagHands bagHands = null)
        {
            if (!host || job.Arrangement != null || !job.Available(save, (GameServices.Clock?.DayIndex ?? 0) + 1)
                || job.Accepted(save) != returning) return null;
            if (!returning)
            {
                if (job.HighWaterOnly && !job.HighWaterNow(GameServices.Clock, GameServices.Environment)) return null;
                save.SetFlag(job.AcceptedFlag, true);
                return new[] { job.Offer.Reply };
            }

            if (job.RewardFood != null)
            {
                using (save.DeferWrites())
                {
                    var result = SupplyGiftResponder.BagItems(save, bagHands, job.Bag,
                        new[] { job.RewardFood.ItemId });
                    if (result != SupplyGiftOutcome.Given)
                        return new[] { result == SupplyGiftOutcome.BagElsewhere ? job.NeedBag : job.NeedRoom };
                    save.SetFlag(job.DoneFlag, true);
                }
                return new[] { job.Delivery.Reply };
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
            readonly PotNote _pots = new PotNote();
            string[] _lines;
            string _text;

            public string Read(ISaveService save, int day, string reminder, int room, bool opening = false)
            {
                if (!IslandWeekStart.Begun(save)) return reminder;
                var jobs = All;
                _lines ??= new string[jobs.Length + 1];
                bool changed = false;
                int count = 0;
                var clock = GameServices.Clock;
                if (room > 0 && clock != null)
                {
                    string pots = _pots.Read(save, clock.TotalSeconds, GameServices.SecondsPerDay);
                    if (pots != null)
                    {
                        changed |= _lines[count] != pots;
                        _lines[count++] = pots;
                    }
                }
                // A short-lived opportunity (or the count in hand) can share the opening note.
                // Keep the longer-lived invitations in their usual order after it.
                for (int pass = 0; pass < (opening ? 1 : 2); pass++)
                foreach (var job in jobs)
                {
                    if (count >= room) break;
                    if (job.HighWaterOnly != (pass == 0) || !job.Available(save, day)) continue;
                    if (job.HighWaterOnly && !job.Accepted(save) &&
                        !job.HighWaterNow(GameServices.Clock, GameServices.Environment)) continue;
                    string line = job.Accepted(save) ? job.DeliveryNote : job.OfferNote;
                    changed |= _lines[count] != line;
                    _lines[count++] = line;
                }
                changed |= _lines[count] != reminder;
                _lines[count++] = reminder;
                if (count == 1) return _text = reminder;
                if (changed) _text = string.Join("\n", _lines, 0, count);
                return _text;
            }
        }
    }
}
