#if UNITY_EDITOR
using System.Collections;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public class NmcPlantHallPlayTests
    {
        static string PlateDir => System.Environment.GetEnvironmentVariable("HH_NMC_PLATES") ?? "NmcPlantHall";

        WharfNightStage _stage;
        PlayerWalkController _player;
        Rigidbody2D _body;
        BuildingInterior _plant;

        IEnumerator Load(float hour)
        {
            Assert.That(System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable),
                Is.Not.Null.And.Not.Empty, "the run must redirect the save before anything loads");
            _stage = new WharfNightStage("NineMileCreek", PlateDir, 504);
            yield return _stage.Load();
            yield return _stage.SetNight(hour);
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            _player = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.That(_player, Is.Not.Null, "no walker in the region");
            _body = _player.GetComponent<Rigidbody2D>();
            var go = GameObject.Find("NmcFishPlant");
            Assert.That(go, Is.Not.Null, "the plant is not in the region");
            Assert.That(go.TryGetComponent(out _plant), Is.True, "the plant has no BuildingInterior");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_player != null) _player.ConfigureWalkInput(null);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null; _player = null; _plant = null; _body = null;
        }

        // The stage freezes engine time once a plate is framed (Time.timeScale = 0), and a
        // WaitForFixedUpdate then never returns: engine time runs while the walker moves, and
        // ReFrameOn freezes it again.
        IEnumerator Put(Vector2 at)
        {
            Time.timeScale = 1f;
            _body.position = at; _body.linearVelocity = Vector2.zero;
            _player.transform.position = new Vector3(at.x, at.y, _player.transform.position.z);
            Physics2D.SyncTransforms();
            for (int i = 0; i < 4; i++) yield return null;
        }


        [UnityTest]
        public IEnumerator WalkTheDoorsAndCheckBothSides()
        {
            yield return Load(12f);
            var held = new HeldWalkIntents();
            var foot = System.Array.Find(_player.GetComponentsInChildren<Collider2D>(true), c => !c.isTrigger);
            Vector2 Feet() => foot.transform.TransformPoint(foot.offset);
            Vector2 AtFeet(Vector2 at) => at - (Feet() - (Vector2)_player.transform.position);
            _player.ConfigureWalkInput(held);
            var hall = GameObject.Find("NmcCommunityHall").GetComponent<BuildingInterior>();
            foreach (var b in new[] { _plant, hall })
            {
                var shell = b.transform.Find("Shell").GetComponent<SpriteRenderer>();
                var room = b.transform.Find("Interior").GetComponent<SpriteRenderer>();
                var inward = b == hall ? Vector2.right : Vector2.up;
                var front = (Vector2)b.transform.position + Vector2.down *
                    (b == hall ? 6.6f : 10f);
                var back = 2 * (Vector2)b.transform.position - front;
                foreach (Vector2 at in new[] { front, back })
                {
                    yield return Put(AtFeet(at));
                    Assert.IsFalse(b.IsInside);
                    Assert.IsTrue(shell.enabled);
                    Assert.IsFalse(room.enabled);
                    int actor = YSortSprite.OrderFor(Feet().y, SortingBands.DecorBase,
                        SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                    Assert.That(actor > shell.sortingOrder, Is.EqualTo(at == front), b.name + " at " + at);
                }

                Vector2 start = b.DoorWorld - inward * 1.1f;
                yield return Put(AtFeet(start));
                held.Walk(inward);
                for (float budget = 4; budget > 0 && !b.IsInside; budget -= Time.deltaTime)
                    yield return null;
                held.Release();
                Assert.IsTrue(b.IsInside, b.name + " stopped at " + _body.position);
                // The pivot can lift the roof before the feet have cleared the threshold.
                held.Walk(inward);
                for (float budget = 2; budget > 0 && Vector2.Dot(Feet() - b.DoorWorld, inward) < .5f; budget -= Time.deltaTime)
                    yield return null;
                held.Release();
                Assert.Greater(Vector2.Dot(Feet() - b.DoorWorld, inward), .3f, b.name + " blocked the entrance");
                Assert.IsFalse(shell.enabled);
                Assert.IsTrue(room.enabled);
                held.Walk(-inward);
                for (float budget = 4; budget > 0 && b.IsInside; budget -= Time.deltaTime)
                    yield return null;
                held.Release();
                Assert.IsFalse(b.IsInside);
                Assert.IsTrue(shell.enabled);

                // Same approach two metres along the wall must stop outside.
                yield return Put(AtFeet(start + new Vector2(inward.y, inward.x) * 2f));
                held.Walk(inward);
                for (float budget = 1; budget > 0; budget -= Time.deltaTime)
                    yield return null;
                held.Release();
                float depth = Vector2.Dot(Feet() - b.DoorWorld, inward);
                Debug.Log($"{b.name} wall contact feet {Feet()} depth {depth:F3}, revealed {b.IsInside}");
                Assert.That(depth, Is.InRange(-.6f, 0f), b.name + " must stop the feet on the outside face");
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator FrontBackAndRooms()
        {
            WharfNightStage.RequireAGraphicsDevice();
            yield return Load(12f);
            var hall = GameObject.Find("NmcCommunityHall").GetComponent<BuildingInterior>();
            Vector2 plant = _plant.transform.position;
            Vector2 parish = hall.transform.position;
            yield return Put(_plant.DoorWorld + Vector2.down);
            yield return _stage.FrameOn(plant);
            var lens = _stage.Camera.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
            bool was = lens && lens.enabled;
            float size = _stage.Camera.orthographicSize;
            if (lens) lens.enabled = false;
            try
            {
                foreach (var (label, hour, season) in new[] {
                    ("noon", 12f, Season.HighSummer), ("dusk", 19.5f, Season.HighSummer),
                    ("night", 22.5f, Season.HighSummer), ("winter", 12f, Season.HardWinter) })
                {
                    Time.timeScale = 1f;
                    var config = GameServices.Config;
                    double day = HiddenHarbours.Tests.Support.PlateCalendar.ElapsedDay(config, season, 14);
                    GameServices.Clock.SeekTo((day + hour / 24.0) * config.SecondsPerDay);
                    for (int i = 0; i < 6; ++i) yield return null;
                    float wait = 0f;
                    foreach (var d in Resources.LoadAll<StoreFrontDef>(StoreFrontDef.ResourcesFolder))
                        wait = Mathf.Max(wait, d.CheckRealSeconds);
                    yield return new WaitForSecondsRealtime(wait + .25f);
                    yield return Shot("Plant-front-" + label, _plant.DoorWorld + Vector2.down,
                        plant + new Vector2(1, 2), 21);
                    yield return Shot("Plant-dock-" + label, plant + new Vector2(22, 10),
                        plant + new Vector2(20, 2), 13);
                    yield return Shot("Hall-front-" + label, hall.DoorWorld + Vector2.left,
                        parish + Vector2.up * 3, 11);
                    yield return Shot("Hall-back-" + label, parish + new Vector2(7, 6),
                        parish + Vector2.up * 4, 10);
                    if (label != "noon") continue;

                    yield return Shot("Hall-rooms", parish + Vector2.left * 2, parish, 7.8f);
                    yield return Shot("Plant-west", plant + new Vector2(-5, -2.7f),
                        plant + new Vector2(-10, 0), 12);
                    yield return Shot("Plant-east", _plant.DoorWorld + Vector2.up * 2,
                        plant + new Vector2(11, 0), 12);
                    yield return Shot("Plant-staff", plant + new Vector2(-4, -7),
                        plant + new Vector2(-3, -6), 6);
                }
            }
            finally
            {
                _stage.Camera.orthographicSize = size;
                if (lens) lens.enabled = was;
            }
        }

        IEnumerator Shot(string name, Vector2 feet, Vector2 centre, float size)
        {
            yield return Put(feet);
            yield return _stage.ReFrameOn(centre);
            // Entering a room restores the walk zoom. Hold the camera at the review distance
            // through LateUpdate so the lighting overlay fits the same view as the grab.
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            var lens = _stage.Camera.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
            follow.enabled = false;
            try
            {
                if (lens) lens.enabled = false;
                _stage.Camera.orthographicSize = size;
                Time.timeScale = 1;
                for (int i = 0; i < 4; ++i) yield return null;
                _stage.Camera.orthographicSize = size;
                _stage.SavePlate(name + ".png", _stage.Capture());
            }
            finally { follow.enabled = true; }
        }
    }
}
#endif
