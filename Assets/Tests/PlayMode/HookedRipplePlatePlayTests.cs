using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Review plates of the water over a hooked fish, through the game's own camera at the game's zoom: the player
    /// aboard his dory at St Peters with a fish on, working across his bow. A strip of frames at a fixed capture
    /// rate, so a before and an after show the same moments. GPU only, run by name; the plates land under the
    /// temporary cache path in a folder named by HH_PLATE_TAG and are never committed.
    /// </summary>
    public sealed class HookedRipplePlatePlayTests
    {
        private const string PlateDir = "hooked-ripple";
        private const string TagEnv = "HH_PLATE_TAG";
        private const string FishId = "fish.atlantic_cod";
        private const float PlateHour = 15.25f;     // the dory's picture nearest her plan at St Peters (haul plates)
        private const int CaptureFps = 60;
        private const int WarmFrames = 60;          // the fight runs this long before the first plate
        private const int StripFrames = 6, StripStep = 8;
        private const float FishOutM = 3f;          // she is this far off the dory toward deep water
        private const float FishSpeedMps = 0.6f;    // and swims across his bow at this speed
        private const float ProbeM = 3f;
        private const int ProbeBearings = 16;

        private WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        [UnityTest, Timeout(600000), Explicit("Review plates; run by name only.")]
        public IEnumerator Plates_AHookedFishWorksAcrossHisBow_StPeters()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            string tag = System.Environment.GetEnvironmentVariable(TagEnv);
            if (string.IsNullOrEmpty(tag)) tag = "plate";

            _stage = new WharfNightStage("StPeters", PlateDir);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            yield return _stage.SetNight(PlateHour);

            TrapHaulController dory = Object.FindFirstObjectByType<TrapHaulController>();
            Assert.IsNotNull(dory, "the dory");
            Vector2 at = dory.transform.position;
            Vector2 seaward = Deepest(at);
            Vector2 across = new Vector2(-seaward.y, seaward.x);

            Time.timeScale = 1f;
            ControlSwitcher sw = Object.FindFirstObjectByType<ControlSwitcher>();
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(sw, "the control switcher");
            Assert.IsNotNull(player, "the player");
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.position = new Vector3(at.x, at.y, player.position.z);
            yield return null;
            sw.TryInteract();
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsNotNull(player.GetComponentInChildren<RodFightPresenter>(true) ?? player.GetComponent<RodFightPresenter>(),
                             "the player's rod presenter");

            Vector2 angler = player.position;
            Vector2 start = at + seaward * FishOutM - across * 1.2f;
            float runS = (WarmFrames + StripFrames * StripStep) / (float)CaptureFps;
            Vector2 mid = start + across * (FishSpeedMps * runS * 0.5f);
            yield return _stage.FrameOn(mid);

            EventBus.Publish(new FishingStateChanged(Fight(FishingPhase.Bite, start - angler)));
            yield return null;

            Time.captureFramerate = CaptureFps;
            int frame = 0;
            int last = WarmFrames + (StripFrames - 1) * StripStep;
            while (frame <= last)
            {
                Vector2 fish = start + across * (FishSpeedMps * frame / CaptureFps);
                EventBus.Publish(new FishingStateChanged(Fight(FishingPhase.FightDeep, fish - (Vector2)player.position)));
                yield return null;
                if (frame >= WarmFrames && (frame - WarmFrames) % StripStep == 0)
                {
                    Time.timeScale = 0f;
                    yield return null;
                    _stage.SavePlate($"{tag}-f{frame - WarmFrames:00}.png", _stage.Capture());
                    Time.timeScale = 1f;
                }
                frame++;
            }
            Time.captureFramerate = 0;
            Debug.Log($"[{PlateDir}] dory {at}, seaward {seaward}, fish from {start} across {across}, framed on {mid}");
        }

        private static FishingState Fight(FishingPhase phase, Vector2 off)
            => new FishingState(phase, 0.5f, 0.3f, FishId, FishId, FishCategory.InshoreGroundfish, 2.5f, 0.4f, false,
                                0.4f, off.x, off.y, 0f, 0f, 0f, 0f, off.x * 0.1f, off.y * 0.1f, 0f);

        /// <summary>The unit bearing from <paramref name="at"/> toward its deepest water within a few metres.</summary>
        private static Vector2 Deepest(Vector2 at)
        {
            ITidalTerrain bed = GameServices.TidalTerrain;
            Vector2 best = Vector2.down;
            float lowest = float.MaxValue;
            for (int i = 0; i < ProbeBearings; i++)
            {
                float a = i * (360f / ProbeBearings) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                float e = bed != null ? bed.ElevationAt(at + dir * ProbeM) : 0f;
                if (e < lowest) { lowest = e; best = dir; }
            }
            return best;
        }
    }
}
