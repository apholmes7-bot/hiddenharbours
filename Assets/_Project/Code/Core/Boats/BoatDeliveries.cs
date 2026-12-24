using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Which named berth a bought hull is delivered to, asked by stable hull id. The save keeps which boat
    /// is in use and not where she lies, so a load works her place out again from the offer she was sold
    /// under. Economy owns the offers and answers through <see cref="Lookup"/>; Boats and the travel code
    /// ask here.
    /// </summary>
    public static class BoatDeliveries
    {
        /// <summary>Hull id to berth id. Null or empty means she has no named berth.</summary>
        public static Func<string, string> Lookup { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Lookup = null;

        /// <summary>The berth named for this hull, or empty.</summary>
        public static string BerthIdFor(string boatId)
            => string.IsNullOrEmpty(boatId) ? "" : Lookup?.Invoke(boatId) ?? "";
    }
}