using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>One kind of pot as a stack</b>: how far apart its tiers sit, how high a stack may go on a deck and on a
    /// washboard, what one pot weighs, and the meshes a stack is merged from.
    ///
    /// <para>The geometry facts (step, height, plan) are the rig's and are written by the deck gear bake, never
    /// typed: the pot above stands with its floor on the crown lath of the one below, so the step is the rig's
    /// own <c>STACK.step_m</c>. The caps and the mass are tuning, the owner's to change here.</para>
    ///
    /// <para>The deck pot rig's step (0.44 m) is not <c>TrapDef.StackStepMeters</c> (0.40): that one belongs to
    /// the trap PICTURE rig, whose pot is a little smaller. A stack of meshes reads this def.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Pot Stack", fileName = "PotStack")]
    public sealed class PotStackDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only: potstack.snake_case.")]
        public string Id = "";

        [Tooltip("The trap this stack is made of (TrapDef.Id).")]
        public string TrapDefId = "";

        [Tooltip("The rig the meshes and the facts below were baked from.")]
        public string SourceRigPath = "";

        [Header("The rig's facts (written by the bake)")]
        [Tooltip("The plan one pot really covers, metres: x along the pot, y across it. Measured off the baked " +
                 "mesh, so the lowest laths that stand proud of the runners are counted.")]
        public Vector2 FootprintMeters = new Vector2(1.128f, 0.69f);

        [Tooltip("Ground to the top of the crown lath, metres: the face the next pot stands on.")]
        [Min(0f)] public float HeightMeters = 0.51f;

        [Tooltip("How far each tier sits above the one below, metres (the rig's STACK.step_m = height - floor).")]
        [Min(0.01f)] public float StepMeters = 0.44f;

        [Header("Tuning")]
        [Tooltip("The most pots one stack may hold standing on a deck.")]
        [Min(1)] public int MaxTiersDeck = 5;

        [Tooltip("The most pots one stack may hold on a washboard (the rail strip).")]
        [Min(0)] public int MaxTiersWashboard = 2;

        [Tooltip("One pot, dry and ballasted, kilograms. ASSUMED (no source in the repo): a wooden bow-top is " +
                 "about 30 kg dry and 35-40 kg wet. Read for the deck load a boat publishes (IDeckLoad), nothing else.")]
        [Min(0f)] public float PotMassKg = 32f;

        [Tooltip("True while PotMassKg is an assumption rather than a measured or ruled number.")]
        public bool PotMassIsAssumption = true;

        [Tooltip("Per-tier lean of a hand-built stack, in steps of SlewMeters along the pot: tier k leans by " +
                 "SlewPattern[k % length].")]
        public int[] SlewPattern = { 0, -1, 1, -1, 0, 1 };

        [Tooltip("One step of the hand-built lean, metres.")]
        [Min(0f)] public float SlewMeters = 0.02f;

        [Tooltip("Below this many screen pixels per metre a stack is drawn as the far block instead of pots. Raised " +
                 "from 16 so a fully loaded deck (up to about 43k triangles near) trades down sooner.")]
        [Min(0f)] public float FarBelowPixelsPerMetre = 24f;

        [Header("Meshes (written by the bake)")]
        [Tooltip("One pot, dry. Its ramp table is the stack's.")]
        public HullPropMeshDef PotMesh;

        [Tooltip("One pot, wet off the sea floor.")]
        public HullPropMeshDef PotMeshWet;

        [Tooltip("The warp coil and buoy a rigged stack's top pot wears, in the pot's frame.")]
        public HullPropMeshDef RiggingMesh;

        [Tooltip("One tier of the far block, in the pot's frame.")]
        public HullPropMeshDef FarTierMesh;

        [Header("Where it is stowed")]
        [Tooltip("Every hull's stowage for this pot (one per potting deck). Found at runtime from here, so a boat's "+
                 "load needs no scene reference. Written by the bake from the stowage folder.")]
        public DeckPotStowageDef[] Stowages = Array.Empty<DeckPotStowageDef>();

        [Header("The shore stack at a berth")]
        [Tooltip("The most pots in one stack on a wharf.")]
        [Min(1)] public int ShoreTiers = 5;

        [Tooltip("Stacks in a row along the wharf before the next row starts inland.")]
        [Min(1)] public int ShoreStacksPerRow = 4;

        [Tooltip("From the top of her berth's ladder, metres inland (away from the water) to the near edge of the stack.")]
        [Min(0f)] public float ShoreInlandMeters = 0.9f;

        [Tooltip("From the top of her berth's ladder, metres along the wharf, away from the way she walks ashore, to the stack's near end.")]
        [Min(0f)] public float ShoreAlongMeters = 1.2f;

        /// <summary>Where the runtime finds the def: Resources.Load path.</summary>
        public const string ResourcePath = "Catalog/Boats/LobsterPotStack";

        /// <summary>The stowage for <paramref name="deck"/>, or null when this pot has none there.</summary>
        public DeckPotStowageDef StowageFor(BoatDeckDef deck)
        {
            if (deck == null || Stowages == null) return null;
            foreach (DeckPotStowageDef s in Stowages) if (s != null && s.Deck == deck) return s;
            return null;
        }

        /// <summary>The tier cap on <paramref name="surface"/>; 0 where a pot cannot stand.</summary>
        public int MaxTiersOn(DeckStackSurface surface) =>
            surface == DeckStackSurface.Deck ? MaxTiersDeck :
            surface == DeckStackSurface.Washboard ? MaxTiersWashboard : 0;

        /// <summary>True when every mesh a stack needs is baked and usable.</summary>
        public bool HasMeshes() =>
            PotMesh != null && PotMesh.IsUsable() && RiggingMesh != null && RiggingMesh.Mesh != null &&
            FarTierMesh != null && FarTierMesh.Mesh != null;
    }
}
