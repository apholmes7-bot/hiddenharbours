using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Everything the card of a loop against the clock says. {0} and {1} stand for what the tooltip names.</summary>
    [Serializable]
    public sealed class LoopRunWords
    {
        [Header("Before the off")]
        [Tooltip("{0} the metres to the start.")] public string RidingUp = "";
        [Tooltip("{0} the key or button.")] public string AtStart = "";
        public string WrongWay = "";
        [Tooltip("The two rows of the small list at the start.")]
        public string RaceRow = "", GetOffRow = "";
        [Tooltip("On the dark screen while the edges are put out.")]
        public string RollOut = "";
        public string Go = "";

        [Header("Riding")]
        [Tooltip("{0} the next gate, {1} how many there are.")] public string Gate = "";
        public string LastGate = "";
        [Tooltip("{0} whose time, {1} the time.")] public string NextToBeat = "";
        [Tooltip("{0} the seconds it costs.")] public string MissedGate = "";

        [Header("After the finish")]
        [Tooltip("{0} whose time is the slowest posted.")] public string NoneBeaten = "";
        [Tooltip("{0} whose time was the quickest beaten.")] public string SomeBeaten = "";
        [Tooltip("{0} whose time is the quickest posted.")] public string AllBeaten = "";
        [Tooltip("{0} the machine, {1} the time.")] public string YourBest = "";
        [Tooltip("{0} the coins.")] public string NewBestPaid = "";
        public string NewBest = "";
        [Tooltip("{0} the key or button.")] public string Again = "";
    }
}
