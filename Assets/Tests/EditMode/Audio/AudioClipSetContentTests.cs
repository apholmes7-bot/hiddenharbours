using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Audio;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The audio lane's manifest slots as DATA. These tests are the gate on the
    /// FILES, not on the mix: every recording in
    /// <c>Assets/_Project/Audio/Resources/AudioClipSet.asset</c> has to be the shape the runtime
    /// assumes, has to be small enough to live in a public repository, and has to be able to name its
    /// licence.
    ///
    /// <para>The bars come from the charter and <c>docs/audio/foley-production-guide.md</c>:</para>
    /// <list type="bullet">
    ///   <item>mono, 44,100 Hz — the manifest's one standard, so nothing resamples at load,</item>
    ///   <item>a loop lasts at most 30 s and its wrap is CONTINUOUS: the sample step across the join is
    ///   no larger than the median step inside the loop, which is the only definition of "seamless"
    ///   that can be checked by a machine,</item>
    ///   <item>a one-shot lasts at most 3 s,</item>
    ///   <item>the committed audio stays under the per-PR byte ceiling,</item>
    ///   <item>every file has a row in <c>LICENSES.md</c>. The repository is public, so a clip whose
    ///   provenance is not written down is not shippable however good it sounds.</item>
    /// </list>
    ///
    /// <para>A NULL slot is not a failure — it is the honest state for a sound we have no
    /// correctly-licensed source for, and the procedural placeholder covers it. What the tests refuse
    /// is a slot going quietly empty after we filled it: <see cref="OnlyDocumentedSlotsAreHeldNull"/>
    /// pins the four we know about by name.</para>
    /// </summary>
    public class AudioClipSetContentTests
    {
        private const int RequiredHz = 44100;
        private const float LoopMaxSeconds = 30f;
        private const float OneShotMaxSeconds = 3f;
        private const long ByteCeiling = 6L * 1024 * 1024;   // the charter's per-PR audio ceiling

        /// <summary>A step below -80 dBFS is not a seam. It is the floor for the join comparison so a
        /// clip built over true silence, whose median interior step is zero, is not judged against
        /// zero.</summary>
        private const float SeamFloor = 1e-4f;

        /// <summary>Slots the runtime loops. Everything else in the set is a one-shot cue.</summary>
        private static readonly HashSet<string> LoopSlots = new HashSet<string>
        {
            "CalmBed", "Gulls", "HullRow", "OutboardEngine", "WindTell", "ModerateSeaBed", "RoughSeaBed",
            "RodCreakLoop", "PayoutTickLoop", "StrainGroanLoop", "ReelClickLoop", "SurfaceThrashLoop",
            "RainOnGround", "RainOnWater", "TavernHearth",
            "ShoreSand", "ShoreRocks", "SurfFar", "DockLapping", "Creek", "Hens", "MeadowWind",
        };

        /// <summary>The slots deliberately left empty — and they are empty for two different reasons.
        /// Two are UNSOURCED: no CC0 recording of oars working in water could be found (HullRow), and
        /// the home warmth waits for a score to sit inside (foley guide section 9; the catch sting has
        /// been filled with the owner's pick). CastEntry is the opposite case — it is ALREADY VOICED. FishingController
        /// publishes JuiceMomentCue(CastEntry) in the same call that emits Cast -> Waiting, which
        /// FishingAudioLogic turns into the real _splashDown recording; a clip in this slot would land
        /// on top of an identical hit rather than under it, so what it needs is a shared bus and a
        /// level, not a file. Filling one later is fine; emptying a filled one is not, which is what
        /// pinning the list by name catches.</summary>
        private static readonly HashSet<string> DocumentedHeldSlots = new HashSet<string>
        {
            "HullRow", "HomeWarmth", "CastEntry",
        };

        private const int ExpectedFilledSlots = 34;

        // ---- fixture ----------------------------------------------------------------------------

        private static AudioClipSetDef LoadSet()
        {
            var set = Resources.Load<AudioClipSetDef>("AudioClipSet");
            Assert.IsNotNull(set,
                "Resources.Load<AudioClipSetDef>(\"AudioClipSet\") found nothing. The asset must live at " +
                "Assets/_Project/Audio/Resources/AudioClipSet.asset — both audio players load it by that " +
                "name before they build their sources.");
            return set;
        }

        private static IEnumerable<FieldInfo> ClipFields()
        {
            return typeof(AudioClipSetDef)
                .GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(AudioClip));
        }

        /// <summary>Every slot that actually carries a recording, as (slot name, clip).</summary>
        private static List<(string Name, AudioClip Clip)> FilledSlots()
        {
            var set = LoadSet();
            // A slot whose guid no longer resolves comes back as Unity's "missing" reference, which
            // compares equal to null here — so a broken link reads as an empty slot and is caught by
            // OnlyDocumentedSlotsAreHeldNull rather than dying further down.
            return ClipFields()
                .Select(f => (Name: f.Name, Clip: (AudioClip)f.GetValue(set)))
                .Where(t => t.Clip != null)
                .ToList();
        }

        /// <summary>The songbird phrases (takes in the Outdoor block), as (name, clip).</summary>
        private static List<(string Name, AudioClip Clip)> GullCalls()
        {
            var set = LoadSet();
            var list = new List<(string Name, AudioClip Clip)>();
            if (set.GullCalls == null) return list;
            for (int i = 0; i < set.GullCalls.Length; i++) list.Add(("GullCalls[" + i + "]", set.GullCalls[i]));
            return list;
        }

        /// <summary>
        /// The gulls are separate calls, each its own short file cut from the gull bed with the bed's silence on
        /// both sides, so a call is played whole and never the same one twice running. Several, mono, short, and
        /// each starting and ending in silence (no click at the cut).
        /// </summary>
        [Test]
        public void TheGullCalls_AreSeveralShortSeparateCalls_EachCutInSilence()
        {
            var calls = GullCalls();
            Assert.That(calls.Count, Is.GreaterThanOrEqualTo(4), "a handful of calls, or the repeats show again");
            var files = new HashSet<string>();
            foreach (var (name, clip) in calls)
            {
                Assert.IsNotNull(clip, name + " is empty");
                Assert.IsTrue(files.Add(AssetDatabase.GetAssetPath(clip)), name + ": the same file twice");
                Assert.AreEqual(1, clip.channels, name + " is mono");
                Assert.That(clip.length, Is.InRange(0.3f, 4.5f), name + ": one call, not a bed");
                if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
                var d = new float[clip.samples];
                Assert.IsTrue(clip.GetData(d, 0), name);
                int edge = clip.frequency / 100;   // 10 ms
                float ends = 0f, peak = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                    if (i < edge || i >= d.Length - edge) ends = Mathf.Max(ends, Mathf.Abs(d[i]));
                }
                Assert.Less(ends, 0.003f, name + ": the first and last 10 ms are the bed's silence, faded");
                Assert.Less(peak, 0.9f, name + ": peaks " + peak);
            }
        }

        /// <summary>
        /// Two listeners heard one call as a piercing double squeal on the beach (gull_call_5): it is 6 dB down, and
        /// the calls are levelled by how loud the ear hears them (the loudest 400 ms, K-weighted, as momentary LUFS are
        /// measured), not by plain rms, so none stands out. The squeal stays under the rest rather than back up to them.
        /// </summary>
        [Test]
        public void TheGullCalls_SitTogetherByEar_AndTheSquealIsUnderTheRest()
        {
            var levels = new List<(string Name, double Lufs)>();
            foreach (var (name, clip) in GullCalls())
            {
                Assert.IsNotNull(clip, name);
                if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
                var d = new float[clip.samples];
                Assert.IsTrue(clip.GetData(d, 0), name);
                levels.Add((Path.GetFileName(AssetDatabase.GetAssetPath(clip)), MomentaryMaxLufs(d, clip.frequency)));
            }
            int squeal = levels.FindIndex(l => l.Name == "gull_call_5.ogg");
            Assert.GreaterOrEqual(squeal, 0, "the squealing call is still one of the calls");
            var rest = levels.Where((l, i) => i != squeal).Select(l => l.Lufs).OrderBy(v => v).ToList();
            double median = rest[rest.Count / 2];
            Debug.Log("[Audio test] gull calls, momentary LUFS: " + string.Join(", ", levels.Select(l => $"{l.Name} {l.Lufs:F1}")));
            foreach (var (name, lufs) in levels)
                Assert.That(lufs, Is.LessThanOrEqualTo(median + 1.0), name + " stands out above the others by ear");
            foreach (double v in rest) Assert.That(v, Is.GreaterThanOrEqualTo(median - 1.0), "the calls sit together");
            Assert.That(levels[squeal].Lufs, Is.LessThanOrEqualTo(median - 1.0), "the squeal is under the rest");
        }

        /// <summary>The loudest 400 ms of <paramref name="x"/>, K-weighted (BS.1770's two stages), as LUFS.</summary>
        private static double MomentaryMaxLufs(float[] x, int rate)
        {
            // Stage 1: the head's high shelf (+4 dB above about 1.7 kHz); stage 2: the 38 Hz high-pass.
            double w = 2 * Math.PI * 1681.9744509555319 / rate, A = Math.Pow(10, 3.99984385397 / 40), q = 0.7071752369554193;
            double al = Math.Sin(w) / (2 * q), c = Math.Cos(w), sa = 2 * Math.Sqrt(A) * al;
            double[] b1 = { A * ((A + 1) + (A - 1) * c + sa), -2 * A * ((A - 1) + (A + 1) * c), A * ((A + 1) + (A - 1) * c - sa) };
            double[] a1 = { (A + 1) - (A - 1) * c + sa, 2 * ((A - 1) - (A + 1) * c), (A + 1) - (A - 1) * c - sa };
            double w2 = 2 * Math.PI * 38.13547087602444 / rate, al2 = Math.Sin(w2) / (2 * 0.5003270373238773), c2 = Math.Cos(w2);
            double[] b2 = { (1 + c2) / 2, -(1 + c2), (1 + c2) / 2 };
            double[] a2 = { 1 + al2, -2 * c2, 1 - al2 };
            double[] y = Biquad(Biquad(x.Select(v => (double)v).ToArray(), b1, a1), b2, a2);
            int win = (int)(0.4 * rate);
            double sum = 0, best = 0;
            for (int i = 0; i < y.Length; i++)
            {
                sum += y[i] * y[i];
                if (i >= win) sum -= y[i - win] * y[i - win];
                best = Math.Max(best, sum);
            }
            return -0.691 + 10 * Math.Log10(Math.Max(1e-20, best / win));
        }

        private static double[] Biquad(double[] x, double[] b, double[] a)
        {
            var y = new double[x.Length];
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double v = (b[0] * x[i] + b[1] * x1 + b[2] * x2 - a[1] * y1 - a[2] * y2) / a[0];
                x2 = x1; x1 = x[i]; y2 = y1; y1 = v; y[i] = v;
            }
            return y;
        }

        private static List<(string Name, AudioClip Clip)> SongbirdPhrases()
        {
            var set = LoadSet();
            var list = new List<(string Name, AudioClip Clip)>();
            var phrases = set.Outdoor != null && set.Outdoor.Songbirds != null ? set.Outdoor.Songbirds.Phrases : null;
            if (phrases == null) return list;
            for (int i = 0; i < phrases.Length; i++) list.Add(("Outdoor.Songbirds.Phrases[" + i + "]", phrases[i]));
            return list;
        }

        private static float[] Samples(AudioClip clip, string slot)
        {
            if (clip.loadState != AudioDataLoadState.Loaded)
                Assert.IsTrue(clip.LoadAudioData(), $"{slot}: could not load the audio data for {clip.name}.");

            var data = new float[clip.samples * clip.channels];
            Assert.IsTrue(clip.GetData(data, 0), $"{slot}: AudioClip.GetData failed for {clip.name}.");

            var peak = 0f;
            for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            Assert.Greater(peak, 0f,
                $"{slot}: {clip.name} decoded to pure silence. A slot filled with silence is worse than a " +
                "null slot, because the placeholder no longer covers it.");

            return data;
        }

        // ---- the slot inventory -----------------------------------------------------------------

        [Test]
        public void SetHasThirtyEightSlots_OneForEachManifestRow()
        {
            Assert.AreEqual(38, ClipFields().Count(),
                "The manifest has 38 slots — 7 original director slots, 4 moments, the talk tick, 13 rod-fight slots, 3 sea/fog slots, and rain on the ground, rain on water, the hearth, and the six outdoor place loops (shore sand, shore rocks, far surf, dock lapping, creek, hens) and the wind in the grass; the songbirds are phrases in the Outdoor block, not a slot. AudioClipSetDef must " +
                "carry exactly one AudioClip field per slot.");
        }

        [Test]
        public void OnlyDocumentedSlotsAreHeldNull()
        {
            var set = LoadSet();
            var empty = ClipFields()
                .Where(f => (AudioClip)f.GetValue(set) == null)
                .Select(f => f.Name)
                .ToList();

            var undocumented = empty.Where(n => !DocumentedHeldSlots.Contains(n)).ToList();
            Assert.IsEmpty(undocumented,
                "These slots are empty but are not among the ones we documented as held: " +
                string.Join(", ", undocumented) +
                ". Either slot a correctly-licensed clip, or say so in LICENSES.md and add the slot to " +
                "DocumentedHeldSlots — an empty slot is honest only when it is written down.");

            Assert.GreaterOrEqual(ClipFields().Count() - empty.Count, ExpectedFilledSlots,
                $"The lane has shipped {ExpectedFilledSlots} filled slots; this build has " +
                $"{ClipFields().Count() - empty.Count}. A slot does not go back to null without a " +
                "reason written down here and in LICENSES.md.");
        }

        [Test]
        public void CatchStingSlot_CarriesTheOwnersRecording_AtATunedLevel()
        {
            var set = LoadSet();
            Assert.IsNotNull(set.CatchSting,
                "CatchSting is empty again. The owner picked the warm pluck for the landed-and-shown moment " +
                "(SFX/catch_sting.wav, LICENSES.md row 24); without it the procedural beep comes back.");
            Assert.AreEqual("catch_sting", set.CatchSting.name, "the slot holds SFX/catch_sting.wav");
            Assert.That(set.CatchStingGain, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f),
                "CatchStingGain is the sting's level on the SFX bus: above zero or it is silent, at most 1.");
            Assert.That(set.CatchStingMinGapSeconds, Is.GreaterThan(0f).And.LessThan(set.CatchSting.length),
                "the gap collapses one haul's FishCaught events into one sting; it must be shorter than the " +
                "sting itself, or two separate catches in a row would lose their second.");
        }

        [Test]
        public void TalkTickSlot_CarriesTheSoftTick_ShortAndTuned()
        {
            var set = LoadSet();
            Assert.IsNotNull(set.TalkTick,
                "TalkTick is empty: the bubbles fill in silence again (SFX/talk_tick.wav, LICENSES.md row 25).");
            Assert.AreEqual("talk_tick", set.TalkTick.name, "the slot holds SFX/talk_tick.wav (a stable name the " +
                                                            "full original replaces the preview under)");
            Assert.LessOrEqual(set.TalkTick.length, 0.15f, "a tick, not a word: about every third letter at " +
                                                          "42 characters a second is 0.07-0.09 s apart");

            TalkTickTuning t = set.TalkTicks;
            Assert.IsNotNull(t, "the clip set carries the TalkTicks tuning");
            Assert.That(t.Gain, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), "the conversation's ticks are heard");
            Assert.That(t.OverheardGain, Is.GreaterThan(0f).And.LessThan(1f),
                "overheard talk is heard, and quieter than the conversation the player is in");
            Assert.That(t.InnerVoiceGain, Is.LessThan(t.OverheardGain),
                "the player's own thoughts are quieter than a villager overheard, or silent");
            Assert.That(t.PitchLow, Is.GreaterThan(0f).And.LessThan(t.PitchHigh),
                "villagers are spread over a real pitch range");
            Assert.That(t.CharactersPerTick, Is.InRange(2.5f, 4.5f), "about every third letter, as auditioned");
            Assert.That(t.MinSpacingSeconds, Is.GreaterThan(0f), "a long frame gives one tick, never a burst");
            Assert.That(t.OverheardMinSpacingSeconds, Is.GreaterThan(t.MinSpacingSeconds),
                "several bubbles filling at once share one slower cap");
        }

        [Test]
        public void Songbirds_AreEightSeparatePhrases_MonoShortAndDistinct()
        {
            var phrases = SongbirdPhrases();
            Assert.AreEqual(8, phrases.Count, "the eight phrases the sound director picked, one take each");
            var names = new HashSet<string>();
            foreach (var (name, clip) in phrases)
            {
                Assert.IsNotNull(clip, $"{name}: an empty phrase");
                Assert.IsTrue(names.Add(clip.name), $"{name}: {clip.name} twice — the takes are distinct");
                Assert.AreEqual(1, clip.channels, $"{name}: mono");
                Assert.AreEqual(RequiredHz, clip.frequency, $"{name}: {RequiredHz} Hz");
                Assert.That(clip.length, Is.InRange(1f, 10f), $"{name}: a phrase, not a bed");
                StringAssert.StartsWith("Assets/_Project/Audio/Ambient/Songbirds/", AssetDatabase.GetAssetPath(clip), name);
                Samples(clip, name);
            }
        }

        // ---- the shape the runtime assumes ------------------------------------------------------

        [Test]
        public void EveryFilledSlot_IsMonoAt44100Hz()
        {
            foreach (var (name, clip) in FilledSlots())
            {
                Assert.AreEqual(1, clip.channels,
                    $"{name}: {clip.name} has {clip.channels} channels. The manifest is mono — a stereo " +
                    "source carries its own width and fights the positional mix.");
                Assert.AreEqual(RequiredHz, clip.frequency,
                    $"{name}: {clip.name} is {clip.frequency} Hz, not {RequiredHz} Hz.");
                Assert.Greater(clip.samples, 0, $"{name}: {clip.name} has no samples.");
            }
        }

        [Test]
        public void LoopSlots_AreShortEnoughToLoop()
        {
            foreach (var (name, clip) in FilledSlots().Where(t => LoopSlots.Contains(t.Name)))
                Assert.LessOrEqual(clip.length, LoopMaxSeconds,
                    $"{name}: {clip.name} is {clip.length:F2} s. A bed longer than {LoopMaxSeconds} s is " +
                    "memory we are not spending on a sound the player hears as a loop anyway.");
        }

        [Test]
        public void OneShotSlots_AreShortEnoughToBeCues()
        {
            foreach (var (name, clip) in FilledSlots().Where(t => !LoopSlots.Contains(t.Name)))
                Assert.LessOrEqual(clip.length, OneShotMaxSeconds,
                    $"{name}: {clip.name} is {clip.length:F2} s. A cue that outlasts {OneShotMaxSeconds} s " +
                    "stops reading as a response to the thing that fired it.");
        }

        // ---- the seam ---------------------------------------------------------------------------

        [Test]
        public void LoopSlots_WrapWithoutAStep()
        {
            foreach (var (name, clip) in FilledSlots().Where(t => LoopSlots.Contains(t.Name)))
            {
                var data = Samples(clip, name);
                Assert.Greater(data.Length, 2, $"{name}: too few samples to have a seam.");

                var join = Mathf.Abs(data[0] - data[data.Length - 1]);

                var steps = new float[data.Length - 1];
                for (int i = 1; i < data.Length; i++) steps[i - 1] = Mathf.Abs(data[i] - data[i - 1]);
                Array.Sort(steps);
                var median = steps[steps.Length / 2];

                Assert.LessOrEqual(join, Mathf.Max(median, SeamFloor),
                    $"{name}: {clip.name} steps {join:E3} across the loop join but only {median:E3} " +
                    "between neighbouring samples inside it. That step is the click the player hears " +
                    "every time the bed wraps.");
            }
        }

        // ---- what a public repository costs -----------------------------------------------------

        [Test]
        public void CommittedAudioStaysUnderTheByteCeiling()
        {
            long total = 0;
            foreach (var (name, clip) in FilledSlots().Concat(SongbirdPhrases()).Concat(GullCalls()))
            {
                var assetPath = AssetDatabase.GetAssetPath(clip);
                Assert.IsNotEmpty(assetPath, $"{name}: {clip.name} has no asset path.");

                var full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
                var info = new FileInfo(full);
                Assert.IsTrue(info.Exists, $"{name}: {assetPath} is not on disk.");

                // An unfetched Git LFS pointer is a ~130-byte text file. Without this the byte total
                // would pass by being empty, which is the most comfortable way for a test to say nothing.
                Assert.Greater(info.Length, 4096,
                    $"{name}: {assetPath} is only {info.Length} bytes — that is an unfetched LFS pointer, " +
                    "not audio. Run `git lfs pull` before trusting anything else in this fixture.");

                total += info.Length;
            }

            Assert.LessOrEqual(total, ByteCeiling,
                $"The committed audio is {total / 1024f / 1024f:F3} MB against a " +
                $"{ByteCeiling / 1024 / 1024} MB ceiling. Every byte here is redistributed to everyone " +
                "who clones a public repository.");
        }

        // ---- provenance -------------------------------------------------------------------------

        [Test]
        public void Credits_CoverEveryAttributionInTheLedger()
        {
            string text = Resources.Load<TextAsset>("Credits").text.Replace("\r", "");
            StringAssert.StartsWith(HiddenHarbours.UI.ShellStrings.GameTitle + "\n", text);
            var sections = text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            var credited = new HashSet<int>();
            foreach (var line in File.ReadLines("Assets/_Project/Audio/LICENSES.md"))
            {
                var cells = line.Split('|').Select(s => s.Trim()).ToArray();
                if (cells.Length < 3 || !int.TryParse(cells[1], out int id)) continue;
                // The truck table uses a shorter layout. Only CC0 and original work are exempt.
                int licence = cells.Length == 7 ? 4 : 7;
                string terms = cells[licence];
                if (terms.StartsWith("[CC0 ") || terms.StartsWith("Original work of the project")) continue;

                string row = "(row " + id + ")";
                string section = sections.SingleOrDefault(s => s.Contains(row));
                Assert.IsNotNull(section, "Add the attribution and edits for " + cells[2] + " " + row);
                Assert.IsTrue(credited.Add(id), "Duplicate attribution " + row);
                var source = Link(cells[licence == 4 ? 3 : 4]);
                var rights = Link(terms);
                string author = licence == 4
                    ? cells[3].Split(new[] { " by " }, StringSplitOptions.None)[1].Split(',')[0]
                    : cells[6];
                string title = source.label.EndsWith(".mp3") ? Path.GetFileNameWithoutExtension(source.label) : source.label;
                foreach (var required in new[] { author, title, source.url, rights.label, rights.url })
                    StringAssert.Contains(required, section, row);
                if (id == 21)
                    foreach (string edit in new[] { "trimmed", "mono", "70 Hz", "60 ms crossfade", "-12 dBFS", "Vorbis" })
                        StringAssert.Contains(edit, section, row);
                if (id == 75) StringAssert.Contains("cut and levelled", section, row);
            }
            CollectionAssert.IsSubsetOf(new[] { 21, 75 }, credited, "Missing CC BY rows or changed ledger layout.");

            static (string label, string url) Link(string cell)
            {
                var link = System.Text.RegularExpressions.Regex.Match(cell, @"\[([^\]]+)\]\(([^)]+)\)");
                Assert.IsTrue(link.Success, "Missing ledger link in " + cell);
                return (link.Groups[1].Value, link.Groups[2].Value);
            }
        }

        [Test]
        public void EveryFilledSlot_HasALicenceRow()
        {
            const string ledger = "Assets/_Project/Audio/LICENSES.md";
            var full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ledger);
            Assert.IsTrue(File.Exists(full), $"{ledger} is missing. It is the attribution ledger; " +
                                             "without it none of these files may be redistributed.");

            var text = File.ReadAllText(full);
            foreach (var (name, clip) in FilledSlots().Concat(SongbirdPhrases()).Concat(GullCalls()))
            {
                var file = Path.GetFileName(AssetDatabase.GetAssetPath(clip));
                Assert.IsTrue(text.Contains(file),
                    $"{name}: {file} has no row in {ledger}. A file without a row does not merge — the " +
                    "repository is public, so every committed byte is redistributed under some licence " +
                    "and we have to be able to name it.");
            }

            // The talk tick is Freesound's preview copy, not the full original: the row has to say so,
            // so the original can replace it under the same name.
            int row = text.IndexOf("`SFX/talk_tick.wav`", StringComparison.Ordinal);
            Assert.GreaterOrEqual(row, 0, "LICENSES.md has no row for SFX/talk_tick.wav");
            int end = text.IndexOf('\n', row);
            string line = end > row ? text.Substring(row, end - row) : text.Substring(row);
            StringAssert.Contains("preview copy", line, "the talk tick's row must say it is the preview, not the original");
            StringAssert.Contains("CC0", line, "the talk tick's row names its licence");
            StringAssert.Contains("759826", line, "the talk tick's row names its Freesound item");
        }
    }
}
