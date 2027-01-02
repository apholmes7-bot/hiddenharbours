using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    // The cafe's movements (CharacterClipAddOn "rig13-cafe") on the people who serve and eat there and on every body the
    // player can choose, with what each clip holds. They are added to skins already baked; nothing else in a skin moves.
    public static partial class CharacterSkinAssetBaker
    {
        static readonly string[] ServesAtTheCafe = { "bowlTake", "dishSet", "dishSetCounter", "dishTake", "ladleBowl", "washBowl" };
        static readonly string[] ServesAndEatsThere = ServesAtTheCafe.Concat(new[] { "eatStanding" }).ToArray();
        static readonly string[] KeepsTheCafe = ServesAtTheCafe.Concat(new[] { "coinsTake", "coinsGive" }).ToArray();
        static readonly string[] EatsAtTheCafe = { "spoonUp", "eatSeated", "soupRest", "spoonDown", "coinsSeated" };

        static readonly string[] CafeGuests = { "angus_gillis", "rene_chiasson", "dougie_macneil", "theresa_gillis", "paul_landry" };

        const string CafeKeeperPreset = "aunt_ginny";

        /// <summary>What the cafe's clips hold that the game stands there itself, or that is too small to see: the dish
        /// (the game's own bowl), the coins once they lie on the table, and any bowl nobody holds
        /// yet or any longer. A bowl in the basin stays: nobody else draws it.</summary>
        static bool DrawnByTheGame(string state, int frame, string piece, string hand) =>
            piece == "dish" || piece == "coins" ||
            (piece.StartsWith("bowl", StringComparison.Ordinal) && hand.Length == 0 && (state == "bowlTake" || (state == "washBowl" && frame >= 27)));

        /// <summary>Batch entry: the pieces, then every body. Log: <c>[cafe] CLI OK</c>.</summary>
        public static void BakeCafeServingCli()
        {
            try
            {
                HeldPropFamily family = HeldPropFleet.FamilyNamed(HeldPropMeshDef.CafeFamily);
                IReadOnlyList<string> pieces;
                using (IRigScriptHost host = RigScriptHostFactory.Create()) pieces = HeldPropFleet.VariantsOf(host, family);
                foreach (string piece in pieces)
                {
                    HeldPropMeshDef def = RigPropMeshBaker.BakeHeld(HeldPropFleet.Make(family, piece));
                    if (def.FlatTones) continue;
                    def.FlatTones = true;
                    EditorUtility.SetDirty(def);
                }
                using (IRigScriptHost host = RigScriptHostFactory.Create())
                {
                    CharacterSkinExtractor.Load9ForSkins(host, CharacterRigKit.Rig13);
                    StampCafe(host, null);
                    foreach (CharacterBuildDef build in CharacterBuilderDef.LoadShipped().Builds) StampCafe(host, build.Preset, ServesAndEatsThere);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[cafe] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[cafe] CLI FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        static void StampCafe(IRigScriptHost host, string[] only)
        {
            if (only == null || Array.IndexOf(only, CafeKeeperPreset) >= 0) StampCafe(host, CafeKeeperPreset, KeepsTheCafe);
            foreach (string guest in CafeGuests)
                if (only == null || Array.IndexOf(only, guest) >= 0) StampCafe(host, guest, EatsAtTheCafe);
        }

        static void StampCafe(IRigScriptHost host, string preset, string[] names)
        {
            var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(VariantPathFor(CharacterRigKit.Rig13, preset))
                      ?? throw new InvalidOperationException("no skin for " + preset);
            var bones = CharacterSkinExtractor.ReadSkeleton9(host, preset);
            var clips = new List<CharacterSkinDef.SkinClip>(def.Clips);
            var states = new List<string>(def.MeshStates);
            var tracks = new List<ClipPropTrack>(def.ClipProps ?? Array.Empty<ClipPropTrack>());
            var held = new Dictionary<string, HeldPropMeshDef>(StringComparer.Ordinal);
            float worst = 0f;
            string at = "";
            foreach (string name in names)
            {
                RigSkinClip read = CharacterSkinExtractor.ReadClip9(host, preset, name, bones, out string state);
                CharacterSkinDef.SkinClip clip = ToClip(read, state, bones.Length, ref worst, ref at);
                clip.Face = read.Face ?? Array.Empty<byte>();
                clip.Tool = read.Tool ?? Array.Empty<CharacterSkinDef.ToolKey>();
                if (!clip.KeysWellFormed(def.BoneCount)) throw new InvalidOperationException(state + " does not fit its bones");
                clip.PackKeys();
                int had = clips.FindIndex(c => c.StateKey == state);
                if (had >= 0) clips[had] = clip; else clips.Add(clip);
                if (!states.Contains(state)) states.Add(state);
                tracks.RemoveAll(t => t.StateKey == state);
                if (ReadCafeTrack(host, preset, state, clip.FrameCount, held, out ClipPropTrack track)) tracks.Add(track);
            }
            def.Clips = clips.ToArray();
            def.MeshStates = states.ToArray();
            def.ClipProps = tracks.ToArray();
            def.ReachPx = CharacterSkinPose.MeasureReach(def);
            EditorUtility.SetDirty(def);
            Debug.Log($"[cafe] {preset}: {names.Length} clips, {def.Clips.Length} in all");
        }

        static bool ReadCafeTrack(IRigScriptHost host, string preset, string state, int frames,
                                  Dictionary<string, HeldPropMeshDef> held, out ClipPropTrack track)
        {
            // The pins name a piece and the state it is in; CafeProps.named says which face set that is.
            string blob = host.EvaluateString(
                "(function(){var C=CharacterIso13,o=[],b=C.BUILDS[" + Literal(preset) + "]||" + Literal(preset) + ";" +
                "var nm=function(q){return q.piece==='bowl'?(q.suds?'bowl_suds':q.wet?'bowl_wet':q.used?'bowl_used':q.pour?'bowl_pour':q.fill===0.5?'bowl_half':q.fill?'bowl_full':'bowl')" +
                ":q.piece==='ladle'&&q.full?'ladle_full':q.piece==='tableSpoon'?'table_spoon':q.piece;};" +
                "for(var k=0;k<" + frames + ";k++){var t=C.CAFE.pins(" + Literal(state) + ",k,b).tavern;" +
                // The soup runs straight down into the bowl under the ladle, the same way for everybody: one piece with the bowl.
                "var P=t&&t.props||[];if(P.some(function(q){return q.piece==='soupStream';}))P=P.filter(function(q){return q.piece!=='soupStream';})" +
                ".map(function(q){return q.piece==='bowl'?Object.assign({},q,{pour:1}):q;});" +
                "o.push(P.map(function(q){return [nm(q),q.hand||'',q.p.join(','),q.R.join(',')].join('|');}).join(';'));}" +
                "return o.join('\\n');})()");
            string[] rows = blob.Split('\n');
            if (rows.Length != frames) throw new InvalidOperationException($"{preset} '{state}': {rows.Length} frames of props, not {frames}.");
            var pieces = new List<HeldPropMeshDef>();
            var keys = new ClipPropKey[frames * ClipPropTrack.SlotsPerFrame];
            for (int i = 0; i < keys.Length; i++) keys[i] = new ClipPropKey { Piece = ClipPropKey.NoPiece, Rotation = Quaternion.identity };
            bool any = false;
            for (int f = 0; f < frames; f++)
            {
                int slot = 0;
                foreach (string row in rows[f].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] q = row.Split('|');
                    if (DrawnByTheGame(state, f, q[0], q[1])) continue;
                    if (slot == ClipPropTrack.SlotsPerFrame) throw new InvalidOperationException($"{preset} '{state}' frame {f} holds too much: {rows[f]}");
                    HeldPropFamily family = HeldPropFleet.FamilyNamed(q[0] == "cloth" ? HeldPropMeshDef.TavernFamily : HeldPropMeshDef.CafeFamily);
                    HeldPropMeshDef def = PieceDef(family, q[0], held);
                    int index = pieces.IndexOf(def);
                    if (index < 0) { pieces.Add(def); index = pieces.Count - 1; }
                    float[] p = Floats(q[2], 3, preset, state, f), r = Floats(q[3], 9, preset, state, f);
                    keys[f * ClipPropTrack.SlotsPerFrame + slot++] = new ClipPropKey
                    {
                        Piece = index,
                        // In both hands it goes with the left: the clip has already put it between them.
                        Hand = q[1].StartsWith("L", StringComparison.Ordinal) ? ClipPropHand.Left : q[1] == "R" ? ClipPropHand.Right : ClipPropHand.Resting,
                        Position = new Vector3(p[0], p[1], p[2]),
                        Rotation = ClipPropTrack.RotationFromRowMajor(r),
                    };
                    any = true;
                }
            }
            track = new ClipPropTrack { StateKey = state, FrameCount = frames, Pieces = pieces.ToArray(), Keys = keys };
            return any;
        }
    }
}
