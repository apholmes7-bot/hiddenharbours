using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using HiddenHarbours.Tools.RigBaking;

namespace HiddenHarbours.Tests.RigBaking
{
    public class CharacterRig13KitTests
    {
        const int SavedBuildFields = 20;

        static readonly string[] PersonFields = { "headSize", "stance", "footwear", "eyeHeight", "eyeSpacing", "mouthHeight" };

        static readonly string[] RetiredStances = { "upright", "pockets" };

        const string RetiredBeard = "short";

        const string DecidedHeadSize = "big";

        static readonly string[] NewClips = { "idleStretch", "idleCap", "idleBounce", "walkStooped", "stanceIn", "stanceOut" };

        static readonly string[] ReplayedPresets = { "fisher", "nan", "boy" };

        IRigScriptHost _host13, _host10;

        IRigScriptHost Host13
        {
            get
            {
                if (_host13 == null)
                {
                    _host13 = RigScriptHostFactory.Create();
                    CharacterSkinExtractor.Load9ForSkins(_host13, CharacterRigKit.Rig13);   // as a skin bake loads it
                }
                return _host13;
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
            _host13?.Dispose();
            _host13 = null;
            _host10?.Dispose();
            _host10 = null;
        }

        static string G13 => CharacterRigKit.Rig13.GlobalName;
        static string G10 => CharacterRigKit.Rig10.GlobalName;

        static string ReadKit(CharacterRigKit kit, string kitRelative) =>
            File.ReadAllText(Path.Combine(kit.KitRoot, kitRelative));

        static string[] List(IRigScriptHost host, string arrayExpr) =>
            host.EvaluateString($"({arrayExpr}).join(',')").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        [Test]
        public void AddOns_LoadBeforePoses_AndUnusedSetsStayOut()
        {
            Assert.IsTrue(Host13.EvaluateBool("typeof CharacterIso13.dressForWeather==='function'"));
            Assert.AreEqual(21, Host13.EvaluateNumber("CharacterIso13.RIDE.names().length"), "seven for each of three machines");
            Assert.AreEqual(61 + 21, Host13.EvaluateNumber("CharacterIso13.LIFE.names().length"));
            var clips = CharacterSkinExtractor.ClipNames9(Host13);
            CollectionAssert.Contains(clips, "carryBucketWalk");
            CollectionAssert.DoesNotContain(clips, "crewSet");
            CollectionAssert.DoesNotContain(clips, "danceHoldLead");
            CollectionAssert.DoesNotContain(clips, "ride_bike_sit", "only the player's figures carry the rider's clips");
        }

        [Test]
        public void TheReaderLoadsRig13_WithItsStowCopy_AndOneHostHoldsOneRig()
        {
            IRigScriptHost host = Host13;
            Assert.AreSame(CharacterRigKit.Rig13, CharacterSkinExtractor.KitOf(host));
            Assert.AreEqual(CharacterRigKit.Rig13.RigName, host.EvaluateString(G13 + ".rig"));
            Assert.AreEqual(CharacterRigKit.Rig13.Revision, host.EvaluateString(G13 + ".revision"));
            Assert.IsTrue(CharacterSkinExtractor.HoldsClipAddOns(host), "the skin host did not take rig 13's stow copy");
            foreach (CharacterClipAddOn addOn in CharacterRigKit.Rig13.ClipAddOns)
                Assert.IsTrue(host.EvaluateBool(addOn.LoadedJs), $"{addOn} is not loaded: {addOn.LoadedJs}");
            Assert.Throws<InvalidOperationException>(() => CharacterSkinExtractor.Load9(host, CharacterRigKit.Rig10),
                "a host holding rig 13 took rig 10 as well");
            Assert.AreSame(CharacterRigKit.Rig13, CharacterRigKit.ForScriptPath(CharacterRigKit.Rig13.ScriptPath));
        }

        [Test]
        public void EveryFaceStateAClipShows_HasAFaceGroup()
        {
            var names = new StringBuilder();
            foreach (string n in CharacterSkinExtractor.ClipNames9(Host13)) names.Append(names.Length == 0 ? "" : ",").Append(Js(n));
            var problems = new List<string>();
            foreach (string preset in new[] { "fisher", "nan", "boy" })
            {
                string bad = Host13.EvaluateString(
                    "(function(){var G=" + G13 + ",GO=G.GROUP_ORDER,N=[" + names + "],o=[];" +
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
            string[] f13 = List(Host13, G13 + ".FIELDS");
            string[] f10 = List(Host10, G10 + ".FIELDS");
            Assert.AreEqual(SavedBuildFields, f13.Length, "rig 13 changed the saved character's field count");
            CollectionAssert.AreEqual(f10, f13, "rig 13's build fields are not rig 10's, in rig 10's order");
        }

        [Test]
        public void HeadSizeAndStanceArePersonData_NeverBuildFields()
        {
            string[] person = List(Host13, G13 + ".PERSON_FIELDS");
            CollectionAssert.AreEqual(PersonFields, person);
            string[] fields = List(Host13, G13 + ".FIELDS");
            foreach (string p in person)
                CollectionAssert.DoesNotContain(fields, p, $"'{p}' is a build field; it is person data");

            string key = Host13.EvaluateString($"{G13}.buildKey({G13}.normBuild('fisher'))");
            string fieldsJson = key.Split('|')[0].Substring("b:".Length);
            int keyFields = (int)Host13.EvaluateNumber($"Object.keys(JSON.parse({Js(fieldsJson)})).length");
            Assert.AreEqual(SavedBuildFields, keyFields, $"the build key carries {keyFields} fields: {key}");
        }

        [Test]
        public void EveryRig10OptionIdKeepsItsPlace_AndRig13OnlyAppends()
        {
            var problems = new List<string>();
            foreach (string field in List(Host10, G10 + ".FIELDS"))
            {
                if (!Host10.EvaluateBool($"Array.isArray({G10}.OPTIONS[{Js(field)}])")) continue;
                var castOnly = new HashSet<string>(StringComparer.Ordinal);
                foreach (CharacterOutfits.CastRamp r in CharacterOutfits.CastRamps)
                    if (r.Axis == field) castOnly.Add(r.Key);
                string[] o10 = Array.FindAll(List(Host10, $"{G10}.OPTIONS[{Js(field)}]"), id => !castOnly.Contains(id));
                string[] o13 = List(Host13, $"{G13}.OPTIONS[{Js(field)}]");
                for (int i = 0; i < o10.Length; i++)
                    if (i >= o13.Length || o13[i] != o10[i])
                        problems.Add($"{field}[{i}] is '{o10[i]}' in rig 10 and '{(i < o13.Length ? o13[i] : "missing")}' in rig 13");
            }
            Assert.IsEmpty(problems, "ids are append-only:\n  " + string.Join("\n  ", problems));

            CollectionAssert.DoesNotContain(List(Host13, G13 + ".OPTIONS.beard"), RetiredBeard,
                "the retired 'short' beard is offered again");
            string[] stances = List(Host13, G13 + ".PERSON_OPTIONS.stance");
            string[] retired = List(Host13, G13 + ".RETIRED.stance");
            CollectionAssert.AreEquivalent(RetiredStances, retired);
            foreach (string r in RetiredStances)
                CollectionAssert.DoesNotContain(stances, r, $"the retired stance '{r}' is offered again");
        }

        [Test]
        public void CastPalette_KeepsTheOriginalDeepAndBlack_AlongsideRig13sDefaults()
        {
            Assert.AreEqual("deep", Host13.EvaluateString($"{G13}.BUILDS.deckboss.skin"));
            Assert.AreEqual("black", Host13.EvaluateString($"{G13}.BUILDS.deckboss.hair"));
            Assert.AreEqual(1, Array.FindAll(List(Host13, G13 + ".OPTIONS.skin"), s => s == "deep10").Length);
            foreach (var (field, table) in new[] { ("skin", "SKINS"), ("hair", "HAIRS") })
            {
                string original = $"{G10}.BUILDS.deckboss.{field}";
                string copy = $"{G13}.castPalette10.deckboss.{field}";
                Assert.AreEqual(Host10.EvaluateString($"{G10}.palettes.{table}[{original}].join(',')"),
                                Host13.EvaluateString($"{G13}.palettes.{table}[{copy}].join(',')"), field);
            }
        }

        [Test]
        public void Rig10sSkeletonAndEveryRig10Clip_AreKept()
        {
            string bones = "{0}.skeleton('fisher').map(function(b){{return b.id+'<'+b.parent;}})";
            CollectionAssert.AreEqual(List(Host10, string.Format(bones, G10)), List(Host13, string.Format(bones, G13)),
                "rig 13's bones are not rig 10's");

            var problems = new List<string>();
            foreach (string clip in List(Host10, $"Object.keys({G10}.ANIMS)"))
            {
                if (!Host13.EvaluateBool($"!!{G13}.ANIMS[{Js(clip)}]")) { problems.Add(clip + " is gone"); continue; }
                foreach (string k in new[] { "frames", "ms" })
                {
                    double a = Host10.EvaluateNumber($"{G10}.ANIMS[{Js(clip)}].{k}");
                    double b = Host13.EvaluateNumber($"{G13}.ANIMS[{Js(clip)}].{k}");
                    if (a != b) problems.Add($"{clip}.{k} {a} -> {b}");
                }
            }
            foreach (string clip in NewClips)
                if (!Host13.EvaluateBool($"!!{G13}.ANIMS[{Js(clip)}]")) problems.Add("new clip " + clip + " is missing");
            Assert.IsEmpty(problems, string.Join("\n  ", problems));
        }

        [Test]
        public void EveryPresetIsReadWithItsPersonRow_TheOneItsSidecarWasWrittenFrom()
        {
            CharacterRigKit kit = CharacterRigKit.Rig13;
            var problems = new List<string>();
            foreach (string preset in CharacterSkinExtractor.Presets9(Host13))
            {
                string sidecar = ReadKit(kit, kit.GameplayFile(preset));
                string fieldsJs = "[" + string.Join(",", Array.ConvertAll<string, string>(PersonFields, Js)) + "]";
                string[] want = Host13.EvaluateString(
                    $"(function(S,F){{return F.map(function(f){{return String(S.person[f]|| (f==='footwear'?'auto':'mid'));}}).join(',');}})(({sidecar}),{fieldsJs})")
                    .Split(',');
                for (int i = 0; i < PersonFields.Length; i++)
                {
                    string f = PersonFields[i];
                    string have = Host13.EvaluateString($"String({G13}.normBuild({Js(preset)})[{Js(f)}])");
                    if (want[i] != have) problems.Add($"{preset}.{f}: sidecar {want[i]}, host {have}");
                }
                string head = Host13.EvaluateString($"String({G13}.normBuild({Js(preset)}).headSize)");
                if (head != DecidedHeadSize) problems.Add($"{preset} bakes at head size {head}, not {DecidedHeadSize}");
            }
            Assert.IsEmpty(problems, "the bake would not read rig 13 as its kit was written:\n  " + string.Join("\n  ", problems));
        }

        [Test]
        public void TheCommittedSidecarsClipPins_ReplayOnTheHost()
        {
            CharacterRigKit kit = CharacterRigKit.Rig13;
            foreach (string preset in ReplayedPresets)
            {
                string sidecar = ReadKit(kit, kit.GameplayFile(preset));
                string first = Host13.EvaluateString(
                    "(function(S,H){var r=function(k,x){return typeof x==='number'?+" + G13 + ".R7(x):x;};" +
                    "var ks=Object.keys(S);for(var i=0;i<ks.length;i++)" +
                    "if(JSON.stringify(S[ks[i]],r)!==JSON.stringify(H[ks[i]],r))return ks[i];return '';})" +
                    $"(({sidecar}).clips,{G13}.gameplay({Js(preset)}).clips)");
                Assert.IsEmpty(first, $"{preset}: clip '{first}' on the host is not the committed sidecar's " +
                                      $"({kit.GameplayFile(preset)}). Is the person row laid on?");
            }
        }

        [Test]
        public void APersonRowWithARetiredOrUnknownId_IsRefused()
        {
            string json = ReadKit(CharacterRigKit.Rig13, CharacterRigKit.Rig13.PersonRowsFile);
            string mutate = $"(function(P){{P.builds.fisher.person.stance={Js(RetiredStances[1])};" +
                            $"P.builds.nan.person.headSize='enormous';return P;}})({json})";
            string problems = Host13.EvaluateString($"({CharacterPersonRows.InstallJs})({G13},{mutate},{Js(CharacterRigKit.Rig13.PresetTable)})");
            StringAssert.Contains("retired", problems);
            StringAssert.Contains("does not offer", problems);
            Assert.AreEqual("plain", Host13.EvaluateString($"{G13}.normBuild('fisher').stance"),
                "a refused install changed the host's rows");
        }

        [Test]
        public void TheKitsTextFiles_MatchItsChecksums()
        {
            string root = CharacterRigKit.Rig13.KitRoot;
            var problems = new List<string>();
            int held = 0;
            foreach (string sums in new[] { "SHA256SUMS.txt" })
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
                        if (have != want) problems.Add($"{rel}: {have.Substring(0, 13)} on disk, {want.Substring(0, 13)} in {sums}");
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
