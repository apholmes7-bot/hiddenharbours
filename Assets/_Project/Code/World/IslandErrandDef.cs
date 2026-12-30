using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>A pair of conversations, or a spoken introduction to an existing licence arrangement.
    /// Hours are local, same-day and end-exclusive. An accepted invitation keeps until the next visit.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Island errand")]
    public sealed class IslandErrandDef : ScriptableObject
    {
        public string Id;
        [Min(1)] public int FirstDay;
        public bool NeedsLanding;
        public bool HighWaterOnly;
        public float CoveredMetres;
        public string OfferNote;
        public Visit Offer;
        [TextArea] public string Invitation;

        [Header("An arrangement supplies its own choice, grant and completion flag")]
        public UnderLicenceArrangementDef Arrangement;
        [Tooltip("The arrangement's pot kind, implementing IPotTiming.")]
        public ScriptableObject Pot;
        public string ToSet, LastToSet, CheckAt, CheckNow;

        [Header("Otherwise, accept and finish in two visits")]
        public string AcceptedFlag;
        public string DoneFlag;
        public string DeliveryNote;
        public Visit Delivery;
        [Min(0)] public int RewardMoney;
        public FoodDef RewardFood;
        public ShoppingBagDef Bag;
        public string NeedRoom, NeedBag;

        public bool HighWaterNow(IGameClock clock, IEnvironmentService sea) =>
            clock != null && sea != null && clock.HourOfDay >= Offer.FromHour &&
            clock.HourOfDay < Offer.UntilHour && sea.WaterLevelAt(clock.TotalSeconds) >= CoveredMetres;

        [System.Serializable]
        public struct Visit
        {
            public string NpcId;
            public string StationId;
            [Tooltip("Other stops in the same building that count as this one, and the walk between them.")]
            public string[] AlsoAt;
            [Range(0, 24)] public float FromHour, UntilHour;
            public string OptionId, Label;
            [TextArea] public string Reply;

            public bool Matches(Interactable speaker, float hour)
            {
                if (speaker.Npc.Id != NpcId || hour < FromHour || hour >= UntilHour) return false;
                var routine = speaker.GetComponent<VillagerRoutine>();
                if (routine == null || routine.IsAway) return false;
                // A visit can replace a stop and seated activities can move its standing point.
                var stops = routine.Today?.StationIds;
                int index = routine.Pose.BlockIndex;
                if (stops == null || index < 0 || index >= stops.Length || !Counts(stops[index])) return false;
                return !routine.Pose.Walking
                    || AlsoAt != null && AlsoAt.Length > 0 && Counts(stops[(index + stops.Length - 1) % stops.Length]);
            }

            bool Counts(string station) =>
                station == StationId || AlsoAt != null && System.Array.IndexOf(AlsoAt, station) >= 0;
        }

        public bool Accepted(ISaveService save) => Arrangement == null && save.GetFlag(AcceptedFlag);

        public bool Available(ISaveService save, int day)
        {
            if (!IslandWeekStart.Begun(save)) return false;
            if (Arrangement == null && save.GetFlag(DoneFlag)) return false;
            if (Accepted(save)) return true;
            if (HighWaterOnly) return day >= FirstDay; // An early landing cannot bring the tide job forward.
            bool landed = save.GetFlag(IslandWeekFactRecorder.FishFromDoryKey);
            if (!landed && (NeedsLanding || day < FirstDay)) return false;
            return Arrangement == null || UnderLicence.PotsDue(Arrangement, save.Current);
        }
    }
}
