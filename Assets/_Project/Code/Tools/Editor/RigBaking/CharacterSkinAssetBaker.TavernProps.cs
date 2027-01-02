using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    // The tavern clips' hand props on the villagers moved to rig 12: the props baked as held meshes (HeldPropFleet's
    // tavern family), then, per villager and per tavern clip its skin draws, the rig's own per-frame pins
    // (CharacterIso12.TAVERN.props) written onto the skin as ClipPropTracks. Nothing is tuned: every grip point and
    // attitude is the rig's, for that villager's build.
    public static partial class CharacterSkinAssetBaker
    {
        /// <summary>The step's name, as its menu items and its log lines say it.</summary>
        public const string TavernPropTrackStep = "Write the tavern clip prop tracks";

        const string TavernPropMenu = "Hidden Harbours/Dev/Tavern/";

        [MenuItem(TavernPropMenu + TavernPropTrackStep + " (dry run)")]
        static void WriteRig12TavernPropTracksDryRunMenu() => Debug.Log(WriteRig12TavernPropTracks(dryRun: true));

        [MenuItem(TavernPropMenu + TavernPropTrackStep + " (apply)")]
        static void WriteRig12TavernPropTracksMenu() => Debug.Log(WriteRig12TavernPropTracks(dryRun: false));

        [MenuItem(TavernPropMenu + "Bake the tavern hand props")]
        static void BakeTavernHeldPropsMenu() => Debug.Log(BakeTavernHeldProps());

        /// <summary>
        /// The batch entry: bake the tavern family's held props, then write every rig 12 villager's clip prop tracks,
        /// save, and leave the editor (0 on success). Grep the log for <c>[tavern-props] CLI OK</c>.
        /// </summary>
        public static void BakeTavernPropsCli()
        {
            string current = "the held props";
            try
            {
                Debug.Log("[tavern-props] CLI start");
                Debug.Log(BakeTavernHeldProps());
                current = TavernPropTrackStep;
                Debug.Log(WriteRig12TavernPropTracks(dryRun: false));
                AssetDatabase.SaveAssets();
                Debug.Log("[tavern-props] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[tavern-props] CLI FAILED at '{current}': {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Bake every piece of the tavern family (<see cref="HeldPropMeshDef.TavernFamily"/>) as a held mesh, flat
        /// toned. Re-running on an unchanged rig writes nothing (<see cref="RigPropMeshBaker.BakeHeld"/>'s rule).
        /// </summary>
        public static string BakeTavernHeldProps()
        {
            HeldPropFamily family = HeldPropFleet.FamilyNamed(HeldPropMeshDef.TavernFamily);
            IReadOnlyList<string> variants;
            using (IRigScriptHost host = RigScriptHostFactory.Create())
                variants = HeldPropFleet.VariantsOf(host, family);
            var report = new StringBuilder($"[tavern-props] {variants.Count} pieces:\n");
            foreach (string v in variants)
            {
                HeldPropMeshDef def = RigPropMeshBaker.BakeHeld(HeldPropFleet.Make(family, v));
                if (!def.FlatTones)
                {
                    def.FlatTones = true;   // owner ruling 2026-12-05: flat tones, no dots
                    EditorUtility.SetDirty(def);
                }
                report.Append($"  {def.Id}: {def.SourceFaceCount} faces, {def.Ramps.Length} ramps, keyline " +
                              $"{def.KeylineOutline}\n");
            }
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        /// <summary>
        /// <b>The named step.</b> For every villager moved to rig 12 (<see cref="CharacterOutfits.Rig12VillagerKeys"/>)
        /// whose skin draws tavern clips, read the rig's props on every frame of every such clip for that villager's
        /// build and write them as the skin's <see cref="CharacterSkinDef.ClipProps"/>; a clip that never shows a prop
        /// gets no track. Every piece must already be baked (<see cref="BakeTavernHeldProps"/>). With
        /// <paramref name="dryRun"/> it reports what it would write and writes nothing. Idempotent: a skin whose
        /// tracks are already these is not written.
        /// </summary>
        public static string WriteRig12TavernPropTracks(bool dryRun) =>
            WriteTavernTracks(dryRun, CharacterRigKit.Rig12, CharacterOutfits.Rig12VillagerKeys);

        static void BakeSpoon()
        {
            var spoon = RigPropMeshBaker.BakeHeld(HeldPropFleet.KitchenSpoon());
            spoon.FlatTones = true;
            EditorUtility.SetDirty(spoon);
        }

        static string WriteTavernTracks(bool dryRun, CharacterRigKit kit, string[] people)
        {
            HeldPropFamily family = HeldPropFleet.FamilyNamed(HeldPropMeshDef.TavernFamily);
            var pieceDefs = new Dictionary<string, HeldPropMeshDef>(StringComparer.Ordinal);
            var report = new StringBuilder($"[tavern-props] {TavernPropTrackStep}{(dryRun ? " (DRY RUN: nothing written)" : "")}\n");
            int written = 0, unchanged = 0;
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                CharacterSkinExtractor.Load9ForSkins(host, kit);
                string g = CharacterSkinExtractor.KitOf(host).GlobalName;
                var tavernClips = new HashSet<string>(
                    host.EvaluateString($"{g}.TAVERN.clips.join(',')").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries),
                    StringComparer.Ordinal);

                foreach (string key in people)
                {
                    string path = VariantPathFor(kit, key);
                    var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path)
                               ?? throw new InvalidOperationException("Missing villager skin: " + path);
                    var tracks = new List<ClipPropTrack>();
                    int keys = 0;
                    var states = new List<string>(TavernStatesFor(host, key));
                    if (kit == CharacterRigKit.Rig13 && Array.IndexOf(Cooks13, key) >= 0)
                    {
                        var cooking = host.EvaluateString($"{g}.KITCHEN.clips.join(',')").Split(',');
                        states.AddRange(cooking);
                        tavernClips.UnionWith(cooking);
                    }
                    foreach (string state in states)
                    {
                        if (!tavernClips.Contains(state) || !skin.DrawsAsMesh(state)) continue;
                        if (!skin.TryGetClip(state, out CharacterSkinDef.SkinClip clip))
                            throw new InvalidOperationException(
                                $"{key} has no '{state}' clip: re-bake it with its clip add-ons first.");
                        int rigFrames = (int)host.EvaluateNumber($"{g}.ANIMS['{state}'].frames");
                        if (rigFrames != clip.FrameCount)
                            throw new InvalidOperationException(
                                $"{key} '{state}': the skin has {clip.FrameCount} frames, the rig {rigFrames}: re-bake the skin.");
                        if (TryReadTrack(host, key, state, clip.FrameCount, family, pieceDefs, out ClipPropTrack track))
                        {
                            tracks.Add(track);
                            keys += track.Keys.Count(k => !k.IsEmpty);
                        }
                    }

                    AppendSeatedMugs(skin, tracks, family, pieceDefs);
                    ClipPropTrack[] next = tracks.ToArray();
                    bool same = SameTracks(skin.ClipProps, next);
                    report.Append($"  {key}: {next.Length} clip(s) with props, {keys} prop key(s): " +
                                  $"{(same ? "unchanged" : dryRun ? "would write" : "written")} ({string.Join(", ", next.Select(t => t.StateKey))})\n");
                    if (same) { unchanged++; continue; }
                    if (dryRun) continue;
                    skin.ClipProps = next;
                    EditorUtility.SetDirty(skin);
                    written++;
                }
            }
            if (!dryRun && written > 0) AssetDatabase.SaveAssets();
            report.Append($"  {written} skin(s) written, {unchanged} unchanged.");
            return report.ToString();
        }

        public static void BakeSeatedMugsCli()
        {
            try
            {
                var family = HeldPropFleet.FamilyNamed(HeldPropMeshDef.TavernFamily);
                var pieces = new Dictionary<string, HeldPropMeshDef>();
                foreach (var key in CharacterOutfits.Rig12VillagerKeys)
                {
                    string path = VariantPathFor(CharacterRigKit.Rig12, key);
                    var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                    var tracks = new List<ClipPropTrack>(skin.ClipProps);
                    tracks.RemoveAll(t => t.StateKey == "sitDrink" || t.StateKey == "sitTapFoot");
                    AppendSeatedMugs(skin, tracks, family, pieces);
                    skin.ClipProps = tracks.ToArray();
                    EditorUtility.SetDirty(skin);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[seated] OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // The desk mug extends inwards from the right palm. The tavern mesh's
        // origin is the handle and its body is along +Y, so turn +Y to -X.
        static void AppendSeatedMugs(CharacterSkinDef skin, List<ClipPropTrack> tracks,
                                      HeldPropFamily family, Dictionary<string, HeldPropMeshDef> pieces)
        {
            int socket = skin.IndexOfBone(HeldPropSockets.RightHandTool);
            if (socket < 0) throw new InvalidOperationException(skin.name + " has no right hand socket");
            var world = new Matrix4x4[skin.BoneCount];
            var mug = PieceDef(family, "mug_pewter", pieces);
            foreach (string state in new[] { "sitDrink", "sitTapFoot" })
            {
                if (!skin.TryGetClip(state, out var clip)) continue;
                var keys = new ClipPropKey[clip.FrameCount * ClipPropTrack.SlotsPerFrame];
                for (int i = 0; i < keys.Length; i++)
                    keys[i] = new ClipPropKey { Piece = ClipPropKey.NoPiece, Rotation = Quaternion.identity };
                for (int f = 0; f < clip.FrameCount; f++)
                {
                    CharacterSkinPose.ComposeWorld(clip, f, skin.Bones, world);
                    keys[f * ClipPropTrack.SlotsPerFrame] = new ClipPropKey
                    {
                        Piece = 0, Hand = ClipPropHand.Right, Position = world[socket].GetColumn(3),
                        Rotation = Quaternion.AngleAxis(90f, Vector3.forward)
                    };
                }
                tracks.Add(new ClipPropTrack { StateKey = state, FrameCount = clip.FrameCount,
                    Pieces = new[] { mug }, Keys = keys });
            }
        }

        /// <summary>One clip's props on every frame for <paramref name="preset"/>'s build, as the rig pins them.
        /// False when no frame shows a prop.</summary>
        static bool TryReadTrack(IRigScriptHost host, string preset, string state, int frames, in HeldPropFamily family,
                                 Dictionary<string, HeldPropMeshDef> pieceDefs, out ClipPropTrack track,
                                 string api = "TAVERN", IReadOnlyList<string> only = null)
        {
            string g = CharacterSkinExtractor.KitOf(host).GlobalName;
            string js = Literal(state), build = Literal(preset);
            // A clip may show more than the hands hold (the stump a bar is set under): only the named pieces are kept.
            string keep = only == null ? "" : $".filter(function(q){{return [{string.Join(",", only.Select(Literal))}].indexOf(q.piece)>=0;}})";
            // Per frame: piece|hand|px,py,pz|r0..r8 for each prop, ';' between props, '\n' between frames.
            string blob = host.EvaluateString(
                $"(function(){{var o=[];for(var k=0;k<{frames};k++){{o.push({g}.{api}.props({js},k,{build}){keep}.map(function(q){{" +
                "return [q.piece,q.hand||'',q.p.join(','),q.R.join(',')].join('|');}).join(';'));}return o.join('\\n');})()");
            string[] rows = blob.Split('\n');
            if (rows.Length != frames)
                throw new InvalidOperationException($"{preset} '{state}': read {rows.Length} frames of props, expected {frames}.");

            var pieces = new List<HeldPropMeshDef>();
            var keys = new ClipPropKey[frames * ClipPropTrack.SlotsPerFrame];
            bool any = false;
            for (int f = 0; f < frames; f++)
            {
                for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                    keys[f * ClipPropTrack.SlotsPerFrame + s] = new ClipPropKey { Piece = ClipPropKey.NoPiece, Rotation = Quaternion.identity };
                if (rows[f].Length == 0) continue;
                string[] props = rows[f].Split(';');
                if (props.Length > ClipPropTrack.SlotsPerFrame)
                    throw new InvalidOperationException(
                        $"{preset} '{state}' frame {f} draws {props.Length} props; a frame holds at most {ClipPropTrack.SlotsPerFrame}.");
                for (int s = 0; s < props.Length; s++)
                {
                    string[] q = props[s].Split('|');
                    if (q.Length != 4) throw new InvalidOperationException($"{preset} '{state}' frame {f}: '{props[s]}' is not piece|hand|p|R.");
                    HeldPropMeshDef def = PieceDef(family, q[0], pieceDefs);
                    int index = pieces.IndexOf(def);
                    if (index < 0) { pieces.Add(def); index = pieces.Count - 1; }
                    float[] p = Floats(q[2], 3, preset, state, f), r = Floats(q[3], 9, preset, state, f);
                    keys[f * ClipPropTrack.SlotsPerFrame + s] = new ClipPropKey
                    {
                        Piece = index,
                        Hand = q[1] == "L" ? ClipPropHand.Left : q[1] == "R" || q[1] == "both" ? ClipPropHand.Right
                             : q[1].Length == 0 ? ClipPropHand.Resting
                             : throw new InvalidOperationException($"{preset} '{state}' frame {f}: hand '{q[1]}'."),
                        Position = new Vector3(p[0], p[1], p[2]),
                        Rotation = ClipPropTrack.RotationFromRowMajor(r),
                    };
                    any = true;
                }
            }
            track = new ClipPropTrack { StateKey = state, FrameCount = frames, Pieces = pieces.ToArray(), Keys = keys };
            return any;
        }

        static HeldPropMeshDef PieceDef(in HeldPropFamily family, string piece, Dictionary<string, HeldPropMeshDef> cache)
        {
            if (cache.TryGetValue(piece, out HeldPropMeshDef def)) return def;
            HeldProp p = HeldPropFleet.Make(family, piece);
            def = AssetDatabase.LoadAssetAtPath<HeldPropMeshDef>(p.AssetPath);
            if (def == null || !def.IsUsable())
                throw new InvalidOperationException(
                    $"The tavern piece '{piece}' has no usable held mesh at {p.AssetPath}: bake the tavern hand props first.");
            cache[piece] = def;
            return def;
        }

        static float[] Floats(string csv, int n, string preset, string state, int frame)
        {
            string[] parts = csv.Split(',');
            if (parts.Length != n)
                throw new InvalidOperationException($"{preset} '{state}' frame {frame}: '{csv}' is not {n} numbers.");
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = float.Parse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture);
            return o;
        }

        static string Literal(string s) => "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";

        /// <summary>True when two track lists say the same thing: same clips, frames, pieces and keys.</summary>
        static bool SameTracks(ClipPropTrack[] a, ClipPropTrack[] b)
        {
            a ??= Array.Empty<ClipPropTrack>();
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].StateKey != b[i].StateKey || a[i].FrameCount != b[i].FrameCount) return false;
                if (a[i].Pieces == null || a[i].Pieces.Length != b[i].Pieces.Length) return false;
                for (int j = 0; j < b[i].Pieces.Length; j++) if (a[i].Pieces[j] != b[i].Pieces[j]) return false;
                if (a[i].Keys == null || a[i].Keys.Length != b[i].Keys.Length) return false;
                for (int j = 0; j < b[i].Keys.Length; j++)
                {
                    ClipPropKey x = a[i].Keys[j], y = b[i].Keys[j];
                    // Exact: a re-run reads the same numbers, so anything else is a change to write.
                    if (x.Piece != y.Piece || x.Hand != y.Hand || !x.Position.Equals(y.Position)
                        || !x.Rotation.Equals(y.Rotation)) return false;
                }
            }
            return true;
        }
    }
}
