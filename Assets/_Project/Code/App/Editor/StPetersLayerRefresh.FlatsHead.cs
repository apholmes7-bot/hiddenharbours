#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The head of the flats and the letter's mailbox</b> (named step <see cref="FlatsHeadStep"/>), the owner's
    /// 2026-12-15 ruling on the two greybox squares: the seawater spot becomes Junior's barrel beside his work spot,
    /// and Ned's letter waits in a mailbox near where you wake. Each part is planned against the committed scene text
    /// and sealed; the run applies them in order and proves a second plan of every part is empty, so applying twice
    /// gives a byte-identical scene. The dry run writes each part's patch to <see cref="PatchFolder"/> and changes
    /// nothing.
    ///
    /// <para>Parts, in order:</para>
    /// <list type="number">
    /// <item><b>flats-lanes</b>: the lane tree as <see cref="StPetersRoutines.BuildLaneTable"/> lays it (the village
    /// life step's own planner, <see cref="VillageLifeLanes"/>): the flats node at the bar head ON the road
    /// (<see cref="StPetersRoutines.BarHead"/>), so the creek visitors and the quad never walk down to the sand.</item>
    /// <item><b>flats-stations</b>: the flats head at the bar head, the lookout (<see cref="StPetersRoutines.FlatsLookout"/>),
    /// and Junior's digging spot (<see cref="StPetersRoutines.StationFlatsDig"/> at <see cref="StPetersRoutines.JuniorSpot"/>,
    /// added once, at the end of the table, if missing), and Raymond's digging spot beside it
    /// (<see cref="StPetersRoutines.StationFlatsDigBeside"/> at <see cref="StPetersRoutines.FlatsDigBeside"/>, 2026-12-20,
    /// appended the same way), each with heading and reason, all off the flats node.</item>
    /// <item><b>junior-stand</b>: Junior's own placed body, at his spot, with the sort its sorter gives there.</item>
    /// <item><b>barrel</b>: <c>WetBucketSpot</c> takes the bait barrel art, untinted at unit scale, at
    /// <see cref="StPetersBuilder.WetBucketPos"/>. Same object, same <see cref="WetBucketPoint"/> (id and reach are
    /// checked, never written).</item>
    /// <item><b>mailbox</b>: <c>NedsLetter</c> takes the mailbox art at <see cref="StPetersBuilder.NedsLetterPos"/>,
    /// gains a <see cref="StPetersBuilder.MailboxBubbleAnchorName"/> child, and its <see cref="Interactable"/> hangs
    /// the bubble there, and a <see cref="StPetersBuilder.MailboxLetterName"/> child: the letter in the box's door,
    /// drawn while <c>read_logbook</c> is unset (<see cref="ShownWhileFlagUnset"/>). Same object, same NpcDef; the
    /// world interactor already lists it (checked).</item>
    /// </list>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string FlatsHeadStep = "flats-head";

        const string WetBucketRootName = "WetBucketSpot";
        const string LetterRootName = "NedsLetter";
        const string WorldInteractorRootName = "WorldInteractor";
        const string JuniorAssetName = "JuniorPoirier";
        const string WetBucketId = "fixture.st_peters.wet_bucket";
        const string WetBucketReach = "4";
        const string NedLetterNpcPath = "Assets/_Project/Data/NPCs/NedLetter.asset";
        const string ShownWhileFlagUnsetScript = "Assets/_Project/Code/World/ShownWhileFlagUnset.cs";

        /// <summary>One named part of the step: its name and its planner (scene in, sealed patches out).</summary>
        static readonly (string Part, Func<SceneYaml, IEnumerable<LayerPatch>> Plan)[] FlatsHeadParts =
        {
            ("flats-lanes", s => new[] { VillageLifeLanes(s) }),
            ("flats-stations", s => new[] { FlatsHeadStations(s) }),
            ("junior-stand", s => new[] { VillageInhabitants(s, new Dictionary<string, Vector2> { [JuniorAssetName] = StPetersRoutines.JuniorSpot }) }),
            ("barrel", s => new[] { FlatsHeadBarrel(s) }),
            ("mailbox", s => new[] { FlatsHeadMailbox(s) }),
        };

        /// <summary>The flats head (the bar head on the road), the lookout, Junior's digging spot and Raymond's beside it:
        /// position, heading (west over the bar; Raymond east, toward Junior) and reason. The two digging spots' rows are
        /// appended to the table if they are not there yet.</summary>
        public static LayerPatch FlatsHeadStations(SceneYaml scene)
        {
            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            RequireIdentity(rootTr, StPetersRoutines.RootName);
            var patch = new LayerPatch(FlatsHeadStep, StPetersRoutines.RootName, root.FileId);
            Doc stationGo = scene.ChildNamed(rootTr, RoutineStations.ObjectName);
            Doc stationDoc = scene.ComponentsOf(stationGo).Single(d => d.IsScript(typeof(RoutineStations).FullName));
            var lines = stationDoc.Lines.ToList();
            // Junior's digging spot (2026-12-15) and Raymond's beside it (2026-12-20), each appended once, in that
            // order, after the table's last row (the table is the document's last block; ids are append-only).
            foreach (string added in new[] { StPetersRoutines.StationFlatsDig, StPetersRoutines.StationFlatsDigBeside })
            {
                if (lines.Contains("  - Id: " + added)) continue;
                int stationsAt = lines.IndexOf("  _stations:");
                if (stationsAt < 0) throw new Refusal($"{FlatsHeadStep}: the station table has no _stations block.");
                int endAt = stationsAt + 1;
                while (endAt < lines.Count && !lines[endAt].StartsWith("  _", StringComparison.Ordinal)) endAt++;
                lines.InsertRange(endAt, new[]
                {
                    "  - Id: " + added,
                    "    Position: {x: 0, y: 0}",
                    "    StandHeadingDegrees: 0",
                    "    Interior: {fileID: 0}",
                    "    LaneNodeName: " + StPetersRoutines.LaneFlatsHead,
                    "    Why: \"\"",
                });
            }
            foreach ((string id, Vector2 at, float heading, string why) in new[]
            {
                (StPetersRoutines.StationFlatsHead, StPetersRoutines.BarHead, 270f, StPetersRoutines.FlatsHeadWhy),
                (StPetersRoutines.StationFlatsLookout, StPetersRoutines.FlatsLookout, 270f, StPetersRoutines.FlatsLookoutWhy),
                (StPetersRoutines.StationFlatsDig, StPetersRoutines.JuniorSpot, 270f, StPetersRoutines.FlatsDigWhy),
                (StPetersRoutines.StationFlatsDigBeside, StPetersRoutines.FlatsDigBeside,
                 StPetersRoutines.FlatsDigBesideHeadingDegrees, StPetersRoutines.FlatsDigBesideWhy),
            })
            {
                if (why.IndexOf('"') >= 0 || why.IndexOf('\\') >= 0 || why.Any(c => c > 126))
                    throw new Refusal($"{FlatsHeadStep}: the reason for {id} needs escaping; the step writes plain quoted ASCII.");
                int[] hits = Enumerable.Range(0, lines.Count).Where(i => lines[i] == "  - Id: " + id).ToArray();
                if (hits.Length != 1) throw new Refusal($"{FlatsHeadStep}: the station {id} is missing or duplicated.");
                int start = hits[0], end = start + 1;
                while (end < lines.Count && !lines[end].StartsWith("  - ", StringComparison.Ordinal) &&
                       !lines[end].StartsWith("  _", StringComparison.Ordinal)) end++;
                int Field(string key)
                {
                    int[] f = Enumerable.Range(start + 1, end - start - 1)
                                        .Where(i => lines[i].StartsWith("    " + key + ":", StringComparison.Ordinal)).ToArray();
                    if (f.Length != 1) throw new Refusal($"{FlatsHeadStep}: the station {id} has {f.Length} '{key}' fields.");
                    return f[0];
                }
                lines[Field("Position")] = "    Position: " + Vec2Yaml(at);
                lines[Field("StandHeadingDegrees")] = "    StandHeadingDegrees: " + F(heading);
                if (lines[Field("LaneNodeName")] != "    LaneNodeName: " + StPetersRoutines.LaneFlatsHead)
                    throw new Refusal($"{FlatsHeadStep}: the station {id} hangs off another lane node.");
                int whyAt = Field("Why"), whyEnd = whyAt + 1;
                while (whyEnd < end && lines[whyEnd].StartsWith("      ", StringComparison.Ordinal)) whyEnd++;
                lines.RemoveRange(whyAt, whyEnd - whyAt);
                lines.Insert(whyAt, "    Why: \"" + why + "\"");
            }
            patch.Edit(stationDoc, string.Join("\n", lines), "RoutineStations: the bar head, the lookout, Junior's digging spot and Raymond's beside it");
            return patch.Seal(scene);
        }

        /// <summary>Junior's barrel: <c>WetBucketSpot</c> with the bait barrel art at its new place.</summary>
        public static LayerPatch FlatsHeadBarrel(SceneYaml scene)
        {
            Doc go = scene.RootNamed(WetBucketRootName);
            var patch = new LayerPatch(FlatsHeadStep, WetBucketRootName, go.FileId);
            List<Doc> comps = scene.ComponentsOf(go);
            Doc point = comps.Single(d => d.IsScript(typeof(WetBucketPoint).FullName));
            if (point.Field("_id") != WetBucketId || point.Field("_reachMeters") != WetBucketReach)
                throw new Refusal($"{FlatsHeadStep}: the seawater spot is not {WetBucketId} with a {WetBucketReach} m reach.");
            Sprite barrel = StPetersBuilder.LoadSubSprite(StPetersBuilder.WetBucketBarrelSheet, StPetersBuilder.WetBucketBarrelSprite)
                            ?? throw new Refusal($"{FlatsHeadStep}: no {StPetersBuilder.WetBucketBarrelSprite} in {StPetersBuilder.WetBucketBarrelSheet}.");
            Dress(patch, scene, go, StPetersBuilder.WetBucketPos, barrel, "the barrel");
            return patch.Seal(scene);
        }

        /// <summary>Ned's letter in its mailbox: <c>NedsLetter</c> with the mailbox art, its bubble anchor child, at the
        /// letter's new place. The world interactor must already list it.</summary>
        public static LayerPatch FlatsHeadMailbox(SceneYaml scene)
        {
            Doc go = scene.RootNamed(LetterRootName);
            Doc tr = scene.TransformOf(go);
            var patch = new LayerPatch(FlatsHeadStep, LetterRootName, go.FileId) { AddAfter = tr.FileId };
            List<Doc> comps = scene.ComponentsOf(go);
            Doc interactable = comps.Single(d => d.IsScript(typeof(Interactable).FullName));
            string npcGuid = AssetDatabase.AssetPathToGUID(NedLetterNpcPath);
            if (string.IsNullOrEmpty(npcGuid) || interactable.Field("_npc") != $"{{fileID: 11400000, guid: {npcGuid}, type: 2}}")
                throw new Refusal($"{FlatsHeadStep}: NedsLetter is not the interactable of {NedLetterNpcPath}.");
            Doc interactorGo = scene.RootNamed(WorldInteractorRootName);
            Doc interactor = scene.ComponentsOf(interactorGo).Single(d => d.IsScript(typeof(WorldInteractor).FullName));
            string listed = $"  - {{fileID: {interactable.FileId.ToString(CultureInfo.InvariantCulture)}}}";
            if (!interactor.Lines.Contains(listed))
                throw new Refusal($"{FlatsHeadStep}: the world interactor does not list the letter (&{interactable.FileId}).");

            Sprite box = StPetersBuilder.LoadSubSprite(StPetersBuilder.MailboxSheet, null)
                         ?? throw new Refusal($"{FlatsHeadStep}: no single sprite in {StPetersBuilder.MailboxSheet}.");
            long anchorGo = FlatsHeadId("NedsLetter/" + StPetersBuilder.MailboxBubbleAnchorName + "/GameObject");
            long anchorTr = FlatsHeadId("NedsLetter/" + StPetersBuilder.MailboxBubbleAnchorName + "/Transform");
            foreach (long id in new[] { anchorGo, anchorTr })
            {
                Doc there = scene.Get(id);
                if (there != null && !(there.ClassId == GameObjectClass || there.ClassId == TransformClass))
                    throw new Refusal($"{FlatsHeadStep}: &{id} is taken by another document.");
            }
            string L = "NedsLetter/" + StPetersBuilder.MailboxLetterName + "/";
            long paperGo = FlatsHeadId(L + "GameObject"), paperTr = FlatsHeadId(L + "Transform");
            long paperSr = FlatsHeadId(L + "SpriteRenderer"), paperShow = FlatsHeadId(L + "ShownWhileFlagUnset");
            foreach ((long id, int cls) in new[] { (paperGo, GameObjectClass), (paperTr, TransformClass), (paperSr, SpriteRendererClass), (paperShow, MonoBehaviourClass) })
            {
                Doc there = scene.Get(id);
                if (there != null && there.ClassId != cls) throw new Refusal($"{FlatsHeadStep}: &{id} is taken by another document.");
            }
            List<long> children = tr.FieldRefs("m_Children");
            if (children.Any(c => c != anchorTr && c != paperTr))
                throw new Refusal($"{FlatsHeadStep}: NedsLetter has children the step does not know.");

            Dress(patch, scene, go, StPetersBuilder.NedsLetterPos, box, "the mailbox", new List<long> { anchorTr, paperTr });
            patch.Edit(interactable, SetField(interactable.Text, "_bubbleAnchor", $"{{fileID: {anchorTr.ToString(CultureInfo.InvariantCulture)}}}"),
                       "NedsLetter's bubble hangs from the box");
            string id1 = anchorGo.ToString(CultureInfo.InvariantCulture), id2 = anchorTr.ToString(CultureInfo.InvariantCulture);
            string name = StPetersBuilder.MailboxBubbleAnchorName;
            FlatsHeadPut(patch, scene, string.Join("\n",
                $"--- !u!1 &{id1}", "GameObject:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}",
                "  m_PrefabInstance: {fileID: 0}", "  m_PrefabAsset: {fileID: 0}", "  serializedVersion: 6", "  m_Component:",
                $"  - component: {{fileID: {id2}}}", "  m_Layer: 0", "  m_Name: " + Plain(name), "  m_TagString: Untagged",
                "  m_Icon: {fileID: 0}", "  m_NavMeshLayer: 0", "  m_StaticEditorFlags: 0", "  m_IsActive: 1"),
                "the letter's bubble anchor");
            FlatsHeadPut(patch, scene, string.Join("\n",
                $"--- !u!4 &{id2}", "Transform:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}",
                "  m_PrefabInstance: {fileID: 0}", "  m_PrefabAsset: {fileID: 0}", $"  m_GameObject: {{fileID: {id1}}}",
                "  serializedVersion: 2", "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}",
                "  m_LocalPosition: " + Vec3Yaml(0f, StPetersBuilder.MailboxBubbleAnchorHeight, 0f),
                "  m_LocalScale: {x: 1, y: 1, z: 1}", "  m_ConstrainProportionsScale: 0", "  m_Children: []",
                $"  m_Father: {{fileID: {tr.FileId.ToString(CultureInfo.InvariantCulture)}}}",
                "  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}"),
                "the letter's bubble anchor transform");

            // The letter in the box's door: its own child, drawn one order in front of the box, shown while unread.
            Sprite paper = StPetersBuilder.LoadSubSprite(StPetersBuilder.MailboxLetterSheet, null)
                           ?? throw new Refusal($"{FlatsHeadStep}: no single sprite in {StPetersBuilder.MailboxLetterSheet}.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(paper, out string paperGuid, out long paperLocal))
                throw new Refusal($"{FlatsHeadStep}: {paper.name} has no asset reference.");
            string showGuid = AssetDatabase.AssetPathToGUID(ShownWhileFlagUnsetScript);
            if (string.IsNullOrEmpty(showGuid)) throw new Refusal($"{FlatsHeadStep}: no script at {ShownWhileFlagUnsetScript}.");
            Doc boxSr = comps.Single(d => d.ClassId == SpriteRendererClass);
            Doc boxSorter = comps.Single(d => d.IsScript(typeof(YSortSprite).FullName));
            int paperOrder = SortingOrderFor(boxSorter, StPetersBuilder.NedsLetterPos.y) + StPetersBuilder.MailboxLetterOrderAboveBox;
            string g = paperGo.ToString(CultureInfo.InvariantCulture), ptr = paperTr.ToString(CultureInfo.InvariantCulture);
            string psr = paperSr.ToString(CultureInfo.InvariantCulture), pshow = paperShow.ToString(CultureInfo.InvariantCulture);
            FlatsHeadPut(patch, scene, string.Join("\n",
                $"--- !u!1 &{g}", "GameObject:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}",
                "  m_PrefabInstance: {fileID: 0}", "  m_PrefabAsset: {fileID: 0}", "  serializedVersion: 6", "  m_Component:",
                $"  - component: {{fileID: {ptr}}}", $"  - component: {{fileID: {psr}}}", $"  - component: {{fileID: {pshow}}}",
                "  m_Layer: 0", "  m_Name: " + Plain(StPetersBuilder.MailboxLetterName), "  m_TagString: Untagged",
                "  m_Icon: {fileID: 0}", "  m_NavMeshLayer: 0", "  m_StaticEditorFlags: 0", "  m_IsActive: 1"),
                "the letter in the box");
            FlatsHeadPut(patch, scene, string.Join("\n",
                $"--- !u!4 &{ptr}", "Transform:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}",
                "  m_PrefabInstance: {fileID: 0}", "  m_PrefabAsset: {fileID: 0}", $"  m_GameObject: {{fileID: {g}}}",
                "  serializedVersion: 2", "  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}",
                "  m_LocalPosition: " + Vec3Yaml(StPetersBuilder.MailboxLetterOffset.x, StPetersBuilder.MailboxLetterOffset.y, StPetersBuilder.MailboxLetterOffset.z),
                "  m_LocalScale: {x: 1, y: 1, z: 1}", "  m_ConstrainProportionsScale: 0", "  m_Children: []",
                $"  m_Father: {{fileID: {tr.FileId.ToString(CultureInfo.InvariantCulture)}}}",
                "  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}"),
                "the letter's transform");
            // The box's own renderer, re-headed: same material, layer and flags, the letter's sprite, size and order.
            Vector2 paperSize = paper.rect.size / paper.pixelsPerUnit;
            var srLines = boxSr.Text.Split('\n').ToList();
            srLines[0] = $"--- !u!212 &{psr}";
            string srText = string.Join("\n", srLines);
            srText = SetField(srText, "m_GameObject", $"{{fileID: {g}}}");
            srText = SetField(srText, "m_Sprite", $"{{fileID: {paperLocal.ToString(CultureInfo.InvariantCulture)}, guid: {paperGuid}, type: 3}}");
            srText = SetField(srText, "m_Color", "{r: 1, g: 1, b: 1, a: 1}");
            srText = SetField(srText, "m_Size", $"{{x: {F(paperSize.x)}, y: {F(paperSize.y)}}}");
            srText = SetField(srText, "m_SortingOrder", Int(paperOrder));
            srText = SetField(srText, "m_Enabled", "1");
            FlatsHeadPut(patch, scene, srText, "the letter's sprite");
            FlatsHeadPut(patch, scene, string.Join("\n",
                $"--- !u!114 &{pshow}", "MonoBehaviour:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}",
                "  m_PrefabInstance: {fileID: 0}", "  m_PrefabAsset: {fileID: 0}", $"  m_GameObject: {{fileID: {g}}}",
                "  m_Enabled: 1", "  m_EditorHideFlags: 0", $"  m_Script: {{fileID: 11500000, guid: {showGuid}, type: 3}}",
                "  m_Name: ", "  m_EditorClassIdentifier: HiddenHarbours.World::" + typeof(ShownWhileFlagUnset).FullName,
                "  _flag: " + Plain(OnboardingFlags.ReadLogbookKey), $"  _renderer: {{fileID: {psr}}}"),
                "the letter shows until it is read");
            return patch.Seal(scene);
        }

        /// <summary>A walk-up prop root re-dressed: its place (unit scale, unrotated), its one sprite renderer's sprite,
        /// white tint, drawn size and the order its own Y sorter gives it there; and, when given, its children.</summary>
        static void Dress(LayerPatch patch, SceneYaml scene, Doc go, Vector3 at, Sprite sprite, string what,
                          IList<long> children = null)
        {
            Doc tr = scene.TransformOf(go);
            if (tr.FieldRef("m_Father") != 0) throw new Refusal($"{FlatsHeadStep}: {what} is not a scene root.");
            if (tr.Field("m_LocalRotation") != "{x: 0, y: 0, z: 0, w: 1}") throw new Refusal($"{FlatsHeadStep}: {what} is rotated.");
            List<Doc> comps = scene.ComponentsOf(go);
            Doc sr = comps.Single(d => d.ClassId == SpriteRendererClass);
            Doc sorter = comps.Single(d => d.IsScript(typeof(YSortSprite).FullName));
            if (sorter.Field("_dynamic") != "0") throw new Refusal($"{FlatsHeadStep}: {what}'s sorter is dynamic; the step writes a static order.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long local))
                throw new Refusal($"{FlatsHeadStep}: {sprite.name} has no asset reference.");

            string t = SetField(tr.Text, "m_LocalPosition", Vec3Yaml(at.x, at.y, at.z));
            t = SetField(t, "m_LocalScale", "{x: 1, y: 1, z: 1}");
            if (children != null) t = SetRefList(t, "m_Children", children);
            patch.Edit(tr, t, go.Field("m_Name") + " place and scale");

            Vector2 size = sprite.rect.size / sprite.pixelsPerUnit;
            string s = SetField(sr.Text, "m_Sprite", $"{{fileID: {local.ToString(CultureInfo.InvariantCulture)}, guid: {guid}, type: 3}}");
            s = SetField(s, "m_Color", "{r: 1, g: 1, b: 1, a: 1}");
            s = SetField(s, "m_Size", $"{{x: {F(size.x)}, y: {F(size.y)}}}");
            s = SetField(s, "m_SortingOrder", Int(SortingOrderFor(sorter, at.y)));
            patch.Edit(sr, s, go.Field("m_Name") + " sprite, tint, size and sort");
        }

        /// <summary>A document this step owns: added when the scene lacks it, edited back when it differs, nothing when it
        /// stands (so a second plan is empty).</summary>
        static void FlatsHeadPut(LayerPatch patch, SceneYaml scene, string text, string name)
        {
            Doc there = scene.Get(new Doc(text).FileId);
            if (there == null) patch.Add(text, name);
            else patch.Edit(there, text, name);
        }

        /// <summary>A stable fileID for a document this step adds (the dock's rule, its own salt).</summary>
        static long FlatsHeadId(string key)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("st-peters-flats-head/" + key));
                return (BitConverter.ToInt64(bytes, 0) & 0x3fffffffffffffffL) + 1;
            }
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Flats Head and Mailbox Patch (dry run)")]
        static void WriteFlatsHeadMenu() { try { RunFlatsHead(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Flats Head and Mailbox Patch to StPeters.unity")]
        static void ApplyFlatsHeadMenu()
        {
            if (!EditorUtility.DisplayDialog("Flats head and mailbox", "Apply the flats head and mailbox patch (Junior's spot, his barrel, the letter's mailbox) to the closed scene file?", "Apply", "Cancel")) return;
            try { RunFlatsHead(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints every part's plan, writes no scene.
        /// <c>-flatsHeadResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunFlatsHeadBatch() => FlatsHeadBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyFlatsHeadBatch() => FlatsHeadBatch(true);

        static void FlatsHeadBatch(bool apply)
        {
            bool ok;
            string report;
            try { report = RunFlatsHead(apply); ok = true; }
            catch (Exception e) { report = $"[{FlatsHeadStep}] FAILED: {e}"; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-flatsHeadResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Plans every part on the scene text, in order, each on the text the previous part left. Pure: reads
        /// and returns text, writes nothing but (when asked) the patch files.</summary>
        public static string PlanFlatsHead(string text, StringBuilder report, bool writePatches)
        {
            var utf8 = new UTF8Encoding(false);
            foreach ((string part, Func<SceneYaml, IEnumerable<LayerPatch>> plan) in FlatsHeadParts)
            {
                int n = 0;
                foreach (LayerPatch p in plan(SceneYaml.Parse(text)).ToList())
                {
                    if (writePatches && !p.IsEmpty)
                    {
                        Directory.CreateDirectory(PatchFolder);
                        File.WriteAllText(Path.Combine(PatchFolder, $"{FlatsHeadStep}.{part}.{n}.patch.yaml"), p.ToYaml(), utf8);
                    }
                    report?.Append($"{FlatsHeadStep}/{part}[{n}]: {(p.IsEmpty ? "no change" : p.Ops.Count + " operations")}\n")
                           .Append(string.Concat(p.Ops.Select(o => "  " + o.Kind + " " + o.Name + "\n")));
                    text = p.ApplyTo(text);
                    n++;
                }
            }
            return text;
        }

        /// <summary>True when no part would change <paramref name="text"/>: the committed scene is the planned one.</summary>
        public static bool FlatsHeadIsSettled(string text)
        {
            foreach ((string _, Func<SceneYaml, IEnumerable<LayerPatch>> plan) in FlatsHeadParts)
                if (plan(SceneYaml.Parse(text)).Any(p => !p.IsEmpty)) return false;
            return true;
        }

        /// <summary>The whole step. Apply writes the scene only if a part changes it, and proves a second plan is empty
        /// and byte-identical before writing.</summary>
        public static string RunFlatsHead(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");
            var sb = new StringBuilder();
            string text = File.ReadAllText(ScenePath);
            sb.Append($"{(apply ? "APPLY" : "DRY RUN")} {ScenePath} {text.Length} chars, sha256 {Sha(text)}\n");
            string after = PlanFlatsHead(text, sb, writePatches: true);
            if (!FlatsHeadIsSettled(after)) throw new Refusal($"{FlatsHeadStep}: a second plan still changes documents.");
            if (PlanFlatsHead(after, null, writePatches: false) != after) throw new Refusal($"{FlatsHeadStep}: a second apply is not byte-identical.");
            sb.Append(DescribeFlatsHead());
            sb.Append($"planned scene sha256 {Sha(after)}; a second plan on it is empty and byte-identical\n");
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{FlatsHeadStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, new UTF8Encoding(false));
            }
            sb.Append($"scene now sha256 {Sha(File.ReadAllText(ScenePath))}{(apply ? "" : " (dry run: unchanged)")}\n");
            Debug.Log("[StPetersLayerRefresh] flats head\n" + sb);
            return sb.ToString();
        }

        static string Sha(string text)
        {
            using (var h = SHA256.Create())
                return string.Concat(h.ComputeHash(new UTF8Encoding(false).GetBytes(text)).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }

        /// <summary>The dry run's facts: where each piece will stand.</summary>
        public static string DescribeFlatsHead() =>
            $"  bar head (flats head, the lane node, on the road) {Vec2Yaml(StPetersRoutines.BarHead)}; " +
            $"Junior's spot (flats dig) {At(StPetersRoutines.JuniorSpot)}, {F(Vector2.Distance(StPetersRoutines.BarHead, StPetersRoutines.JuniorSpot))} m off it; lookout {At(StPetersRoutines.FlatsLookout)}\n" +
            $"  barrel (WetBucketSpot) {At(StPetersBuilder.WetBucketPos)}, {F(Vector2.Distance(StPetersBuilder.WetBucketPos, StPetersRoutines.JuniorSpot))} m from Junior\n" +
            $"  mailbox (NedsLetter) {At(StPetersBuilder.NedsLetterPos)}, {F(Vector2.Distance(StPetersBuilder.NedsLetterPos, StPetersBuilder.StartSpawnPos))} m from the spawn; bubble anchor {F(StPetersBuilder.MailboxBubbleAnchorHeight)} m up; the letter at {At(StPetersBuilder.MailboxLetterOffset)} on the box until read\n";
    }
}
#endif
