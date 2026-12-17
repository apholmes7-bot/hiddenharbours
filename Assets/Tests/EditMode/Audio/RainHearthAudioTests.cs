using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>The rain beds and the hearth: their decisions, their shipped tuning, and the hearth's place.</summary>
    public class RainHearthAudioTests
    {
        private const string TavernPrefab = "Assets/_Project/Prefabs/Buildings/StPeters/Tavern.prefab";
        private const string HearthLight = "light.st_peters.tavern_hearth";

        private static AudioClipSetDef Set()
        {
            var set = Resources.Load<AudioClipSetDef>("AudioClipSet");
            Assert.IsNotNull(set);
            return set;
        }

        // ---- rain ---------------------------------------------------------------------------------

        [Test]
        public void VisibleRain_IsClampedAndClears()
        {
            VisibleRain.Report(2f);
            Assert.AreEqual(1f, VisibleRain.Intensity01);
            VisibleRain.Report(-1f);
            Assert.AreEqual(0f, VisibleRain.Intensity01);
            VisibleRain.Report(0.4f);
            VisibleRain.Clear();
            Assert.AreEqual(0f, VisibleRain.Intensity01);
        }

        [Test]
        public void Rain_FollowsTheDrawnRain_EasingInAndOut()
        {
            RainAudioTuning t = Set().Rain;
            Assert.AreEqual(0f, RainAudioLogic.Wanted(0f, t.IntensityExponent), "dry is silent");
            Assert.Less(RainAudioLogic.Wanted(0.3f, t.IntensityExponent), 0.3f, "a drizzle stays quiet");
            Assert.AreEqual(1f, RainAudioLogic.Wanted(1f, t.IntensityExponent), 1e-5f);

            float level = 0f;
            for (int i = 0; i < 30; i++) level = RainAudioLogic.Follow(level, 1f, 0.1f, t.FollowSeconds);
            Assert.That(level, Is.GreaterThan(0.5f).And.LessThan(1f), "3 s in: coming up, not a jump");
            for (int i = 0; i < 100; i++) level = RainAudioLogic.Follow(level, 0f, 0.1f, t.FollowSeconds);
            Assert.AreEqual(0f, level, "and gone when the rain stops");
        }

        [Test]
        public void Rain_OnWaterAtSea_ByTheShoreByShare()
        {
            RainAudioTuning t = Set().Rain;
            Assert.AreEqual(t.AtSeaWaterShare, RainAudioLogic.WaterShare(true, t.AtSeaWaterShare, 0, 0));
            Assert.AreEqual(0f, RainAudioLogic.WaterShare(false, t.AtSeaWaterShare, 0, 9), "inland: all on the ground");
            Assert.AreEqual(1f / 3f, RainAudioLogic.WaterShare(false, t.AtSeaWaterShare, 3, 9), 1e-6f, "by the shore: some of each");
            Vector2 p = RainAudioLogic.RingPoint(Vector2.zero, 8f, 2, 8);
            Assert.AreEqual(8f, p.magnitude, 1e-4f);
        }

        /// <summary>The rising-wind tell is sacred: as it rises the rain gives way, and indoors the rain is lower.</summary>
        [Test]
        public void Rain_GivesWayToTheTell_AndUnderARoof()
        {
            RainAudioTuning t = Set().Rain;
            float open = RainAudioLogic.Bus(0.8f, 0f, 0f, t);
            Assert.AreEqual(0.8f, open, 1e-6f);
            Assert.Less(RainAudioLogic.Bus(0.8f, 0f, 1f, t), open * 0.5f, "a full tell: the rain is under half");
            Assert.AreEqual(RainAudioLogic.Bus(0.8f, 0f, 1f, t), RainAudioLogic.Bus(0.8f, 0f, t.UnderTellKnee, t), 1e-6f,
                            "and already all the way down at the tell's first stretch");
            Assert.Less(RainAudioLogic.Bus(0.8f, 0f, t.UnderTellKnee * 0.5f, t), open, "giving way from the first breath");
            Assert.AreEqual(open * t.IndoorsGain, RainAudioLogic.Bus(0.8f, 1f, 0f, t), 1e-6f, "indoors: the roof's level");
            Assert.Less(t.IndoorsCutoffHz, 2000f, "and muffled");
        }

        /// <summary>Stepping indoors muffles the rain over its own, longer, eased roof time rather than switching
        /// it off with the other beds' quick indoor blend (which is left as it was).</summary>
        [Test]
        public void Rain_MovesUnderTheRoof_SlowlyAndEased()
        {
            AudioClipSetDef set = Set();
            RainAudioTuning t = set.Rain;
            Assert.Greater(t.RoofSeconds, set.IndoorsAmbienceBlendSeconds * 4f, "slower than the beds' own blend");
            Assert.AreEqual(0.35f, set.IndoorsAmbienceBlendSeconds, 1e-6f, "the other beds' blend is unchanged");

            var rain = new RainBedPlayer(t, null, null, null, null);
            float dt = 1f / 60f;
            float first = rain.StepRoof(true, dt);
            Assert.Less(first, dt / t.RoofSeconds, "eased: the first frame moves less than a linear ramp would");
            float prev = first, mid = 0f;
            int frames = Mathf.CeilToInt(t.RoofSeconds / dt);
            for (int i = 1; i < frames; i++)
            {
                float r = rain.StepRoof(true, dt);
                Assert.GreaterOrEqual(r, prev, "never back");
                Assert.LessOrEqual(r - prev, 1.6f * dt / t.RoofSeconds, "no frame jumps: at most the eased ramp's steepest");
                if (i == frames / 2) mid = r;
                prev = r;
            }
            Assert.AreEqual(0.5f, mid, 0.05f, "half way under by half the time");
            Assert.AreEqual(1f, rain.StepRoof(true, dt), 1e-5f, "under the roof by the roof time");
            for (int i = 0; i < frames + 1; i++) rain.StepRoof(false, dt);
            Assert.AreEqual(0f, rain.Roof01, 1e-5f, "and out again");
        }

        // ---- the hearth ---------------------------------------------------------------------------

        [Test]
        public void Hearth_LouderAtTheStone_HeardOnlyInside_AndLitOnly()
        {
            HearthAudioTuning t = Set().Hearth;
            Assert.AreEqual(1f, HearthAudioLogic.Placement(0f, t));
            Assert.AreEqual(t.FarGain, HearthAudioLogic.Placement(t.FarMetres + 5f, t), 1e-6f);
            Assert.AreEqual(0f, HearthAudioLogic.Volume(1f, 1f, 0f, 1f, 0f, t), "outside the room: silent");
            Assert.AreEqual(0f, HearthAudioLogic.Volume(1f, 0f, 1f, 1f, 0f, t), "fire out: silent");
            Assert.Less(HearthAudioLogic.Volume(1f, 1f, 1f, 1f, 1f, t), HearthAudioLogic.Volume(1f, 1f, 1f, 1f, 0f, t),
                        "dips under talk");
        }

        /// <summary>The hearth's sound stands where the hearth's light stands in the tavern prefab, and burns while
        /// the venue's evening is on because that light is one of the lamps lit with it.</summary>
        [Test]
        public void Hearth_StandsAtTheHearthLight_WhichIsLitWithTheLamps()
        {
            HearthAudioTuning t = Set().Hearth;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TavernPrefab);
            Assert.IsNotNull(prefab, TavernPrefab);
            var lamps = prefab.GetComponent<TavernLamps>();
            Assert.IsNotNull(lamps, "the tavern's root carries its lamps (the IMusicVenue)");
            Assert.AreEqual(t.VenueId, lamps.VenueId, "the hearth's venue is the tavern's");
            Transform hearth = prefab.GetComponentsInChildren<Transform>(true).SingleOrDefault(x => x.name == HearthLight);
            Assert.IsNotNull(hearth, HearthLight);
            Vector2 offset = hearth.position - prefab.transform.position;
            Assert.AreEqual(t.OffsetMetres.x, offset.x, 0.05f, "x");
            Assert.AreEqual(t.OffsetMetres.y, offset.y, 0.05f, "y");
            Assert.IsTrue(lamps.LitObjects.Contains(hearth.gameObject), "the hearth light is lit with the lamps");

            var waltz = Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder).FirstOrDefault(d => d.VenueId == t.VenueId);
            Assert.IsNotNull(waltz, "the band plays the same venue");
        }

        [Test]
        public void RainAndHearth_LoopsAreFilled_AndTheOverlayKeepsTheBlocks()
        {
            AudioClipSetDef set = Set();
            Assert.IsNotNull(set.RainOnGround);
            Assert.IsNotNull(set.RainOnWater);
            Assert.IsNotNull(set.TavernHearth);
            var priv = ScriptableObject.CreateInstance<AudioClipSetDef>();
            try
            {
                AudioClipSetDef merged = AudioClipSets.Overlay(set, priv, out _);
                Assert.AreSame(set.Footsteps, merged.Footsteps);
                Assert.AreSame(set.Rain, merged.Rain);
                Assert.AreSame(set.Hearth, merged.Hearth);
                Object.DestroyImmediate(merged);
            }
            finally { Object.DestroyImmediate(priv); }
        }
    }
}
