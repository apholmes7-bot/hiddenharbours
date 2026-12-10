using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.App
{
    /// <summary>What an NPC boat carries on deck, for the boat-load model (<see cref="IDeckLoad"/>). Written each
    /// frame by <see cref="NpcPotStacks"/>; never saved.</summary>
    public sealed class NpcDeckLoad : MonoBehaviour, IDeckLoad
    {
        public int PotsAboard { get; set; }
        public float MassPerPotKg { get; set; }
        public bool MassIsAssumption { get; set; }
        public float DeckLoadKg => PotsAboard * MassPerPotKg;
    }
}