using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Every unscaled-time picture ticks on the one wall frame</b> (<c>Core/Time/WallFrame.cs</c>).
    /// The wall frame is <c>Time.unscaledDeltaTime</c> in play, so the hit-stop's time scale still cannot
    /// reach any of these; under a fixed-rate recording it is the capture step, so a recorded clip shows
    /// the cloud fade, the lamp pools, the foam, the camera feel and the figures' one-shots at the speed
    /// the game clock runs instead of at the editor's real frame rate (recording fault, 2026-12-13).
    ///
    /// <para>A source guard, because each of these takes its delta as an argument and a regression back to
    /// the raw unscaled delta is invisible to every behavioural test. Slow-tick THROTTLES (a refresh
    /// every N real seconds) are deliberately not on the list: they decide how often, not how far.</para>
    /// </summary>
    public class WallFramePresentationTests
    {
        private static readonly string[] Files =
        {
            "App/CameraFollow.cs",
            "App/FightStrainCamera.cs",
            "App/HitStopHost.cs",
            "Art/CloudShadowSystem.cs",
            "Art/FoamInjector.cs",
            "Art/LampPoolSystem.cs",
            "Art/MomentBurstEmitter.cs",
            "Boats/BoatCabinDoor.cs",
            "Boats/MeshHullDriver.cs",
            "Player/DigImpactRelay.cs",
            "Player/LiftFeedback.cs",
            "Player/PlayerFishingAnimator.cs",
            "Player/PlayerHaulAnimator.cs",
        };

        [Test]
        public void EveryPictureOnUnscaledTime_TicksOnTheWallFrame()
        {
            foreach (string rel in Files)
            {
                string src = File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Code", rel));
                StringAssert.Contains("WallFrame.DeltaSeconds", src, rel + " ticks on the wall frame");
                StringAssert.DoesNotContain("Time.unscaledDeltaTime", src,
                    rel + " reads the raw unscaled delta; use WallFrame.DeltaSeconds so a recording steps it");
            }
        }

        [Test]
        public void TheFightTremorsPhase_IsAccumulatedWallTime_NotTheUnscaledClock()
        {
            string src = File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Code", "App", "FightStrainCamera.cs"));
            StringAssert.DoesNotContain("Time.unscaledTime", src, "the tremor phase is its own wall clock");
            StringAssert.Contains("_shakeClock += dt", src, "stepped by the wall frame");
        }
    }
}
