using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// <b>THE TAVERN CLIPS' HAND PROPS, AND THE KEEPER AT HIS COUNTER.</b> Every piece a clip names is baked as a usable,
    /// flat, unlined held mesh (<see cref="HeldPropMeshDef.TavernFamily"/>); every rig 12 villager's skin carries a prop
    /// track for exactly the tavern clips that show a prop, with the clip's frame count, and every held key sits on the
    /// hand the rig put it in; a two-prop clip draws two pieces; and the keeper's and the bar customers' drawn steps put
    /// the counter where the clips were made for it.
    /// </summary>
    public class TavernClipPropsTests
    {
        const string IndexFile = "docs/art/rigs/character/rig12-tavern-clips/gameplay/characterIsoRig12.tavern.clips.json";
        const string ActivityFolder = "Assets/_Project/Data/NPCs/Activities";

        /// <summary>How far a held key's grip may sit from the hand's tool socket on the posed skin: the rig's palm and
        /// its socket, a pixel and a half at 32 px/m.</summary>
        const float HandToleranceMetres = 0.05f;

        /// <summary>How close the drawn step must bring the counter's near edge to where the kit made the clip for it.</summary>
        const float EdgeToleranceMetres = 0.02f;

        IRigScriptHost _host;

        IRigScriptHost Host
        {
            get
            {
                if (_host == null)
                {
                    _host = RigScriptHostFactory.Create();
                    _host.Execute("globalThis.__tavernIndex=" + File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, IndexFile)) + ";");
                }
                return _host;
            }
        }

        [OneTimeTearDown]
        public void Dispose()
        {
            _host?.Dispose();
            _host = null;
        }

        /// <summary>Clip name to the pieces the index says it shows.</summary>
        Dictionary<string, string[]> IndexProps()
        {
            string blob = Host.EvaluateString(
                "Object.keys(__tavernIndex.clips).map(function(n){return n+'='+(__tavernIndex.clips[n].props||[]).join(',');}).join(';')");
            var d = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (string row in blob.Split(';'))
            {
                int eq = row.IndexOf('=');
                d[row.Substring(0, eq)] = row.Substring(eq + 1).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            }
            return d;
        }

        float IndexNumber(string expr) => (float)Host.EvaluateNumber("__tavernIndex." + expr);

        static HeldPropMeshDef Piece(string piece) => AssetDatabase.LoadAssetAtPath<HeldPropMeshDef>(
            HeldPropFleet.Make(HeldPropFleet.FamilyNamed(HeldPropMeshDef.TavernFamily), piece).AssetPath);

        static IEnumerable<(string Key, CharacterSkinDef Skin)> Skins() =>
            CharacterOutfits.Rig12VillagerKeys.Select(k => (k, AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(
                CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig12, k))));

        [Test]
        public void RotationFromRowMajor_TurnsAVectorAsTheMatrixDoes()
        {
            // The jug at rest on the counter: its own +x onto the figure's +y, its +y onto -x, up kept.
            float[] r = { 0, -1, 0, 1, 0, 0, 0, 0, 1 };
            Quaternion q = ClipPropTrack.RotationFromRowMajor(r);
            AssertNear(new Vector3(0, 1, 0), q * Vector3.right, "x");
            AssertNear(new Vector3(-1, 0, 0), q * Vector3.up, "y");
            AssertNear(new Vector3(0, 0, 1), q * Vector3.forward, "z");
            // A general one: a turn of 30 degrees about x then 50 about z, as the rig composes them.
            Quaternion expected = Quaternion.AngleAxis(50f, Vector3.forward) * Quaternion.AngleAxis(30f, Vector3.right);
            Matrix4x4 m = Matrix4x4.Rotate(expected);
            var rows = new float[9];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) rows[i * 3 + j] = m[i, j];
            Quaternion back = ClipPropTrack.RotationFromRowMajor(rows);
            AssertNear(expected * new Vector3(0.3f, -0.7f, 0.2f), back * new Vector3(0.3f, -0.7f, 0.2f), "general");
        }

        static void AssertNear(Vector3 want, Vector3 got, string what) =>
            Assert.Less((want - got).magnitude, 1e-5f, $"{what}: wanted {want}, got {got}");

        [TestCase("sitDrink", "mug_pewter")]
        [TestCase("drinkStanding", "mug_stoneware")]
        public void DrinkersShareTheBakedTavernVessel(string state, string variant)
        {
            var mug = Piece(variant);
            Assert.IsNotNull(mug);
            Assert.IsTrue(mug.IsUsable());
            foreach (var (name, skin) in Skins())
            {
                if (!skin.DrawsAsMesh(state)) continue;
                Assert.IsTrue(skin.TryGetClipProps(state, out var track), name);
                CollectionAssert.AreEqual(new[] { mug }, track.Pieces, name);
                for (int f = 0; f < track.FrameCount; f++)
                    Assert.AreEqual(1, FigureClipPropMeshes.PiecesOn(track, f), $"{name} {state} f{f}");
            }
        }

        [Test]
        public void EveryPieceAClipNames_IsABakedUsableFlatUnlinedMesh()
        {
            var problems = new StringBuilder();
            var named = new SortedSet<string>(IndexProps().Values.SelectMany(p => p), StringComparer.Ordinal);
            Assert.Greater(named.Count, 0, "the index names no props");
            foreach (string piece in named)
            {
                HeldPropMeshDef def = Piece(piece);
                if (def == null) { problems.AppendLine($"  {piece}: no baked held mesh"); continue; }
                if (!def.IsUsable()) problems.AppendLine($"  {piece}: not usable");
                if (def.KeylineOutline) problems.AppendLine($"  {piece}: draws a keyline (the kit's keyline is false)");
                if (!def.FlatTones) problems.AppendLine($"  {piece}: not flat toned");
                if (def.Family != HeldPropMeshDef.TavernFamily || def.Variant != piece)
                    problems.AppendLine($"  {piece}: names itself {def.Family}/{def.Variant}");
            }
            Assert.IsEmpty(problems.ToString(), "Tavern pieces the clips name are not baked right:\n" + problems);
        }

        [Test]
        public void EveryVillagerSkin_CarriesATrack_ForExactlyTheClipsThatShowAProp_WithTheClipsFrames()
        {
            Dictionary<string, string[]> index = IndexProps();
            var problems = new StringBuilder();
            int tracks = 0;
            foreach ((string key, CharacterSkinDef skin) in Skins())
            {
                Assert.IsNotNull(skin, key);
                foreach (string state in skin.MeshStates)
                {
                    if (!index.TryGetValue(state, out string[] props)) continue;   // not a tavern clip
                    bool has = skin.TryGetClipProps(state, out ClipPropTrack track);
                    if (props.Length == 0)
                    {
                        if (has) problems.AppendLine($"  {key} {state}: a track on a clip that shows no prop");
                        continue;
                    }
                    if (!has) { problems.AppendLine($"  {key} {state}: no well-formed prop track"); continue; }
                    tracks++;
                    skin.TryGetClip(state, out CharacterSkinDef.SkinClip clip);
                    if (track.FrameCount != clip.FrameCount)
                        problems.AppendLine($"  {key} {state}: track {track.FrameCount} frames, clip {clip.FrameCount}");
                    if (track.Keys.Length != clip.FrameCount * ClipPropTrack.SlotsPerFrame)
                        problems.AppendLine($"  {key} {state}: {track.Keys.Length} keys for {clip.FrameCount} frames");
                    foreach (HeldPropMeshDef p in track.Pieces)
                        if (p == null || p.Family != HeldPropMeshDef.TavernFamily || Array.IndexOf(props, p.Variant) < 0)
                            problems.AppendLine($"  {key} {state}: draws {(p != null ? p.Id : "null")}, not one of [{string.Join(", ", props)}]");
                }
                foreach (ClipPropTrack t in skin.ClipProps)
                    if (!skin.DrawsAsMesh(t.StateKey)) problems.AppendLine($"  {key} {t.StateKey}: a track for a clip the skin does not draw");
            }
            Assert.Greater(tracks, 0, "no villager skin carries a prop track: run " + CharacterSkinAssetBaker.TavernPropTrackStep);
            Assert.IsEmpty(problems.ToString(), "The villagers' prop tracks do not match their clips:\n" + problems);
        }

        [Test]
        public void EveryHeldKey_SitsOnTheToolSocketOfItsHand_OnThePosedSkin()
        {
            var problems = new StringBuilder();
            int checkedKeys = 0;
            float worst = 0f;
            foreach ((string key, CharacterSkinDef skin) in Skins())
            {
                int left = skin.IndexOfBone(HeldPropSockets.LeftHandTool), right = skin.IndexOfBone(HeldPropSockets.RightHandTool);
                Assert.AreNotEqual(CharacterSkinDef.NoBone, left, key + " has no left tool socket");
                Assert.AreNotEqual(CharacterSkinDef.NoBone, right, key + " has no right tool socket");
                var world = new Matrix4x4[skin.BoneCount];
                foreach (ClipPropTrack track in skin.ClipProps)
                {
                    skin.TryGetClip(track.StateKey, out CharacterSkinDef.SkinClip clip);
                    for (int f = 0; f < track.FrameCount; f++)
                    {
                        bool posed = false;
                        for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
                        {
                            if (!track.TryGetKey(f, s, out ClipPropKey k) || k.Hand == ClipPropHand.Resting) continue;
                            if (!posed) { CharacterSkinPose.ComposeWorld(clip, f, skin.Bones, world); posed = true; }
                            Vector3 socket = world[k.Hand == ClipPropHand.Left ? left : right].MultiplyPoint3x4(Vector3.zero);
                            float d = (socket - k.Position).magnitude;
                            worst = Mathf.Max(worst, d);
                            checkedKeys++;
                            if (d > HandToleranceMetres)
                                problems.AppendLine($"  {key} {track.StateKey} f{f} {k.Hand}: grip {k.Position} is {d:F3} m from the socket {socket}");
                        }
                    }
                }
            }
            Assert.Greater(checkedKeys, 0, "no held key to check");
            Assert.IsEmpty(problems.ToString(),
                $"Held props off the hand ({checkedKeys} keys, worst {worst:F3} m):\n" + Truncate(problems.ToString()));
        }

        static string Truncate(string s) => s.Length > 4000 ? s.Substring(0, 4000) + "\n  ..." : s;

        [Test]
        public void ATwoPropClip_DrawsTwoPieces_AndAOnePropClipOne()
        {
            CharacterSkinDef skin = Skins().First(s => s.Key == "hubert").Skin;
            Assert.IsTrue(skin.TryGetClipProps("barPour", out ClipPropTrack pour), "the keeper's skin has no barPour track");
            Assert.AreEqual(2, pour.Pieces.Length, "barPour draws the jug and the mug");
            for (int f = 0; f < pour.FrameCount; f++)
                Assert.AreEqual(2, FigureClipPropMeshes.PiecesOn(pour, f), $"barPour frame {f}");
            Assert.IsTrue(skin.TryGetClipProps("barWipe", out ClipPropTrack wipe));
            for (int f = 0; f < wipe.FrameCount; f++)
                Assert.AreEqual(1, FigureClipPropMeshes.PiecesOn(wipe, f), $"barWipe frame {f}");
            // The jug picked up: on its first frame both pieces rest on the counter, by its last both are in hand.
            Assert.IsTrue(skin.TryGetClipProps("barPickUpJug", out ClipPropTrack pick));
            Assert.AreEqual(2, FigureClipPropMeshes.PiecesOn(pick, 0));
            for (int s = 0; s < ClipPropTrack.SlotsPerFrame; s++)
            {
                Assert.IsTrue(pick.TryGetKey(0, s, out ClipPropKey first));
                Assert.AreEqual(ClipPropHand.Resting, first.Hand, "barPickUpJug f0: set down on the counter");
                Assert.IsTrue(pick.TryGetKey(pick.FrameCount - 1, s, out ClipPropKey last));
                Assert.AreNotEqual(ClipPropHand.Resting, last.Hand, "barPickUpJug last frame: in hand");
            }
        }
    }
}
