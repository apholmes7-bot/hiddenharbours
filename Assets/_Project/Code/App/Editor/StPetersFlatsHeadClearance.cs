#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Junior's workplace is trodden bare.</b> At the head of the flats the dune grass and the wrack stood
    /// knee-high all round Junior and his barrel. Plants are drawn by their root's y, so every clump rooted just in
    /// front of him painted over his legs and the barrel's staves. This keeps one worn patch clear round the two of
    /// them. It is a disc round Junior and a disc round the barrel, reaching
    /// <see cref="SouthReachMetres"/> further on the camera side, where a plant's blades would rise over them, and
    /// joined by a strip between, so it reads as one patch a man walks across all day.
    ///
    /// <para><b>The edge is not a cut circle.</b> Each ground cell's distance to the patch is moved by up to
    /// <see cref="EdgeJitterMetres"/>, fixed per cell by a hash of the cell. Some plants stay a little inside the
    /// line and some gaps reach a little outside it, and the grass round the edge is left standing.</para>
    ///
    /// <para><b>How.</b> This is the same clearing the island's other worked places use
    /// (<see cref="StPetersBuildingClearance"/>, <see cref="StPetersTrolleyStageClearance"/>,
    /// <see cref="StPetersPickingBedClearance"/>). The plant field's ground grid is closed (<c>255</c>) under the
    /// patch, so no recipe seeds there, and any plant set down by hand inside it is taken off the field's authored
    /// list. The terrain plan's own keep-clear (<c>BuiltRoots</c>, 3 m round each listed scene root) acts only when
    /// the plan's maps are derived, and those maps are frozen and hash-pinned. A re-derivation would rewrite every
    /// painted map of the island, so this patch is the post-derivation clearing instead. The painted sand under the
    /// patch is not touched. Idempotent: a second run closes nothing and removes nothing.</para>
    /// </summary>
    public static class StPetersFlatsHeadClearance
    {
        /// <summary>The patch's radius round Junior's spot and round his barrel, metres.</summary>
        public const float RadiusMetres = 2.25f;

        /// <summary>How much further the patch reaches on the south (camera) side, where a knee-high plant rooted
        /// in front would draw over a standing man, metres.</summary>
        public const float SouthReachMetres = 0.5f;

        /// <summary>Half the width of the worn strip joining the two discs, metres.</summary>
        public const float JoinHalfWidthMetres = 1.6f;

        /// <summary>How far each cell's edge test is moved, either way, so the edge is ragged, metres.</summary>
        public const float EdgeJitterMetres = 0.5f;

        /// <summary>The hash's salt, so this patch's ragged edge is its own.</summary>
        const uint EdgeSalt = 0x6a756e72u;

        /// <summary>The two centres: Junior's spot and the barrel.</summary>
        public static Vector2 Junior => StPetersRoutines.JuniorSpot;
        public static Vector2 Barrel => StPetersBuilder.WetBucketPos;

        static float Disc(Vector2 p, Vector2 centre)
        {
            Vector2 d = p - centre;
            float r = RadiusMetres + (d.y < 0f && d.sqrMagnitude > 0f ? SouthReachMetres * (-d.y / d.magnitude) : 0f);
            return d.magnitude - r;
        }

        static float Strip(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t) - JoinHalfWidthMetres;
        }

        /// <summary>The smooth patch's signed distance at a point: negative inside, metres.</summary>
        public static float Distance(Vector2 p) =>
            Mathf.Min(Mathf.Min(Disc(p, Junior), Disc(p, Barrel)), Strip(p, Junior, Barrel));

        /// <summary>The cell's fixed edge shift in [-<see cref="EdgeJitterMetres"/>, +<see cref="EdgeJitterMetres"/>].</summary>
        public static float Jitter(int x, int y)
        {
            uint h = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u ^ EdgeSalt;
            h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
            return ((h & 0xffffu) / 65535f * 2f - 1f) * EdgeJitterMetres;
        }

        /// <summary>True when the ground cell at (x, y), centred at <paramref name="centre"/>, is in the worn patch.</summary>
        public static bool Closes(int x, int y, Vector2 centre) => Distance(centre) + Jitter(x, y) < 0f;

        /// <summary>True when a hand-set plant at this point is in the patch: the same ragged line, its shift fixed by
        /// the plant's own place (to the centimetre) instead of a grid cell.</summary>
        public static bool Holds(Vector2 at) =>
            Distance(at) + Jitter(Mathf.RoundToInt(at.x * 100f), Mathf.RoundToInt(at.y * 100f)) < 0f;

        /// <summary>The box that holds the patch and its ragged edge.</summary>
        public static Rect Bounds()
        {
            float pad = RadiusMetres + SouthReachMetres + EdgeJitterMetres;
            return Rect.MinMaxRect(Mathf.Min(Junior.x, Barrel.x) - pad, Mathf.Min(Junior.y, Barrel.y) - pad,
                                   Mathf.Max(Junior.x, Barrel.x) + pad, Mathf.Max(Junior.y, Barrel.y) + pad);
        }

        /// <summary>What a run would change, worked out on the committed assets without writing them.</summary>
        public sealed class Plan
        {
            public readonly List<int> CellsToClose = new List<int>();
            public readonly List<string> AuthoredToRemove = new List<string>();
            public int CellsInPatch;
            public int CellsOpenAtTheEdge;
            public int AuthoredKeptAtTheEdge;

            public string Describe() =>
                $"worn patch round Junior {Junior} and the barrel {Barrel}: {CellsInPatch} ground cell(s) in it, " +
                $"{CellsToClose.Count} still to close, {AuthoredToRemove.Count} hand-set plant(s) still to remove" +
                (AuthoredToRemove.Count > 0 ? " (" + string.Join(", ", AuthoredToRemove) + ")" : "") +
                $"; at the ragged edge {CellsOpenAtTheEdge} open ground cell(s) and {AuthoredKeptAtTheEdge} hand-set plant(s) left standing";
        }

        public static Plan Work(PlantFieldDefinition definition, PlantFieldGroundData ground)
        {
            if (definition == null || ground == null) throw new InvalidOperationException("The St Peters plant field does not load.");
            var plan = new Plan();
            byte[] map = ground.Decode();
            float cell = ground.CellSize;
            Rect box = Bounds();
            int x0 = Mathf.Max(0, Mathf.FloorToInt((box.xMin - ground.Origin.x) / cell));
            int x1 = Mathf.Min(ground.Width - 1, Mathf.FloorToInt((box.xMax - ground.Origin.x) / cell));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((box.yMin - ground.Origin.y) / cell));
            int y1 = Mathf.Min(ground.Height - 1, Mathf.FloorToInt((box.yMax - ground.Origin.y) / cell));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var centre = new Vector2(ground.Origin.x + (x + 0.5f) * cell, ground.Origin.y + (y + 0.5f) * cell);
                int at = y * ground.Width + x;
                if (Closes(x, y, centre))
                {
                    plan.CellsInPatch++;
                    if (map[at] != 255) plan.CellsToClose.Add(at);
                }
                else if (Distance(centre) < EdgeJitterMetres && map[at] != 255) plan.CellsOpenAtTheEdge++;
            }
            foreach (var row in definition.Authored)
            {
                if (row == null) continue;
                if (Holds(row.At)) plan.AuthoredToRemove.Add(row.Id);
                else if (Distance(row.At) < EdgeJitterMetres) plan.AuthoredKeptAtTheEdge++;
            }
            return plan;
        }

        [MenuItem("Hidden Harbours/World/St Peters/Wear Junior's Workplace Bare (dry run)")]
        static void DryRunMenu() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters/Wear Junior's Workplace Bare")]
        static void ApplyMenu() => Run(true);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersFlatsHeadClearance.DryRunBatch</c>;
        /// <c>-flatsHeadResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunBatch() => Batch(false);

        /// <summary>Batch apply.</summary>
        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            string report; bool ok;
            try { report = Run(apply); ok = true; }
            catch (Exception e) { report = "[flats-head-clearance] FAILED: " + e; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-flatsHeadResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>The run: plan, then (on apply) close the cells and remove the hand-set plants, then plan again and
        /// require nothing left to do.</summary>
        public static string Run(bool apply)
        {
            var definition = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath);
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            var log = new StringBuilder();
            Plan plan = Work(definition, ground);
            log.AppendLine((apply ? "APPLY " : "DRY RUN ") + plan.Describe());
            if (apply)
            {
                if (plan.CellsToClose.Count > 0)
                {
                    byte[] map = ground.Decode();
                    foreach (int at in plan.CellsToClose) map[at] = 255;
                    ground.Payload = StPetersBuildingClearance.Encode(map);
                    EditorUtility.SetDirty(ground);
                    AssetDatabase.SaveAssetIfDirty(ground);
                }
                if (plan.AuthoredToRemove.Count > 0)
                {
                    var gone = new HashSet<string>(plan.AuthoredToRemove);
                    definition.Authored = definition.Authored.Where(r => r == null || !gone.Contains(r.Id)).ToArray();
                    EditorUtility.SetDirty(definition);
                    AssetDatabase.SaveAssetIfDirty(definition);
                }
                Plan again = Work(definition, ground);
                if (again.CellsToClose.Count > 0 || again.AuthoredToRemove.Count > 0)
                    throw new InvalidOperationException("A second run still has work: " + again.Describe());
                log.AppendLine("second run: " + again.Describe());
            }
            Debug.Log("[StPetersFlatsHeadClearance]\n" + log);
            return log.ToString();
        }
    }
}
#endif
