using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App
{
    /// <summary>The opening's two chart frames and named ways in, authored from the region plans.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Arrival at sea", fileName = "ArrivalSea")]
    public sealed class ArrivalSeaDef : ScriptableObject
    {
        public string Id;
        public RegionDef SeaRegion;
        public RegionDef HomeRegion;
        public string OpeningArrivalKey;
        public string HomeArrivalKey;
        public Vector2 LiePosition;
        public Vector2 ExitTarget;

        [Header("At the fishing grounds")]
        [Range(0, 24)] public float LessonHour;
        public ToolDef LoanRod;
        public FishSpeciesDef LessonFish;
        [Min(1)] public float StrikeWindowScale, LineStrengthScale;
        [Range(0, 1)] public float RestAtTension;
        public Vector2 Passenger, Skipper, BesidePassenger;
        public Vector3 RackPoint, BucketPoint, TubPoint;
        public Sprite StowedRod, EmptyBucket, FishBucket, ClosedTub;
        public float RodScale, BucketScale, TubScale;

        [Header("Armand")]
        public Sprite BubblePanel, ChoiceGold;
        public Sprite[] BubbleTails;
        [TextArea] public string Tradition, Encouragement, Question;
        public DialogueOption HeadIn, KeepFishing;
        [TextArea] public string TakeRod, Cast, WindBack, Wait, Strike, Pull, Rest, Stow, Iced;

        [Header("The same lines with a gamepad in hand (empty: the line above)")]
        [TextArea] public string PadTakeRod;
        [TextArea] public string PadCast, PadWindBack, PadStrike, PadPull, PadRest, PadStow;
    }
}
