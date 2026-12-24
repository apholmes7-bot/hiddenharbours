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
    /// <b>The St Peters households, batch 1, in the scene</b> (<see cref="StPetersFamilies"/>). The scene cannot be
    /// rebuilt, so three named steps patch its text, each the smallest patch that does its part and each settled by
    /// its own output (a second plan is empty and a second apply byte-identical):
    /// <list type="bullet">
    /// <item><see cref="FamiliesRoutinesStep"/>: the households' stations appended to <see cref="RoutineStations"/>
    /// (indoor rows measured off the rooms as they stand in the scene, as <c>BuildStations</c> measures them), and their
    /// four junctions appended to <see cref="RoutineLanes"/>, the whole tree then written as
    /// <see cref="StPetersRoutines.BuildLaneTable"/> lays it (the village-life step's way).</item>
    /// <item><see cref="FamiliesVillagersStep"/>: one walking villager per person in <see cref="StPetersFamilies.Placed"/>
    /// under <see cref="StPetersInhabitants.RootName"/>, built as the tavern keeper is (sprite, iso body, Y sort, talk,
    /// routine, grass).</item>
    /// <item><see cref="FamiliesRegisterStep"/>: the region's interactor lists each of them once.</item>
    /// </list>
    /// Every other document is left exactly as it stands.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string FamiliesRoutinesStep = "FamiliesRoutines";
        public const string FamiliesVillagersStep = "FamiliesVillagers";
        public const string FamiliesRegisterStep = "FamiliesRegister";
        const string FamiliesNpcFolder = "Assets/_Project/Data/NPCs/";
        const string FamiliesRoutineFolder = "Assets/_Project/Data/Routines/";

        // ---- part 1: stations and lanes ----------------------------------------------------------------------------

        /// <summary>A building's ground room as the scene stands it, and the id of its <see cref="BuildingInterior"/>.</summary>
        public static InteriorFootprint SceneRoom(SceneYaml scene, string buildingName, out long interior)
        {
            var gos = scene.Docs.Where(d => !d.Stripped && d.ClassId == GameObjectClass && d.Field("m_Name") == buildingName)
                                .Where(g => scene.ComponentsOf(g).Any(c => c.IsScript(typeof(BuildingInterior).FullName)))
                                .ToList();
            if (gos.Count != 1) throw new Refusal($"{FamiliesRoutinesStep}: {gos.Count} '{buildingName}' buildings with a room in the scene; the step needs one.");
            Doc bi = scene.ComponentsOf(gos[0]).Single(c => c.IsScript(typeof(BuildingInterior).FullName));
            interior = bi.FileId;
            Vector2 at = InteriorFixturePlacement.WorldOf(scene, scene.TransformOf(gos[0]));
            return new InteriorFootprint(at, ParseFloat(bi.Field("_widthMetres")), ParseFloat(bi.Field("_lengthMetres")),
                ParseInt(bi.Field("_facing")), ParseInt(bi.Field("_facings")), ParseFloat(bi.Field("_groundDepthScale")),
                bi.Field("_doorOnPlusY") == "1" ? 1f : -1f, ParseFloat(bi.Field("_doorAcrossMetres")));
        }

        static string StationEntry(string id, Vector2 at, float heading, long interior, string lane, string why) =>
            string.Join("\n",
                "  - Id: " + Plain(id),
                "    Position: " + Vec2Yaml(at),
                "    StandHeadingDegrees: " + F(heading),
                $"    Interior: {{fileID: {Id(interior)}}}",
                "    LaneNodeName: " + Plain(lane),
                "    Why: " + Plain(why));

        /// <summary>The patch that appends (or re-writes) the households' stations and junctions.</summary>
        public static LayerPatch PlanFamiliesRoutines(SceneYaml scene)
        {
            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersRoutines.RootName);
            var patch = new LayerPatch(FamiliesRoutinesStep, StPetersRoutines.RootName, root.FileId);

            // --- the stations
            Doc stationGo = scene.ChildNamed(rootTr, RoutineStations.ObjectName);
            Doc stations = scene.ComponentsOf(stationGo).Single(d => d.IsScript(typeof(RoutineStations).FullName));
            string[] block = WallFieldBlock(stations.Text, "_stations").Split('\n');
            if (block[0] != "  _stations:") throw new Refusal("RoutineStations' _stations is not a list.");
            var order = new List<string>();
            var text = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 1; i < block.Length;)
            {
                if (!block[i].StartsWith("  - Id: ", StringComparison.Ordinal)) throw new Refusal($"an unexpected station line: '{block[i]}'.");
                int end = i + 1;
                while (end < block.Length && !block[end].StartsWith("  - Id: ", StringComparison.Ordinal)) end++;
                string id = block[i].Substring(8);
                if (text.ContainsKey(id)) throw new Refusal("a duplicated station: " + id);
                order.Add(id);
                text[id] = string.Join("\n", block, i, end - i);
                i = end;
            }

            // The measure is proved on the rows already there: the store's and the farmhouse's home rows, measured
            // the same way, must land where the builder put them.
            foreach (var (building, existing) in new[] { ("whiteFarmhouse", StPetersRoutines.StationHomeFarmhouse),
                                                         ("generalStore", StPetersRoutines.StationHomeStore) })
            {
                InteriorFootprint room = SceneRoom(scene, building, out _);
                Vector2 want = StPetersRoutines.InsideStandPoint(room, 0f);
                if (!text.TryGetValue(existing, out string row)) throw new Refusal($"{FamiliesRoutinesStep}: no {existing} row to measure against.");
                string posLine = row.Split('\n').Single(l => l.StartsWith("    Position: ", StringComparison.Ordinal));
                Vector2 was = (Vector2)ParseVec3(posLine.Substring(14).Replace("}", ", z: 0}"));
                if ((was - want).magnitude > 0.01f)
                    throw new Refusal($"{FamiliesRoutinesStep}: {existing} measures at {At(want)} but stands at {At(was)}; the room measure is not the builder's.");
            }

            foreach (StPetersFamilies.IndoorRow r in StPetersFamilies.IndoorRows())
            {
                InteriorFootprint room = SceneRoom(scene, r.Building, out long interior);
                Vector2 inside = StPetersRoutines.InsideStandPoint(room, r.Lateral);
                if (!text.ContainsKey(r.Id)) order.Add(r.Id);
                text[r.Id] = StationEntry(r.Id, inside, StPetersRoutines.HeadingTo(room.DoorWorld, inside), interior, r.Lane, r.Why);
            }
            foreach (StPetersFamilies.OutdoorRow r in StPetersFamilies.OutdoorRows())
            {
                if (!text.ContainsKey(r.Id)) order.Add(r.Id);
                text[r.Id] = StationEntry(r.Id, r.Position, r.Heading, 0, r.Lane, r.Why);
            }
            // Once the square is present its shared stops own the outdoor garden and porch
            // positions, and the freshly measured indoor stops keep the square's descriptions.
            if (scene.Docs.Any(d => !d.Stripped && d.ClassId == GameObjectClass && d.Field("m_Name") == SquareRoot))
                SquareStops(scene, StPetersRoutines.BuildLaneTable(), text, order);
            patch.Edit(stations, WithWallFieldBlock(stations.Text, "_stations", "  _stations:\n" + string.Join("\n", order.Select(id => text[id]))),
                       $"RoutineStations: the households' {StPetersFamilies.AllStationIds.Length} places");

            // --- the junctions: appended, then the whole tree as the lane table lays it
            StPetersRoutines.LaneTable table = StPetersRoutines.BuildLaneTable();
            Doc laneGo = scene.ChildNamed(rootTr, RoutineLanes.ObjectName);
            Doc lanes = scene.ComponentsOf(laneGo).Single(d => d.IsScript(typeof(RoutineLanes).FullName));
            List<string> names = WallFieldBlock(lanes.Text, "_nodeNames").Split('\n').Skip(1).Select(l => l.Substring(4)).ToList();
            if (names.Count > table.Count || !names.SequenceEqual(table.Names.Take(names.Count)))
                throw new Refusal($"{FamiliesRoutinesStep}: the scene's lane nodes ({string.Join(", ", names)}) are not a head of the table's ({string.Join(", ", table.Names)}).");
            if (table.Names.Skip(names.Count).Any(n => !StPetersFamilies.LaneNodeNames.Contains(n)))
                throw new Refusal($"{FamiliesRoutinesStep}: the scene lacks lane nodes that are not the households' ({string.Join(", ", table.Names.Skip(names.Count))}); run their own steps first.");
            string l = WithWallFieldBlock(lanes.Text, "_nodeNames", "  _nodeNames:\n" + string.Join("\n", table.Names.Select(n => "  - " + Plain(n))));
            l = DockVectorArray(l, "_nodePositions", table.Positions);
            l = DockVectorArray(l, "_via", table.Via);
            l = SetField(l, "_nodeParents", Hex(table.Parents));
            l = SetField(l, "_viaStart", Hex(table.ViaStart));
            l = SetField(l, "_viaCount", Hex(table.ViaCount));
            patch.Edit(lanes, l, "RoutineLanes: the households' four junctions");
            if (lanes.Text != l)
                foreach (StPetersFamilies.Node n in StPetersFamilies.Nodes())
                    patch.Note(n.Name, "a household's junction", $"at {At(n.Position)}, a child of {n.Parent}, {n.Bends.Length} bends");
            return patch.Seal(scene);
        }

        // ---- part 2: the villagers --------------------------------------------------------------------------------

        /// <summary>The place a villager is first stood on (a station's position, from the scene's own table).</summary>
        static Vector2 StationPosition(SceneYaml scene, string id)
        {
            Doc stationGo = scene.ChildNamed(scene.TransformOf(scene.RootNamed(StPetersRoutines.RootName)), RoutineStations.ObjectName);
            Doc stations = scene.ComponentsOf(stationGo).Single(d => d.IsScript(typeof(RoutineStations).FullName));
            string[] lines = stations.Text.Split('\n');
            int at = Array.IndexOf(lines, "  - Id: " + Plain(id));
            if (at < 0 || at + 1 >= lines.Length || !lines[at + 1].StartsWith("    Position: ", StringComparison.Ordinal))
                throw new Refusal($"{FamiliesVillagersStep}: no station {id} to stand a villager on; plan {FamiliesRoutinesStep} first.");
            return ParseVec3(lines[at + 1].Substring(14).Replace("}", ", z: 0}"));
        }

        /// <summary>Stand every household member in <see cref="StPetersFamilies.Placed"/> under the inhabitants' root.</summary>
        public static LayerPatch PlanFamiliesVillagers(SceneYaml scene, ITavernKeeperAssets assets)
        {
            Doc root = scene.RootNamed(StPetersInhabitants.RootName);
            Doc rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersInhabitants.RootName);
            var patch = new LayerPatch(FamiliesVillagersStep, StPetersInhabitants.RootName, root.FileId);
            List<long> children = rootTr.FieldRefs("m_Children");

            var existing = new Dictionary<string, Doc>(StringComparer.Ordinal);
            foreach (long c in children)
            {
                Doc tr = scene.Get(c);
                Doc go = tr == null ? null : scene.Get(ObjRef.Parse(tr.Field("m_GameObject")).FileId);
                if (go != null) existing[go.Field("m_Name")] = go;
            }
            var owned = new HashSet<long>();
            foreach (var (name, _) in StPetersFamilies.Placed)
                if (existing.TryGetValue(name, out Doc go)) owned.UnionWith(scene.SubtreeOf(go.FileId));
            // Nobody in the batch may already walk the island under another root.
            foreach (var (name, _) in StPetersFamilies.Placed)
            {
                string npcGuid = assets.Asset(FamiliesNpcFolder + name + ".asset").Guid;
                foreach (Doc talk in scene.Docs.Where(d => !d.Stripped && d.IsScript(typeof(Interactable).FullName)))
                    if (ObjRef.Parse(talk.Field("_npc")).Guid == npcGuid && !owned.Contains(talk.FileId))
                        throw new Refusal($"{FamiliesVillagersStep}: {name} already stands in the scene (&{talk.FileId}).");
            }

            var ids = new IdAllocator(scene, owned);
            Doc stationGo = scene.ChildNamed(scene.TransformOf(scene.RootNamed(StPetersRoutines.RootName)), RoutineStations.ObjectName);
            long stations = scene.ComponentsOf(stationGo).Single(d => d.IsScript(typeof(RoutineStations).FullName)).FileId;
            Doc laneGo = scene.ChildNamed(scene.TransformOf(scene.RootNamed(StPetersRoutines.RootName)), RoutineLanes.ObjectName);
            long lanes = scene.ComponentsOf(laneGo).Single(d => d.IsScript(typeof(RoutineLanes).FullName)).FileId;

            var wanted = new List<Wanted>();
            var newChildren = new List<long>(children);
            foreach (var (name, first) in StPetersFamilies.Placed)
            {
                string npcPath = FamiliesNpcFolder + name + ".asset";
                string key = StPetersInhabitants.RootName + "/" + name + "/";
                long kg = ids.Next(key + "GameObject"), kt = ids.Next(key + "Transform"), sr = ids.Next(key + "SpriteRenderer");
                long iso = ids.Next(key + "IsoCharacterSprite"), sort = ids.Next(key + "YSortSprite");
                long talk = ids.Next(key + "Interactable"), walk = ids.Next(key + "VillagerRoutine");
                long grass = ids.Next(key + "GrassFootstep");
                if (existing.TryGetValue(name, out Doc was) && was.FileId != kg)
                    throw new Refusal($"{FamiliesVillagersStep}: {name} has unexpected ids.");
                Vector2 at = StationPosition(scene, first);
                SpriteRef cell = assets.FirstSpriteOf(npcPath, out ObjRef visual);
                int order = YSortSprite.OrderFor(at.y, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                    SortingBands.DecorFloor, SortingBands.DecorCeiling);
                var none = new List<long>();
                // The villager-outfits step owns a CastFigureColours on a villager whose build paints a person colour over
                // its outfit (VillagerOutfitsRefresh): kept as it stands, listed after the components this step writes.
                var kept = was == null ? new List<long>() : scene.ComponentsOf(was)
                    .Where(c => c.IsScript(typeof(CastFigureColours).FullName)).Select(c => c.FileId).ToList();
                wanted.AddRange(kept.Select(k => new Wanted(scene.Get(k).Text, name, "CastFigureColours")));
                wanted.Add(Want(GameObjectYaml(kg, name, new[] { kt, sr, iso, sort, talk, walk, grass }.Concat(kept).ToArray()), name, "GameObject"));
                wanted.Add(Want(TransformYaml(kt, kg, at, none, rootTr.FileId), name, "Transform"));
                wanted.Add(Want(SpriteRendererYaml(sr, kg, new ObjRef(2100000, TavernKeeperMaterialGuid, 2), cell, order), name, "SpriteRenderer"));
                wanted.Add(Want(MonoBehaviourYaml(iso, kg, assets.ScriptFor(typeof(IsoCharacterSprite)), new[]
                {
                    "  _visual: " + visual.Yaml, "  _initialHeadingDegrees: " + F(TavernKeeperFirstHeading),
                    "  _speedSmoothingSeconds: 0.08", "  _headingMinSpeed: 0.05",
                }), name, "IsoCharacterSprite"));
                wanted.Add(Want(MonoBehaviourYaml(sort, kg, assets.ScriptFor(typeof(YSortSprite)), new[]
                {
                    "  _dynamic: 1", "  _baseOrder: " + F(SortingBands.DecorBase),
                    "  _orderPerUnit: " + F(SortingBands.OrdersPerMetre), "  _minOrder: " + Int(SortingBands.DecorFloor),
                    "  _maxOrder: " + Int(SortingBands.DecorCeiling), "  _pivotYOffset: 0",
                }), name, "YSortSprite"));
                wanted.Add(Want(MonoBehaviourYaml(talk, kg, assets.ScriptFor(typeof(Interactable)), new[]
                {
                    "  _npc: " + assets.Asset(npcPath).Yaml, "  _bubbleAnchor: {fileID: 0}", "  _kind: 0",
                    "  _speaker: ", "  _conversationId: ", "  _completionFlag: ",
                }), name, "Interactable"));
                wanted.Add(Want(MonoBehaviourYaml(walk, kg, assets.ScriptFor(typeof(VillagerRoutine)), new[]
                {
                    "  _routine: " + assets.Asset(FamiliesRoutineFolder + name + "Routine.asset").Yaml,
                    $"  _stations: {{fileID: {Id(stations)}}}", $"  _lanes: {{fileID: {Id(lanes)}}}",
                    $"  _renderer: {{fileID: {Id(sr)}}}",
                }), name, "VillagerRoutine"));
                wanted.Add(Want(MonoBehaviourYaml(grass, kg, assets.ScriptFor(typeof(GrassFootstep)), new[]
                {
                    "  _source: {fileID: 0}", "  _priority: 0", "  _moveSpeedForFull: 1.2", "  _moveSmoothing: 0.12",
                    "  _trailLifetime: 1.2", "  _pointSpacing: 0.25", "  _resetOnDisable: 1",
                }), name, "GrassFootstep"));
                if (!newChildren.Contains(kt)) newChildren.Add(kt);
            }

            var desired = new HashSet<long>(wanted.Select(w => w.FileId));
            foreach (Doc doc in scene.Docs.Where(d => owned.Contains(d.FileId) && !desired.Contains(d.FileId)).ToList())
                patch.Delete(doc, NameOfExisting(scene, doc));
            foreach (Wanted want in wanted)
            {
                Doc doc = scene.Get(want.FileId);
                if (doc == null) patch.Add(want.Text, want.Name);
                else patch.Edit(doc, want.Text, want.Name);
            }
            if (newChildren.Count != children.Count)
                patch.Edit(rootTr, SetRefList(rootTr.Text, "m_Children", newChildren),
                           StPetersInhabitants.RootName + "/Transform (the households join the islanders)");
            return patch.Seal(scene);
        }

        /// <summary>The region's interactor talks to every household member: each appended once, after those already there.</summary>
        public static LayerPatch RegisterFamilies(SceneYaml scene)
        {
            Doc go = scene.RootNamed(KeepersInteractorName);
            Doc interactor = scene.ComponentsOf(go).Single(d => d.IsScript(typeof(WorldInteractor).FullName));
            var patch = new LayerPatch(FamiliesRegisterStep, KeepersInteractorName, go.FileId);
            Doc rootTr = scene.TransformOf(scene.RootNamed(StPetersInhabitants.RootName));
            List<long> listed = interactor.FieldRefs("_interactables");
            var add = new List<long>();
            foreach (var (name, _) in StPetersFamilies.Placed)
            {
                Doc person = scene.ChildNamed(rootTr, name);
                long talk = scene.ComponentsOf(person).Single(d => d.IsScript(typeof(Interactable).FullName)).FileId;
                if (!listed.Contains(talk)) add.Add(talk);
            }
            if (add.Count == 0) return patch.Seal(scene);
            var lines = interactor.Text.Split('\n').ToList();
            int head = lines.FindIndex(x => x == "  _interactables:" || x == "  _interactables: []");
            if (head < 0 || lines.Count(x => x.StartsWith("  _interactables:", StringComparison.Ordinal)) != 1)
                throw new Refusal(FamiliesRegisterStep + ": the interactor's list is not one plain block.");
            lines[head] = "  _interactables:";
            int end = head + 1;
            while (end < lines.Count && lines[end].StartsWith("  - ", StringComparison.Ordinal)) end++;
            lines.InsertRange(end, add.Select(id => "  - {fileID: " + Id(id) + "}"));
            patch.Edit(interactor, string.Join("\n", lines), KeepersInteractorName + "/talks to the households");
            return patch.Seal(scene);
        }

        // ---- the runner ---------------------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Households Patch (dry run)")]
        static void WriteFamiliesMenu() { try { RunFamilies(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Households Patch to StPeters.unity")]
        static void ApplyFamiliesMenu()
        {
            if (!EditorUtility.DisplayDialog("Households", "Apply the households patch (stations, lanes and nine villagers) to the closed scene file?", "Apply", "Cancel")) return;
            try { RunFamilies(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>; <c>-tsResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunFamiliesBatch() => FamiliesBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyFamiliesBatch() => FamiliesBatch(true);

        static void FamiliesBatch(bool apply)
        {
            bool ok;
            string report;
            try { report = RunFamilies(apply); ok = true; }
            catch (Exception e) { report = $"[{FamiliesRoutinesStep}] FAILED: {e}"; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-tsResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>The three steps in order, each planned on the one before's result. Apply writes the scene only after
        /// proving a second plan of every step (and of Basil's junction step) is empty and byte-identical.</summary>
        public static string RunFamilies(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");
            var assets = new EditorTavernKeeperAssets();
            string text = File.ReadAllText(ScenePath);
            var sb = new StringBuilder();
            sb.Append($"{(apply ? "APPLY" : "DRY RUN")} {ScenePath} {text.Length} chars, sha256 {Sha(text)}\n");
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            string after = text;
            var steps = new Func<string, LayerPatch>[]
            {
                s => PlanFamiliesRoutines(SceneYaml.Parse(s)),
                s => PlanFamiliesVillagers(SceneYaml.Parse(s), assets),
                s => RegisterFamilies(SceneYaml.Parse(s)),
            };
            foreach (var plan in steps)
            {
                LayerPatch patch = plan(after);
                File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
                after = patch.ApplyTo(after);
                sb.Append($"{patch.Step}: {(patch.IsEmpty ? "no change" : patch.Ops.Count + " operations")}\n")
                  .Append(string.Concat(patch.Ops.Select(o => "  " + o.Kind + " " + o.Name + "\n")));
            }
            foreach (var plan in steps.Append(s => PlanBasilHouseRoutines(s)))
            {
                LayerPatch again = plan(after);
                if (!again.IsEmpty) throw new Refusal($"{again.Step}: a second plan still has {again.Ops.Count} operations.");
                if (again.ApplyTo(after) != after) throw new Refusal($"{again.Step}: a second apply is not byte-identical.");
            }
            sb.Append($"planned scene sha256 {Sha(after)}; a second plan of every step on it is empty and byte-identical\n");
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{FamiliesRoutinesStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            sb.Append($"scene now sha256 {Sha(File.ReadAllText(ScenePath))}{(apply ? "" : " (dry run: unchanged)")}\n");
            Debug.Log("[StPetersLayerRefresh] households\n" + sb);
            return sb.ToString();
        }
    }
}
#endif
