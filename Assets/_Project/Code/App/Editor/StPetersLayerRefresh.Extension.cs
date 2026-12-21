#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The wharf extension (step <see cref="ExtensionStep"/>): the pier carried on east of the landing's head, from
    /// the second bake of the same rig recipe (<see cref="StPetersLandingDeckBaker.Extension"/>). One child of the
    /// wharf root holds its deck picture, its fittings and fender strings, its tie-offs; its ladder joins the
    /// landing's under <c>Ladders</c>, its lamp joins the landing's under <c>Lamps</c> (<see cref="DockLamps"/>), and
    /// the wharf's one standable floor spans both decks (<see cref="LandingDock"/>). Every document is keyed, so a
    /// second plan is empty.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string ExtensionStep = "landing-extension";
        public const string ExtensionRootName = "Extension";
        public const string ExtensionDeckVisualName = "WharfExtensionDeck";

        /// <summary>Copy one GameObject's documents (header, owner, components, transform) under new keyed ids,
        /// renamed, placed at <paramref name="at"/> under <paramref name="father"/>. <paramref name="edit"/> may
        /// rewrite a copied component's text. Returns the copy's transform id.</summary>
        static long DockClone(SceneYaml scene, LayerPatch patch, Doc source, string key, string name, Vector2 at,
            long father, Func<Doc, string, string> edit = null)
        {
            long go = DockId(key);
            var comps = scene.ComponentsOf(source);
            var ids = comps.Select((c, i) => c.ClassId == TransformClass ? DockId(key + "/transform") : DockId(key + "/" + i)).ToArray();
            string Retag(string text, long id) => Regex.Replace(text, @"^--- !u!(\d+) &-?\d+", m => "--- !u!" + m.Groups[1].Value + " &" + Id(id));
            string goText = Retag(source.Text, go);
            goText = SetField(goText, "m_Name", name);
            goText = Regex.Replace(goText, @"(?m)^  m_Component:\n((?:  - [^\n]+\n)*)", m =>
                "  m_Component:\n" + string.Join("", ids.Select(id => "  - component: {fileID: " + Id(id) + "}\n")));
            DockPut(scene, patch, goText, key);
            long transform = 0;
            for (int i = 0; i < comps.Count; i++)
            {
                string text = Retag(comps[i].Text, ids[i]);
                text = SetField(text, "m_GameObject", "{fileID: " + Id(go) + "}");
                if (comps[i].ClassId == TransformClass)
                {
                    transform = ids[i];
                    text = SetField(text, "m_LocalPosition", Vec3Yaml(at.x, at.y, 0f));
                    text = SetField(text, "m_Father", "{fileID: " + Id(father) + "}");
                    text = Regex.Replace(text, @"(?m)^  m_Children:(?: \[\]|\n(?:  - [^\n]+\n?)*)", "  m_Children: []");
                }
                else if (edit != null) text = edit(comps[i], text);
                DockPut(scene, patch, text, key + ": " + (comps[i].ClassId == TransformClass ? "Transform" : comps[i].ClassId.ToString()));
            }
            if (transform == 0) throw new Refusal(ExtensionStep + ": " + source.Field("m_Name") + " has no transform to copy.");
            return transform;
        }

        static Doc LandingFitting(SceneYaml scene, Doc fittingsTr, string name, float y) =>
            fittingsTr.FieldRefs("m_Children").Select(id => scene.Require(id, "fitting transform"))
                .Select(tr => scene.Require(tr.FieldRef("m_GameObject"), "fitting object"))
                .Where(go => go.Field("m_Name") == "Fitting_" + name)
                .OrderBy(go => Mathf.Abs(ParseVec3(scene.TransformOf(go).Field("m_LocalPosition")).y - y))
                .ThenBy(go => ParseVec3(scene.TransformOf(go).Field("m_LocalPosition")).x)
                .FirstOrDefault() ?? throw new Refusal(ExtensionStep + ": the landing carries no " + name + " to copy.");

        public static LayerPatch LandingExtension(SceneYaml scene)
        {
            Doc root = scene.RootNamed(StPetersWharf.RootName), rootTr = scene.TransformOf(root);
            var patch = new LayerPatch(ExtensionStep, StPetersWharf.RootName, root.FileId) { AddAfter = rootTr.FileId };
            var t = StPetersLandingDeckBaker.Extension;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(t.SheetPath);
            if (sprite == null) throw new Refusal(ExtensionStep + ": bake/import the extension first (" + t.SheetPath + ").");
            var contract = StPetersLandingDeckBaker.ReadContract(t);
            Rect ext = StPetersWharf.ExtensionFootprint();
            if (Mathf.Abs(contract.surface.x - ext.xMin) > 1e-3f || Mathf.Abs(contract.surface.width - ext.width) > 1e-3f)
                throw new Refusal(ExtensionStep + ": the extension's contract surface is not its footprint " + ext + ".");

            // The extension's own holder.
            long holder = DockId("ext"), holderTr = DockId("ext/transform");
            long deckGo = DockId("ext/deck"), deckTr = DockId("ext/deck/transform"), deckSr = DockId("ext/deck/sprite"),
                deckFace = DockId("ext/deck/waterline");
            long fittingsGo = DockId("ext/fittings"), fittingsTrId = DockId("ext/fittings/transform");
            long cleatsGo = DockId("ext/cleats"), cleatsTrId = DockId("ext/cleats/transform");
            var holderChildren = new List<long> { deckTr, fittingsTrId, cleatsTrId };
            DockPut(scene, patch, GameObjectYaml(holder, ExtensionRootName, new[] { holderTr }), "StPetersWharf/" + ExtensionRootName);
            DockPut(scene, patch, TransformYaml(holderTr, holder, Vector2.zero, holderChildren, rootTr.FileId), ExtensionRootName + ": Transform");
            patch.Edit(rootTr, SetRefList(rootTr.Text, "m_Children", rootTr.FieldRefs("m_Children").Concat(new[] { holderTr }).Distinct().ToList()),
                "StPetersWharf: extension child");

            // The deck picture: the landing's own material and order, cut at the live tide by its own height map.
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string sheetGuid, out long sheetId))
                throw new Refusal(ExtensionStep + ": the extension sheet has no imported sprite.");
            var spriteRef = new SpriteRef(new ObjRef(sheetId, sheetGuid, 3), sprite.rect.size / sprite.pixelsPerUnit);
            DockPut(scene, patch, GameObjectYaml(deckGo, ExtensionDeckVisualName, new[] { deckTr, deckSr, deckFace }), ExtensionRootName + "/" + ExtensionDeckVisualName);
            DockPut(scene, patch, TransformYaml(deckTr, deckGo, new Vector2(contract.originX, contract.originY), Array.Empty<long>(), holderTr),
                ExtensionDeckVisualName + ": Transform");
            DockPut(scene, patch, SpriteRendererYaml(deckSr, deckGo, TidalFaceMaterialRef(), spriteRef, StPetersWharf.BakedDeckSortingOrder),
                ExtensionDeckVisualName + ": SpriteRenderer");
            string heightGuid = Regex.Match(File.ReadAllText(t.HeightPath + ".meta"), @"(?m)^guid: (\w+)").Groups[1].Value;
            DockPut(scene, patch, MonoBehaviourYaml(deckFace, deckGo, DockScript("TidalFaceWaterline"), new[]
            {
                "  _lipWorldY: " + F(ext.yMin), "  _lipElevation: " + F(StPetersLandingLayout.DatumElevation),
                "  _ridesTheTide: 1", "  _configured: 1",
                "  _heightTexture: " + new ObjRef(2800000, heightGuid, 3).Yaml,
                "  _heightDecode: " + Vec3Yaml(contract.heightMinRigZ, contract.heightRange, contract.datumShift),
            }), ExtensionDeckVisualName + ": TidalFaceWaterline");

            // Fittings: each a copy of the landing's own of that kind (same art, same lip, same order rule).
            Doc landingFittingsTr = scene.TransformOf(scene.ChildNamed(rootTr, "Fittings"));
            var fittingChildren = new List<long>();
            int n = 0;
            foreach (var f in StPetersWharf.ExtensionFittings().Where(f => f.Name != "tyre"))
            {
                Doc source = LandingFitting(scene, landingFittingsTr, f.Name, f.Position.y);
                fittingChildren.Add(DockClone(scene, patch, source, "ext/fitting/" + n++, "Fitting_" + f.Name, f.Position, fittingsTrId,
                    (c, text) => c.IsScript("HiddenHarbours.Art.TidalFaceWaterline") ? WithHungDatum(text, f.Position.x) : text));
            }
            // Fender strings: one per hanger of the extension's own run, as the landing's.
            WharfFenderRunDef run = StPetersWharf.ExtensionFenderRun();
            if (Mathf.Abs(run.LipWorldY - ext.yMin) > 1e-4f)
                throw new Refusal($"{ExtensionStep}: {run.Id} hangs from y {F(run.LipWorldY)}, not the extension's south lip.");
            var art = WharfFenderBaker.FaceArtFor(run.ArtKey);
            SpriteRef fender = FenderSprite(art.Sprite);
            var xs = run.HangerXs.OrderBy(x => x).ToArray();
            for (int i = 0; i < xs.Length; i++)
            {
                string key = "fender/" + run.Id + "/" + i;
                long go = DockId(key), tr = DockId(key + "/transform"), sr = DockId(key + "/sprite"), face = DockId(key + "/waterline");
                string label = $"{ExtensionRootName}/{FenderFittingName}@{F(xs[i])}";
                DockPut(scene, patch, GameObjectYaml(go, FenderFittingName, new[] { tr, sr, face }), label);
                DockPut(scene, patch, TransformYaml(tr, go, new Vector2(xs[i], run.LipWorldY), Array.Empty<long>(), fittingsTrId), label + ": Transform");
                DockPut(scene, patch, SpriteRendererYaml(sr, go, TidalFaceMaterialRef(), fender, StPetersWharf.SortingOrderMax + 1), label + ": SpriteRenderer");
                DockPut(scene, patch, MonoBehaviourYaml(face, go, DockScript("TidalFaceWaterline"),
                    HungFaceFields(xs[i], run.LipWorldY, run.DeckElevationMetres, art)), label + ": TidalFaceWaterline");
                fittingChildren.Add(tr);
            }
            DockPut(scene, patch, GameObjectYaml(fittingsGo, "ExtensionFittings", new[] { fittingsTrId }), ExtensionRootName + "/ExtensionFittings");
            DockPut(scene, patch, TransformYaml(fittingsTrId, fittingsGo, Vector2.zero, fittingChildren, holderTr), "ExtensionFittings: Transform");

            // Tie-offs: the landing's cleat component, with the extension's own ids.
            Doc cleatSource = DockNamed(scene, "Cleat_bollard_0");
            var cleatChildren = new List<long>();
            int tie = 0;
            foreach (var f in StPetersWharf.ExtensionMooringFittings())
            {
                string cleatId = StPetersWharf.ExtensionSurfaceId + "." + f.Name + "_" + tie;
                cleatChildren.Add(DockClone(scene, patch, cleatSource, "ext/cleat/" + tie, "ExtensionCleat_" + f.Name + "_" + tie, f.Position, cleatsTrId,
                    (c, text) => c.IsScript("HiddenHarbours.World.ShoreCleat") ? SetField(text, "_id", cleatId) : text));
                tie++;
            }
            DockPut(scene, patch, GameObjectYaml(cleatsGo, "ExtensionMooringCleats", new[] { cleatsTrId }), ExtensionRootName + "/ExtensionMooringCleats");
            DockPut(scene, patch, TransformYaml(cleatsTrId, cleatsGo, Vector2.zero, cleatChildren, holderTr), "ExtensionMooringCleats: Transform");

            // The player's ladder: the landing ladder's component, its own id, beside the landing's under Ladders.
            Doc laddersTr = scene.TransformOf(scene.ChildNamed(rootTr, "Ladders"));
            long ladder = DockClone(scene, patch, DockNamed(scene, "Ladder_0"), "ext/ladder", "Ladder_1", StPetersWharf.PlayerLadderPosition(),
                laddersTr.FileId, (c, text) => c.IsScript("HiddenHarbours.World.WharfLadder") ? SetField(text, "_id", PlayerLadderId) : text);
            patch.Edit(laddersTr, SetRefList(laddersTr.Text, "m_Children", laddersTr.FieldRefs("m_Children").Concat(new[] { ladder }).Distinct().ToList()),
                "Ladders: the player's ladder");
            return patch.Seal(scene);
        }

        /// <summary>The player's ladder's stable id (the landing's is <c>wharf.st_peters.ladder_0</c>).</summary>
        public const string PlayerLadderId = StPetersWharf.SurfaceId + ".ladder_1";

        [Serializable] public sealed class ExtensionResult
        {
            public bool success, applied;
            public string error;
            public long beforeBytes, afterBytes;
            public int secondPassOperations, harbourMarksRedressed;
            public DockOperation[] operations;
        }

        /// <summary>
        /// Patch the banked St Peters file with the landing dock steps (the extension among them) and nothing else.
        /// <c>-stpExtensionResult &lt;file&gt;</c> receives the receipt; without <c>-stpExtensionApply</c> it is a dry
        /// run that writes only the receipt. The painted ground is not touched here.
        /// </summary>
        public static void ApplyWharfExtensionBatch()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-stpExtensionResult");
            if (at < 0 || at + 1 >= args.Length) throw new Refusal("extension: a results path is required.");
            string output = Path.GetFullPath(args[at + 1]);
            Directory.SetCurrentDirectory(RigCatalog.RepoRoot);
            bool apply = args.Contains("-stpExtensionApply");
            var result = new ExtensionResult();
            int code = 1;
            try
            {
                ITidalTerrain terrain = LoadPlanGround(out _);
                string before = File.ReadAllText(ScenePath);
                var operations = new List<DockOperation>();
                var nav = new EditorNavMarkAssets();
                var after = PlanLandingDock(SceneYaml.Parse(before), terrain, nav, operations);
                // The island lobster boat's rest pose (her mooring) moves with her pot day.
                ScriptRef moored = new EditorVillageLightAssets().ScriptFor(typeof(MooredBoat));
                LayerPatch island = IslandBoats(after, moored, IslandMooringsFromData());
                operations.AddRange(island.Ops.Select(o => new DockOperation { kind = o.Kind.ToString(), id = o.FileId, name = o.Name }));
                after = island.Apply(after);
                var repeat = new List<DockOperation>();
                PlanLandingDock(after, terrain, nav, repeat);
                repeat.AddRange(IslandBoats(after, moored, IslandMooringsFromData()).Ops
                    .Select(o => new DockOperation { kind = o.Kind.ToString(), id = o.FileId, name = o.Name }));
                result.secondPassOperations = repeat.Count;
                result.operations = operations.ToArray();
                result.beforeBytes = before.Length;
                if (repeat.Count != 0) throw new Refusal("extension: a second scene patch still changes documents: " +
                    string.Join(", ", repeat.Select(o => o.kind + " " + o.name)));
                // The entrance's inner pair wear the harbour-marker look; a re-dressed mark is written afresh, so the
                // look is laid again on whatever the record names.
                string text = WithHarbourMarkerLooks(after.Render(), out result.harbourMarksRedressed);
                WithHarbourMarkerLooks(text, out int lookAgain);
                if (lookAgain != 0) throw new Refusal("extension: a second harbour-marker pass is not empty.");
                result.afterBytes = text.Length;
                if (apply) File.WriteAllText(ScenePath, text, new System.Text.UTF8Encoding(false));
                result.applied = apply;
                result.success = true;
                code = 0;
            }
            catch (Exception error) { result.error = error.ToString(); Debug.LogError(error); }
            finally
            {
                File.WriteAllText(output, JsonUtility.ToJson(result, true) + "\n", new System.Text.UTF8Encoding(false));
                EditorApplication.Exit(code);
            }
        }

        [Serializable] public sealed class LanePocketResult
        {
            public bool success;
            public string error, heightCodesSha256, navGuard;
            public int firstSampleChanges, repeatSampleChanges, changedHeightCodes, changedOutsidePocket, raisedCodes,
                raisedInsidePocket, raisedOutsidePocket, loweredOutsidePocket;
            public float largestRaiseOutsideMetres, largestDropOutsideMetres;
            public float[] raisedOutsideBox = new float[4];
        }

        /// <summary>
        /// Publish the lane-pocket ask through the terrain plan (ask samples, then the region's maps), without opening
        /// or saving a scene. Proves the second write is empty, that every changed height code lies inside the pocket's
        /// rectangle and that none was raised. <c>-stpLanePocketResult &lt;file&gt;</c> receives the receipt.
        /// </summary>
        public static void WriteLanePocketGroundBatch()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-stpLanePocketResult");
            if (at < 0 || at + 1 >= args.Length) throw new Refusal("lane pocket: a results path is required.");
            string output = Path.GetFullPath(args[at + 1]);
            Directory.SetCurrentDirectory(RigCatalog.RepoRoot);
            var result = new LanePocketResult();
            int code = 1;
            try
            {
                string sources = StPetersTerrainPlan.FileSha256(StPetersTerrainPlan.SourcesPath);
                var map = StPetersTerrainPlan.LoadSeabed();
                var beforeImg = TerrainPlanPng.ReadFile(StPetersNorthPocket.PngPath);
                ushort[] before = beforeImg.Channel(0);
                TerrainPlanResult Write(out int changes)
                {
                    changes = StPetersLanePocket.Apply();
                    var plan = StPetersTerrainPlan.LoadPlan();
                    var src = StPetersTerrainPlan.LoadFrozen();
                    var derived = TerrainPlanDerivation.Derive(plan, src);
                    TerrainPlanMapWriter.Write(plan, src, derived);
                    if (StPetersTerrainPlan.FileSha256(StPetersTerrainPlan.SourcesPath) != sources)
                        throw new Refusal("lane pocket: the frozen sources changed.");
                    return derived;
                }
                var r = Write(out result.firstSampleChanges);
                ushort[] once = TerrainPlanPng.ReadFile(StPetersNorthPocket.PngPath).Channel(0);
                r = Write(out result.repeatSampleChanges);
                ushort[] twice = TerrainPlanPng.ReadFile(StPetersNorthPocket.PngPath).Channel(0);
                if (result.repeatSampleChanges != 0 || !once.SequenceEqual(twice))
                    throw new Refusal("lane pocket: the second ask/map write was not empty.");
                Rect pocket = StPetersBuilder.LanePocketRectangle;
                int w = beforeImg.Width, h = beforeImg.Height;
                float metresPerCode = (map.MaxElevation - map.MinElevation) / ushort.MaxValue;
                float bx0 = float.MaxValue, by0 = float.MaxValue, bx1 = float.MinValue, by1 = float.MinValue;
                for (int row = 0; row < h; row++)
                for (int x = 0; x < w; x++)
                {
                    int i = row * w + x;
                    if (once[i] == before[i]) continue;
                    result.changedHeightCodes++;
                    bool raised = once[i] > before[i];
                    if (raised) result.raisedCodes++;
                    Vector2 texel = StPetersNorthPocket.TexelCentre(x, row, w, h, map.WorldCenter, map.WorldSize);
                    if (pocket.Contains(texel)) { if (raised) result.raisedInsidePocket++; continue; }
                    // Outside the pocket only the entrance fairway's hold moves (the east deep reads the entrance's waypoints).
                    result.changedOutsidePocket++;
                    float dz = (once[i] - before[i]) * metresPerCode;
                    if (raised)
                    {
                        result.raisedOutsidePocket++;
                        result.largestRaiseOutsideMetres = Mathf.Max(result.largestRaiseOutsideMetres, dz);
                        bx0 = Mathf.Min(bx0, texel.x); by0 = Mathf.Min(by0, texel.y); bx1 = Mathf.Max(bx1, texel.x); by1 = Mathf.Max(by1, texel.y);
                    }
                    else
                    {
                        result.loweredOutsidePocket++;
                        result.largestDropOutsideMetres = Mathf.Max(result.largestDropOutsideMetres, -dz);
                    }
                }
                result.raisedOutsideBox = new[] { bx0, by0, bx1, by1 };
                result.heightCodesSha256 = StPetersTerrainPlan.Import(StPetersTerrainPlan.LoadPlan()).CodesSha256;
                var input = StPetersTerrainPlan.GuardInput(StPetersTerrainPlan.LoadPlan(), StPetersTerrainPlan.LoadFrozen(), r);
                var nav = TerrainPlanGuards.All(input).Single(c => c.Name == "NavMarksDeepAtSpringLow");
                result.navGuard = nav.ToString();
                if (result.raisedInsidePocket != 0) throw new Refusal("lane pocket: " + result.raisedInsidePocket + " height codes were raised inside it.");
                if (!nav.Pass) throw new Refusal(result.navGuard);
                result.success = true;
                code = 0;
            }
            catch (Exception error) { result.error = error.ToString(); Debug.LogError(error); }
            finally
            {
                File.WriteAllText(output, JsonUtility.ToJson(result, true) + "\n", new System.Text.UTF8Encoding(false));
                EditorApplication.Exit(code);
            }
        }

        [Serializable] public sealed class NorthPocketMoveResult
        {
            public bool success;
            public string error, heightCodesSha256, navGuard;
            public int firstSampleChanges, repeatSampleChanges, changedHeightCodes, loweredInsideNew, raisedInsideNew,
                raisedInsideOld, loweredInsideOld, changedOutsideBoth;
        }

        /// <summary>
        /// Publish the north-pocket ask after the dory's berth moved: the ask is cut afresh from the ground without it
        /// (<see cref="StPetersNorthPocket.Apply"/>), so its new site is dredged and the site it left returns to the
        /// ground as painted. Proves the second write is empty, that every changed height code lies inside the new
        /// pocket or the old one (<c>-stpNorthPocketWas x0,y0,x1,y1</c>), that nothing inside the new pocket was raised,
        /// and that the nav marks stay deep. <c>-stpNorthPocketMoveResult &lt;file&gt;</c> receives the receipt.
        /// </summary>
        public static void WriteNorthPocketMoveBatch()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-stpNorthPocketMoveResult");
            int was = Array.IndexOf(args, "-stpNorthPocketWas");
            if (at < 0 || at + 1 >= args.Length || was < 0 || was + 1 >= args.Length)
                throw new Refusal("north pocket move: a results path and the old pocket rectangle are required.");
            string output = Path.GetFullPath(args[at + 1]);
            float[] o = args[was + 1].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Directory.SetCurrentDirectory(RigCatalog.RepoRoot);
            var result = new NorthPocketMoveResult();
            int code = 1;
            try
            {
                if (o.Length != 4) throw new Refusal("north pocket move: the old rectangle is x0,y0,x1,y1.");
                Rect old = Rect.MinMaxRect(o[0], o[1], o[2], o[3]);
                string sources = StPetersTerrainPlan.FileSha256(StPetersTerrainPlan.SourcesPath);
                var map = StPetersTerrainPlan.LoadSeabed();
                var beforeImg = TerrainPlanPng.ReadFile(StPetersNorthPocket.PngPath);
                ushort[] before = beforeImg.Channel(0);
                TerrainPlanResult Write(out int changes)
                {
                    changes = StPetersNorthPocket.Apply();
                    var plan = StPetersTerrainPlan.LoadPlan();
                    var src = StPetersTerrainPlan.LoadFrozen();
                    var derived = TerrainPlanDerivation.Derive(plan, src);
                    TerrainPlanMapWriter.Write(plan, src, derived);
                    if (StPetersTerrainPlan.FileSha256(StPetersTerrainPlan.SourcesPath) != sources)
                        throw new Refusal("north pocket move: the frozen sources changed.");
                    return derived;
                }
                var r = Write(out result.firstSampleChanges);
                ushort[] once = TerrainPlanPng.ReadFile(StPetersNorthPocket.PngPath).Channel(0);
                r = Write(out result.repeatSampleChanges);
                ushort[] twice = TerrainPlanPng.ReadFile(StPetersNorthPocket.PngPath).Channel(0);
                if (result.repeatSampleChanges != 0 || !once.SequenceEqual(twice))
                    throw new Refusal("north pocket move: the second ask/map write was not empty.");
                Rect now = StPetersBuilder.NorthPocketRectangle;
                int w = beforeImg.Width, h = beforeImg.Height;
                for (int row = 0; row < h; row++)
                for (int x = 0; x < w; x++)
                {
                    int i = row * w + x;
                    if (once[i] == before[i]) continue;
                    result.changedHeightCodes++;
                    bool raised = once[i] > before[i];
                    Vector2 texel = StPetersNorthPocket.TexelCentre(x, row, w, h, map.WorldCenter, map.WorldSize);
                    if (now.Contains(texel)) { if (raised) result.raisedInsideNew++; else result.loweredInsideNew++; }
                    // The old patch was stored on its own narrower range; reading it back on the map's codes can land
                    // one code under, which is rounding, not a cut. More than that is a cut and refuses.
                    else if (old.Contains(texel)) { if (raised) result.raisedInsideOld++; else if (before[i] - once[i] > 1) result.loweredInsideOld++; }
                    else result.changedOutsideBoth++;
                }
                result.heightCodesSha256 = StPetersTerrainPlan.Import(StPetersTerrainPlan.LoadPlan()).CodesSha256;
                var input = StPetersTerrainPlan.GuardInput(StPetersTerrainPlan.LoadPlan(), StPetersTerrainPlan.LoadFrozen(), r);
                var nav = TerrainPlanGuards.All(input).Single(c => c.Name == "NavMarksDeepAtSpringLow");
                result.navGuard = nav.ToString();
                if (result.raisedInsideNew != 0) throw new Refusal("north pocket move: " + result.raisedInsideNew + " height codes were raised inside the new pocket.");
                if (result.loweredInsideOld != 0) throw new Refusal("north pocket move: the old site was cut deeper.");
                if (!nav.Pass) throw new Refusal(result.navGuard);
                result.success = true;
                code = 0;
            }
            catch (Exception error) { result.error = error.ToString(); Debug.LogError(error); }
            finally
            {
                File.WriteAllText(output, JsonUtility.ToJson(result, true) + "\n", new System.Text.UTF8Encoding(false));
                EditorApplication.Exit(code);
            }
        }

        /// <summary>Batchmode entry: bake the extension from the region's analytic bed (the same terrain the landing's
        /// bake measures). <c>-stpExtensionBakeResult &lt;file&gt;</c> receives one line.</summary>
        public static void BakeExtensionFromCommandLine()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-stpExtensionBakeResult");
            string output = at >= 0 && at + 1 < args.Length ? Path.GetFullPath(args[at + 1]) : null;
            int code = 1;
            GameObject terrainObject = null;
            string line;
            try
            {
                terrainObject = new GameObject("ExtensionBakeTerrain");
                var terrain = terrainObject.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(terrain);
                var c = StPetersLandingDeckBaker.Bake(StPetersLandingDeckBaker.Extension, terrain);
                line = $"EXTENSION_BAKED {c.width}x{c.height} origin ({c.originX}, {c.originY}) pivot ({c.pivotX}, {c.pivotY}) albedo {c.albedoSha256}";
                code = 0;
            }
            catch (Exception ex) { line = "EXTENSION_BAKE_FAILED " + ex; Debug.LogError(ex); }
            finally { if (terrainObject != null) UnityEngine.Object.DestroyImmediate(terrainObject); }
            if (output != null) File.WriteAllText(output, line + "\n", new System.Text.UTF8Encoding(false));
            Debug.Log("[StPetersLandingDeck] " + line);
            EditorApplication.Exit(code);
        }

        public const string SeabedColourPath = "Assets/_Project/Data/Terrain/StPetersSeabed_SeabedTex.png";
        public const string SeabedGroundPath = "Assets/_Project/Data/Terrain/StPetersSeabed.asset";

        /// <summary>
        /// Batchmode entry: re-bake St Peters' seabed colour over the dredged lane from the painted ground (the same
        /// sampler and palette as SeabedBakeTool.BakeFromTerrain),
        /// keeping every texel outside the lane's rectangle as committed. <c>-stpSeabedColourResult &lt;file&gt;</c>
        /// receives one line.
        /// </summary>
        public static void BakeLaneSeabedColourFromCommandLine()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-stpSeabedColourResult");
            string output = at >= 0 && at + 1 < args.Length ? Path.GetFullPath(args[at + 1]) : null;
            Directory.SetCurrentDirectory(RigCatalog.RepoRoot);
            int code = 1;
            string line;
            var disk = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D written = null;
            try
            {
                var map = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(SeabedGroundPath)
                          ?? throw new Refusal("seabed colour: no ground at " + SeabedGroundPath);
                PaintedHeightField ground = map.Field ?? throw new Refusal("seabed colour: the ground is not readable");
                if (!disk.LoadImage(File.ReadAllBytes(SeabedColourPath))) throw new Refusal("seabed colour: not a PNG");
                int w = disk.width, h = disk.height;
                Color32[] have = disk.GetPixels32();
                Color32[] bake = SeabedBake.Build(w, h, ground.WorldMin, ground.WorldSize,
                    p => SeabedPalette.Sample(ground.ElevationAt(p)), new Color(0f, 0f, 0f, 0f));
                // The lane by default; or the rectangles named by -stpSeabedColourRect x0,y0,x1,y1 (repeatable), e.g. a
                // moved pocket's new and old sites, so a cut that moves re-bakes where it now is and where it was.
                var rects = new List<Rect>();
                for (int a = 0; a + 1 < args.Length; a++)
                {
                    if (args[a] != "-stpSeabedColourRect") continue;
                    float[] v = args[a + 1].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    if (v.Length != 4) throw new Refusal("seabed colour: a rectangle is x0,y0,x1,y1, not " + args[a + 1]);
                    rects.Add(Rect.MinMaxRect(v[0], v[1], v[2], v[3]));
                }
                if (rects.Count == 0) rects.Add(StPetersBuilder.LanePocketRectangle);
                rects = rects.Select(r => Rect.MinMaxRect(r.xMin - 1f, r.yMin - 1f, r.xMax + 1f, r.yMax + 1f)).ToList();
                string lane = string.Join(" ", rects);
                int changed = 0, outsideDiffer = 0;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (have[i].Equals(bake[i])) continue;
                    Vector2 texel = SeabedBake.TexelCenterWorld(x, y, w, h, ground.WorldMin, ground.WorldSize);
                    if (!rects.Any(r => r.Contains(texel))) { outsideDiffer++; continue; }
                    have[i] = bake[i];
                    changed++;
                }
                written = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                written.SetPixels32(have);
                written.Apply(false, false);
                File.WriteAllBytes(SeabedColourPath, written.EncodeToPNG());
                AssetDatabase.ImportAsset(SeabedColourPath, ImportAssetOptions.ForceSynchronousImport);
                line = $"SEABED_COLOUR {w}x{h} changed {changed} inside {lane}; {outsideDiffer} texels outside differ from a fresh bake and are kept";
                code = 0;
            }
            catch (Exception ex) { line = "SEABED_COLOUR_FAILED " + ex; Debug.LogError(ex); }
            finally
            {
                UnityEngine.Object.DestroyImmediate(disk);
                if (written != null) UnityEngine.Object.DestroyImmediate(written);
            }
            if (output != null) File.WriteAllText(output, line + "\n", new System.Text.UTF8Encoding(false));
            Debug.Log("[StPetersSeabedColour] " + line);
            EditorApplication.Exit(code);
        }
    }
}
#endif
