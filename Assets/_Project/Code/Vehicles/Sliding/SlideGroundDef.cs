using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>What each kind of ground can hold before a wheel lets go, dry and wet, and what flies up from it.
    /// One table for every machine that slides.</summary>
    [CreateAssetMenu(fileName = "SlideGround", menuName = "Hidden Harbours/Vehicles/Slide Ground", order = 62)]
    public sealed class SlideGroundDef : ScriptableObject
    {
        [Serializable]
        public struct Hold
        {
            [Tooltip("The game's own ground kind. None is rock, paving and boards.")]
            public GroundSurface Surface;
            [Tooltip("Sideways pull it holds when dry, metres per second squared.")]
            [Min(0.1f)] public float Dry;
            [Tooltip("The same when soaked.")]
            [Min(0.1f)] public float Wet;
            [Tooltip("How much of a machine's furthest slide this ground allows when dry.")]
            [Range(0f, 1f)] public float DryReach;
            [Tooltip("The same when soaked.")]
            [Range(0f, 1f)] public float WetReach;
            [Tooltip("Dust off it when dry. Alpha 0: none.")]
            public Color Dust;
            [Tooltip("Spatter off it when wet. Alpha 0: none.")]
            public Color Spatter;

            public float At(float wet01) => Mathf.Lerp(Dry, Wet, wet01);
            public float ReachAt(float wet01) => Mathf.Lerp(DryReach, WetReach, wet01);
        }

        [Tooltip("Stable id, append-only: slideground.snake_case.")]
        public string Id = "slideground.unnamed";
        public string DisplayName = "Unnamed Ground";
        public Hold[] Holds = Array.Empty<Hold>();
        public WetGroundSettings Wetness;
        [Tooltip("Wetter than this, a wheel throws spatter instead of dust.")]
        [Range(0f, 1f)] public float SpatterFrom = 0.4f;

        public bool TryGet(GroundSurface surface, out Hold hold)
        {
            for (int i = 0; i < Holds.Length; i++)
                if (Holds[i].Surface == surface) { hold = Holds[i]; return true; }
            hold = default;
            return false;
        }
    }
}
