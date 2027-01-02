using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One kind of work done on foot with both hands</b>: the axe, the bar, the scythe. A short clip takes the tool in
    /// hand, a loop does the work with one contact in each turn, and the first clip read backwards puts the tool up.
    /// One file per kind.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Work Move", fileName = "WorkMove")]
    public sealed class WorkMoveDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only.")]
        public string Id = "workmove.new";
        [Tooltip("The clip that brings the tool to its first place, played once before the work and backwards after it.")]
        public string ReadyClip = "";
        [Min(0f)] public float ReadySeconds = 1f;
        [Tooltip("The clip of the work itself, played again and again while the key is held.")]
        public string LoopClip = "";
        [Min(0.05f)] public float LoopSeconds = 1.5f;
        [Tooltip("When in each turn of the loop the tool meets its work (s).")]
        [Min(0f)] public float ContactSeconds = 1f;
        [Tooltip("How far ahead of his feet the tool meets the ground (m).")]
        [Min(0f)] public float StandOffMeters = 0.8f;
        [Tooltip("How far he steps forward in one turn of the loop (m of ground). 0 = he stands.")]
        [Min(0f)] public float StepMeters;
        [Tooltip("How many strokes of the work one contact is worth.")]
        [Min(1)] public int StrokesAContact = 1;
        [Tooltip("The longest he walks to his place before he begins where he is (s).")]
        [Min(0f)] public float ComeLimitSeconds = 0.9f;
        [Tooltip("Within this of his place he begins (m).")]
        [Min(0.01f)] public float NearMeters = 0.12f;
    }
}
