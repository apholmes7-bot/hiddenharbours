using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>What the words of a <see cref="TalkAsk"/> mean in numbers: one asset, in Resources.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/NPC/Neighbour Talk Settings", fileName = "NeighbourTalkSettings")]
    public sealed class NeighbourTalkSettings : ScriptableObject
    {
        public const string ResourcesPath = "NeighbourTalk/NeighbourTalkSettings";

        [Header("Tide")]
        [Tooltip("Near low or high water: within this many hours of the turn.")]
        [Min(0.05f)] public float NearTurnHours = 0.75f;
        [Tooltip("The flats are bare at or below this height of water (metres).")]
        public float BareAtMetres = 0f;
        [Tooltip("How far apart, in hours, a day's water is read to find its lowest.")]
        [Min(0.05f)] public float LowSearchStepHours = 0.25f;

        [Header("Sky (0 thick fog, 1 clear)")]
        [Tooltip("Below this it is fog.")]
        [Range(0f, 1f)] public float FogBelow = 0.65f;
        [Tooltip("From this up it is clear.")]
        [Range(0f, 1f)] public float ClearFrom = 0.85f;

        [Header("Rain: a rough sea under a short view, as the rain on screen is drawn")]
        [Range(0f, 1f)] public float RainSeaFrom = 0.3f;
        [Range(0f, 1f)] public float RainSeaFull = 1f;
        [Range(0f, 1f)] public float RainViewFull = 0.4f;
        [Range(0f, 1f)] public float RainViewNone = 0.65f;
        [Tooltip("Rain from this much; below it nobody would call it rain.")]
        [Range(0f, 1f)] public float RainFrom = 0.15f;
        [Tooltip("A dry day has had less than this at every hour.")]
        [Range(0f, 1f)] public float DryBelow = 0.02f;

        [Header("Wind (metres per second)")]
        [Tooltip("Below this there is hardly any wind.")]
        [Min(0f)] public float EasyBelow = 3f;
        [Tooltip("From this it is too much for a dory: the number Basil's weather read uses.")]
        [Min(0f)] public float TooMuchFrom = 8f;
        [Tooltip("From this it is a gale: the number Basil's weather read uses.")]
        [Min(0f)] public float GaleFrom = 11f;
        [Tooltip("The wind is averaged over this many hours, so one puff does not decide.")]
        [Min(0f)] public float WindLookHours = 2f;
        [Range(1, 16)] public int WindLookSamples = 5;
        [Tooltip("A blow is coming when it arrives within this many hours.")]
        [Min(0f)] public float BlowComingHours = 4f;
        [Tooltip("How far apart, in hours, the wind and the sky are read when looking ahead or back.")]
        [Min(0.05f)] public float LookStepHours = 0.5f;
        [Tooltip("Last night began at this hour of yesterday.")]
        [Range(12f, 24f)] public float NightFrom = 21f;
        [Tooltip("Last night ended at this hour of today.")]
        [Range(0f, 12f)] public float NightTo = 5f;

        [Header("Said again")]
        [Tooltip("Ordinary small talk (NeighbourLine.SmallTalk) may be said again after this many days.")]
        [Min(1)] public int SmallTalkAgainAfterDays = 14;

        [Header("The player")]
        [Tooltip("He is muddy from this much dirt (0 clean, 1 filthy).")]
        [Range(0f, 1f)] public float MuddyFrom = 0.5f;
    }
}
