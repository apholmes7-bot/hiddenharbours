#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The landing's two tyre fenders</b> (named step <see cref="LandingTyresStep"/>): the west and east tyres drawn
    /// for the landing (<c>SetPiece_landingTyreWest/East</c>) hung on the pier at the tidal rub band, each from a pile
    /// face on a short line, and cut at the live tide by its own height map, as the fender strings are
    /// (<see cref="LandingFenders"/>). The coiled line drawn with them is not this step's: its object is the key scene's
    /// <c>prop.stp_landing_rope</c> row, which the key-scene step dresses in its own picture (<see cref="LandingRecipeKeys"/>).
    ///
    /// <para>Where each tyre hangs is the table <see cref="LandingTyreRows"/>; how high is derived: the tyre's body centre
    /// sits on spring high water (the Def's baked <c>highWater</c> plus its <c>bodyCentre</c> drop below the hanger), the
    /// top of the band a hull lying alongside rubs, inside the fender run's band (spring low to high plus freeboard).
    /// Idempotent: a second plan on the result is empty. The dry run prints the plan and the ground under each tyre.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string LandingTyresStep = "landing-tyres";
        public const string LandingTyresHeightContract =
            "Assets/_Project/Art/Sprites/StPeters/LandingFittings/stpLandingFittings.height-contract.json";

        /// <summary>Which pier face a tyre hangs on: the south (mooring) face the camera sees, or the head's east end.</summary>
        public enum LandingFace { South, East }

        /// <summary>One tyre: its picture (a SetPieceDef key), the face it hangs on, where along that face, and the kit
        /// dir its picture faces (outward from the face).</summary>
        public readonly struct LandingTyreRow
        {
            public readonly string Key; public readonly LandingFace Face; public readonly float AlongFace; public readonly int Dir;
            public LandingTyreRow(string key, LandingFace face, float alongFace, int dir) { Key = key; Face = face; AlongFace = alongFace; Dir = dir; }
        }

        /// <summary>The table. <c>AlongFace</c> is world x on the south face, and on the east face the fraction of the
        /// deck's depth from its south lip (0) to its north lip (1).</summary>
        public static readonly LandingTyreRow[] LandingTyreRows =
        {
            // The south (mooring) face's piles stand in bays of 3.05 m: FenderRun_StPetersSouth hangs its strings on
            // those at x 201.3, 204.35, 207.4 and 213.5 (210.45 is left for the ladder at 211). The two tyres take the
            // two piles west of the run, where nothing hangs: 201.3 - 3.05 = 198.25 (column 498 of stpLandingDeck.png,
            // 198 + (498 - 491) / 32 = 198.22) and 198.25 - 3.05 = 195.2 (column 401: 195.19). Both face south (kit
            // dir 4), the face the camera sees.
            // (The head's east end was tried first: there the camera sees a tyre edge-on, in front of the corner
            // string at 213.5, and the 2026-12-12 plates showed it could not be seen at all.)
            new LandingTyreRow("landingTyreWest", LandingFace.South, 195.2f, 4),
            new LandingTyreRow("landingTyreEast", LandingFace.South, 198.25f, 4),
        };

        [Serializable] sealed class TyreGameplay { public float highWater; public float[] bodyCentre; public float outsideDiameter; }
        [Serializable] sealed class TyreHeightMap { public string key, path; public float minimumLocalZ, maximumLocalZ; }
        [Serializable] sealed class TyreHeightContract { public TyreHeightMap[] maps; }

        /// <summary>One tyre as the step hangs it.</summary>
        public sealed class LandingTyrePlacement
        {
            public string Key, Id; public LandingFace Face; public int Dir, Frame;
            /// <summary>The hanger: its screen point, and its height above datum.</summary>
            public Vector2 Hanger; public float HangerElevation;
            /// <summary>The world point of the ground directly under the hanger (for the terrain).</summary>
            public Vector2 GroundPoint;
            /// <summary>Lowest point of the tyre body, metres above datum.</summary>
            public float BodyBottom;
            public SetPieceDef Def;
        }

        public static SetPieceDef LandingTyreDef(string key) =>
            AssetDatabase.LoadAssetAtPath<SetPieceDef>("Assets/_Project/Data/SetPieces/SetPiece_" + key + ".asset");

        /// <summary>Where each row of the table hangs, read from the Defs and the measured deck. Reads; writes nothing.</summary>
        public static List<LandingTyrePlacement> PlanLandingTyres()
        {
            Rect floor = StPetersLandingLayout.Floor;
            float deck = StPetersLandingLayout.DatumElevation;
            var list = new List<LandingTyrePlacement>();
            foreach (LandingTyreRow row in LandingTyreRows)
            {
                SetPieceDef def = LandingTyreDef(row.Key) ?? throw new Refusal($"{LandingTyresStep}: no SetPieceDef '{row.Key}'.");
                var g = JsonUtility.FromJson<TyreGameplay>(def.GameplayJson);
                if (g.bodyCentre == null || g.bodyCentre.Length != 3)
                    throw new Refusal($"{LandingTyresStep}: '{def.Id}' names no body centre.");
                // The body's centre on spring high water: the hanger stands its drop above that.
                float hanger = g.highWater - g.bodyCentre[2];
                float lipY; float x;
                if (row.Face == LandingFace.South) { lipY = floor.yMin; x = row.AlongFace; }
                else { lipY = floor.yMin + row.AlongFace * floor.height; x = floor.xMax; }
                if (x < floor.xMin || x > floor.xMax) throw new Refusal($"{LandingTyresStep}: '{def.Id}' hangs off the pier at x {F(x)}.");
                list.Add(new LandingTyrePlacement
                {
                    Key = row.Key, Id = def.Id, Face = row.Face, Dir = row.Dir, Frame = SetPieceDef.FrameForRigDir(row.Dir), Def = def,
                    Hanger = new Vector2(x, TidalFaceWaterline.WaterlineWorldY(lipY, deck, hanger)),
                    HangerElevation = hanger,
                    GroundPoint = new Vector2(x, lipY - deck * IsoGround.HeightScale),
                    BodyBottom = g.highWater - g.outsideDiameter / 2f,   // the body's centre on high water, less its radius
                });
            }
            return list;
        }

        static TyreHeightMap LandingTyreHeight(string key)
        {
            var c = JsonUtility.FromJson<TyreHeightContract>(File.ReadAllText(LandingTyresHeightContract));
            return c.maps.SingleOrDefault(m => m.key == key) ?? throw new Refusal($"{LandingTyresStep}: no height map for '{key}'.");
        }

        /// <summary>The patch: each tyre an object under <c>StPetersWharf/Fittings</c>, named by its Def id, with its
        /// picture on the tidal-face material and its waterline cut; any older tyre of this step that the table no longer
        /// names goes. Sealed before it is returned.</summary>
        public static LayerPatch LandingTyres(SceneYaml scene)
        {
            Doc root = scene.RootNamed(StPetersWharf.RootName), rootTr = scene.TransformOf(root);
            Doc fittings = scene.ChildNamed(rootTr, "Fittings"), fittingsTr = scene.TransformOf(fittings);
            var patch = new LayerPatch(LandingTyresStep, StPetersWharf.RootName, root.FileId) { AddAfter = rootTr.FileId };
            ObjRef material = TidalFaceMaterialRef();
            int order = StPetersWharf.SortingOrderMax + 1;   // the fender strings' own order: over the deck, under a hull
            var children = fittingsTr.FieldRefs("m_Children").ToList();
            var wanted = new HashSet<long>();
            foreach (LandingTyrePlacement t in PlanLandingTyres())
            {
                string key = "landing-tyre/" + t.Id;
                long go = DockId(key), tr = DockId(key + "/transform"), sr = DockId(key + "/sprite"), face = DockId(key + "/waterline");
                wanted.Add(go);
                SpriteRef sprite = FenderSprite(t.Def.SpriteFor(t.Frame));
                TyreHeightMap map = LandingTyreHeight(t.Key);
                var height = AssetDatabase.LoadAssetAtPath<Texture2D>(map.path) ?? throw new Refusal($"{LandingTyresStep}: '{map.path}' is not imported.");
                string label = $"Fittings/{t.Id}";
                DockPut(scene, patch, GameObjectYaml(go, t.Id, new[] { tr, sr, face }), label);
                DockPut(scene, patch, TransformYaml(tr, go, t.Hanger, Array.Empty<long>(), fittingsTr.FileId), label + ": Transform");
                DockPut(scene, patch, SpriteRendererYaml(sr, go, material, sprite, order), label + ": SpriteRenderer");
                DockPut(scene, patch, MonoBehaviourYaml(face, go, DockScript("TidalFaceWaterline"), new[]
                {
                    "  _lipWorldY: " + F(t.Hanger.y), "  _lipElevation: " + F(t.HangerElevation),
                    "  _ridesTheTide: 1", "  _configured: 1",
                    "  _heightTexture: " + TextureRef(height).Yaml,
                    "  _heightDecode: " + Vec3Yaml(map.minimumLocalZ, map.maximumLocalZ - map.minimumLocalZ, -t.HangerElevation),
                }), label + ": TidalFaceWaterline");
                if (!children.Contains(tr)) children.Add(tr);
            }
            foreach (long child in fittingsTr.FieldRefs("m_Children"))
            {
                Doc go = scene.Require(scene.Require(child, "fitting transform").FieldRef("m_GameObject"), "fitting object");
                string name = go.Field("m_Name") ?? "";
                if (!name.StartsWith("prop.stp_landing_tyre_", StringComparison.Ordinal) || wanted.Contains(go.FileId)) continue;
                foreach (Doc c in scene.ComponentsOf(go)) patch.Delete(c, "retired " + name + ": " + c.ClassId);
                patch.Delete(go, "retired " + name);
                children.Remove(child);
            }
            patch.Edit(fittingsTr, SetRefList(fittingsTr.Text, "m_Children", children), "Fittings: landing tyres");
            return patch.Seal(scene);
        }

        /// <summary>The dry run's lines: where each tyre hangs, and the ground under it against the tide.</summary>
        public static string DescribeLandingTyres(ITidalTerrain terrain)
        {
            var sb = new StringBuilder();
            foreach (LandingTyrePlacement t in PlanLandingTyres())
            {
                sb.Append($"  {t.Id} ({t.Key}) on the {t.Face} face, dir {t.Dir} (frame {t.Frame}): hanger at ({F(t.Hanger.x)}, {F(t.Hanger.y)}), " +
                          $"{F(t.HangerElevation)} m; body bottom {F(t.BodyBottom)} m");
                if (terrain != null) sb.Append($"; ground under it {F(terrain.ElevationAt(t.GroundPoint))} m at ({F(t.GroundPoint.x)}, {F(t.GroundPoint.y)})");
                sb.Append('\n');
            }
            return sb.ToString();
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Landing Fittings Patch (dry run)")]
        static void WriteLandingFittingsMenu() { try { RunLandingFittings(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Landing Fittings Patch to StPeters.unity")]
        static void ApplyLandingFittingsMenu()
        {
            if (!EditorUtility.DisplayDialog("Landing fittings", "Apply the landing's coiled line and tyre fenders to the closed scene file?", "Apply", "Cancel")) return;
            try { RunLandingFittings(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints both patches, writes no scene.
        /// <c>-landingFittingsResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunLandingFittingsBatch() => LandingFittingsBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyLandingFittingsBatch() => LandingFittingsBatch(true);

        static void LandingFittingsBatch(bool apply)
        {
            bool ok;
            string report;
            try { report = RunLandingFittings(apply); ok = true; }
            catch (Exception e) { report = $"[{LandingTyresStep}] FAILED: {e}"; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-landingFittingsResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>The landing's fittings in one run: the key-scene step (which dresses the coiled line in its own
        /// picture) and then the tyres. Apply writes the scene only where a patch changes it, and proves a second plan of
        /// each is empty.</summary>
        public static string RunLandingFittings(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");
            var sb = new StringBuilder();
            long before = new FileInfo(ScenePath).Length;
            sb.Append($"{(apply ? "APPLY" : "DRY RUN")} {ScenePath} {before} bytes\n");

            LayerPatch keys = RunKeyScenes(apply);
            sb.Append($"{KeyScenesStep}: {(keys.IsEmpty ? "no change" : keys.Ops.Count + " operations")}\n")
              .Append(string.Join("\n", keys.Ops.Select(o => "  " + o.Kind + " " + o.Name))).Append('\n');

            GameObject temp = new GameObject("LandingTyresProfile");
            try
            {
                var terrain = temp.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(terrain);
                string text = File.ReadAllText(ScenePath);
                LayerPatch tyres = LandingTyres(SceneYaml.Parse(text));
                Directory.CreateDirectory(PatchFolder);
                var utf8 = new UTF8Encoding(false);
                File.WriteAllText(Path.Combine(PatchFolder, tyres.Step + ".patch.yaml"), tyres.ToYaml(), utf8);
                string after = tyres.ApplyTo(text);
                if (!LandingTyres(SceneYaml.Parse(after)).IsEmpty) throw new Refusal($"{LandingTyresStep}: a second plan still changes documents.");
                sb.Append($"{LandingTyresStep}: {(tyres.IsEmpty ? "no change" : tyres.Ops.Count + " operations")}\n")
                  .Append(string.Join("\n", tyres.Ops.Select(o => "  " + o.Kind + " " + o.Name))).Append('\n')
                  .Append(DescribeLandingTyres(terrain));
                if (apply && after != text) File.WriteAllText(ScenePath, after, utf8);
            }
            finally { UnityEngine.Object.DestroyImmediate(temp); }
            sb.Append($"scene {before} -> {new FileInfo(ScenePath).Length} bytes{(apply ? "" : " (dry run: unchanged)")}\n");
            Debug.Log("[StPetersLayerRefresh] landing fittings\n" + sb);
            return sb.ToString();
        }
    }
}
#endif
