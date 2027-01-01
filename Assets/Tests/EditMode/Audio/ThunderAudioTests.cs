using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>Thunder comes after the light by its distance, duller far off and under a roof, and gives way to the
    /// rising-wind warning.</summary>
    public class ThunderAudioTests
    {
        static readonly ThunderAudioTuning T = new ThunderAudioTuning();

        [Test]
        public void FartherOffAndUnderARoof_ItIsSofterAndDuller()
        {
            Assert.Greater(ThunderAudioLogic.Gain(800f, 0f, 0f, T), ThunderAudioLogic.Gain(4000f, 0f, 0f, T));
            Assert.Greater(ThunderAudioLogic.CutoffHz(800f, 0f, 0f, T), ThunderAudioLogic.CutoffHz(4000f, 0f, 0f, T));
            Assert.Greater(ThunderAudioLogic.Gain(800f, 0f, 0f, T), ThunderAudioLogic.Gain(800f, 1f, 0f, T));
            Assert.LessOrEqual(ThunderAudioLogic.CutoffHz(800f, 1f, 0f, T), T.IndoorsCutoffHz + 0.1f);
        }

        [Test]
        public void OnceTheWindWarningIsUp_TheThunderLiesUnderItsVoice()
        {
            foreach (float metres in new[] { 700f, 1500f, 5200f })
            {
                Assert.LessOrEqual(ThunderAudioLogic.CutoffHz(metres, 0f, 0.2f, T), 200f, "the warning's voice starts at 200 Hz");
                Assert.LessOrEqual(ThunderAudioLogic.Gain(metres, 0f, 0.2f, T), 0.3f);
            }
        }

        GameObject _host;
        ThunderPlayer Player(out AudioSource[] voices)
        {
            _host = new GameObject("ThunderAudioTests");
            voices = new AudioSource[ThunderPlayer.Voices];
            var filters = new AudioLowPassFilter[ThunderPlayer.Voices];
            for (int i = 0; i < voices.Length; i++)
            {
                var go = new GameObject("voice"); go.transform.SetParent(_host.transform);
                voices[i] = go.AddComponent<AudioSource>();
                filters[i] = go.AddComponent<AudioLowPassFilter>();
            }
            var take = AudioClip.Create("take", 44100, 1, 44100, false);
            return new ThunderPlayer(new ThunderAudioTuning { Near = new[] { take }, Middle = new[] { take }, Far = new[] { take } }, voices, filters);
        }

        [TearDown] public void TearDown() { if (_host != null) Object.DestroyImmediate(_host); }

        static LightningSeen Seen(float metres) =>
            new LightningSeen(new LightningStrike(0, metres, 0f, 0f, false, 3), Vector2.up, metres / 340f);

        [Test]
        public void ItComesWhenTheSoundHasCrossed_AndAPauseHoldsIt()
        {
            var player = Player(out _);
            player.Hear(Seen(1700f));   // five seconds
            for (int i = 0; i < 49; i++) player.Tick(0.1f, false, 1f, 0f, 0f);
            Assert.AreEqual(0, player.Rolled);
            for (int i = 0; i < 100; i++) player.Tick(0.1f, true, 1f, 0f, 0f);
            Assert.AreEqual(0, player.Rolled, "held by the pause");
            for (int i = 0; i < 3; i++) player.Tick(0.1f, false, 1f, 0f, 0f);
            Assert.AreEqual(1, player.Rolled);
        }

        [Test]
        public void WhileTheWarningIsJustComingUp_NoThunderStarts()
        {
            var player = Player(out _);
            player.Hear(Seen(340f));
            for (int i = 0; i < 30; i++) player.Tick(0.1f, false, 1f, 0f, 0.05f);
            Assert.AreEqual(0, player.Rolled);
            player.Hear(Seen(1700f));
            for (int i = 0; i < 60; i++) player.Tick(0.1f, false, 1f, 0f, 0.5f);
            Assert.AreEqual(1, player.Rolled, "once the warning has had its say, thunder rolls under it");
        }

        [Test]
        public void WithNoTakes_ItIsSilent()
        {
            _host = new GameObject("ThunderAudioTests");
            var player = new ThunderPlayer(new ThunderAudioTuning(), new[] { _host.AddComponent<AudioSource>() }, new AudioLowPassFilter[1]);
            player.Hear(Seen(400f));
            for (int i = 0; i < 40; i++) player.Tick(0.1f, false, 1f, 0f, 0f);
            Assert.AreEqual(0, player.Rolled);
        }
    }
}
