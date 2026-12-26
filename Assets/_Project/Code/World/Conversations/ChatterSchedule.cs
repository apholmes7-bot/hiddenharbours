using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    public static class ChatterSchedule
    {
        public static uint PairKey(int seed, int window, string a, string b)
        {
            if (string.CompareOrdinal(a, b) > 0) (a, b) = (b, a);
            uint key = ConversationSchedule.SeedFor(seed, window, a);
            return RoutineSchedule.Finalize(RoutineSchedule.Fold(key, b));
        }

        // -1 during the beat or rest. Absolute clock, including seeks and sleep.
        public static int Turn(ChatterSettings settings, float phase, out float elapsed)
        {
            elapsed = phase;
            if (phase < 0) return -1;
            if (phase < settings.LineSeconds) return 0;
            elapsed -= settings.LineSeconds + settings.BeatSeconds;
            return elapsed >= 0 && phase < settings.Duration ? 1 : -1;
        }

        public static bool CanShow(string a, string b, string playerSpeaker, int ambientCount) =>
            a != b && playerSpeaker != a && playerSpeaker != b &&
            ambientCount < DialogueBubbleKit.AmbientBubbleCap;

        internal static ChatterPlace PlaceAt(string station)
        {
            if (string.IsNullOrEmpty(station)) return ChatterPlace.Any;
            if (station.Contains(".tavern_")) return ChatterPlace.Tavern;
            if (station.Contains(".store_")) return ChatterPlace.Store;
            if (station.Contains(".wharf_")) return ChatterPlace.Wharf;
            if (station.Contains(".flats_")) return ChatterPlace.Flats;
            if (station.Contains(".green_")) return ChatterPlace.Green;
            if (station.Contains("_dooryard") || station.EndsWith("_step", System.StringComparison.Ordinal))
                return ChatterPlace.Doorstep;
            return ChatterPlace.Any;
        }

        /// <summary>Somebody with a voice: a passer-by has none, whatever the place they stand at is called.</summary>
        public static bool MayChat(NpcDef npc) => npc != null && !npc.PasserBy;

        internal static bool Context(VillagerRoutine v, out ChatterPlace place, out ChatterActivity activity)
        {
            place = ChatterPlace.Any;
            activity = ChatterActivity.Any;
            if (v == null || !v.isActiveAndEnabled || !v.ChatterVisible || !v.IsLiving || v.Today == null
                || v.Routine == null || !MayChat(v.Routine.Npc) || v.Pose.Walking) return false;
            int block = v.Pose.BlockIndex;
            if (block < 0 || block >= v.Today.StationIds.Length) return false;
            place = PlaceAt(v.Today.StationIds[block]);
            if (place == ChatterPlace.Any) return false;
            if (v.Pose.Activity == RoutineActivity.Drive || v.Pose.Activity == RoutineActivity.Washroom ||
                (v.Pose.Activity == RoutineActivity.Home && place != ChatterPlace.Doorstep)) return false;

            var doing = v.Today.DoingAt(block);
            if (doing is NpcSeatedActivityDef) activity = ChatterActivity.Seated;
            else if (doing is NpcStoreBoardActivityDef board && !board.TurnsToOpen) activity = ChatterActivity.Closing;
            else if (doing != null && doing.Id == "npc_activity.flats_dig") activity = ChatterActivity.Digging;
            else if (doing == null || doing is NpcStandingActivityDef)
                activity = v.Pose.Activity == RoutineActivity.Work ? ChatterActivity.Working : ChatterActivity.OffDuty;
            else return false; // performers, dancers, angling and other dedicated actions
            return true;
        }

        // Sorted stable ids make the draw independent of the asset discovery order.
        public static ChatterDef Pick(ChatterDef[] topics, uint key, string npc, ChatterPlace place,
                                      ChatterActivity activity, float hour, Season season, SeaState sea)
        {
            int count = 0;
            ChatterDef choice = null;
            for (int i = 0; i < topics.Length; i++)
            {
                var t = topics[i];
                if (!t.Fits(npc, place, activity, hour, season, sea)) continue;
                if (++count == 1 || RoutineSchedule.Hash01(key, 1, i) < 1f / count) choice = t;
            }
            return choice;
        }
    }
}
