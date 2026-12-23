using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The couples travel round the Dory &amp; Lantern's dance floor.</b> While the band plays each couple goes round
    /// the band's circuit (an oval, counter-clockwise, the lead inside), the partners a little further apart than the
    /// kit's hold, two figures across the picture for most of the lap and one partly behind the other only briefly in
    /// the turns; inside the floor and clear of every solid piece; starting and ending on its spot; a pure function of
    /// the clock.
    /// </summary>
    public sealed class TavernDanceCircuitTests
    {
        /// <summary>The kit's couple clips join the inside hands with the partners this far apart (rig 12 tavern
        /// clips, TUNABLES.dance.couple.gap).</summary>
        const float KitGapMetres = 0.56f;
        /// <summary>One art pixel, metres (32 px a metre): the most each joined hand may fall short of its partner's.</summary>
        const float ArtPixelMetres = 1f / 32f;
        /// <summary>A grown rig 12 figure's drawn width across the shoulders and the arms at the sides, metres: closer
        /// across the picture than this, one figure is partly behind the other.</summary>
        const float FigureWidthMetres = 0.45f;
        /// <summary>The most of a lap one partner may be partly behind the other, and the longest such stretch.</summary>
        const float MostStackedShare = 0.2f, LongestStackedSeconds = 3.5f;
        /// <summary>Real seconds a frame at 60 fps; and the most a dancer may move in one (no pop), metres.</summary>
        const float FrameSeconds = 1f / 60f, MostStepMetres = 0.05f;

        [Test]
        public void StrongStepDrivesBothFeetAndTheRiseWaitsForTheLightBeats()
        {
            var band = Band();
            var c = band.Circuit;
            double lap = DanceCircuitMath.LapSeconds(c, band, SecondsPerGameHour);
            double loop = band.LoopSeconds;
            double Drive(int beat) => DanceCircuitMath.PulseSeconds(c, (beat + 1) / 6d, loop)
                                     - DanceCircuitMath.PulseSeconds(c, beat / 6d, loop);
            Assert.Greater(Drive(0), Drive(1));
            Assert.Greater(Drive(0), Drive(2));
            Assert.AreEqual(0, Drive(0) + Drive(1) + Drive(2), 1e-5);
            Assert.Greater(DanceCircuitMath.Rise(c, .25), DanceCircuitMath.Rise(c, 0));
            Assert.Less(DanceCircuitMath.GesturePhase(c, DanceRole.Follow, .5, 6), .5);
            for (int i = 0; i < 180; i++)
            {
                double t = i / 180d;
                Vector2 Draw(DanceRole role)
                {
                    DanceCircuitMath.PartnerAt(c, t, role, 1f, out var feet, out _);
                    DanceCircuitMath.Phrase(c, t, lap, loop, t * lap / loop, role, out var step, out _);
                    return feet + step;
                }
                Assert.AreEqual(c.HoldGapMetres, Vector2.Distance(Draw(DanceRole.Lead), Draw(DanceRole.Follow)), 1e-4f);
            }
        }

        static float K => IsoGround.GroundDepthScale;
        static float SecondsPerGameHour => GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

        static TavernBandDef Band() => StPetersTavern.LoadBand();

        static IEnumerable<(NpcDanceActivityDef lead, NpcDanceActivityDef follow)> Couples(TavernBandDef band) =>
            band.Dancers.GroupBy(d => d.CoupleId)
                .Select(g => (g.Single(d => d.Role == DanceRole.Lead), g.Single(d => d.Role == DanceRole.Follow)));

        /// <summary>Partner positions undone from the depth scale: ground metres.</summary>
        static Vector2 Ground(Vector2 world) => new Vector2(world.x, world.y / K);

        [Test]
        public void TheCircuitIsAuthored_AndTheHoldIsWiderThanTheKits_ButTheHandsStillMeet()
        {
            TavernDanceCircuit c = Band().Circuit;
            Assert.That(c.IsSet, Is.True);
            Assert.That(c.HoldGapMetres, Is.GreaterThan(KitGapMetres), "the partners stand further apart than the kit's");
            Assert.That((c.HoldGapMetres - KitGapMetres) * 0.5f, Is.LessThanOrEqualTo(ArtPixelMetres + 1e-4f),
                        "each joined hand reaches within an art pixel of its partner's");
            Assert.That(c.RadiiMetres.y, Is.GreaterThan(c.RadiiMetres.x), "the oval runs up and down the floor");
        }

        [Test]
        public void ThePartnersAlwaysHoldTheGap_AndStandApartAcrossThePicture_MostOfTheLap()
        {
            TavernDanceCircuit c = Band().Circuit;
            const int samples = 2000;
            double lap = DanceCircuitMath.LapSeconds(in c, Band(), SecondsPerGameHour);
            Assert.That(lap, Is.GreaterThan(0d));
            int stacked = 0, run = 0, longest = 0;
            for (int i = 0; i < samples; i++)
            {
                double s = (double)i / samples;
                DanceCircuitMath.PartnerAt(in c, s, DanceRole.Lead, K, out Vector2 lead, out float hl);
                DanceCircuitMath.PartnerAt(in c, s, DanceRole.Follow, K, out Vector2 follow, out float hf);
                Assert.That(hl, Is.EqualTo(hf), "one facing");
                Assert.That(Vector2.Distance(Ground(lead), Ground(follow)), Is.EqualTo(c.HoldGapMetres).Within(1e-4f),
                            "the hold at " + s);
                // The follow is to the lead's right.
                float h = hl * Mathf.Deg2Rad;
                var right = new Vector2(Mathf.Cos(h), -Mathf.Sin(h));
                Assert.That(Vector2.Dot(Ground(follow) - Ground(lead), right), Is.GreaterThan(0f), "the follow on the right at " + s);
                bool behind = Mathf.Abs(follow.x - lead.x) < FigureWidthMetres;
                if (behind) { stacked++; run++; longest = Mathf.Max(longest, run); }
                else run = 0;
            }
            Assert.That(stacked / (float)samples, Is.LessThanOrEqualTo(MostStackedShare), "one behind the other too much of the lap");
            Assert.That(longest * lap / samples, Is.LessThanOrEqualTo(LongestStackedSeconds), "one behind the other too long at a time");
            TestContext.WriteLine($"lap {lap:F2} s; one partly behind the other {stacked * 100f / samples:F1}% of it, " +
                                  $"at most {longest * lap / samples:F2} s at a time");
        }

        [Test]
        public void EveryDancer_StaysInsideTheFloor_AndClearOfEverySolidPiece_AndOfTheOtherCouple()
        {
            TavernBandDef band = Band();
            TavernDanceCircuit c = band.Circuit;
            (Vector2 f0, Vector2 f1) = StPetersTavern.DanceFloorBox(band);
            List<(Vector2 min, Vector2 max)> solids = Solids(band);
            var couples = Couples(band).ToArray();
            const int samples = 720;
            for (int i = 0; i < samples; i++)
            {
                var at = new List<Vector2>();
                foreach ((NpcDanceActivityDef lead, NpcDanceActivityDef follow) in couples)
                foreach (NpcDanceActivityDef d in new[] { lead, follow })
                {
                    DanceCircuitMath.PartnerAt(in c, d.LapStart01 + (double)i / samples, d.Role, K, out Vector2 o, out _);
                    Vector2 p = StPetersTavern.StageStationOffset + o;
                    at.Add(p);
                    Assert.That(p.x - c.ClearanceMetres, Is.GreaterThanOrEqualTo(f0.x), d.Id + " off the floor's west edge");
                    Assert.That(p.x + c.ClearanceMetres, Is.LessThanOrEqualTo(f1.x), d.Id + " off the floor's east edge");
                    Assert.That(p.y - c.ClearanceMetres * K, Is.GreaterThanOrEqualTo(f0.y), d.Id + " off the floor's south edge");
                    Assert.That(p.y + c.ClearanceMetres * K, Is.LessThanOrEqualTo(f1.y), d.Id + " off the floor's north edge");
                    foreach ((Vector2 min, Vector2 max) in solids)
                        Assert.That(StPetersTavernKit.GapToBox(p, min, max), Is.GreaterThanOrEqualTo(c.ClearanceMetres * K),
                                    d.Id + " walks into a solid piece");
                }
                for (int a = 2; a < at.Count; a++)
                for (int b = 0; b < (a / 2) * 2; b++)
                    Assert.That(Vector2.Distance(Ground(at[a]), Ground(at[b])), Is.GreaterThan(c.ClearanceMetres * 2f),
                                "two couples run into each other");
            }
        }

        [Test]
        public void EachCouple_StartsAndEndsOnItsSpot_FacingItsWay()
        {
            TavernBandDef band = Band();
            TavernDanceCircuit c = band.Circuit;
            foreach ((NpcDanceActivityDef lead, NpcDanceActivityDef follow) in Couples(band))
            {
                Assert.That(follow.LapStart01, Is.EqualTo(lead.LapStart01), lead.CoupleId + ": one start");
                foreach (NpcDanceActivityDef d in new[] { lead, follow })
                {
                    DanceCircuitMath.PartnerAt(in c, d.LapStart01, d.Role, K, out Vector2 o, out float h);
                    Assert.That(Vector2.Distance(o, d.OffsetFromStation), Is.LessThan(5e-3f), d.Id + "'s spot is the circuit's place");
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(h, d.FacingDegrees)), Is.LessThan(0.5f), d.Id + " faces the circuit's way");
                    // At the stroke of the band and its last moment she is on her spot.
                    float from = band.PlaysFromHour, until = band.PlaysUntilHour - 1e-4f;
                    d.TryTravelAt(from, SecondsPerGameHour, 1f, 1f, K, out Vector2 first, out _);
                    d.TryTravelAt(until, SecondsPerGameHour, 1f, 1e-4f, K, out Vector2 last, out _);
                    Assert.That(Vector2.Distance(first, d.OffsetFromStation), Is.LessThan(1e-3f), d.Id + " starts on the spot");
                    Assert.That(Vector2.Distance(last, d.OffsetFromStation), Is.LessThan(1e-2f), d.Id + " ends on the spot");
                    // Before and after the music, the spot.
                    Assert.That(d.TryTravelAt(band.PlaysFromHour - 0.1f, SecondsPerGameHour, 1f, 1f, K, out Vector2 before, out _), Is.False);
                    Assert.That(before, Is.EqualTo(d.OffsetFromStation));
                }
            }
        }

        [Test]
        public void TheTravel_IsSmooth_AllEvening_EvenForADancerWhoArrivesLate_AndGoesRoundTheFloor()
        {
            TavernBandDef band = Band();
            float sph = SecondsPerGameHour;
            double evening = DanceCircuitMath.EveningSeconds(band, sph);
            const double lateSeconds = 4d;   // three game minutes behind her partner
            (Vector2 f0, Vector2 f1) = StPetersTavern.DanceFloorBox(band);
            foreach ((NpcDanceActivityDef lead, NpcDanceActivityDef follow) in Couples(band))
            {
                Vector2 min = lead.OffsetFromStation, max = min;
                foreach (NpcDanceActivityDef d in new[] { lead, follow })
                foreach (double late in new[] { 0d, lateSeconds })
                {
                    Vector2 last = d.OffsetFromStation;
                for (double t = 0d; t <= evening; t += FrameSeconds)
                {
                    float hour = band.PlaysFromHour + (float)(t / sph);
                    float since = (float)((t - late) / sph), until = (float)((evening - t) / sph);
                    Vector2 p = d.OffsetFromStation;
                    if (since >= 0f) d.TryTravelAt(hour, sph, since, until, K, out p, out _);
                    Assert.That(Vector2.Distance(Ground(p), Ground(last)), Is.LessThan(MostStepMetres),
                                $"{d.Id} jumps at {t:F2} s (late {late} s)");
                    last = p;
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
                }
                // The couple between them: across most of the floor's middle, and up and down most of its depth.
                Assert.That((max.x - min.x) / (f1.x - f0.x), Is.GreaterThan(0.45f), lead.CoupleId + " goes across the floor");
                Assert.That((max.y - min.y) / (f1.y - f0.y), Is.GreaterThan(0.7f), lead.CoupleId + " goes up and down the floor");
            }
        }

        [Test]
        public void TravellingHold_ClearsThePlatformChairsAndOccupiedPlacesForTheWholeLap()
        {
            var band = Band();
            var (lo, hi) = StPetersTavern.StageBox(band);
            float clearance = band.Circuit.ClearanceMetres;
            var seats = StPetersTavern.Seats.Select(s => s.Offset).ToList();
            seats.Add(StPetersTavern.KeeperPostOffset);
            seats.AddRange(band.Players.Select(p => StPetersTavern.StageStationOffset + p.OffsetFromStation));
            foreach (var dancer in band.Dancers.Where(d => d.TravelsInHold))
            {
                int n = dancer.WaltzMiddle.Length;
                double duration = band.LoopSeconds * dancer.WaltzBeats / band.BeatsPerLoop;
                // Four quarters. Include every baked pose and three interpolation points per frame.
                for (int sample = 0; sample < 16 * n; sample++)
                {
                    dancer.WaltzPresentation(null, duration * sample / (4 * n), 1f, K,
                        out var offset, out _, out _, out _);
                    var feet = StPetersTavern.StageStationOffset + offset;
                    Assert.Greater(StPetersTavernKit.GapToBox(feet, lo, hi), clearance * K);
                    foreach (var seat in seats)
                        Assert.Greater(Ground(feet - seat).magnitude, clearance * 2);
                    foreach (var chair in StPetersTavern.Furniture.Where(f => StPetersTavern.StageStoolNames.Contains(f.Name)))
                        Assert.Greater(Ground(feet - chair.Offset).magnitude, clearance + .21f);
                }
            }
        }

        [Test]
        public void Waltz_BothPartnersShareOneDrawnOriginAndKeepTheirOwnDepth()
        {
            var band = Band();
            int active = 0;
            foreach ((NpcDanceActivityDef lead, NpcDanceActivityDef follow) in Couples(band))
            {
                if (!lead.TravelsInHold) continue;
                active++;
                Assert.IsTrue(follow.TravelsInHold);
                Assert.AreEqual(48, lead.WaltzMiddle.Length);
                Assert.AreEqual(12, lead.WaltzBeats);
                double loop = band.LoopSeconds * lead.WaltzBeats / band.BeatsPerLoop;
                for (int i = 0; i < 4 * 48; ++i)
                {
                    double t = loop * (i + .25) / 48;
                    lead.WaltzAt(t, out var l, out var dl, out float hl, out float sl);
                    follow.WaltzAt(t, out var r, out var dr, out float hr, out float sr);
                    Assert.Less(Vector2.Distance(l + dl, r + dr), 0.0001f);
                    Assert.That((l + dl).magnitude, Is.EqualTo(1.25f).Within(0.001f));
                    Assert.Greater(Vector2.Distance(l, r), 0.61f);
                    Assert.AreEqual(hl, hr);
                    Assert.AreEqual(sl, sr);
                    Assert.AreEqual(Mathf.Repeat(180 - 90 * (i / 48), 360f), hl);
                }
            }
            Assert.AreEqual(1, active);
        }

        [Test]
        public void TheTravel_IsAPureFunctionOfTheClock()
        {
            TavernBandDef band = Band();
            NpcDanceActivityDef d = band.Dancers[0];
            float sph = SecondsPerGameHour;
            var seen = new List<(Vector2, float)>();
            for (int k = 0; k < 50; k++)
            {
                float hour = band.PlaysFromHour + 0.03f * k;
                d.TryTravelAt(hour, sph, 1f, 1f, K, out Vector2 p, out float h);
                seen.Add((p, h));
            }
            for (int k = 49; k >= 0; k--)   // backwards: no memory of the order asked in
            {
                float hour = band.PlaysFromHour + 0.03f * k;
                d.TryTravelAt(hour, sph, 1f, 1f, K, out Vector2 p, out float h);
                Assert.That(p, Is.EqualTo(seen[k].Item1));
                Assert.That(h, Is.EqualTo(seen[k].Item2));
            }
            TavernDanceCircuit c = band.Circuit;
            Assert.That(DanceCircuitMath.AngleAt(in c, 0.25), Is.EqualTo(DanceCircuitMath.AngleAt(in c, 1.25)).Within(1e-5f), "laps repeat");
            Assert.That(DanceCircuitMath.AngleAt(in c, 0.5), Is.EqualTo(Mathf.PI).Within(1e-3f), "half a lap is the west end");
            double lap = DanceCircuitMath.LapSeconds(in c, band, sph);
            double evening = DanceCircuitMath.EveningSeconds(band, sph);
            Assert.That(evening / lap, Is.EqualTo(System.Math.Round(evening / lap)).Within(1e-9), "whole laps an evening");
            Assert.That(lap / band.LoopSeconds, Is.EqualTo(c.LoopsPerLap).Within(c.LoopsPerLap * 0.5), "about the authored lap");
        }

        /// <summary>The ground floor's solid boxes, as the walk grid counts them, and the stage.</summary>
        static List<(Vector2 min, Vector2 max)> Solids(TavernBandDef band)
        {
            var boxes = new List<(Vector2, Vector2)>();
            foreach (StPetersTavern.Piece own in StPetersTavern.Furniture)
            {
                if (!own.Solid || own.Level != 0) continue;
                bool across = own.Facing % 4 == 0;
                Vector2 half = new Vector2(across ? own.Sheet.FootW : own.Sheet.FootD, (across ? own.Sheet.FootD : own.Sheet.FootW) * K) * 0.5f;
                boxes.Add((own.Offset - half, own.Offset + half));
            }
            foreach (StPetersTavernKit.Stood kit in StPetersTavernKit.Plan(new StPetersTavernKit.EditorKitAssets(), Vector2.zero))
                if (kit.Piece.Level == 0 && kit.Walls.Count > 0) boxes.Add((kit.FootMin, kit.FootMax));
            boxes.Add(StPetersTavern.StoveBox);
            boxes.Add(StPetersTavern.StageBox(band));
            return boxes;
        }
    }
}
