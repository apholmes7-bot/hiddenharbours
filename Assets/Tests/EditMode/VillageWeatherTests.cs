using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The wind and the rain noticed ashore: the data is whole, and the rules behind the picture.</summary>
    public class VillageWeatherTests
    {
        static VillageWindDef Wind() => Resources.Load<VillageWindDef>(VillageWindDef.ResourcePath);
        static RainLandingDef Rain() => Resources.Load<RainLandingDef>(RainLandingDef.ResourcePath);

        [Test]
        public void EveryPieceAndEaveNamesArtThatIsThere()
        {
            Assert.AreEqual("HiddenHarbours/WindCloth", Wind().Cloth.shader.name);
            Assert.AreEqual(3, Wind().Pieces.Length);
            foreach (var p in Wind().Pieces)
            {
                Assert.IsNotNull(p.Sheet);
                Assert.IsTrue(!p.Flag || p.Headings.Length == 8 && p.Headings.All(h => h != null && h.texture == p.Sheet));
            }
            Assert.IsNotEmpty(Rain().Eaves);
            foreach (var e in Rain().Eaves)
            {
                Assert.IsNotNull(e.House);
                foreach (Vector2 end in new[] { e.From, e.To })
                    Assert.IsTrue(end.x >= 0 && end.y >= e.Fall && end.x <= e.House.rect.width && end.y <= e.House.rect.height, e.House.name);
            }
        }

        [Test]
        public void AFlagFliesDownTheWind_AndHangsWhereItWasInACalm()
        {
            Assert.AreEqual(6, VillageWind.HeadingFor(Vector2.right * 8, -1));
            Assert.AreEqual(2, VillageWind.HeadingFor(Vector2.left * 8, -1));
            Assert.AreEqual(5, VillageWind.HeadingFor(new Vector2(6, 6), -1));
            Assert.AreEqual(7, VillageWind.HeadingFor(new Vector2(6, -6), -1));
            Assert.AreEqual(2, VillageWind.HeadingFor(Vector2.right * 0.05f, 2));
            Assert.AreEqual(6, VillageWind.HeadingFor(new Vector2(8, 4), 6), "a wind that wanders does not flick it about");
        }

        [Test]
        public void LeavesOnlyInAWind()
        {
            Assert.AreEqual(0, VillageWind.LeavesFor(0.4f, Wind()));
            Assert.Less(VillageWind.LeavesFor(0.7f, Wind()), VillageWind.LeavesFor(1.3f, Wind()));
            Assert.AreEqual(Wind().MostLeaves, VillageWind.LeavesFor(2f, Wind()));
        }

        [Test]
        public void TheWindComesInGusts()
        {
            float slack = 0f, blowing = 0f;
            for (int i = 0; i < 1200; i++)
            {
                float g = VillageWind.Gust01(i * 0.1f, Wind());
                Assert.That(g, Is.InRange(0f, 1f));
                if (g < 0.1f) slack += 0.1f; else if (g > 0.8f) blowing += 0.1f;
            }
            Assert.That(slack, Is.InRange(30f, 90f), "most of two minutes is no gust");
            Assert.That(blowing, Is.InRange(8f, 60f));
        }

        [Test]
        public void PuddlesNeverCoverMoreThanAnEighthOfAPath()
        {
            Assert.That(Rain().MostUnderWater01, Is.InRange(0.02f, 0.12f));
            Assert.Less(Rain().PuddleHalfLength.y * 2f, 1.6f, "a side path is wider than any puddle is long");
        }

        [Test]
        public void ABlackSkyCastsNoSunShadow()
        {
            var day = Resources.Load<DayNightProfile>("DayNightProfile");
            var sim = new EnvironmentSample(Vector2.zero, Vector2.zero, 0f, default, 1f, 0f);
            float At(float cover) => DayNightMath.ShadowStrength(12f, day.SunriseHour, day.SunsetHour, cover, day.OvercastFadesShadow);
            try
            {
                LocalWeather.Clear();
                float clear = At(CloudShadowMath.SunCover(in sim, LocalWeather.Squall, day)), last = clear;
                Assert.Greater(clear, 0.8f, "a clear noon");
                for (float k = 0.25f; k <= 1f; k += 0.25f)
                {
                    LocalWeather.Set(new LocalWeatherShade(k, Vector2.zero, 0.12f, 1f));
                    float now = At(CloudShadowMath.SunCover(in sim, LocalWeather.Squall, day));
                    Assert.Less(now, last, "darker sky, weaker shadow");
                    last = now;
                }
                Assert.AreEqual(0f, last, 0.02f, "a storm drawn over the region hides the sun as the day's own does");
                LocalWeather.Clear();
                LocalWeather.SetSquall(new LocalSquall(1f, Vector2.right, 0.6f, 0.5f, Color.black, 0f, Vector2.one));
                Assert.AreEqual(0f, At(CloudShadowMath.SunCover(in sim, LocalWeather.Squall, day)), 0.02f, "its front over the whole view does too");
            }
            finally { LocalWeather.Clear(); }
        }

        [Test]
        public void PuddlesFillInTheRain_AndDryAfterIt_InOneStepOrMany()
        {
            float many = 0f;
            for (int i = 0; i < 100; i++) many = RainLanding.WetAfter(many, 1f, 0.5f, Rain());
            Assert.AreEqual(RainLanding.WetAfter(0f, 1f, 50f, Rain()), many, 1e-3f);
            Assert.AreEqual(1f, RainLanding.WetAfter(0f, 1f, 1000f, Rain()), 1e-3f);
            Assert.AreEqual(0f, RainLanding.WetAfter(1f, 0f, 5000f, Rain()), "a dry night leaves none");
            Assert.That(RainLanding.WetAfter(1f, 0f, Rain().DrySeconds / 2f, Rain()), Is.InRange(0.45f, 0.55f));
        }
    }
}
