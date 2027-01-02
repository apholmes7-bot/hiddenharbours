using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>A small thing that rides up front on the machines that have a place for it, once a note in the save says it is
    /// the player's. Drawn from pictures: one for each heading, clockwise from north.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Vehicles/Ride Mascot", fileName = "RideMascot")]
    public sealed class RideMascotDef : ScriptableObject
    {
        public const string ResourcesFolder = "RideMascots";

        [Serializable]
        public struct Mount
        {
            public string VehicleId;
            [Tooltip("Where its feet go, in the machine's own metres with the bars straight: right, ahead, up.")]
            public Vector3 At;
            [Tooltip("The bars it turns with: how far ahead of her middle they pivot. Off: it is fixed to the body.")]
            public bool OnBars;
            public float BarsAhead;
            [Tooltip("What holds it, drawn under it.")]
            public Sprite[] Holder;
        }

        [Tooltip("Stable id, append-only (ride_mascot.snake_case).")]
        public string Id = "ride_mascot.example";
        [Tooltip("The yes/no note that gives it to the player.")]
        public string OwnedFlag = "";
        public Sprite[] Still, Down, Up;
        public Mount[] Mounts = Array.Empty<Mount>();
        public Material Material;
        [Tooltip("It nods once in this many metres ridden.")]
        [Min(0.1f)] public float NodMetres = 2.4f;
        [Tooltip("The bars at full lock.")]
        public float BarDegrees = 30f;
        [Tooltip("Headed within this many degrees of straight away from the camera, rider and machine hide it.")]
        [Range(0f, 180f)] public float BehindWithinDegrees = 60f;

        public bool TryMount(string vehicleId, out Mount mount)
        {
            foreach (Mount one in Mounts) if (one.VehicleId == vehicleId) { mount = one; return true; }
            mount = default;
            return false;
        }

        /// <summary>The picture for a compass heading.</summary>
        public static int Cell(float bearingDegrees, int headings)
            => (Mathf.RoundToInt(bearingDegrees * headings / 360f) % headings + headings) % headings;
    }
}
