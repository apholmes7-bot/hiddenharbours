using System.IO;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Audio;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// Where the music sits (the listening desk's balance, 2026-12-17): the songs a little lower outdoors and
    /// lower again under a roof, a venue's band lower still, and all of it easing back 2 dB while a
    /// conversation is open, about 0.3 s in and 1.2 s out. The numbers are the clip set's, not the player's
    /// music slider; an overheard line opens no conversation, so it never dips the music.
    /// </summary>
    public class MusicMixTests
    {
        private static MusicMixTuning Shipped()
        {
            var set = Resources.Load<AudioClipSetDef>("AudioClipSet");
            Assert.IsNotNull(set);
            Assert.IsNotNull(set.MusicMix, "the clip set carries the music mix");
            return set.MusicMix;
        }

        private static float Db(float gain) => 20f * Mathf.Log10(gain);

        [Test]
        public void TheShippedMix_IsTheDesksBalance()
        {
            MusicMixTuning t = Shipped();
            Assert.That(Db(t.SongOutdoorsGain), Is.EqualTo(-1f).Within(0.05f), "songs outdoors");
            Assert.That(Db(t.SongIndoorsGain), Is.EqualTo(-2f).Within(0.05f), "songs under a roof");
            Assert.That(Db(t.VenueGain), Is.EqualTo(-4f).Within(0.05f), "a venue's own band");
            Assert.That(t.TalkDipDb, Is.EqualTo(-2f), "the ease back under a conversation");
            Assert.That(t.TalkDipAttackSeconds, Is.EqualTo(0.3f));
            Assert.That(t.TalkDipReleaseSeconds, Is.EqualTo(1.2f));
        }

        [Test]
        public void TheSongs_BlendFromOutdoorsToIndoors_AsThePlayerStepsIn()
        {
            MusicMixTuning t = Shipped();
            Assert.That(MusicMixLogic.SongGain(t, 0f), Is.EqualTo(t.SongOutdoorsGain).Within(1e-6f));
            Assert.That(MusicMixLogic.SongGain(t, 1f), Is.EqualTo(t.SongIndoorsGain).Within(1e-6f));
            float half = MusicMixLogic.SongGain(t, 0.5f);
            Assert.That(half, Is.InRange(t.SongIndoorsGain, t.SongOutdoorsGain), "between, half way in");
            Assert.That(MusicMixLogic.SongGain(null, 0.3f), Is.EqualTo(1f), "no tuning, no change");
            Assert.That(MusicMixLogic.VenueGain(t), Is.EqualTo(t.VenueGain).Within(1e-6f));
        }

        [Test]
        public void TheTalkDip_EasesIn_InAboutAThirdOfASecond_AndOutInAboutOneAndAFifth()
        {
            MusicMixTuning t = Shipped();
            const float Frame = 1f / 60f;
            float dip = 0f, s = 0f;
            Assert.That(MusicMixLogic.TalkGain(0f, t), Is.EqualTo(1f), "no conversation: no dip");
            while (dip < 1f && s < 5f) { dip = MusicMixLogic.StepTalk(dip, true, Frame, t); s += Frame; }
            Assert.That(s, Is.EqualTo(t.TalkDipAttackSeconds).Within(2f * Frame), "in");
            Assert.That(Db(MusicMixLogic.TalkGain(dip, t)), Is.EqualTo(t.TalkDipDb).Within(1e-3f), "fully down");
            Assert.That(Db(MusicMixLogic.TalkGain(0.5f, t)), Is.EqualTo(t.TalkDipDb * 0.5f).Within(1e-3f),
                        "the decibels move evenly through the ease");

            s = 0f;
            while (dip > 0f && s < 5f) { dip = MusicMixLogic.StepTalk(dip, false, Frame, t); s += Frame; }
            Assert.That(s, Is.EqualTo(t.TalkDipReleaseSeconds).Within(2f * Frame), "out");
            Assert.That(MusicMixLogic.TalkGain(dip, t), Is.EqualTo(1f), "back to full");
        }

        /// <summary>The dip follows the director's count of open conversations, which only the conversation
        /// presenter's DialogueOpened raises; the overheard lines' presenter publishes none.</summary>
        [Test]
        public void AnOverheardLine_OpensNoConversation_SoNeverDipsTheMusic()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string overheard = File.ReadAllText(Path.Combine(root, "Assets/_Project/Code/World/AmbientSpeechPresenter.cs"));
            StringAssert.DoesNotContain("DialogueOpened", overheard, "an overheard line must not open a conversation");
            string director = File.ReadAllText(Path.Combine(root, "Assets/_Project/Code/Audio/AudioDirector.cs"));
            StringAssert.Contains("MusicMixLogic.StepTalk(_musicTalkDip01, _conversationsUp > 0", director,
                                  "the music dips on the open conversations the director counts");
        }
    }
}
