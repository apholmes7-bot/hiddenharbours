using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// Talk as the bubble fills (<see cref="TalkTickVoicing"/>): each villager's pitch is their own and the
    /// same every session, a line ticks about every third letter at the shipped cadence, a long frame or a
    /// crowd of bubbles never machine-guns, overheard talk is quieter, and the player's thoughts are quieter
    /// still. The fill itself is the real <see cref="DialogueTypewriter"/>, so the rate is measured against
    /// what the bubbles actually publish.
    /// </summary>
    public class TalkTickLogicTests
    {
        private const string Line = "Morning. Tide's turning, so mind the wharf.";
        private const float Frame = 1f / 60f;

        private static TalkTickTuning Tuning() => new TalkTickTuning();

        private static DialogueTypewriterTick Tick(string speaker, int index, char c,
                                                   DialogueTickSource source = DialogueTickSource.Conversation)
            => new DialogueTypewriterTick(speaker, null, index, c, source);

        /// <summary>The ticks a bubble publishes for <paramref name="line"/> at the default voice, one frame
        /// at a time, as (time, index, character): exactly the presenters' Update loop.</summary>
        private static List<(double T, int Index, char C)> Fill(string line, double start, DialogueVoice voice)
        {
            var ticks = new List<(double, int, char)>();
            var tw = new DialogueTypewriter(line, voice);
            double t = start;
            int guard = 0;
            while (!tw.IsComplete && guard++ < 100000)
            {
                t += Frame;
                tw.Advance(Frame);
                while (tw.TryTakeTick(out int i, out char c)) ticks.Add((t, i, c));
            }
            return ticks;
        }

        // ---- pitch: the villager's own --------------------------------------------------------------

        [Test]
        public void SpeakerHash_IsPinned_SoAVillagerSoundsTheSameEverySession()
        {
            // FNV-1a over the id's UTF-16 code units, then a finaliser. Pinned, so a change to the hash (or a
            // slip to string.GetHashCode, which differs per process) fails here instead of re-voicing the coast.
            Assert.That(TalkTickVoicing.SpeakerHash("npc.aunt_ginny"), Is.EqualTo(3698304399u));
            Assert.That(TalkTickVoicing.SpeakerHash("npc.lionel_cormier"), Is.EqualTo(196014956u));
            Assert.That(TalkTickVoicing.SpeakerHash("npc.hector_bernard"), Is.EqualTo(4224030144u));
            Assert.That(TalkTickVoicing.SpeakerHash(null), Is.EqualTo(0u));
            Assert.That(TalkTickVoicing.SpeakerHash(""), Is.EqualTo(0u));
        }

        [Test]
        public void SpeakerPitch_SitsInTheRange_AndNoIdSitsHalfway()
        {
            var t = Tuning();
            Assert.That(TalkTickVoicing.SpeakerPitch("npc.aunt_ginny", t), Is.EqualTo(1.4305f).Within(1e-3f));
            Assert.That(TalkTickVoicing.SpeakerPitch("npc.lionel_cormier", t), Is.EqualTo(1.0228f).Within(1e-3f));
            Assert.That(TalkTickVoicing.SpeakerPitch(null, t), Is.EqualTo(1.25f).Within(1e-6f));
            Assert.That(TalkTickVoicing.SpeakerPitch(string.Empty, t), Is.EqualTo(1.25f).Within(1e-6f));
        }

        [Test]
        public void EveryVillager_HasAPitchInRange_AndTheyAreSpreadOut()
        {
            var t = Tuning();
            string[] ids = NpcIds();
            Assume.That(ids.Length, Is.GreaterThan(5), "the NPC defs are in the project");
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (string id in ids)
            {
                float p = TalkTickVoicing.SpeakerPitch(id, t);
                Assert.That(p, Is.InRange(t.PitchLow, t.PitchHigh), id);
                lo = Mathf.Min(lo, p); hi = Mathf.Max(hi, p);
            }
            Assert.That(hi - lo, Is.GreaterThan(0.6f * (t.PitchHigh - t.PitchLow)),
                "the villagers use most of the range, so people sound different from one another");
        }

        private static string[] NpcIds()
        {
            var ids = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:NpcDef"))
            {
                var def = AssetDatabase.LoadAssetAtPath<NpcDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def != null && !string.IsNullOrEmpty(def.Id)) ids.Add(def.Id);
            }
            return ids.ToArray();
        }

        [Test]
        public void EachTick_JittersALittle_TheSameWayEveryTime()
        {
            var t = Tuning();
            var a = new List<TalkTickVoice>();
            var b = new List<TalkTickVoice>();
            foreach (var run in new[] { a, b })
            {
                var v = new TalkTickVoicing();
                foreach (var (time, index, c) in Fill(Line, 0d, DialogueVoice.Default))
                    if (v.TryVoice(Tick("npc.aunt_ginny", index, c), time, t, out TalkTickVoice voice)) run.Add(voice);
            }
            Assert.That(a.Count, Is.GreaterThan(5));
            Assert.That(b.Count, Is.EqualTo(a.Count));
            float own = TalkTickVoicing.SpeakerPitch("npc.aunt_ginny", t);
            bool varied = false;
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(b[i].Pitch, Is.EqualTo(a[i].Pitch), "no global randomness: the same line sounds the same");
                Assert.That(b[i].Gain, Is.EqualTo(a[i].Gain));
                Assert.That(a[i].Pitch / own, Is.InRange(1f - t.PitchJitter - 1e-4f, 1f + t.PitchJitter + 1e-4f));
                Assert.That(a[i].Gain / t.Gain, Is.InRange(1f - t.GainJitter - 1e-4f, 1f + t.GainJitter + 1e-4f));
                if (Mathf.Abs(a[i].Pitch - a[0].Pitch) > 1e-4f) varied = true;
            }
            Assert.That(varied, Is.True, "the ticks are not all one pitch");
        }

        // ---- how often ------------------------------------------------------------------------------

        [Test]
        public void AShippedLine_TicksAboutEveryThirdLetter_AndNeverOnPunctuation()
        {
            var t = Tuning();
            var v = new TalkTickVoicing();
            int played = 0;
            double first = -1, last = 0;
            foreach (var (time, index, c) in Fill(Line, 0d, DialogueVoice.Default))
            {
                if (!v.TryVoice(Tick("npc.aunt_ginny", index, c), time, t, out _)) continue;
                Assert.That(char.IsLetterOrDigit(c), Is.True, $"ticked on '{c}'");
                played++;
                if (first < 0) first = time;
                last = time;
            }
            int letters = 0;
            foreach (char c in Line) if (char.IsLetter(c)) letters++;
            float lettersPerTick = letters / (float)played;
            Assert.That(lettersPerTick, Is.InRange(2.5f, 3.6f), $"{played} ticks for {letters} letters");
            Assert.That(first, Is.LessThan(0.1d), "the first letter is heard at once");
        }

        [Test]
        public void ALongFrame_GivesOneTick_NotABurst()
        {
            var t = Tuning();
            var v = new TalkTickVoicing();
            int played = 0;
            for (int i = 0; i < 40; i += 2)      // twenty ticks in one frame (a hitch)
                if (v.TryVoice(Tick("npc.aunt_ginny", i, 'a'), 1.0, t, out _)) played++;
            Assert.That(played, Is.EqualTo(1));

            // ...and no backlog afterwards: the next frames tick at the normal pace, not to catch up.
            int after = 0;
            for (int f = 1; f <= 6; f++)         // 0.1 s of frames, one tick event each
                if (v.TryVoice(Tick("npc.aunt_ginny", 40 + 2 * f, 'a'), 1.0 + f * Frame, t, out _)) after++;
            Assert.That(after, Is.LessThanOrEqualTo(2));
        }

        [Test]
        public void ANewLine_TicksOnItsFirstLetter()
        {
            var t = Tuning();
            var v = new TalkTickVoicing();
            Assert.That(v.TryVoice(Tick("npc.aunt_ginny", 1, 'o'), 1.0, t, out _), Is.True);
            Assert.That(v.TryVoice(Tick("npc.aunt_ginny", 3, 'n'), 1.05, t, out _), Is.False, "too soon after");
            // The next line starts again from its first characters.
            Assert.That(v.TryVoice(Tick("npc.aunt_ginny", 1, 'e'), 1.5, t, out _), Is.True);
        }

        // ---- who is heard ---------------------------------------------------------------------------

        [Test]
        public void OverheardTalk_IsQuieter_AndThoughtsAreSilentByDefault()
        {
            var t = Tuning();
            var v = new TalkTickVoicing();
            Assert.That(v.TryVoice(Tick("npc.aunt_ginny", 1, 'a'), 1.0, t, out TalkTickVoice spoken), Is.True);
            Assert.That(v.TryVoice(Tick("npc.basil_samson", 1, 'a', DialogueTickSource.Overheard), 5.0, t,
                                   out TalkTickVoice overheard), Is.True);
            Assert.That(overheard.Gain, Is.LessThan(spoken.Gain * 0.6f), "overheard talk is clearly quieter");
            Assert.That(v.TryVoice(Tick(null, 1, 'a', DialogueTickSource.InnerVoice), 9.0, t, out _), Is.False,
                "the player's thoughts are his head, not a villager: silent at the shipped level");

            t.InnerVoiceGain = 0.2f;         // the owner's dial
            Assert.That(v.TryVoice(Tick(null, 1, 'a', DialogueTickSource.InnerVoice), 13.0, t, out TalkTickVoice thought),
                        Is.True);
            Assert.That(thought.Gain, Is.LessThan(overheard.Gain), "a thought, when heard, is quieter than overheard talk");
            Assert.That(thought.Pitch, Is.InRange(1.25f * (1f - t.PitchJitter), 1.25f * (1f + t.PitchJitter)),
                        "no speaker sits in the middle of the range");
        }

        [Test]
        public void ManyBubblesFillingAtOnce_AreCapped_AndTheConversationComesFirst()
        {
            var t = Tuning();
            var v = new TalkTickVoicing();
            string[] crowd = { "npc.a", "npc.b", "npc.c", "npc.d" };
            int played = 0;
            double seconds = 2.0;
            int frames = (int)(seconds / Frame);
            for (int f = 0; f < frames; f++)
                foreach (string who in crowd)       // every bubble publishes a tick every frame: far past the real rate
                    if (v.TryVoice(Tick(who, 1 + 2 * f, 'a', DialogueTickSource.Overheard), f * Frame, t, out _)) played++;
            Assert.That(played, Is.LessThanOrEqualTo((int)(seconds / t.OverheardMinSpacingSeconds) + 1),
                "overheard ticks share one cap however many bubbles fill");

            // The conversation's tick holds the overheard ones back.
            double now = 10.0;
            Assert.That(v.TryVoice(Tick("npc.aunt_ginny", 1, 'a'), now, t, out _), Is.True);
            Assert.That(v.TryVoice(Tick("npc.z", 1, 'a', DialogueTickSource.Overheard), now + 0.1, t, out _), Is.False);
            Assert.That(v.TryVoice(Tick("npc.z", 1, 'a', DialogueTickSource.Overheard), now + 1.0, t, out _), Is.True);
        }

        [Test]
        public void ForgettingTheConversation_StartsItsNextLineAfresh()
        {
            var t = Tuning();
            var v = new TalkTickVoicing();
            Assert.That(v.TryVoice(Tick("npc.aunt_ginny", 1, 'a'), 1.0, t, out _), Is.True);
            v.ForgetConversation();
            Assert.That(v.TryVoice(Tick("npc.aunt_ginny", 3, 'a'), 1.07, t, out _), Is.True);
        }

        [Test]
        public void ThePrivatePack_PlaysThePublicSetsTalkTuning()
        {
            var publicSet = ScriptableObject.CreateInstance<AudioClipSetDef>();
            var privateSet = ScriptableObject.CreateInstance<AudioClipSetDef>();
            try
            {
                privateSet.TalkTicks.Gain = 0.01f;
                AudioClipSetDef merged = AudioClipSets.Overlay(publicSet, privateSet, out _);
                Assert.That(merged.TalkTicks, Is.SameAs(publicSet.TalkTicks));
                if (merged != publicSet) UnityEngine.Object.DestroyImmediate(merged);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(publicSet);
                UnityEngine.Object.DestroyImmediate(privateSet);
            }
        }

        // ---- the demo schedule (run by name only) ----------------------------------------------------

        /// <summary>
        /// Writes the tick schedule of the demos from the SHIPPED tuning (the clip set asset) and the real
        /// fill and voicing: one row per tick played, <c>file,seconds,pitch,gain</c>, to the path in
        /// <c>HH_TALK_TICK_DEMO_OUT</c>. The audio files are mixed from it outside Unity.
        /// </summary>
        [Test, Explicit("writes the demo tick schedule; run by name")]
        public void WriteDemoSchedule()
        {
            string path = Environment.GetEnvironmentVariable("HH_TALK_TICK_DEMO_OUT");
            Assume.That(path, Is.Not.Null.And.Not.Empty, "set HH_TALK_TICK_DEMO_OUT");
            var set = AssetDatabase.LoadAssetAtPath<AudioClipSetDef>("Assets/_Project/Audio/Resources/AudioClipSet.asset");
            TalkTickTuning t = set.TalkTicks;
            var sb = new StringBuilder("file,seconds,pitch,gain,speaker\n");
            DialogueVoice voice = DialogueVoice.Default;

            foreach (string who in new[] { "npc.lionel_cormier", "npc.eileen_doiron", "npc.aunt_ginny" })
            {
                var v = new TalkTickVoicing();
                Write(sb, who.Substring(4), v, t, who, Fill(Line, 0.3, voice), DialogueTickSource.Conversation);
            }

            // Two villagers talking to each other where the player can see them (overheard), each line
            // standing its read pause before the other answers, as the conversation director sequences them.
            {
                var v = new TalkTickVoicing();
                string[] lines = { "Did the boat come in?", "Not yet. Fog's thick past the point.",
                                   "She'll wait it out, then.", "Ayuh. Kettle's on if you want it." };
                string[] who = { "npc.marguerite_leblanc", "npc.lionel_cormier" };
                double start = 0.3;
                for (int i = 0; i < lines.Length; i++)
                {
                    Write(sb, "exchange", v, t, who[i % 2], Fill(lines[i], start, voice), DialogueTickSource.Overheard);
                    start += AmbientDwell.Seconds(lines[i], voice);
                }
                sb.Append("exchange_end,").Append(F(start + 0.3)).Append(",0,0,\n");
            }
            File.WriteAllText(path, sb.ToString());
        }

        private static void Write(StringBuilder sb, string file, TalkTickVoicing v, TalkTickTuning t, string who,
                                  List<(double T, int Index, char C)> fill, DialogueTickSource source)
        {
            foreach (var (time, index, c) in fill)
                if (v.TryVoice(Tick(who, index, c, source), time, t, out TalkTickVoice voice))
                    sb.Append(file).Append(',').Append(F(time)).Append(',').Append(F(voice.Pitch)).Append(',')
                      .Append(F(voice.Gain)).Append(',').Append(who).Append('\n');
        }

        private static string F(double x) => x.ToString("R", CultureInfo.InvariantCulture);
    }
}
