using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The one-shot cues (doors, the tavern, the store, home, the notebook, the camera): the clip-contact tracker
    /// the drawn figures report through, how a fired cue is voiced, the notebook's two signals, and the cues
    /// themselves as content (their takes, levels, ledger rows, and that every moment they name exists).
    /// </summary>
    public class OneShotCueTests
    {
        private const string Folder = "Assets/_Project/Audio/SFX/Indoor";
        private const string Ledger = "Assets/_Project/Audio/LICENSES.md";
        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        private static AudioClipSetDef Set()
        {
            var set = Resources.Load<AudioClipSetDef>("AudioClipSet");
            Assert.IsNotNull(set, "the clip set");
            Assert.IsNotNull(set.OneShots, "the clip set carries the OneShots block");
            return set;
        }

        // ---- the contact tracker ---------------------------------------------------------------------

        [TestCase(5, 6, 6, 24, true)]
        [TestCase(5, 9, 7, 24, true)]
        [TestCase(6, 6, 6, 24, false)]   // no move, no contact
        [TestCase(6, 9, 6, 24, false)]   // already past it
        [TestCase(22, 1, 0, 24, true)]   // came round again
        [TestCase(22, 1, 23, 24, true)]
        [TestCase(22, 1, 5, 24, false)]
        [TestCase(1, 3, 30, 24, false)]  // a frame the clip does not have
        public void Crossed_IsTheDrawnFramesBetween(int previous, int current, int contact, int frames, bool expected)
            => Assert.AreEqual(expected, ClipContacts.Crossed(previous, current, contact, frames));

        [Test]
        public void Tracker_PublishesOnTheContactFrameOnly_ForRegisteredClips()
        {
            ClipContacts.Clear();
            ClipContacts.Register("drinkSeated", 18);
            var heard = new List<FigureClipContact>();
            Action<FigureClipContact> on = e => heard.Add(e);
            EventBus.Subscribe(on);
            try
            {
                var t = new FigureClipTracker();
                for (int f = 0; f < 24; f++) t.Step("drinkSeated", f, 24, new Vector2(1f, 2f), 7);
                Assert.AreEqual(1, heard.Count, "one set-down a turn");
                Assert.AreEqual(18, heard[0].Frame);
                Assert.AreEqual("drinkSeated", heard[0].StateKey);
                Assert.AreEqual(new Vector2(1f, 2f), heard[0].Position);
                for (int f = 0; f < 24; f++) t.Step("drinkSeated", f, 24, Vector2.zero, 7);
                Assert.AreEqual(2, heard.Count, "and again the next turn");

                heard.Clear();
                var u = new FigureClipTracker();
                for (int f = 0; f < 24; f++) u.Step("cardsSeated", f, 24, Vector2.zero, 8);
                Assert.AreEqual(0, heard.Count, "a clip nobody listens to publishes nothing");

                var mid = new FigureClipTracker();
                mid.Step("drinkSeated", 20, 24, Vector2.zero, 9);
                Assert.AreEqual(0, heard.Count, "seen first past the contact: wait for the next time round");
                mid.Step("drinkSeated", 18, 24, Vector2.zero, 9);   // came round (20 -> 18 wraps through 18)
                Assert.AreEqual(1, heard.Count);
                var on18 = new FigureClipTracker();
                on18.Step("drinkSeated", 18, 24, Vector2.zero, 10);
                Assert.AreEqual(2, heard.Count, "seen first ON the contact counts");
            }
            finally
            {
                EventBus.Unsubscribe(on);
                ClipContacts.Clear();
            }
        }

        /// <summary>
        /// Two listeners heard the keeper's pour twice, 1.9 s apart. It was one pour: the keeper's pour task loops the
        /// barPour clip twice (BarKeeperActivity, LoopCycles 2), and each time round the jug tipped on the contact frame.
        /// A contact now says how many came before it in the run of the clip, and the pour sounds on the first only.
        /// Separate pours (a new run of the clip) each sound, and with two or three takes never the same take twice.
        /// </summary>
        [Test]
        public void TheKeepersPour_SoundsOncePerPour_HoweverOftenTheJugTipsInIt()
        {
            ClipContacts.Clear();
            ClipContacts.Register("barPour", 1);
            var heard = new List<FigureClipContact>();
            Action<FigureClipContact> on = e => heard.Add(e);
            EventBus.Subscribe(on);
            try
            {
                var t = new FigureClipTracker();
                for (int lap = 0; lap < 2; lap++)
                    for (int f = 0; f < 12; f++) t.Step("barPour", f, 12, Vector2.zero, 3);
                Assert.AreEqual(2, heard.Count, "the jug tips twice in one pour");
                Assert.AreEqual(0, heard[0].Repeat, "the first tip");
                Assert.AreEqual(1, heard[1].Repeat, "the second time round");
                t.Step("barPutDownJug", 0, 8, Vector2.zero, 3);   // a clip nobody listens to: the pour is over
                for (int f = 0; f < 12; f++) t.Step("barPour", f, 12, Vector2.zero, 3);
                Assert.AreEqual(0, heard[2].Repeat, "the next pour is a pour of its own");
            }
            finally
            {
                EventBus.Unsubscribe(on);
                ClipContacts.Clear();
            }

            OneShotCue pour = Array.Find(Set().OneShots.Cues, c => c.Id == "cue.keeper_pour");
            Assert.IsNotNull(pour);
            Assert.IsTrue(pour.FirstContactOnly, "the pour sounds on the first tip of a pour only");
            Assert.IsTrue(OneShotVoicing.AnswersRepeat(pour, 0));
            Assert.IsFalse(OneShotVoicing.AnswersRepeat(pour, 1), "not again the next time the clip comes round");
            Assert.That(pour.TakeCount, Is.InRange(1, 3), "one take now; two or three drop in with no code");

            foreach (int takes in new[] { 2, 3 })
            {
                OneShotCue c = Cue(takes);
                var v = new OneShotVoicing(1);
                OneShotTuning tuning = Tuning(c);
                int last = -1;
                var used = new HashSet<int>();
                for (int i = 0; i < 30; i++)
                {
                    Assert.IsTrue(v.TryVoice(tuning, 0, Vector2.zero, Vector2.zero, true, i * 10.0, out OneShotVoice voice));
                    Assert.AreNotEqual(last, voice.Take, $"{takes} takes: never the same twice running");
                    used.Add(voice.Take);
                    last = voice.Take;
                }
                Assert.AreEqual(takes, used.Count, $"{takes} takes: all heard");
            }
        }

        // ---- voicing ---------------------------------------------------------------------------------

        private static OneShotTuning Tuning(params OneShotCue[] cues) => new OneShotTuning { Seed = 5, Cues = cues };

        private static OneShotCue Cue(int takes, bool flat = false, float spacing = 0f, float from = 0f, string venue = "")
        {
            var clips = new AudioClip[takes];
            for (int i = 0; i < takes; i++) clips[i] = AudioClip.Create("t" + i, 64, 1, 44100, false);
            return new OneShotCue
            {
                Id = "cue.test", Moment = OneShotMoment.Interacted, Takes = clips, Gain = 0.5f, PitchJitter = 0.05f,
                GainJitter = 0.1f, MinSpacingSeconds = spacing, Flat = flat, FullMetres = 2f, EarshotMetres = 10f,
                FromMetres = from, InsideVenueId = venue,
            };
        }

        [Test]
        public void ATake_IsNeverPlayedTwiceRunning_AndTheSpreadIsSeededAndSmall()
        {
            OneShotTuning t = Tuning(Cue(2), Cue(3));
            var a = new OneShotVoicing(2);
            var b = new OneShotVoicing(2);
            int last = -1;
            for (int i = 0; i < 60; i++)
            {
                Assert.IsTrue(a.TryVoice(t, 1, Vector2.zero, Vector2.zero, true, i, out OneShotVoice v));
                Assert.IsTrue(b.TryVoice(t, 1, Vector2.zero, Vector2.zero, true, i, out OneShotVoice w));
                Assert.AreNotEqual(last, v.Take, "never the same take twice running");
                Assert.AreEqual(v.Take, w.Take, "deterministic");
                Assert.AreEqual(v.Pitch, w.Pitch);
                Assert.That(v.Pitch, Is.InRange(0.95f, 1.05f));
                Assert.That(v.Gain, Is.InRange(0.45f, 0.55f));
                last = v.Take;
            }
            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(a.TryVoice(t, 0, Vector2.zero, Vector2.zero, true, 100 + i, out OneShotVoice v));
                Assert.AreEqual(i % 2 == 0 ? v.Take : v.Take, v.Take);
            }
        }

        [Test]
        public void Spacing_Distance_TheRoom_AndFlat()
        {
            OneShotTuning t = Tuning(Cue(1, spacing: 0.5f), Cue(1, from: 8f), Cue(1, venue: "tavern.test"), Cue(1, flat: true));
            t.Cues[1].FullMetres = 8f;
            t.Cues[1].EarshotMetres = 24f;
            var v = new OneShotVoicing(4);
            Assert.IsTrue(v.TryVoice(t, 0, Vector2.zero, Vector2.zero, true, 0.0, out _));
            Assert.IsFalse(v.TryVoice(t, 0, Vector2.zero, Vector2.zero, true, 0.3, out _), "inside its spacing");
            Assert.IsTrue(v.TryVoice(t, 0, Vector2.zero, Vector2.zero, true, 0.6, out _));
            Assert.IsFalse(v.TryVoice(t, 0, Vector2.zero, new Vector2(11f, 0f), true, 5.0, out _), "past its earshot");
            Assert.IsTrue(v.TryVoice(t, 0, Vector2.zero, new Vector2(6f, 0f), true, 6.0, out OneShotVoice faded));
            Assert.That(faded.Gain, Is.LessThan(0.5f).And.GreaterThan(0f), "fades with distance");
            Assert.That(faded.Pan, Is.GreaterThan(-1f).And.LessThan(0f), "heard from its side (it is left of the listener)");

            Assert.IsFalse(v.TryVoice(t, 1, Vector2.zero, new Vector2(3f, 0f), true, 0.0, out _), "the far variant is silent near");
            Assert.IsTrue(v.TryVoice(t, 1, Vector2.zero, new Vector2(12f, 0f), true, 1.0, out _), "and heard far");

            Assert.IsFalse(v.TryVoice(t, 2, Vector2.zero, Vector2.zero, false, 0.0, out _), "stops at its room's walls");
            Assert.IsTrue(v.TryVoice(t, 2, Vector2.zero, Vector2.zero, true, 1.0, out _));

            Assert.IsTrue(v.TryVoice(t, 3, Vector2.zero, new Vector2(500f, 0f), false, 0.0, out OneShotVoice flat), "flat: no distance, no room");
            Assert.AreEqual(0f, flat.Pan);
            Assert.That(flat.Gain, Is.InRange(0.45f, 0.55f));
        }

        [Test]
        public void AGapGroup_SpacesEveryCueInIt_Unevenly_AndLeavesOthersAlone()
        {
            OneShotCue a = Cue(2), b = Cue(2), other = Cue(2);
            foreach (OneShotCue c in new[] { a, b }) { c.GapGroup = "room.test"; c.GroupGapSeconds = 5f; c.GroupGapJitterSeconds = 3f; }
            OneShotTuning t = Tuning(a, b, other);
            var v = new OneShotVoicing(3);
            Assert.IsTrue(v.TryVoice(t, 0, Vector2.zero, Vector2.zero, true, 0.0, out _));
            Assert.IsFalse(v.TryVoice(t, 1, Vector2.zero, Vector2.zero, true, 1.0, out _), "another cue of the group waits too");
            Assert.IsTrue(v.TryVoice(t, 2, Vector2.zero, Vector2.zero, true, 1.0, out _), "a cue outside the group does not");
            var gaps = new HashSet<double>();
            double now = 0.0, last = 0.0;
            for (int i = 0; i < 40; i++)
            {
                double opens = v.GroupOpensAt("room.test");
                Assert.That(opens - last, Is.InRange(5.0, 8.0 + 1e-6), "5 s plus up to 3 s");
                gaps.Add(Math.Round(opens - last, 3));
                Assert.IsFalse(v.TryVoice(t, i % 2, Vector2.zero, Vector2.zero, true, opens - 0.01, out _));
                now = opens;
                Assert.IsTrue(v.TryVoice(t, i % 2, Vector2.zero, Vector2.zero, true, now, out _));
                last = now;
            }
            Assert.Greater(gaps.Count, 20, "the gaps are uneven");
            var w = new OneShotVoicing(3);
            Assert.IsTrue(w.TryVoice(t, 0, Vector2.zero, Vector2.zero, true, 0.0, out _));
            Assert.AreEqual(new OneShotVoicing(3).GroupOpensAt("room.test"), double.NegativeInfinity);
            var x = new OneShotVoicing(3);
            Assert.IsTrue(x.TryVoice(t, 0, Vector2.zero, Vector2.zero, true, 0.0, out _));
            Assert.AreEqual(w.GroupOpensAt("room.test"), x.GroupOpensAt("room.test"), "seeded: the same every run");
        }

        [Test]
        public void TheTavernsMugs_ShareOneRoomGap_OfFiveToEightSeconds()
        {
            var mugs = Set().OneShots.Cues.Where(c => c.Takes.Any(k => k != null && k.name.StartsWith("mug_down"))).ToList();
            Assert.That(mugs.Count, Is.GreaterThanOrEqualTo(6));
            foreach (OneShotCue c in mugs)
            {
                Assert.AreEqual("tavern.mugs", c.GapGroup, c.Id);
                Assert.That(c.GroupGapSeconds, Is.InRange(5f, 8f), c.Id);
                Assert.That(c.GroupGapSeconds + c.GroupGapJitterSeconds, Is.InRange(5f, 8f), c.Id);
                Assert.That(c.GroupGapJitterSeconds, Is.GreaterThan(0f), $"{c.Id}: uneven");
                Assert.That(c.TakeCount, Is.GreaterThanOrEqualTo(4), $"{c.Id}: varied takes");
            }
        }

        /// <summary>A chair scrapes as a villager sits down or stands up in the tavern: on a frame inside the rig's
        /// 12-frame seat clips (the seat reached, the rise begun), inside the barroom only, sharing one room-wide gap.</summary>
        [Test]
        public void TheTavernsChairs_ScrapeOnTheSeatClips_InsideTheRoom_Sparsely()
        {
            var cues = Set().OneShots.Cues;
            OneShotCue sit = cues.Single(c => c.Id == "cue.chair_sit"), stand = cues.Single(c => c.Id == "cue.chair_stand");
            CollectionAssert.AreEqual(new[] { "sitDown" }, sit.Keys);
            CollectionAssert.AreEqual(new[] { "standUp" }, stand.Keys);
            foreach (OneShotCue c in new[] { sit, stand })
            {
                Assert.AreEqual(OneShotMoment.ClipContact, c.Moment, c.Id);
                Assert.That(c.ContactFrame, Is.InRange(1, 11), $"{c.Id}: inside the 12-frame clip");
                Assert.AreEqual("tavern.st_peters", c.InsideVenueId, c.Id);
                Assert.AreEqual("tavern.chairs", c.GapGroup, c.Id);
                Assert.That(c.GroupGapSeconds, Is.GreaterThan(0f), c.Id);
                Assert.That(c.TakeCount, Is.GreaterThanOrEqualTo(3), $"{c.Id}: varied takes");
                Assert.IsFalse(c.Flat, c.Id);
            }
            Assert.Greater(sit.ContactFrame, stand.ContactFrame, "sitting, the chair takes the weight late; standing, it is pushed back early");
        }

        // ---- the notebook's signals -----------------------------------------------------------------

        [Test]
        public void TheNotebook_SaysWhenItOpens_TurnsAPage_AndShuts()
        {
            var shown = new List<bool>();
            var turned = new List<bool>();
            Action<NotebookShown> s = e => shown.Add(e.Open);
            Action<NotebookPageTurned> p = e => turned.Add(e.ToTab);
            EventBus.Subscribe(s);
            EventBus.Subscribe(p);
            var host = new GameObject("[NotebookSoundTest]");
            NotebookPresenter book = host.AddComponent<NotebookPresenter>();
            try
            {
                book.WireContent(() => new List<QuestDef>(), () => new List<KnowledgePageDef>(),
                                 () => new List<NotebookNote>(), new InMemoryFlagStore());
                book.Open();
                Assert.AreEqual(new[] { true }, shown.ToArray(), "opened once");
                if (book.Tabs.Count > 1)
                {
                    book.SelectTab(book.TabIndex + 1);
                    Assert.AreEqual(new[] { true }, turned.ToArray(), "a tab turned, once");
                }
                book.Close();
                Assert.AreEqual(new[] { true, false }, shown.ToArray(), "then put away");
                book.SelectTab(0);
                Assert.That(turned.Count, Is.LessThanOrEqualTo(1), "a shut book turns no page you hear");
            }
            finally
            {
                EventBus.Unsubscribe(s);
                EventBus.Unsubscribe(p);
                Object.DestroyImmediate(host);
            }
        }

        // ---- the cues as content --------------------------------------------------------------------

        [Test]
        public void EveryCue_HasAnId_AMoment_AndMonoTakesThatAreCues()
        {
            OneShotTuning t = Set().OneShots;
            Assert.That(t.Cues.Length, Is.GreaterThanOrEqualTo(20));
            Assert.That(t.WorldVoices, Is.InRange(1, 4), "a small cap");
            var ids = new HashSet<string>();
            foreach (OneShotCue c in t.Cues)
            {
                Assert.IsTrue(ids.Add(c.Id), $"{c.Id}: ids are unique");
                StringAssert.StartsWith("cue.", c.Id);
                Assert.AreNotEqual(OneShotMoment.None, c.Moment, c.Id);
                Assert.That(c.TakeCount, Is.GreaterThan(0), c.Id);
                Assert.That(c.Gain, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), c.Id);
                foreach (AudioClip clip in c.Takes)
                {
                    Assert.IsNotNull(clip, $"{c.Id}: a take is missing");
                    Assert.AreEqual(1, clip.channels, $"{c.Id}: {clip.name} is mono");
                    Assert.AreEqual(44100, clip.frequency, $"{c.Id}: {clip.name} is 44.1 kHz");
                    Assert.LessOrEqual(clip.length, 3f, $"{c.Id}: {clip.name} is a cue, not a bed");
                    StringAssert.StartsWith(Folder + "/", AssetDatabase.GetAssetPath(clip), c.Id);
                }
                if (c.Flat) Assert.IsEmpty(c.InsideVenueId ?? "", $"{c.Id}: a flat cue names no room");
                else Assert.That(c.EarshotMetres, Is.GreaterThan(c.FullMetres), $"{c.Id}: a world cue fades with distance");
            }
        }

        private static float Max50(AudioClip clip, float gain)
        {
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
            var d = new float[clip.samples];
            Assert.IsTrue(clip.GetData(d, 0), clip.name);
            int w = Mathf.Max(1, clip.frequency / 20);
            double sum = 0, best = 0;
            for (int i = 0; i < d.Length; i++)
            {
                sum += d[i] * (double)d[i];
                if (i >= w) sum -= d[i - w] * (double)d[i - w];
                if (i >= w - 1) best = Math.Max(best, sum / w);
            }
            if (d.Length < w) best = sum / Math.Max(1, d.Length);
            return 20f * Mathf.Log10(Mathf.Max(1e-9f, (float)Math.Sqrt(Math.Max(0, best)) * gain));
        }

        /// <summary>How far every cue's loudest 50 ms (at the top of its jitter) sits under the conversation's
        /// ticks and the catch sting. The listening desk's balance (2026-12-17) set the cues where blind listeners
        /// preferred them; that put the notebook closing 4 dB under talk and a few cues over the sale chime,
        /// which plays only in the store, where the till cues keep their old level.</summary>
        private const float UnderTalkAndStingDb = 3f;

        [Test]
        public void EveryCue_SitsUnderTalk_AndTheCatchSting_AndNeverPassesFullScale()
        {
            AudioClipSetDef set = Set();
            float talk = Max50(set.TalkTick, set.TalkTicks.Gain);
            float sting = Max50(set.CatchSting, set.CatchStingGain);
            float under = Mathf.Min(talk, sting) - UnderTalkAndStingDb;
            foreach (OneShotCue c in set.OneShots.Cues)
            {
                Assert.LessOrEqual(c.Gain * (1f + c.GainJitter), 1f,
                    $"{c.Id}: gain {c.Gain} at the top of its jitter passes 1, where a voice stops getting louder: " +
                    "lift the take instead");
                foreach (AudioClip clip in c.Takes)
                {
                    float level = Max50(clip, c.Gain * (1f + c.GainJitter));
                    Assert.LessOrEqual(level, under,
                        $"{c.Id}: {clip.name} peaks {level:F1} dBFS (loudest 50 ms, at its top jitter) against {under:F1}: " +
                        $"{UnderTalkAndStingDb} dB under the quieter of talk {talk:F1} and the catch sting {sting:F1}");
                }
            }
        }

        /// <summary>
        /// The cues no scene of the desk heard took their sibling's change; none may come out louder than the
        /// nearer or bigger one beside it. Pairs are (never louder, than this), by each cue's loudest take.
        /// </summary>
        [Test]
        public void UnheardCues_AreNeverLouderThanTheirNearerOrBiggerSibling()
        {
            AudioClipSetDef set = Set();
            float Loudest(string id)
            {
                OneShotCue c = Array.Find(set.OneShots.Cues, x => x.Id == id);
                Assert.IsNotNull(c, id);
                float best = float.NegativeInfinity;
                foreach (AudioClip clip in c.Takes) best = Mathf.Max(best, Max50(clip, c.Gain));
                return best;
            }
            var pairs = new (string quieter, string louder)[]
            {
                ("cue.door_shut_far", "cue.door_shut_soft"),       // the same door, further off
                ("cue.mug_down_standing", "cue.mug_down_seated"),  // your own mug, set down standing or seated
                ("cue.mug_served", "cue.mug_down_seated"),         // the keeper's mug, never over your own
                ("cue.mug_served", "cue.mug_down_bar_cloth"),
                ("cue.notebook_open", "cue.cupboard"),             // the cupboard took the notebook's change; it is the bigger
            };
            foreach ((string quieter, string louder) in pairs)
            {
                float q = Loudest(quieter), l = Loudest(louder);
                Assert.LessOrEqual(q, l + 0.05f, $"{quieter} at {q:F1} dBFS is louder than {louder} at {l:F1}");
            }
        }

        [Test]
        public void EveryTake_HasAPreviewLedgerRow_AndEveryFileIsUsed_AndItIsSmall()
        {
            OneShotTuning t = Set().OneShots;
            string ledger = File.ReadAllText(Path.Combine(ProjectRoot, Ledger));
            var used = new HashSet<string>();
            foreach (OneShotCue c in t.Cues)
                foreach (AudioClip clip in c.Takes)
                    used.Add(Path.GetFileName(AssetDatabase.GetAssetPath(clip)));
            long bytes = 0;
            foreach (string f in Directory.GetFiles(Path.Combine(ProjectRoot, Folder)).Where(f => !f.EndsWith(".meta")))
            {
                string name = Path.GetFileName(f);
                Assert.IsTrue(used.Contains(name), $"{name} is in the folder but no cue plays it");
                int row = ledger.IndexOf("`SFX/Indoor/" + name + "`", StringComparison.Ordinal);
                Assert.GreaterOrEqual(row, 0, $"{name} has no row in LICENSES.md");
                int start = ledger.LastIndexOf('\n', row) + 1;
                int end = ledger.IndexOf('\n', row);
                string line = ledger.Substring(start, (end > 0 ? end : ledger.Length) - start);
                StringAssert.Contains("preview copy", line, $"{name}: its row says it is the preview copy");
                StringAssert.Contains("CC0", line, $"{name}: its row names its licence");
                foreach (string held in new[] { "455754", "35033", "564893", "751473", "264864", "580226", "370217", "220951" })
                    StringAssert.DoesNotContain("Freesound " + held + ")", line, $"{name}: held or not wired, not shipped");
                var info = new FileInfo(f);
                Assert.Greater(info.Length, 1024, $"{name}: an unfetched LFS pointer is not audio");
                bytes += info.Length;
            }
            Assert.LessOrEqual(bytes, 2L * 1024 * 1024, "the batch stays under about 2 MB");
        }

        [Test]
        public void EveryMomentACueNames_Exists()
        {
            OneShotTuning t = Set().OneShots;
            var places = new HashSet<string>(Resources.LoadAll<ScoreThemeDef>(AudioDirector.ScoreMusicFolder).Select(d => d.Id));
            var stations = new HashSet<string>(Resources.LoadAll<CookingStationDef>(CookingStationDef.ResourcesFolder).Select(d => d.Id));
            var knocks = new HashSet<string>(AssetDatabase.FindAssets("t:KnockDoorDef")
                .Select(g => AssetDatabase.LoadAssetAtPath<KnockDoorDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null).Select(d => d.Id));
            var skins = AssetDatabase.FindAssets("t:CharacterSkinDef", new[] { "Assets/_Project/Data/Characters/SkinNext" })
                .Select(g => AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null).ToList();
            Assert.IsNotEmpty(skins, "the rig-12 skins");
            foreach (OneShotCue c in t.Cues)
            {
                foreach (string key in c.Keys ?? new string[0])
                {
                    switch (c.Moment)
                    {
                        case OneShotMoment.PlaceEntered:
                        case OneShotMoment.SaleInPlace:
                            Assert.IsTrue(places.Contains(key), $"{c.Id}: no place tune {key}");
                            break;
                        case OneShotMoment.CookStarted:
                            Assert.IsTrue(stations.Contains(key), $"{c.Id}: no cooking station {key}");
                            break;
                        case OneShotMoment.Interacted:
                            Assert.IsTrue(knocks.Contains(key), $"{c.Id}: no knock door {key}");
                            break;
                        case OneShotMoment.DialogueOpened:
                            StringAssert.Contains("Id: " + key,
                                File.ReadAllText(Path.Combine(ProjectRoot, "Assets/_Project/Data/NPCs/NedLetter.asset")),
                                $"{c.Id}: the letter is not the speaker {key}");
                            break;
                        case OneShotMoment.ClipContact:
                            int drawn = 0;
                            foreach (CharacterSkinDef s in skins)
                            {
                                if (!s.TryGetClip(key, out CharacterSkinDef.SkinClip clip)) continue;
                                drawn++;
                                Assert.Less(c.ContactFrame, clip.FrameCount, $"{c.Id}: {s.name}'s {key} has {clip.FrameCount} frames");
                            }
                            Assert.Greater(drawn, 0, $"{c.Id}: no skin draws {key}");
                            break;
                    }
                }
                if (c.Moment == OneShotMoment.ClipContact)
                    Assert.AreEqual("tavern.st_peters", c.InsideVenueId, $"{c.Id}: the tavern's sounds stop at its walls");
            }
        }
    }
}
