using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>On a solid (a tree trunk, a stump) that nudges a machine back a little instead of only stopping her.</summary>
    [DisallowMultipleComponent]
    public sealed class GentleStop : MonoBehaviour { }

    /// <summary>A machine ran into a <see cref="GentleStop"/>: for the camera's small shake. Nobody is hurt.</summary>
    public readonly struct MachineBumped
    {
        public readonly Transform Machine;
        /// <summary>0 to 1.</summary>
        public readonly float Severity;
        public MachineBumped(Transform machine, float severity) { Machine = machine; Severity = severity; }
    }
}
