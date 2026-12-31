using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    // It is the drawn sea that breaks: when it comes up at a spot, as hard as that one wave is.
    public partial class SplashOnEverythingTests
    {
        private List<GaleSpray.Strike> Broke(GaleSpray spray, float seconds)
        {
            var all = new List<GaleSpray.Strike>();
            int from = spray.StrikeCount, kept = from;
            // One is written down when all of it has been thrown up: a second and a half later.
            Walk(spray, seconds, () => { while (kept < spray.StrikeCount && _clock.TotalSeconds - spray.StrikeNumber(kept).When > 1.5) all.Add(spray.StrikeNumber(kept++)); });
            return all;
        }

        /// <summary>The surface at the spot, worked out afresh from the waves alone: the crest that comes up through the still
        /// level at that moment, and how fast it does.</summary>
        private bool CrestAfter(Vector2 at, double when, out float high, out float quick, out float wait)
        {
            const double Step = 1.0 / 60.0;
            high = quick = wait = 0f;
            double t = when - 0.7;
            float was = 0f;
            bool up = false;
            for (int i = 0; i < 300; i++, t += Step)
            {
                SeaForSplashes.Run(_sea.Wind, t);
                float h = SeaForSplashes.Lift(at);
                if (i > 0)
                {
                    if (!up && was <= 0f && h > 0f) { up = true; high = quick = 0f; }
                    if (up && h < was && t >= when - Step) return true;
                    if (up && h < was) up = false;
                    if (up) { high = Mathf.Max(high, h); quick = Mathf.Max(quick, (h - was) / (float)Step); wait = (float)(t - when); }
                }
                was = h;
            }
            return false;
        }

        /// <summary>A minute of a mixed sea on a long wall: no strike without a wave that comes up there and then, and the
        /// higher and steeper the wave the higher it is thrown.</summary>
        [Test]
        public void EveryStrikeIsAWave_AndAsStrongAsThatWave([Values(7f, 14f)] float wind)
        {
            Pier();
            _sea.Wind = new Vector2(0.25f, 1f).normalized * wind;
            _sea.Level = -2.2f;
            GaleSpray spray = Spray();
            Walk(spray, 8f);
            List<GaleSpray.Strike> all = Broke(spray, 60f);
            var highs = new List<float>(); var quicks = new List<float>(); var throws_ = new List<float>();
            float longest = 0f;
            foreach (var s in all)
            {
                Assert.IsTrue(CrestAfter(s.At, s.When, out float high, out float quick, out float wait), $"at {s.At}, {s.When:0.0}: no wave comes up there");
                highs.Add(high); quicks.Add(quick); throws_.Add(s.Throw);
                longest = Mathf.Max(longest, wait);
            }
            double byHeight = SeaForSplashes.Rank(highs, throws_), byRise = SeaForSplashes.Rank(quicks, throws_);
            TestContext.WriteLine($"{wind} m/s: {all.Count} strikes, crests {highs.Min():0.00} to {highs.Max():0.00} m at most {longest:0.0} s after, thrown {throws_.Min():0.00} to {throws_.Max():0.00} m; rank with the crest {byHeight:0.00}, with its rise {byRise:0.00}");
            Assert.Greater(all.Count, 40);
            Assert.Greater(byHeight, 0.8, "a high crest is not a hard strike");
            Assert.Greater(throws_.Max(), 4f * throws_.OrderBy(t => t).ElementAt(throws_.Count / 4), "low and high seas break much alike");
        }

        /// <summary>The wind drops and the sea goes on, or the wind gets up over a flat sea: only the sea counts.</summary>
        [Test]
        public void TheWindDecidesNothing()
        {
            Pier();
            GaleSpray spray = Spray();
            List<GaleSpray.Strike> With(Vector2 wind, Vector2 waves)
            {
                _clock.TotalSeconds = 1000.0;
                _waves = waves;
                _sea.Wind = wind;
                Walk(spray, 10f);
                return Broke(spray, 30f);
            }
            var gale = With(new Vector2(0f, 1f), new Vector2(0f, 13f));   // an old sea in a calm
            var swell = With(new Vector2(0f, 1f), new Vector2(0f, 5f));
            var flat = With(new Vector2(0f, 16f), Vector2.zero);
            _waves = null;
            TestContext.WriteLine($"calm over a high sea {gale.Count} strikes, {gale.Max(s => s.Throw):0.0} m; over a low one {swell.Count}, {swell.Max(s => s.Throw):0.00} m; a gale over flat water {flat.Count}");
            Assert.Greater(gale.Max(s => s.Throw), 1.5f);
            Assert.Greater(swell.Count, 20, "an old low swell does not even lap");
            Assert.Less(swell.Max(s => s.Throw), 1f, "an old low swell comes up like a sea");
            Assert.AreEqual(0, flat.Count, "the wind breaks on the wall by itself");
        }

        /// <summary>What is drawn of a strike is its own: at the same spot no two in a row, and no two anywhere, are one
        /// picture shown again.</summary>
        [Test]
        public void NoTwoStrikes_DrawTheSamePictures()
        {
            Pier();
            _sea.Wind = new Vector2(1f, 11f);
            GaleSpray spray = Spray();
            Walk(spray, 6f);
            var since = new Dictionary<int, int>();
            var drawn = new Dictionary<int, int>();   // strike -> what stood there a third of a second in
            Walk(spray, 40f, () =>
            {
                foreach (var s in SeaForSplashes.Seas(spray))
                {
                    since[s.Strike] = since.TryGetValue(s.Strike, out int n) ? n + 1 : 1;
                    if (since[s.Strike] != 10 || s.bounds.size.y < 0.3f) continue;
                    int hash = 17;
                    foreach (Color32 c in ((Texture2D)s.Picture.sprite.texture).GetPixelData<Color32>(0)) unchecked { hash = hash * 31 + c.r + c.a * 7; }
                    drawn[s.Strike] = hash;
                }
            });
            TestContext.WriteLine($"{drawn.Count} looked at, {drawn.Values.Distinct().Count()} different");
            Assert.Greater(drawn.Count, 40);
            Assert.AreEqual(drawn.Count, drawn.Values.Distinct().Count());
        }

        /// <summary>The crest runs along the posts: each is struck as it gets there, not all at one time.</summary>
        [Test]
        public void AlongAPier_OnePostFollowsTheOther()
        {
            Pier(piles: true);
            _sea.Wind = new Vector2(-9f, 12f);   // well along it
            _sea.Level = -2.2f;
            GaleSpray spray = Spray();
            Walk(spray, 8f);
            List<GaleSpray.Strike> all = Broke(spray, 60f);
            int left = 0, right = 0, together = 0;
            foreach (var s in all)
            {
                // Its neighbour down the wind, struck next.
                var next = all.Where(o => o.At.x < s.At.x - 1f && o.At.x > s.At.x - 5f && System.Math.Abs(o.When - s.When) < 1.2).OrderBy(o => System.Math.Abs(o.When - s.When)).ToList();
                if (next.Count == 0) continue;
                double gap = next[0].When - s.When;
                if (System.Math.Abs(gap) < 0.05) together++; else if (gap > 0) left++; else right++;
            }
            TestContext.WriteLine($"{all.Count} strikes; the next post after it {left}, before it {right}, in the same moment {together}");
            Assert.Greater(left, 2 * right, "the crest does not run along the pier");
            Assert.Less(together, left / 3, "the posts go off together, like a row of fountains");
        }
    }
}
