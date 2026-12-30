#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public class DeckBargePlatePlayTests
    {
        const string Boats = "Assets/_Project/Data/Boats/";
        const string Prefabs = "Assets/_Project/Prefabs/Boats/";
        WharfNightStage _stage;
        string _output;
        bool _intro;

        [Test]
        public void RemovableLoad_HasSocketsAndDoesNotChangeTheBareDeck()
        {
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(Boats + "DeckBarge.asset");
            Assert.IsTrue(hull.Visual.Deck.HasWalkableDeck());
            Assert.IsTrue(hull.Visual.HullMesh.IsUsable());
            Assert.That(hull.Visual.Deck.HasHelmStation, Is.False);
            foreach (string name in new[] { "DeckMortarFour", "DeckMortarSix" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab");
                var load = prefab.GetComponent<DeckMortarRack>();
                Assert.IsTrue(load.Fitting.StandsOnDeck);
                Assert.IsTrue(load.LaunchPoints.All(p => p.localPosition.z > 0));
            }
        }

        [UnityTearDown]
        public IEnumerator Release()
        {
            if (_stage == null) yield break;
            yield return _stage.TearDown();
            GameServices.OpeningCinematicRunning = _intro;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _stage = null;
        }

        MooredBoat Spawn(string name, Vector2 at, float heading, bool crew = false)
        {
            var owner = _stage.Track(ScriptableObject.CreateInstance<BoatOwnerDef>());
            owner.Boat = AssetDatabase.LoadAssetAtPath<BoatHullDef>(Boats + name + ".asset");
            owner.Id = "owner.plate_" + owner.Boat.Id.Replace("boat.", "");
            owner.DisplayName = name;
            if (crew) owner.Skipper = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(Boats + "Owners/BernardCeleste.asset").Skipper;
            var go = _stage.Track(new GameObject(name));
            go.SetActive(false);
            go.transform.position = at;
            var boat = go.AddComponent<MooredBoat>();
            boat.Configure(owner, heading);
            go.SetActive(true);
            boat.SetWay(VesselWay.UnderWay);
            Assert.IsTrue(boat.IsPresented, name);
            return boat;
        }

        IEnumerator Grab(string name, Vector2 center)
        {
            yield return _stage.ReFrameOn(center);
            for (int i = 0; i < 4; i++) yield return null;
            var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(_stage.Capture());
            tex.Apply();
            if (!name.Contains("wharf"))
            {
                // Keep a native pixel crop of the same camera for the deck and compass.
                int width = Mathf.Min(tex.width, 800), height = Mathf.Min(tex.height, 560);
                Color[] crop = tex.GetPixels((tex.width-width)/2, (tex.height-height)/2, width, height);
                Object.DestroyImmediate(tex);
                tex = new Texture2D(width,height,TextureFormat.RGBA32,false);
                tex.SetPixels(crop);
                tex.Apply();
            }
            File.WriteAllBytes(Path.Combine(_output, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[barge] {name} hour {GameServices.Clock.HourOfDay:F2}, water {HullTideRide.WaterLevelNow():F3}, ortho {_stage.Camera.orthographicSize}");
        }

        [UnityTest]
        public IEnumerator WharfByDayAndNight()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _output = System.Environment.GetEnvironmentVariable("HH_BARGE_PLATES");
            if (string.IsNullOrEmpty(_output)) Assert.Ignore("Set HH_BARGE_PLATES to a plate folder for the visual review.");
            Directory.CreateDirectory(_output);
            _intro = GameServices.OpeningCinematicRunning;
            _stage = new WharfNightStage("NineMileCreek", "BargeWharf", 1024);
            yield return _stage.Load();
            ShellFlow.Reset();
            InteractionGate.Reset();
            GameServices.OpeningCinematicRunning = false;
            var clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            yield return _stage.SetNight(12);
            // Clear the resident berths in this transient stage. Keep the trench and the real wall.
            var wall = Object.FindObjectsByType<MooredBoat>(FindObjectsSortMode.None)
                .Where(b => b.Owner != null && !b.Owner.LiesAtTheFloat).OrderBy(b => b.Owner.BerthIndex).ToArray();
            Assert.IsNotEmpty(wall);
            Vector2 at = new Vector2(121,83);
            foreach (var hull in wall) hull.gameObject.SetActive(false);
            var wide = at + new Vector2(-1,-6);
            yield return _stage.FrameOn(wide);
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            follow.FramingHeld = true;
            follow.SetFraming(_stage.Height / 32f, false);
            var tug = Spawn("HarbourTug", at + new Vector2(1,-15), 100);
            var dory = Spawn("Dory", at + new Vector2(-6,-7), 62);
            yield return Grab("01-wharf-before", wide);
            var boat = Spawn("DeckBarge", at, 90, true);
            var ride = boat.GetComponentInChildren<HullTideRide>();
            Assert.IsNotNull(ride);
            var posed = boat.GetComponentInChildren<IsoFacetHullRenderer>().PosedMesh;
            Assert.IsNotNull(posed);
            yield return Grab("02-wharf-day", wide);
            Assert.That(boat.OccupantStandRigMeters.z, Is.EqualTo(1.68f).Within(.01f));
            yield return Grab("03-deck-empty", at);
            foreach (var row in new[] { ("DeckMortarFour",-4f), ("DeckMortarSix",0f), ("DeckMortarFour",4f) })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + row.Item1 + ".prefab");
                var rack = Object.Instantiate(prefab, posed, false);
                rack.transform.localPosition = new Vector3(0,row.Item2,boat.Visual.HullMesh.WatertightDeckHeightMeters);
            }
            boat.StandTheSkipperAt(new Vector3(2.22f,0,1.68f));
            yield return Grab("04-racks-and-watch", at);
            yield return _stage.SetNight(21.65f);
            yield return Grab("05-navigation-lights", at);
            yield return Grab("06-wharf-night", wide);

            // Search the game's tide in daylight to keep both plates legible.
            float Sea(double t) => GameServices.Environment.WaterLevelAt(t);
            double step = GameServices.Config.SecondsPerDay / 144.0;
            var times = Enumerable.Range(0, 28 * 60).Select(i => (i / 60 * 144 + 48 + i % 60) * step)
                .Where(t => Sea(t) > ride.BedElevation + ride.DraughtMetres + .05f)
                .OrderBy(Sea).ToArray();
            double low = times.First(t => Sea(t) <= Sea(t-step) && Sea(t) <= Sea(t+step));
            double high = times.Last(t => Sea(t) >= Sea(t-step) && Sea(t) >= Sea(t+step));
            Assert.Less(Sea(low), 0);
            Assert.Greater(Sea(high), 0);
            foreach (var tide in new[] { ("07-low-water",low), ("08-high-water",high) })
            {
                clock.SeekTo(tide.Item2);
                yield return Grab(tide.Item1, at);
                Debug.Log($"[barge] bed {ride.BedElevation} aground {ride.IsAgroundNow()}");
                Assert.IsFalse(ride.IsAgroundNow());
            }
            // Open water off the wall for the compass, one camera and light for all eight.
            yield return _stage.SetNight(12);
            Object.DestroyImmediate(boat.gameObject);
            Object.DestroyImmediate(tug.gameObject);
            Object.DestroyImmediate(dory.gameObject);
            at.y -= 19;
            for (int i = 0; i < 8; i++)
            {
                var heading = Spawn("DeckBarge", at, i * 45f);
                yield return Grab($"heading-{i * 45:000}", at);
                Object.DestroyImmediate(heading.gameObject);
            }
        }
    }
}
#endif
