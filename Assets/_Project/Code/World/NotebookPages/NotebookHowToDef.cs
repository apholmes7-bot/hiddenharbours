using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>One how-to page</b>: three drawings, a step beside each, and what must have been in his hands for the
    /// page to be in the book. The signs are read from what the save already keeps, so no page has a record of
    /// its own. A page with no signs is in the book from the start.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Notebook How-to", fileName = "HowTo")]
    public sealed class NotebookHowToDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (notebook_howto.snake_case).")]
        public string Id = "notebook_howto.";

        [Header("Page")]
        [Tooltip("The heading, at most 18 letters.")]
        public string Heading = "";

        [Tooltip("Place in the book, smallest first.")]
        public int Order;

        [Tooltip("Three steps, each at most 28 letters.")]
        public string[] StepsText = Array.Empty<string>();

        [Tooltip("The Resources key of each step's drawing, 44 x 34 pixels.")]
        public string[] Drawings = Array.Empty<string>();

        [Header("In the book once he has any of these (none: from the start)")]
        [Tooltip("Gear he owns (gear.shovel).")]
        public string[] OwnsGear = Array.Empty<string>();

        [Tooltip("Pots he has, ashore or in the water (trap.lobster).")]
        public string[] HasPots = Array.Empty<string>();

        [Tooltip("Boats he owns (boat.dory).")]
        public string[] OwnsBoats = Array.Empty<string>();

        [Tooltip("Animals he has landed (fish.blue_mussel).")]
        public string[] HasCaught = Array.Empty<string>();

        /// <summary>No sign is named, so the page is in the book from the start.</summary>
        public bool FromTheStart =>
            Length(OwnsGear) + Length(HasPots) + Length(OwnsBoats) + Length(HasCaught) == 0;

        /// <summary>Is the page in the book of the player whose save this is?</summary>
        public bool IsKnown(SaveData save)
        {
            if (FromTheStart) return true;
            if (save == null) return false;

            if (AnyIn(OwnsGear, save.OwnedGear) || AnyIn(OwnsBoats, save.OwnedBoats)) return true;

            for (int i = 0; i < Length(HasPots); i++)
            {
                if (save.PotStock != null)
                    foreach (PotStock stock in save.PotStock)
                        if (stock.Count > 0 && stock.TrapDefId == HasPots[i]) return true;
                if (save.PlacedTraps != null)
                    foreach (PlacedTrapDto trap in save.PlacedTraps)
                        if (trap.TrapDefId == HasPots[i]) return true;
            }

            for (int i = 0; i < Length(HasCaught); i++)
                if (save.CaughtSpecies != null)
                    foreach (CaughtSpeciesDto row in save.CaughtSpecies)
                        if (row != null && row.Count > 0 && row.SpeciesId == HasCaught[i]) return true;

            return false;
        }

        private static int Length(string[] ids) => ids != null ? ids.Length : 0;

        private static bool AnyIn(string[] ids, List<string> held)
        {
            if (held == null) return false;
            for (int i = 0; i < Length(ids); i++)
                if (held.Contains(ids[i])) return true;
            return false;
        }
    }
}