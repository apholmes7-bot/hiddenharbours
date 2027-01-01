using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// How plants give way: what stands in front of and behind somebody inside a patch, how far a brushed plant
    /// swings and how it settles, how long it stays pressed, how much it slows whoever pushes through, and how wide a tree's solid foot is. Every number
    /// the rule reads is here. A field with none bound draws its plants as before.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Plant Give")]
    public sealed class PlantGiveDef : ScriptableObject
    {
        public string Id;

        [Header("Who goes through")]
        [Tooltip("Speed (m/s) at which a plant is thrown as far as it goes.")]
        [Min(0.1f)] public float FullSpeed = 6f;
        [Tooltip("How the swing grows up to that speed: 1 evenly, less stirs sooner.")]
        [Range(0.2f, 2f)] public float SpeedCurve = 0.8f;
        [Tooltip("The share of the full swing a grown person gives; a small animal gives less by its height.")]
        [Range(0, 1)] public float PersonWeight = 0.6f;
        [Range(0, 1.5f)] public float MachineWeight = 1f;
        [Tooltip("Half the width (m) a person treads.")]
        [Min(0.05f)] public float FootHalfWidth = 0.2f;
        [Tooltip("Height (m) of the person the numbers above are for.")]
        [Min(0.1f)] public float PersonHeight = 1.7f;
        [Tooltip("How far (m) beside the feet or wheels a plant still stirs at a standstill, and how much further at full swing.")]
        [Min(0.05f)] public float Reach = 0.45f;
        [Min(0)] public float ReachAtSpeed = 0.75f;
        [Tooltip("How far to the side a plant is parted, against how far along the way it is thrown.")]
        [Range(0, 1)] public float Parting = 0.55f;

        [Header("In front and behind")]
        [Tooltip("The highest (m) a plant nearer the viewer covers a person: never the face.")]
        [Min(0)] public float CoversPersonTo = 0.9f;
        [Tooltip("The highest (m) it covers a machine, over the ground at her near side.")]
        [Min(0)] public float CoversMachineTo = 0.6f;
        [Tooltip("How ragged (m) that upper edge is, so it never reads as a cut.")]
        [Min(0)] public float RaggedEdge = 0.15f;

        [Header("Pressed down")]
        [Tooltip("How far feet press growth down, against a machine's wheels.")]
        [Range(0, 1)] public float PersonPressShare = 0.4f;
        [Tooltip("Seconds until trodden growth stands again.")]
        [Min(0.1f)] public float PersonPressSeconds = 1.6f;
        [Tooltip("The same behind a machine: her pressed line.")]
        [Min(0.1f)] public float MachinePressSeconds = 6f;

        [Header("Drawing")]
        [Tooltip("Pieces across a wide patch: more lets one end stir while the other stands still.")]
        [Range(1, 8)] public int PatchColumns = 4;
        [Tooltip("Only movers this near the camera's middle (m) are worked on.")]
        [Min(5)] public float WorkRadius = 22f;

        [Header("Bushes the scene draws itself")]
        [Tooltip("Kinds the scene draws with its own sprites that lean and swing like the field's plants when somebody comes by. They keep their own picture.")]
        public string[] SceneBushes = System.Array.Empty<string>();
        [Tooltip("How much further their picture leans than the kind's swing says: their crowns are few and must be seen to move.")]
        [Range(1f, 10f)] public float SceneBushLean = 5f;

        [Header("Green slows")]
        [Tooltip("Seconds in which the thickest growth takes hold of somebody, and lets go.")]
        [Min(0.05f)] public float SlowEaseSeconds = 0.35f;

        public PlantGiveKind[] Kinds = Array.Empty<PlantGiveKind>();

        [Header("Wood blocks")]
        public PlantGiveTrunk[] Trunks = Array.Empty<PlantGiveTrunk>();

        /// <summary>Seconds until the slowest kind has stopped swinging to the eye.</summary>
        public float LongestSwing { get { float s = 0f; foreach (var k in Kinds) s = Mathf.Max(s, k.Settle); return s * 4.5f; } }
        /// <summary>The longest any kind stays pressed, against the times above.</summary>
        public float LongestPress { get { float s = 0f; foreach (var k in Kinds) s = Mathf.Max(s, k.PressTime); return s; } }

        /// <summary>Half the width (m) of a tree's foot as drawn, by the start of its picture's name; 0 when unknown.</summary>
        public float TrunkHalfWidth(string picture)
        {
            foreach (var t in Trunks)
                if (t != null && !string.IsNullOrEmpty(t.Picture) && picture.StartsWith(t.Picture, StringComparison.Ordinal)) return t.HalfWidth;
            return 0f;
        }

        /// <summary>The kind a species belongs to, or null: that plant only knows the wind.</summary>
        public PlantGiveKind KindOf(PlantSpeciesDef species) => species == null ? null : KindOf(species.SpeciesKey);
        public PlantGiveKind KindOf(string speciesKey)
        {
            if (Kinds == null) return null;
            foreach (var kind in Kinds)
                if (kind != null && kind.Species != null && Array.IndexOf(kind.Species, speciesKey) >= 0) return kind;
            return null;
        }
    }

    [Serializable]
    public sealed class PlantGiveKind
    {
        public string Name;
        [Tooltip("SpeciesKey of each plant of this kind; a patch goes by its main species.")]
        public string[] Species = Array.Empty<string>();
        [Tooltip("How far (m) the tip is thrown at full swing.")]
        [Min(0)] public float Swing = 0.3f;
        [Tooltip("Seconds for one swing there and back.")]
        [Min(0.1f)] public float Period = 0.9f;
        [Tooltip("Seconds until the swing has died to about a third.")]
        [Min(0.05f)] public float Settle = 0.7f;
        [Tooltip("How far the tip also dips, against its swing: a fern nods.")]
        [Range(0, 1.5f)] public float Nod = 0.2f;
        [Tooltip("How flat it is pressed: 1 to the ground.")]
        [Range(0, 1)] public float Press = 0.6f;
        [Tooltip("How long it stays pressed, against the times above.")]
        [Range(0.1f, 3f)] public float PressTime = 1f;
        [Tooltip("Share of speed a grown one takes from somebody walking or running through it.")]
        [Range(0, PlantSlowing.Most)] public float SlowsOnFoot;
        [Tooltip("The same for a quad, trike, bike or truck.")]
        [Range(0, PlantSlowing.Most)] public float SlowsMachines;
        [Tooltip("Leaves shaken off for each metre pushed through.")]
        [Min(0)] public float LeavesPerMetre;
        public bool Slows => SlowsOnFoot > 0f || SlowsMachines > 0f;
    }

    [Serializable]
    public sealed class PlantGiveTrunk
    {
        [Tooltip("How the names of its pictures start: species and stage.")]
        public string Picture;
        [Min(0)] public float HalfWidth;
    }
}
