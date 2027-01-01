using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>One player's answer to "shall we sail?".</summary>
    public enum FerryAnswer { None, No, Yes }

    /// <summary>What the answers come to.</summary>
    public enum FerryDecision { Wait, Stay, Sail }

    /// <summary>
    /// The shipped ferry (<see cref="DemoFerryDef"/>) and the questions every module asks about her: does she
    /// stand in this game, is she mended, may she be boarded now. Nothing here is saved: the day and the hour
    /// decide it, so an old save finds her as a new one does.
    /// </summary>
    public static class DemoFerry
    {
        /// <summary>The Resources name of the asset.</summary>
        public const string ResourceName = "DemoFerry";

        private static DemoFerryDef _def;
        private static bool _read;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Load(null);

        /// <summary>Her data, or null when none ships.</summary>
        public static DemoFerryDef Def
        {
            get
            {
                if (!_read)
                {
                    _def = Resources.Load<DemoFerryDef>(ResourceName);
                    _read = true;
                }
                return _def;
            }
        }

        /// <summary>Use other data (fixtures). Null puts the shipped asset back on the next read.</summary>
        public static void Load(DemoFerryDef def)
        {
            _def = def;
            _read = def != null;
        }

        /// <summary>True when this is the demo and she stands in it: the demo then ends when she is boarded.</summary>
        public static bool Stands => DemoBuild.Enabled && Def != null && Def.Stands;

        /// <summary>True when she stands and her day has come.</summary>
        public static bool MendedOn(int dayIndex) => Stands && Def.MendedOn(dayIndex);

        /// <summary>True when she may be boarded at this moment of the game clock.</summary>
        public static bool BoardingNow
        {
            get
            {
                IGameClock clock = GameServices.Clock;
                return clock != null && MendedOn(clock.DayIndex) && Def.InHours(clock.HourOfDay);
            }
        }

        /// <summary>
        /// The rule for more than one player, settled by the host: she sails when everyone has said yes; one
        /// no keeps her at the landing; an answer that never comes counts as no after
        /// <paramref name="limitSeconds"/>. Nobody asked is nobody sailing.
        /// </summary>
        public static FerryDecision Decide(IReadOnlyList<FerryAnswer> answers, float waitedSeconds, float limitSeconds)
        {
            if (answers == null || answers.Count == 0) return FerryDecision.Stay;
            bool waiting = false;
            for (int i = 0; i < answers.Count; i++)
            {
                if (answers[i] == FerryAnswer.No) return FerryDecision.Stay;
                if (answers[i] == FerryAnswer.None) waiting = true;
            }
            if (!waiting) return FerryDecision.Sail;
            return waitedSeconds >= limitSeconds ? FerryDecision.Stay : FerryDecision.Wait;
        }
    }
}
