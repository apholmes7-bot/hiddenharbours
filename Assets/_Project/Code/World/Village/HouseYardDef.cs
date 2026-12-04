using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>One house's yard, as data.</b> The fence or hedge line, the garden beds and planters, and the walk from
    /// the front step to the nearest lane, for one building that is placed as a prefab (its yard travels with it).
    /// Every point is in world metres from the building's ground point (the prefab's root), as drawn: x east, y
    /// north squashed by the ground's depth scale, the frame the region's roads and lots are measured in.
    ///
    /// <para>The village yards of St Peters (<see cref="YardDef"/>) belong to that village's plan and its lots;
    /// this is the same idea for a house that stands on its own, so it names its building rather than a lot.</para>
    ///
    /// <para>The fence is authored as open runs (a front line, an L along a lane), not a closed ring: a house on a
    /// bank or beside a working yard is fenced where a fence would stand, and nowhere else. The
    /// <see cref="Outline"/> is the ground the yard holds: the fence faces out of it and the dressing stands in it.
    /// Gates are leaves stood in the gaps the runs leave.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Village/HouseYardDef", fileName = "HouseYardDef")]
    public sealed class HouseYardDef : ScriptableObject
    {
        public const string IdPrefix = "yard.";

        [Tooltip("Stable id, yard.<snake_case>.")]
        public string Id = "yard.example";

        [Tooltip("The building's prefab name: the yard is dressed under that prefab.")]
        public string BuildingName = "";

        [TextArea] public string Why = "";

        [Tooltip("What the runs are built of.")]
        public YardFence Fence = YardFence.None;

        [Tooltip("The ground the yard holds, metres from the building's ground point. The fence faces out of it.")]
        public Vector2[] Outline = Array.Empty<Vector2>();

        public HouseYardRun[] FenceRuns = Array.Empty<HouseYardRun>();

        [Tooltip("A gate leaf stood in a gap between two runs, metres from the building's ground point.")]
        public Vector2[] Gates = Array.Empty<Vector2>();

        public HouseYardPiece[] Dressing = Array.Empty<HouseYardPiece>();

        [Tooltip("The prop-piece kit the walks are laid from, by id.")]
        public string WalkKitId = "proppiecekit.stp_light_pieces";

        [Tooltip("The kit's floor run piece the walks are laid with.")]
        public string WalkPiece = "plank";

        public HouseYardWalk[] Walks = Array.Empty<HouseYardWalk>();

        [Tooltip("Flat ground patches laid under the walks (worn gravel where a walk meets a lane).")]
        public HouseYardPatch[] Patches = Array.Empty<HouseYardPatch>();

        [Tooltip("Ground cleared of trees and shrubs beyond the runs, walks and beds (a tree over a roof), metres from the building's ground point.")]
        public Rect[] ClearPlanting = Array.Empty<Rect>();

        [Tooltip("What this yard should have and no art exists for yet (a mailbox, a parking pad), named so it is not forgotten.")]
        public string[] Needed = Array.Empty<string>();

        /// <summary>Whether a point (metres from the building's ground point) is inside the yard's ground.</summary>
        public bool Holds(Vector2 p) => Inside(Outline, p);

        /// <summary>
        /// What is wrong with this yard as authored, one line each; empty when it is sound. Pure: no asset is
        /// loaded, so the content tests ask it of every yard without a scene.
        /// </summary>
        public List<string> Problems()
        {
            var problems = new List<string>();
            string who = string.IsNullOrEmpty(Id) ? name : Id;
            if (string.IsNullOrEmpty(Id) || !Id.StartsWith(IdPrefix, StringComparison.Ordinal) || !SnakeTail(Id.Substring(IdPrefix.Length)))
                problems.Add($"{who}: the id is not yard.<snake_case>.");
            if (string.IsNullOrEmpty(BuildingName)) problems.Add($"{who}: names no building.");
            if (Outline == null || Outline.Length < 3) problems.Add($"{who}: the outline has under three points.");
            var ids = new HashSet<string>(StringComparer.Ordinal);

            foreach (HouseYardRun run in FenceRuns ?? Array.Empty<HouseYardRun>())
            {
                if (run == null) { problems.Add($"{who}: an empty fence run."); continue; }
                if (!ids.Add(run.Id ?? "")) problems.Add($"{who}: '{run.Id}' is used twice.");
                if (!PropId(run.Id)) problems.Add($"{who}: fence run id '{run.Id}' is not prop.<snake_case>.");
                if (run.Path == null || run.Path.Length < 2) problems.Add($"{who}: fence run '{run.Id}' has under two points.");
            }
            if (Fence == YardFence.None && FenceRuns != null && FenceRuns.Length > 0)
                problems.Add($"{who}: runs authored for a yard with no fence.");
            if (Fence != YardFence.None && (FenceRuns == null || FenceRuns.Length == 0))
                problems.Add($"{who}: a {Fence} fence with no runs.");

            foreach (HouseYardPiece piece in Dressing ?? Array.Empty<HouseYardPiece>())
            {
                if (piece == null) { problems.Add($"{who}: an empty dressing row."); continue; }
                if (!ids.Add(piece.Id ?? "")) problems.Add($"{who}: '{piece.Id}' is used twice.");
                if (!PropId(piece.Id)) problems.Add($"{who}: dressing id '{piece.Id}' is not prop.<snake_case>.");
                if (string.IsNullOrEmpty(piece.Kind)) problems.Add($"{who}: '{piece.Id}' names no yard-kit piece.");
                if (Outline != null && Outline.Length >= 3 && !Holds(piece.At))
                    problems.Add($"{who}: '{piece.Id}' stands outside the yard.");
            }

            foreach (HouseYardWalk walk in Walks ?? Array.Empty<HouseYardWalk>())
            {
                if (walk == null) { problems.Add($"{who}: an empty walk."); continue; }
                if (!ids.Add(walk.Id ?? "")) problems.Add($"{who}: '{walk.Id}' is used twice.");
                if (!PropId(walk.Id)) problems.Add($"{who}: walk id '{walk.Id}' is not prop.<snake_case>.");
                if (walk.Path == null || walk.Path.Length < 2) problems.Add($"{who}: walk '{walk.Id}' has under two points.");
                if (!(walk.StepEveryMetres >= 0f) || float.IsInfinity(walk.StepEveryMetres))
                    problems.Add($"{who}: walk '{walk.Id}' has a step spacing that is not a positive length or 0.");
            }

            foreach (HouseYardPatch patch in Patches ?? Array.Empty<HouseYardPatch>())
            {
                if (patch == null) { problems.Add($"{who}: an empty patch row."); continue; }
                if (!ids.Add(patch.Id ?? "")) problems.Add($"{who}: '{patch.Id}' is used twice.");
                if (!PropId(patch.Id)) problems.Add($"{who}: patch id '{patch.Id}' is not prop.<snake_case>.");
                if (string.IsNullOrEmpty(patch.Sheet) || string.IsNullOrEmpty(patch.Picture))
                    problems.Add($"{who}: patch '{patch.Id}' names no sheet and picture.");
            }
            if ((Walks?.Length ?? 0) > 0 && (string.IsNullOrEmpty(WalkKitId) || string.IsNullOrEmpty(WalkPiece)))
                problems.Add($"{who}: walks with no kit piece to lay them with.");
            return problems;
        }

        static bool PropId(string id) =>
            !string.IsNullOrEmpty(id) && id.StartsWith("prop.", StringComparison.Ordinal) && SnakeTail(id.Substring(5));

        static bool SnakeTail(string s)
        {
            if (string.IsNullOrEmpty(s) || s[0] == '_' || s[s.Length - 1] == '_') return false;
            foreach (char c in s)
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_') return false;
            return true;
        }

        /// <summary>Even-odd point in polygon.</summary>
        public static bool Inside(IReadOnlyList<Vector2> polygon, Vector2 p)
        {
            if (polygon == null || polygon.Count < 3) return false;
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }
    }

    /// <summary>One open run of a house yard's fence or hedge.</summary>
    [Serializable]
    public sealed class HouseYardRun
    {
        public string Id = "";
        public Vector2[] Path = Array.Empty<Vector2>();
        [TextArea] public string Why = "";
    }

    /// <summary>One yard-kit piece in a house yard: a bed, a planter, a bench.</summary>
    [Serializable]
    public sealed class HouseYardPiece
    {
        public string Id = "";
        [Tooltip("The yard kit's piece key (borderBed, vegRows, barrelPlanter...).")]
        public string Kind = "";
        [Tooltip("The compass bearing its face points, degrees clockwise from north.")]
        public float FacesDegrees = 180f;
        public Vector2 At;
        [TextArea] public string Why = "";
    }

    /// <summary>One walk in a house yard: a floor run from a step to a lane, laid with the yard's walk piece.</summary>
    [Serializable]
    public sealed class HouseYardWalk
    {
        public string Id = "";
        public Vector2[] Path = Array.Empty<Vector2>();
        [Tooltip("0 lays the walk end to end, with end pieces and bends. Above 0, single pieces stepped this far apart " +
                 "(ground metres, rounded to fit) with the grass between them: stepping planks.")]
        [Min(0f)] public float StepEveryMetres;
        [TextArea] public string Why = "";
    }

    /// <summary>One flat ground patch in a house yard (worn gravel where a walk meets a lane), a picture from an
    /// existing ground sheet laid under the walks.</summary>
    [Serializable]
    public sealed class HouseYardPatch
    {
        public string Id = "";
        [Tooltip("The sheet's asset path.")]
        public string Sheet = "";
        [Tooltip("The picture's name on that sheet.")]
        public string Picture = "";
        public Vector2 At;
        [TextArea] public string Why = "";
    }
}
