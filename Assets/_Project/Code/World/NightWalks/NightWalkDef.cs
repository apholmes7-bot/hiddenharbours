using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The ways people walk after dark in one lived-in place, and which of them carry light. Every path the
    /// place has is listed, lit or left dark on purpose, so none is forgotten. A way with no points of its
    /// own is read from the route or path that has its id: the line itself is written down once only.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Night Walk", fileName = "NightWalk")]
    public sealed class NightWalkDef : ScriptableObject
    {
        [Serializable]
        public struct Way
        {
            [Tooltip("The route or path this is, or a name of its own when it brings its own points.")]
            public string Id;
            [Tooltip("Lit = people live and work along it. Off = countryside, shore, woods: it stays dark.")]
            public bool Lit;
            [Tooltip("Still lit after everybody has gone to bed: the way to the boat, the street, the wharf.")]
            public bool AllNight;
            [Tooltip("The lived-in part, metres from its first point. Zero and zero = all of it.")]
            [Min(0f)] public float FromMetres;
            [Min(0f)] public float ToMetres;
            [Tooltip("Empty = the points of the route or path with this id.")]
            public Vector2[] Points;
            public string Why;
        }

        /// <summary>A door, stair, ladder top or edge that has to be found in the dark.</summary>
        [Serializable]
        public struct Sight
        {
            public string Id;
            public Vector2 Position;
            [Tooltip("Seen all night, not only while its people are up.")]
            public bool AllNight;
        }

        public string Id;
        public string RegionId;
        public Way[] Ways = Array.Empty<Way>();
        public Sight[] Sights = Array.Empty<Sight>();
        [TextArea] public string Why = "";
    }
}