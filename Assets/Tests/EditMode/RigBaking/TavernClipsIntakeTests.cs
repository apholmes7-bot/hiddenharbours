using System;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// <b>THE TAVERN-LIFE CLIPS, AS THE GAME TAKES THEM</b> (<see cref="CharacterClipAddOn.Tavern12"/>, the rig 12
    /// add-on under <c>character/rig12-tavern-clips/</c>). The skin host loads them after the stow copy; every clip
    /// in the kit's index is on the host with the index's frames, frame time and loop; the bake takes all of them;
    /// every prop a clip names is a piece of the kit's prop file; the index's exclusions are the add-on's own
    /// (no child at the bar, no child with the fiddle); and the villagers moved to rig 12 carry the clips as the
    /// index says and draw only the ones made for their build.
    /// </summary>
    public class TavernClipsIntakeTests
    {
        const string KitFolder = "docs/art/rigs/character/rig12-tavern-clips";
        const string IndexFile = KitFolder + "/gameplay/characterIsoRig12.tavern.clips.json";
        const string PropsFile = KitFolder + "/Art/tavernProps.js";

        /// <summary>The clip count the kit ships (README: thirty-eight clips).</summary>
        const int KitClipCount = 38;

        /// <summary>The prop count the kit ships (README: 21 hand props).</summary>
        const int KitPropCount = 21;

        IRigScriptHost _host;

        IRigScriptHost Host
        {
            get
            {
                if (_host == null)
                {
                    _host = RigScriptHostFactory.Create();
                    CharacterSkinExtractor.Load9ForSkins(_host, CharacterRigKit.Rig12);
                    _host.Execute("globalThis.__tavernIndex=" + ReadRepo(IndexFile) + ";");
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

        static string ReadRepo(string rel) => File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, rel));

        static string G => CharacterRigKit.Rig12.GlobalName;

        static string[] List(IRigScriptHost host, string arrayExpr) =>
            host.EvaluateString($"({arrayExpr}).join(',')").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        static string Js(string s) => "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";

        string[] IndexClips => List(Host, "Object.keys(globalThis.__tavernIndex.clips)");

        [Test]
        public void Rig12TakesTheTavernAddOn_AfterItsStowCopy_AndTheBakeTakesEveryClip()
        {
            CharacterClipAddOn[] addOns = CharacterRigKit.Rig12.ClipAddOns;
            CollectionAssert.AreEqual(new[] { CharacterClipAddOn.Stow12, CharacterClipAddOn.Tavern12, CharacterClipAddOn.Keyed12 }, addOns);
            Assert.IsTrue(Host.EvaluateBool(CharacterClipAddOn.Tavern12.LoadedJs), CharacterClipAddOn.Tavern12.LoadedJs);
            Assert.IsTrue(Host.EvaluateBool(CharacterClipAddOn.Stow12.LoadedJs), "the stow copy is gone with the tavern loaded");
            string[] added = List(Host, CharacterClipAddOn.Tavern12.AddedClipsJs);
            string[] taken = List(Host, CharacterClipAddOn.Tavern12.TakenClipsJs);
            Assert.AreEqual(KitClipCount, added.Length);
            CollectionAssert.AreEqual(added, taken, "the bake leaves tavern clips out");
            CollectionAssert.IsSubsetOf(added, CharacterSkinExtractor.ClipNames9(Host), "a tavern clip is not in the skin host's clip list");
            Assert.AreEqual(
                Host.EvaluateString("globalThis.__tavernIndex.version"),
                Host.EvaluateString(G + ".TAVERN.VERSION"), "the index is not the add-on's version");
        }

        [Test]
        public void EveryIndexClip_IsOnTheHost_WithTheIndexsFramesTimeAndLoop()
        {
            string[] index = IndexClips;
            Assert.AreEqual(KitClipCount, index.Length);
            CollectionAssert.AreEquivalent(index, List(Host, G + ".TAVERN.clips"));
            var problems = new List<string>();
            foreach (string n in index)
            {
                string c = $"globalThis.__tavernIndex.clips[{Js(n)}]", a = $"{G}.ANIMS[{Js(n)}]";
                if (!Host.EvaluateBool($"!!{a}")) { problems.Add(n + " is not in ANIMS"); continue; }
                foreach (string k in new[] { "frames", "ms" })
                    if (Host.EvaluateNumber($"{c}.{k}") != Host.EvaluateNumber($"{a}.{k}"))
                        problems.Add($"{n}.{k}: index {Host.EvaluateNumber($"{c}.{k}")}, host {Host.EvaluateNumber($"{a}.{k}")}");
                bool indexLoops = Host.EvaluateBool($"{c}.loop===true");
                bool hostOneShot = Host.EvaluateBool($"{a}.oneShot===true");
                if (indexLoops == hostOneShot) problems.Add($"{n}: index loop {indexLoops}, host oneShot {hostOneShot}");
                double seconds = Host.EvaluateNumber($"{c}.seconds");
                double frames = Host.EvaluateNumber($"{c}.frames"), ms = Host.EvaluateNumber($"{c}.ms");
                if (Math.Abs(seconds - frames * ms / 1000d) > 1e-9) problems.Add($"{n}: {seconds} s is not {frames} x {ms} ms");
            }
            Assert.IsEmpty(problems, string.Join("\n  ", problems));
        }

        [Test]
        public void TheWaltzClips_AreSixBeatsOfFourFrames()
        {
            double perLoop = Host.EvaluateNumber("globalThis.__tavernIndex.tempo.beatsPerLoop");
            double perBeat = Host.EvaluateNumber("globalThis.__tavernIndex.tempo.framesPerBeat");
            var problems = new List<string>();
            foreach (string n in IndexClips)
            {
                string c = $"globalThis.__tavernIndex.clips[{Js(n)}]";
                if (!Host.EvaluateBool($"typeof {c}.beats==='number'")) continue;
                if (Host.EvaluateNumber($"{c}.beats") != perLoop || Host.EvaluateNumber($"{c}.frames") != perLoop * perBeat)
                    problems.Add(n);
            }
            Assert.IsEmpty(problems, "beat clips that are not one loop of the tempo: " + string.Join(", ", problems));
        }

        [Test]
        public void EveryPropAClipNames_IsAPieceOfTheKitsPropFile()
        {
            using IRigScriptHost props = RigScriptHostFactory.Create();
            props.Execute(ReadRepo(PropsFile));
            string[] pieces = List(props, "TavernProps.held.variants");
            Assert.AreEqual(KitPropCount, pieces.Length);
            CollectionAssert.AreEqual(pieces, List(Host, "globalThis.__tavernIndex.props.pieces"),
                "the index's pieces are not the prop file's");
            Assert.AreEqual(props.EvaluateString("TavernProps.VERSION"), Host.EvaluateString("globalThis.__tavernIndex.props.version"));
            var have = new HashSet<string>(pieces, StringComparer.Ordinal);
            var problems = new List<string>();
            foreach (string n in IndexClips)
                foreach (string p in List(Host, $"globalThis.__tavernIndex.clips[{Js(n)}].props"))
                    if (!have.Contains(p)) problems.Add($"{n} names '{p}'");
            Assert.IsEmpty(problems, string.Join("; ", problems));
            foreach (string p in pieces)
                Assert.IsFalse(props.EvaluateBool($"TavernProps.held.keyline({Js(p)})"), $"{p} draws a keyline");
        }

        /// <summary>The index's exclusions and the add-on's own <c>fits</c> agree for every clip on every core
        /// body; and the states the game switches on for a build are exactly the clips that fit it.</summary>
        [Test]
        public void TheExclusionsAreHonoured_NoChildAtTheBarOrWithTheFiddle()
        {
            string[] bodies = List(Host, "globalThis.__tavernIndex.bodies.core");
            var problems = new List<string>();
            foreach (string n in IndexClips)
            {
                string ex = $"globalThis.__tavernIndex.bodies.exclusions[{Js(n)}]";
                var excluded = new HashSet<string>(Host.EvaluateBool($"!!{ex}") ? List(Host, ex + ".builds") : Array.Empty<string>(),
                                                   StringComparer.Ordinal);
                foreach (string b in bodies)
                {
                    bool fits = Host.EvaluateBool($"{G}.TAVERN.fits({Js(n)},{Js(b)})");
                    if (fits == excluded.Contains(b)) problems.Add($"{n} on {b}: fits {fits}, index excludes {excluded.Contains(b)}");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n  ", problems));

            string[] child = CharacterSkinAssetBaker.TavernStatesFor(Host, "boy");
            string[] adult = CharacterSkinAssetBaker.TavernStatesFor(Host, "fisher");
            Assert.AreEqual(CharacterSkinAssetBaker.SeatedBaseState, adult[0]);
            Assert.AreEqual(KitClipCount + 1, adult.Length, "an adult does not draw every tavern clip");
            foreach (string n in new[] { "barWipe", "barPickUpCloth", "barServe", "leanOnBar", "drinkStanding", "playFiddle" })
                CollectionAssert.DoesNotContain(child, n, $"a child draws {n}");
            CollectionAssert.Contains(child, "drinkSeated");
        }

        /// <summary>The villagers moved to rig 12, as committed: every tavern clip they are made for is baked with
        /// the index's frames, rate and loop, and switched on with the seated pose; nothing excluded is.</summary>
        [Test]
        public void TheRig12Villagers_CarryAndDrawTheTavernClips()
        {
            var problems = new List<string>();
            foreach (string key in CharacterOutfits.Rig12VillagerKeys)
            {
                string path = CharacterSkinAssetBaker.VariantPathFor(CharacterRigKit.Rig12, key);
                var def = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                if (def == null) { problems.Add(path + " is missing"); continue; }
                string[] want = CharacterSkinAssetBaker.TavernStatesFor(Host, key);
                var drawn = new HashSet<string>(def.MeshStates ?? Array.Empty<string>(), StringComparer.Ordinal);
                foreach (string state in want)
                    if (!drawn.Contains(state)) problems.Add($"{key} does not draw {state}");
                foreach (string n in IndexClips)
                {
                    if (!def.TryGetClip(n, out CharacterSkinDef.SkinClip clip)) { problems.Add($"{key} has no {n} clip"); continue; }
                    string c = $"globalThis.__tavernIndex.clips[{Js(n)}]";
                    if (clip.FrameCount != (int)Host.EvaluateNumber($"{c}.frames")) problems.Add($"{key} {n}: {clip.FrameCount} frames");
                    double fps = 1000d / Host.EvaluateNumber($"{c}.ms");
                    if (Math.Abs(clip.FramesPerSecond - fps) > 1e-3) problems.Add($"{key} {n}: {clip.FramesPerSecond} fps, index {fps}");
                    if (clip.Loop != Host.EvaluateBool($"{c}.loop===true")) problems.Add($"{key} {n}: loop {clip.Loop}");
                    if (!clip.KeysWellFormed(def.BoneCount)) problems.Add($"{key} {n}: keys not well formed");
                    if (Array.IndexOf(want, n) < 0 && drawn.Contains(n)) problems.Add($"{key} draws {n}, not made for its build");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n  ", problems));
        }
    }
}
