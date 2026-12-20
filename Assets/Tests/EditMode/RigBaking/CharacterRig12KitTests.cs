using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// <b>CHARACTER RIG 12.4, AS THE READER LOADS IT (the character rig 12 intake, 2026-12-08).</b>
    ///
    /// <para>Rig 12 lands beside rig 10.3 as a proposal (<see cref="CharacterRigKit.Rig12"/>); nothing in the
    /// game reads it. These pin the contract it was accepted on, without a bake: the saved character stays
    /// rig 10's twenty build fields, same names and order; head size and stance are person data beside the
    /// build, never fields; every option id rig 10 offers keeps its place and the new ones are appended; the
    /// skeleton and every rig 10 clip are unchanged; the reader loads it with its stow copy; and each preset
    /// is read with the person row the kit's own sidecars were written from (<see cref="CharacterPersonRows"/>),
    /// so a bake cannot draw rig 12 at rig 10's head without a red here.</para>
    /// </summary>
    public class CharacterRig12KitTests
    {
        /// <summary>The saved character's field count, rig 10's and rig 12's alike. A change here is a save
        /// format change and is not this kit's to make.</summary>
        const int SavedBuildFields = 20;

        /// <summary>The person fields rig 12 carries beside the build, in its order.</summary>
        static readonly string[] PersonFields = { "headSize", "stance" };

        /// <summary>Stance ids retired before they were saved anywhere, never to be offered or reused.</summary>
        static readonly string[] RetiredStances = { "upright", "pockets" };

        /// <summary>The beard id tried and retired in 12.4 before it was saved anywhere.</summary>
        const string RetiredBeard = "short";

        /// <summary>The head size every preset bakes with (decided at the 12.2 review: everyone big).</summary>
        const string DecidedHeadSize = "big";

        /// <summary>The clips rig 12 adds to rig 10.3's.</summary>
        static readonly string[] NewClips = { "idleStretch", "idleCap", "idleBounce", "walkStooped", "stanceIn", "stanceOut" };

        /// <summary>The presets whose committed sidecar's every clip pin is replayed here: the player, the
        /// stooped elder and a child.</summary>
        static readonly string[] ReplayedPresets = { "fisher", "nan", "boy" };

        IRigScriptHost _host12, _host10;

        IRigScriptHost Host12
        {
            get
            {
                if (_host12 == null)
                {
                    _host12 = RigScriptHostFactory.Create();
                    CharacterSkinExtractor.Load9ForSkins(_host12, CharacterRigKit.Rig12);   // as a skin bake loads it
                }
                return _host12;
            }
        }

        IRigScriptHost Host10
        {
            get
            {
                if (_host10 == null)
                {
                    _host10 = RigScriptHostFactory.Create();
                    CharacterSkinExtractor.Load9(_host10, CharacterRigKit.Rig10);
                }
                return _host10;
            }
        }

        [OneTimeTearDown]
        public void Dispose()
        {
            _host12?.Dispose();
            _host12 = null;
            _host10?.Dispose();
            _host10 = null;
        }

        static string G12 => CharacterRigKit.Rig12.GlobalName;
        static string G10 => CharacterRigKit.Rig10.GlobalName;

        static string ReadKit(CharacterRigKit kit, string kitRelative) =>
            File.ReadAllText(Path.Combine(kit.KitRoot, kitRelative));

        static string[] List(IRigScriptHost host, string arrayExpr) =>
            host.EvaluateString($"({arrayExpr}).join(',')").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        [Test]
        public void TheReaderLoadsRig12_WithItsStowCopy_AndOneHostHoldsOneRig()
        {
            IRigScriptHost host = Host12;
            Assert.AreSame(CharacterRigKit.Rig12, CharacterSkinExtractor.KitOf(host));
            Assert.AreEqual(CharacterRigKit.Rig12.RigName, host.EvaluateString(G12 + ".rig"));
            Assert.AreEqual(CharacterRigKit.Rig12.Revision, host.EvaluateString(G12 + ".revision"));
            Assert.IsTrue(CharacterSkinExtractor.HoldsClipAddOns(host), "the skin host did not take rig 12's stow copy");
            foreach (CharacterClipAddOn addOn in CharacterRigKit.Rig12.ClipAddOns)
                Assert.IsTrue(host.EvaluateBool(addOn.LoadedJs), $"{addOn} is not loaded: {addOn.LoadedJs}");
            Assert.Throws<InvalidOperationException>(() => CharacterSkinExtractor.Load9(host, CharacterRigKit.Rig10),
                "a host holding rig 12 took rig 10 as well");
            Assert.AreSame(CharacterRigKit.Rig12, CharacterRigKit.ForScriptPath(CharacterRigKit.Rig12.ScriptPath));
        }

        /// <summary>
        /// Every face state any clip shows has a face group: a state without one draws nothing (12.4's idleCap
        /// once showed eyes 'down', and no eyes were drawn while the cap was tugged), and the bake refuses it.
        /// Read for the three presets the trial bakes, over every clip the skin host plays.
        /// </summary>
        [Test]
        public void EveryFaceStateAClipShows_HasAFaceGroup()
        {
            var names = new StringBuilder();
            foreach (string n in CharacterSkinExtractor.ClipNames9(Host12)) names.Append(names.Length == 0 ? "" : ",").Append(Js(n));
            var problems = new List<string>();
            foreach (string preset in new[] { "fisher", "nan", "boy" })
            {
                string bad = Host12.EvaluateString(
                    "(function(){var G=" + G12 + ",GO=G.GROUP_ORDER,N=[" + names + "],o=[];" +
                    "for(var i=0;i<N.length;i++){var c=G.clip(N[i]," + Js(preset) + ");" +
                    "for(var t=0;t<c.tracks.length;t++){var f=c.tracks[t].face||{};" +
                    "for(var s in f)if(GO.indexOf(s+'.'+f[s])<0&&o.indexOf(N[i]+' '+s+'.'+f[s])<0)o.push(N[i]+' '+s+'.'+f[s]);}}" +
                    "return o.join(', ');})()");
                if (bad.Length > 0) problems.Add(preset + ": " + bad);
            }
            Assert.IsEmpty(problems, "clips show face states with no face group: " + string.Join("; ", problems));
        }

        [Test]
        public void TheSavedCharacterIsRig10sTwentyFields_SameNamesSameOrder()
        {
            string[] f12 = List(Host12, G12 + ".FIELDS");
            string[] f10 = List(Host10, G10 + ".FIELDS");
            Assert.AreEqual(SavedBuildFields, f12.Length, "rig 12 changed the saved character's field count");
            CollectionAssert.AreEqual(f10, f12, "rig 12's build fields are not rig 10's, in rig 10's order");
        }

        [Test]
        public void HeadSizeAndStanceArePersonData_NeverBuildFields()
        {
            string[] person = List(Host12, G12 + ".PERSON_FIELDS");
            CollectionAssert.AreEqual(PersonFields, person);
            string[] fields = List(Host12, G12 + ".FIELDS");
            foreach (string p in person)
                CollectionAssert.DoesNotContain(fields, p, $"'{p}' is a build field; it is person data");

            // The rig's build key (what a player build stores) is the twenty fields; a person row only adds a
            // tail after them, never a field inside.
            string key = Host12.EvaluateString($"{G12}.buildKey({G12}.normBuild('fisher'))");
            string fieldsJson = key.Split('|')[0].Substring("b:".Length);
            int keyFields = (int)Host12.EvaluateNumber($"Object.keys(JSON.parse({Js(fieldsJson)})).length");
            Assert.AreEqual(SavedBuildFields, keyFields, $"the build key carries {keyFields} fields: {key}");
        }

        [Test]
        public void EveryRig10OptionIdKeepsItsPlace_AndRig12OnlyAppends()
        {
            var problems = new List<string>();
            foreach (string field in List(Host10, G10 + ".FIELDS"))
            {
                if (!Host10.EvaluateBool($"Array.isArray({G10}.OPTIONS[{Js(field)}])")) continue;
                // Both hosts also hold the cast's own ramps (CharacterOutfits.CastRamps, e.g. 'drab'), installed
                // into each host's OPTIONS only (after the rig's own ids) and never offered by the rig: they are
                // not rig 10's ids, and on rig 12 they come after every id compared here.
                var castOnly = new HashSet<string>(StringComparer.Ordinal);
                foreach (CharacterOutfits.CastRamp r in CharacterOutfits.CastRamps)
                    if (r.Axis == field) castOnly.Add(r.Key);
                string[] o10 = Array.FindAll(List(Host10, $"{G10}.OPTIONS[{Js(field)}]"), id => !castOnly.Contains(id));
                string[] o12 = List(Host12, $"{G12}.OPTIONS[{Js(field)}]");
                for (int i = 0; i < o10.Length; i++)
                    if (i >= o12.Length || o12[i] != o10[i])
                        problems.Add($"{field}[{i}] is '{o10[i]}' in rig 10 and '{(i < o12.Length ? o12[i] : "missing")}' in rig 12");
            }
            Assert.IsEmpty(problems, "ids are append-only:\n  " + string.Join("\n  ", problems));

            CollectionAssert.DoesNotContain(List(Host12, G12 + ".OPTIONS.beard"), RetiredBeard,
                "the retired 'short' beard is offered again");
            string[] stances = List(Host12, G12 + ".PERSON_OPTIONS.stance");
            string[] retired = List(Host12, G12 + ".RETIRED.stance");
            CollectionAssert.AreEquivalent(RetiredStances, retired);
            foreach (string r in RetiredStances)
                CollectionAssert.DoesNotContain(stances, r, $"the retired stance '{r}' is offered again");
        }

        [Test]
        public void CastPalette_KeepsTheOriginalDeepAndBlack_AlongsideRig12sDefaults()
        {
            Assert.AreEqual("deep", Host12.EvaluateString($"{G12}.BUILDS.deckboss.skin"));
            Assert.AreEqual("jet", Host12.EvaluateString($"{G12}.BUILDS.deckboss.hair"));
            Assert.AreEqual(1, Array.FindAll(List(Host12, G12 + ".OPTIONS.skin"), s => s == "deep10").Length);
            foreach (var (field, table) in new[] { ("skin", "SKINS"), ("hair", "HAIRS") })
            {
                string original = $"{G10}.BUILDS.deckboss.{field}";
                string copy = $"{G12}.castPalette10.deckboss.{field}";
                Assert.AreEqual(Host10.EvaluateString($"{G10}.palettes.{table}[{original}].join(',')"),
                                Host12.EvaluateString($"{G12}.palettes.{table}[{copy}].join(',')"), field);
            }
        }

        [Test]
        public void Rig10sSkeletonAndEveryRig10Clip_AreKept()
        {
            string bones = "{0}.skeleton('fisher').map(function(b){{return b.id+'<'+b.parent;}})";
            CollectionAssert.AreEqual(List(Host10, string.Format(bones, G10)), List(Host12, string.Format(bones, G12)),
                "rig 12's bones are not rig 10's");

            var problems = new List<string>();
            foreach (string clip in List(Host10, $"Object.keys({G10}.ANIMS)"))
            {
                if (!Host12.EvaluateBool($"!!{G12}.ANIMS[{Js(clip)}]")) { problems.Add(clip + " is gone"); continue; }
                foreach (string k in new[] { "frames", "ms" })
                {
                    double a = Host10.EvaluateNumber($"{G10}.ANIMS[{Js(clip)}].{k}");
                    double b = Host12.EvaluateNumber($"{G12}.ANIMS[{Js(clip)}].{k}");
                    if (a != b) problems.Add($"{clip}.{k} {a} -> {b}");
                }
            }
            foreach (string clip in NewClips)
                if (!Host12.EvaluateBool($"!!{G12}.ANIMS[{Js(clip)}]")) problems.Add("new clip " + clip + " is missing");
            Assert.IsEmpty(problems, string.Join("\n  ", problems));
        }

        [Test]
        public void EveryPresetIsReadWithItsPersonRow_TheOneItsSidecarWasWrittenFrom()
        {
            CharacterRigKit kit = CharacterRigKit.Rig12;
            var problems = new List<string>();
            foreach (string preset in CharacterSkinExtractor.Presets9(Host12))
            {
                string sidecar = ReadKit(kit, kit.GameplayFile(preset));
                string fieldsJs = "[" + string.Join(",", Array.ConvertAll<string, string>(PersonFields, Js)) + "]";
                string[] want = Host12.EvaluateString(
                    $"(function(S,F){{return F.map(function(f){{return String(S.person[f]);}}).join(',');}})(({sidecar}),{fieldsJs})")
                    .Split(',');
                for (int i = 0; i < PersonFields.Length; i++)
                {
                    string f = PersonFields[i];
                    string have = Host12.EvaluateString($"String({G12}.normBuild({Js(preset)})[{Js(f)}])");
                    if (want[i] != have) problems.Add($"{preset}.{f}: sidecar {want[i]}, host {have}");
                }
                string head = Host12.EvaluateString($"String({G12}.normBuild({Js(preset)}).headSize)");
                if (head != DecidedHeadSize) problems.Add($"{preset} bakes at head size {head}, not {DecidedHeadSize}");
            }
            Assert.IsEmpty(problems, "the bake would not read rig 12 as its kit was written:\n  " + string.Join("\n  ", problems));
        }

        [Test]
        public void TheCommittedSidecarsClipPins_ReplayOnTheHost()
        {
            CharacterRigKit kit = CharacterRigKit.Rig12;
            foreach (string preset in ReplayedPresets)
            {
                string sidecar = ReadKit(kit, kit.GameplayFile(preset));
                // Every clip the sidecar pins (the skin host also holds the stow copy's clips, which the rig's
                // own sidecar does not carry), number for number at the rig's seven decimals.
                string first = Host12.EvaluateString(
                    "(function(S,H){var r=function(k,x){return typeof x==='number'?+" + G12 + ".R7(x):x;};" +
                    "var ks=Object.keys(S);for(var i=0;i<ks.length;i++)" +
                    "if(JSON.stringify(S[ks[i]],r)!==JSON.stringify(H[ks[i]],r))return ks[i];return '';})" +
                    $"(({sidecar}).clips,{G12}.gameplay({Js(preset)}).clips)");
                Assert.IsEmpty(first, $"{preset}: clip '{first}' on the host is not the committed sidecar's " +
                                      $"({kit.GameplayFile(preset)}). Is the person row laid on?");
            }
        }

        [Test]
        public void APersonRowWithARetiredOrUnknownId_IsRefused()
        {
            string json = ReadKit(CharacterRigKit.Rig12, CharacterRigKit.Rig12.PersonRowsFile);
            string mutate = $"(function(P){{P.builds.fisher.person.stance={Js(RetiredStances[1])};" +
                            $"P.builds.nan.person.headSize='enormous';return P;}})({json})";
            string problems = Host12.EvaluateString($"({CharacterPersonRows.InstallJs})({G12},{mutate},{Js(CharacterRigKit.Rig12.PresetTable)})");
            StringAssert.Contains("retired", problems);
            StringAssert.Contains("does not offer", problems);
            Assert.AreEqual("plain", Host12.EvaluateString($"{G12}.normBuild('fisher').stance"),
                "a refused install changed the host's rows");
        }

        /// <summary>
        /// The kit's two SHA256SUMS files hold for its text files (the rig, poses, checks, stow copy, data,
        /// builds and sidecars) on this checkout: the .gitattributes LF rule is what keeps them so. Renders are
        /// left out because a checkout without LFS objects holds pointers for them.
        /// </summary>
        [Test]
        public void TheKitsTextFiles_MatchItsChecksums()
        {
            string root = CharacterRigKit.Rig12.KitRoot;
            var problems = new List<string>();
            int held = 0;
            foreach (string sums in new[] { "SHA256SUMS.txt", "stow/SHA256SUMS.txt" })
            {
                string dir = Path.GetDirectoryName(Path.Combine(root, sums));
                foreach (string line in File.ReadAllLines(Path.Combine(root, sums)))
                {
                    string t = line.Trim();
                    if (t.Length < 66) continue;
                    string want = t.Substring(0, 64);
                    string rel = t.Substring(64).TrimStart(' ', '*');
                    string ext = Path.GetExtension(rel).ToLowerInvariant();
                    if (ext == ".png" || ext == ".gif") continue;
                    string path = Path.Combine(dir, rel);
                    if (!File.Exists(path)) { problems.Add(rel + " is missing"); continue; }
                    using (SHA256 sha = SHA256.Create())
                    {
                        string have = Hex(sha.ComputeHash(File.ReadAllBytes(path)));
                        if (have != want) problems.Add($"{rel}: {have.Substring(0, 12)} on disk, {want.Substring(0, 12)} in {sums}");
                        else held++;
                    }
                }
            }
            Assert.IsEmpty(problems, string.Join("\n  ", problems));
            Assert.Greater(held, 0, "no text file was checked: the sums files were not read");
        }

        static string Hex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        static string Js(string s) => "'" + s.Replace("\\", "\\\\").Replace("'", "\\'") + "'";
    }
}
