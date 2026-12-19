#if UNITY_EDITOR
using System;
using System.Linq;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// A bounded, repeatable dredge of the painted bed south of the wharf: the island lobster boat's lane past a boat
    /// lying at the wharf extension, her turning water off her ladder berth and her mooring
    /// (<see cref="StPetersBuilder.LanePocketRectangle"/>). The same game patch-ask pattern as
    /// <see cref="StPetersNorthPocket"/>, with one difference: the cut is taken from the PAINTED bed itself, so the
    /// shoulders meet the measured ground they run into, and it only ever lowers it.
    /// </summary>
    public static class StPetersLanePocket
    {
        public const string AskId = "ground.stp_lane_pocket";
        public const string AskPath = StPetersTerrainPlan.GroundFolder + "/GroundAsk_StpLanePocket.asset";
        public const string PatchPath = StPetersTerrainPlan.GroundFolder + "/GroundPatch_StpLanePocket.png";

        public static ushort[] PatchCodes(ushort[] original, int width, int height,
            Vector2 centre, Vector2 size, float minElevation, float maxElevation, TidalTerrain terrain)
        {
            if (original.Length != width * height || maxElevation <= minElevation)
                throw new ArgumentException("Lane-pocket height dimensions or elevation range are invalid.");
            var result = (ushort[])original.Clone();
            Rect bounds = StPetersBuilder.LanePocketRectangle;
            for (int row = 0; row < height; row++)
            for (int x = 0; x < width; x++)
            {
                Vector2 at = StPetersNorthPocket.TexelCentre(x, row, width, height, centre, size);
                if (!bounds.Contains(at)) continue;
                int i = row * width + x;
                float before = minElevation + (maxElevation - minElevation) * original[i] / (float)ushort.MaxValue;
                float after = terrain.LanePocketElevation(at, before);
                if (after >= before) continue;
                ushort target = (ushort)Mathf.RoundToInt(Mathf.Clamp01(
                    (after - minElevation) / (maxElevation - minElevation)) * ushort.MaxValue);
                // Cut from the ground WITHOUT this ask (see ImportWithoutPocket), then only lower: a second apply
                // reproduces the same codes, never a deeper cut.
                result[i] = Math.Min(original[i], target);
            }
            return result;
        }

        /// <summary>The source ground with this ask omitted; committed maps are outputs.</summary>
        public static GroundFileImport.Result ImportWithoutPocket()
        {
            var plan = UnityEngine.Object.Instantiate(StPetersTerrainPlan.LoadPlan());
            var ground = UnityEngine.Object.Instantiate(plan.Ground);
            try
            {
                ground.Asks = ground.Asks.Where(a => a != null && a.Id != AskId).ToArray();
                plan.Ground = ground;
                return StPetersTerrainPlan.Import(plan);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ground);
                UnityEngine.Object.DestroyImmediate(plan);
            }
        }

        /// <summary>Write the ask's samples from the ground without it. Returns the number of samples changed.</summary>
        public static int Apply()
        {
            var ask = AssetDatabase.LoadAssetAtPath<GroundAskDef>(AskPath);
            if (ask == null || ask.Id != AskId || ask.Source != GroundAskSource.Game || ask.Kind != GroundAskKind.Patch)
                throw new InvalidOperationException("The lane pocket requires its own game patch ask.");
            if (ask.Retired) return 0;
            Rect bounds = StPetersBuilder.LanePocketRectangle;
            if (ask.BoxMin.x > bounds.xMin || ask.BoxMin.y > bounds.yMin || ask.BoxMax.x < bounds.xMax || ask.BoxMax.y < bounds.yMax)
                throw new InvalidOperationException("The lane-pocket ask's box does not cover the pocket " + bounds + ".");
            var map = StPetersTerrainPlan.LoadSeabed();
            // The import decodes a patch's samples over the ask's own PatchRange; this ask carries the map's range,
            // so its samples ARE the map's codes and the dredge round-trips without a clamp or a rescale.
            if (ask.PatchRange.x != map.MinElevation || ask.PatchRange.y != map.MaxElevation)
                throw new InvalidOperationException("The lane-pocket ask's PatchRange " + ask.PatchRange +
                    " is not the seabed map's range (" + map.MinElevation + ", " + map.MaxElevation + ").");
            var source = ImportWithoutPocket();
            int width = source.Grid.W, height = source.Grid.H;
            var go = new GameObject("LanePocketProfile");
            try
            {
                var terrain = go.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(terrain);
                ushort[] original = TerrainPlanPng.FlipRows(source.Codes, width, height);
                ushort[] updated = PatchCodes(original, width, height, map.WorldCenter,
                    map.WorldSize, map.MinElevation, map.MaxElevation, terrain);
                var samples = new ushort[ask.Width * ask.Height];
                for (int y = 0; y < ask.Height; y++)
                for (int x = 0; x < ask.Width; x++)
                {
                    var at = ask.BoxMin + new Vector2(x * ask.Step, y * ask.Step);
                    int col = Mathf.RoundToInt((at.x - (float)source.Grid.X0) / (float)source.Grid.Mpp - .5f);
                    int row = Mathf.RoundToInt(((float)source.Grid.Y1 - at.y) / (float)source.Grid.Mpp - .5f);
                    if ((uint)col >= width || (uint)row >= height ||
                        Vector2.Distance(StPetersNorthPocket.TexelCentre(col, row, width, height, map.WorldCenter, map.WorldSize), at) > 1e-5f)
                        throw new InvalidOperationException("A lane-pocket patch sample is not a source cell centre.");
                    samples[y * ask.Width + x] = updated[row * width + col];
                }
                ushort[] previous = ask.Patch != null ? GroundFileIntake.PatchOf(ask) : null;
                int changed = 0;
                for (int i = 0; i < samples.Length; i++) if (previous == null || samples[i] != previous[i]) changed++;
                string hash = GroundFileImport.Sha256BigEndian(samples);
                if (changed == 0 && hash == ask.PatchSha256) return 0;
                var pixels = new Color[samples.Length];
                for (int i = 0; i < samples.Length; i++)
                {
                    float value = samples[i] / (float)ushort.MaxValue;
                    pixels[i] = new Color(value, value, value, 1f);
                }
                ask.Patch = PaintedHeightPng.WriteAndImport(PatchPath, pixels, ask.Width, ask.Height);
                ask.PatchSha256 = hash;
                EditorUtility.SetDirty(ask);
                AssetDatabase.SaveAssets();
                if (!GroundFileIntake.PatchOf(ask).SequenceEqual(samples))
                    throw new InvalidOperationException("The lane-pocket ask samples did not read back exactly.");
                return changed;
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
#endif
