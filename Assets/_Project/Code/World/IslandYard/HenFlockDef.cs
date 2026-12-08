using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>One hen of a flock: her id, her plumage and her sheet cut into the contract's 80 cells.</summary>
    [Serializable]
    public sealed class HenEntry
    {
        [Tooltip("Stable within the flock, `snake_case` (red). Seeds her day, so renaming her moves her.")]
        public string Id;
        [Tooltip("The plumage her sheet is drawn in, as the hen contract names it.")]
        public string Plumage;
        [Tooltip("Her 80 cells, row by row: index = heading * 10 + column (stand 0-1, peck 2-5, walk 6-9).")]
        public Sprite[] Cells = new Sprite[HenSchedule.CellsPerSheet];
    }

    /// <summary>
    /// <b>A small flock of hens in a run</b> (the island yards: hens first). One asset per flock under
    /// <c>Data/Regions/StPetersIslandYard/</c>, id <c>henflock.snake_case</c> (rule 2). The run's prefab carries a
    /// <see cref="HenRun"/> that points here; everything the hens do is <see cref="HenSchedule"/> read with
    /// these numbers, so retuning their day is an edit to this asset (rule 6).
    ///
    /// <para><b>Units.</b> <see cref="Walkable"/> and <see cref="PopHole"/> are in the run's LOCAL units as the
    /// game draws them (x east, y up the screen), measured from the run's centre: the drawn wire is
    /// 3.2 m wide and its 2.4 m depth is 1.54 units on screen at the 40 degree camera.</para>
    ///
    /// <para><b>Sorting.</b> A hen draws between the run's back wire and its front wire, and in front of the
    /// henhouse, only while her feet stay at least one sorting step (0.25 units) inside each of their sort
    /// lines. <see cref="Walkable"/> is kept inside those lines; <c>HenFlockTests</c> checks it.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Hen Flock", fileName = "HenFlock")]
    public sealed class HenFlockDef : ScriptableObject
    {
        [Tooltip("Stable id, `henflock.snake_case`. Append-only: it seeds every hen's day.")]
        public string Id;
        [Tooltip("The region the flock lives in (`region.snake_case`).")]
        public string RegionId;
        public HenEntry[] Hens = new HenEntry[0];

        [Header("Her day in beats")]
        [Tooltip("Seconds of world time per beat: a walk to a new spot, then standing and pecking.")]
        [Min(0.5f)] public float BeatSeconds = 12f;
        [Tooltip("Seconds per idle step; each step is a peck or a stand.")]
        [Min(0.1f)] public float IdleStepSeconds = 1.6f;
        [Tooltip("Chance a beat moves to a new spot (the rest she stays and pecks).")]
        [Range(0f, 1f)] public float MoveChance = 0.55f;
        [Tooltip("Chance an idle step is a peck.")]
        [Range(0f, 1f)] public float PeckChance = 0.45f;
        [Tooltip("Every Nth beat always moves; bounds the search for her current spot.")]
        [Min(1)] public int AnchorEveryBeats = 6;

        [Header("Her clips (the hen contract's timings)")]
        [Min(0.01f)] public float WalkUnitsPerSecond = 0.42f;
        [Min(0.01f)] public float StandFrameSeconds = 0.48f;
        [Min(0.01f)] public float PeckFrameSeconds = 0.11f;
        [Min(0.01f)] public float WalkFrameSeconds = 0.14f;

        [Header("The run (local units from the run's centre)")]
        [Tooltip("Where her feet may be. Convex, so a straight walk between two spots stays inside.")]
        public Rect Walkable = new Rect(-1.3f, -0.47f, 2.6f, 0.36f);
        [Tooltip("The foot of the henhouse ramp, where she goes in at dusk and comes out at dawn. Inside Walkable.")]
        public Vector2 PopHole = new Vector2(-0.64f, -0.3f);

        [Header("Roosting (game hours)")]
        [Tooltip("The hour the first hen goes in.")]
        [Range(0f, 24f)] public float RoostHour = 20.5f;
        [Tooltip("The hour the first hen comes out.")]
        [Range(0f, 24f)] public float WakeHour = 6f;
        [Tooltip("Each hen goes in and comes out up to this many hours after the first.")]
        [Min(0f)] public float StaggerHours = 0.4f;
        [Tooltip("Hours before her roost hour that she heads for the pop hole.")]
        [Min(0f)] public float RoostLeadHours = 0.5f;

        /// <summary>The struct <see cref="HenSchedule"/> reads.</summary>
        public HenTuning ToTuning() => new HenTuning(BeatSeconds, IdleStepSeconds, WalkUnitsPerSecond,
            StandFrameSeconds, PeckFrameSeconds, WalkFrameSeconds, MoveChance, PeckChance, AnchorEveryBeats,
            Walkable, PopHole, RoostHour, WakeHour, StaggerHours, RoostLeadHours);

        /// <summary>The longest walk across <see cref="Walkable"/>, in seconds.</summary>
        public float LongestWalkSeconds =>
            new Vector2(Walkable.width, Walkable.height).magnitude / Mathf.Max(0.01f, WalkUnitsPerSecond);

        /// <summary>Why the flock cannot run, or null when it can.</summary>
        public string Problem()
        {
            if (string.IsNullOrEmpty(Id) || !Id.StartsWith("henflock.", StringComparison.Ordinal)) return "id is not henflock.*";
            if (Hens == null || Hens.Length == 0) return "no hens";
            for (int i = 0; i < Hens.Length; i++)
            {
                HenEntry h = Hens[i];
                if (h == null || string.IsNullOrEmpty(h.Id)) return "hen " + i + " has no id";
                for (int j = 0; j < i; j++) if (Hens[j].Id == h.Id) return "hen " + h.Id + " twice";
                if (h.Cells == null || h.Cells.Length != HenSchedule.CellsPerSheet) return "hen " + h.Id + " does not have 80 cells";
                for (int c = 0; c < h.Cells.Length; c++) if (h.Cells[c] == null) return "hen " + h.Id + " cell " + c + " is empty";
            }
            if (Walkable.width <= 0f || Walkable.height <= 0f) return "the walkable rectangle is empty";
            if (!Walkable.Contains(PopHole)) return "the pop hole is outside the walkable rectangle";
            if (LongestWalkSeconds > BeatSeconds * 0.9f) return "the longest walk does not fit in a beat";
            if (IdleStepSeconds < HenSchedule.PeckFrames * PeckFrameSeconds) return "a peck does not fit in an idle step";
            return null;
        }
    }
}
