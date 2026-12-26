#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public class RedrawnCapeBoatPlayTests : RedrawnBoatStage
    {
        protected override string Subject => "CapeIslander";
    }

    public class RedrawnInshoreLobsterBoatPlayTests : RedrawnBoatStage
    {
        protected override string Subject => "LobsterInshoreHardtopNorthumberland";
    }

    public class RedrawnInshoreOpenLobsterBoatPlayTests : RedrawnBoatStage
    {
        protected override string Subject => "LobsterInshoreOpenNorthumberland";
    }

    /// <summary>
    /// Opt-in pictures of a boat before and after she is redrawn: the same calls, the same places, the same
    /// light. Set HH_REDRAWN_PHOTOS to a folder; nothing here reads which layout she is on.
    /// </summary>
    public abstract class RedrawnBoatStage : WorkingBoatCameraStage
    {
        protected override string Neighbour => "MusselBoat";
        protected override string PhotoVariable => "HH_REDRAWN_PHOTOS";

        [UnityTest, Timeout(900000)]
        public IEnumerator EightHeadings_DayAndNight()
        {
            yield return Load("NineMileCreek");
            foreach (var b in Object.FindObjectsByType<MooredBoat>())
                if (b.Owner != null && !b.Owner.LiesAtTheFloat) b.gameObject.SetActive(false);
            Vector2 at = new Vector2(126, 60);
            yield return _stage.FrameOn(at);
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            follow.FramingHeld = true;
            follow.SetFraming(Hull(Subject).CameraWorldHeightMeters, false);
            foreach (int hour in new[] { 12, 22 })
            {
                yield return _stage.SetNight(hour);
                for (int i = 0; i < 8; i++)
                {
                    var boat = Spawn(Subject, at, i * 45f);
                    boat.GetComponentInChildren<BoatLamps>()?.SetCabinLights(CabinLightsSwitch.On);
                    yield return Grab($"{Subject}-{hour:00}-{i * 45:000}", at);
                    Object.DestroyImmediate(boat.gameObject);
                }
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator AtTheWheel_AtSea_AndAtThePier()
        {
            yield return BoardAtWheel();
            var boat = Object.FindAnyObjectByType<DevBoatPicker>().GetComponent<BoatController>();
            var player = Object.FindAnyObjectByType<PlayerWalkController>();
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            var env = Object.FindAnyObjectByType<HiddenHarbours.Environment.EnvironmentService>();
            float normal = Hull(Subject).CameraWorldHeightMeters;
            follow.FramingHeld = true;
            follow.SetFraming(normal, false);
            env.DevForceSeaState = true;
            foreach (bool rough in new[] { false, true })
            {
                env.DevSeaState01 = rough ? (float)Hull(Subject).MaxSafeSeaState / (float)SeaState.Storm : 0f;
                Time.timeScale = 1f;
                yield return new WaitForSeconds(3f);
                yield return Grab($"{Subject}-sea-{(rough ? "rough" : "calm")}", boat.transform.position);
            }
            env.DevForceSeaState = false;

            // Monique's own place at the St Peters pier, her boat put aside.
            var hers = Object.FindObjectsByType<MooredBoat>(FindObjectsInactive.Include)
                .First(b => b.Owner != null && b.Owner.Id == "owner.landry_monique");
            float datum = hers.GetComponentInChildren<HullTideRide>(true).BakedWaterlineElevation;
            hers.gameObject.SetActive(false);
            boat.GetComponent<HullTideRide>().Configure(datum);
            foreach (int hour in new[] { 12, 22 })
            {
                yield return _stage.SetNight(hour);
                foreach (int angle in new[] { 270, 0 })
                {
                    boat.transform.SetPositionAndRotation(new Vector3(208.5f, .13f, 0), Quaternion.Euler(0, 0, -angle));
                    boat.GetComponentInChildren<BoatLamps>()?.SetCabinLights(CabinLightsSwitch.On);
                    foreach (float zoom in new[] { normal, 8f })
                    {
                        follow.SetFraming(zoom, false);
                        Time.timeScale = 1f;
                        yield return new WaitForSeconds(.5f);
                        yield return Grab($"{Subject}-pier-{hour:00}-{angle:000}-{(zoom == normal ? "normal" : "near")}",
                                          boat.transform.position);
                    }
                }
            }
            var presenter = player.GetComponent<DeckRiderMeshPresenter>();
            Debug.Log($"[{Subject}] at the wheel: {presenter.DrawnStateKey} mesh {presenter.DrawsInsteadOfSprite} {presenter.NotDrawingReason}");
        }
    }
}
#endif
