using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.App;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The skipper's trip on the wharf ladder with a crate (<see cref="NpcLadderLeg"/>): she steps across from her
    /// rail to the ladder, climbs rung by rung and steps off at the top, with no jump in any frame, inside the
    /// plan's time; and the crate she carries is drawn in front of her unless she faces away.
    /// </summary>
    public class NpcLadderLegTests
    {
        private const float FrameSeconds = 1f / 60f;
        private const float Seconds = 6f;
        private const float WalkSpeed = 1.3f;
        private const float LoopSeconds = 1.4f;
        // A drawn frame may move her one sheet frame of the stair (a rung over the clip's frames) plus her walk.
        private const float MostPerFrameMetres = 0.08f;

        private static readonly Vector2 Top = new Vector2(211f, 3.03f);
        private static readonly Vector2[] Feet =
        {
            new Vector2(211f, 1.93f),   // the rail as measured on day 1114
            new Vector2(210.8f, 0.9f),  // a low tide: the rail drawn a metre lower
            new Vector2(211.2f, 2.6f),  // a high tide: a short ladder
        };

        private static Vector2 At(NpcLadderLeg leg, float u, bool up)
        {
            NpcLadderLeg.Pose p = leg.At(u, up);
            return p.Climbing ? leg.ClimbAt(p.Phase, up) : p.Position;
        }

        [Test]
        public void TheLeg_StartsAtHerRail_EndsAtTheTop_AndFitsThePlansTime([Values(true, false)] bool up)
        {
            foreach (Vector2 foot in Feet)
            {
                NpcLadderLeg leg = NpcLadderLeg.Make(foot, Top, null, Seconds, WalkSpeed, LoopSeconds);
                Assert.That(leg.TotalSeconds, Is.EqualTo(Seconds).Within(1e-3f), $"foot {foot}");
                Assert.That(leg.ClimbSeconds, Is.GreaterThan(0f), $"foot {foot}: she climbs");
                Vector2 start = up ? foot : Top, end = up ? Top : foot;
                Assert.That((At(leg, 0f, up) - start).magnitude, Is.LessThan(1e-3f), $"foot {foot}: the leg starts where she is");
                Assert.That((At(leg, 1f, up) - end).magnitude, Is.LessThan(1e-3f), $"foot {foot}: the leg ends where she goes next");
            }
        }

        /// <summary>Fault A (the trailer's take): she went from her deck to the ladder head in one frame. Now no drawn
        /// frame moves her more than a step of the stair, and the climb itself takes seconds, not a frame.</summary>
        [Test]
        public void NoFrame_JumpsHer_AndTheClimbTakesSeconds([Values(true, false)] bool up)
        {
            foreach (Vector2 foot in Feet)
            {
                NpcLadderLeg leg = NpcLadderLeg.Make(foot, Top, null, Seconds, WalkSpeed, LoopSeconds);
                int frames = Mathf.CeilToInt(Seconds / FrameSeconds);
                Vector2 was = At(leg, 0f, up);
                float most = 0f;
                for (int f = 1; f <= frames; f++)
                {
                    Vector2 now = At(leg, Mathf.Min(1f, f * FrameSeconds / Seconds), up);
                    most = Mathf.Max(most, (now - was).magnitude);
                    was = now;
                }
                TestContext.WriteLine($"foot {foot} up {up}: climb {leg.ClimbSeconds:0.00} s, wait {leg.WaitSeconds:0.00} s, " +
                                      $"most per frame {most:0.000} m");
                Assert.That(most, Is.LessThan(MostPerFrameMetres), $"foot {foot}: a frame jumped her {most:0.000} m");
                float screenRise = Mathf.Abs(leg.Seat.y - leg.RungsStart.y);
                if (screenRise > 0.3f)
                    Assert.That(leg.ClimbSeconds, Is.GreaterThan(1f), $"foot {foot}: a climb of {screenRise:0.00} m in under a second");
            }
        }

        [Test]
        public void TheCrate_IsInFrontOfHer_OnlyWhenSheFacesTheCamera()
        {
            var def = ScriptableObject.CreateInstance<NpcPotDayDef>();
            try
            {
                Assert.That(NpcPotLandingWalk.CrateBehind(def, 0f), Is.True, "facing north (away): behind her");
                Assert.That(NpcPotLandingWalk.CrateBehind(def, 30f), Is.True, "facing north-east: behind her");
                Assert.That(NpcPotLandingWalk.CrateBehind(def, 90f), Is.True, "side on: behind her near arm, not over her");
                Assert.That(NpcPotLandingWalk.CrateBehind(def, 180f), Is.False, "facing the camera: in front");
                Assert.That(NpcPotLandingWalk.CrateBehind(def, 270f), Is.True, "side on, walking up the wharf: behind her near arm, not over her");
                Assert.That(NpcPotLandingWalk.CrateBehind(def, 135f), Is.False, "facing the camera, quartering: in front");
                Vector2 south = NpcPotLandingWalk.CrateHeldOffset(def, 180f);
                Vector2 north = NpcPotLandingWalk.CrateHeldOffset(def, 0f);
                Assert.That(south.y, Is.LessThan(north.y), "held ahead of her along the way she faces");
            }
            finally { Object.DestroyImmediate(def); }
        }
    }
}
