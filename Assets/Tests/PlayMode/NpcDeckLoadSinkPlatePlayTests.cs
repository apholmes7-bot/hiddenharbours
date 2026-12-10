using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A stacked deck sits lower</b>: Monique's boat in St Peters on her setting day, with her deck empty (her
    /// string still on the wharf before she casts off) and loaded for her first trip, drawn by the runtime's own
    /// stack presenter fed her real day. Her published deck load (<see cref="IDeckLoad"/>) reaches her load ledger
    /// through <see cref="DeckLoadAboardSource"/> and the mesh drawer lowers her by its drawn sink. She is held at
    /// her mooring for the camera. GPU only; CI skips it. The two crops and a side-by-side land beside
    /// <c>HH_BOAT_LOAD_FEEL_NUMBERS</c> (else the temporary cache), the numbers in the log.
    /// </summary>
    public sealed class NpcDeckLoadSinkPlatePlayTests
    {
        private const string PlateDir = "deck-load-sink";
        private const string DayPath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";
        private const float NoonHour = 12f;
        private const int Seed = 1234;
        // Each shot waits out the flat sea's settle (unscaled seconds) plus this, with the eased sink re-started
        // at rest, then a few frames so the settled pose is the one drawn.
        private const float ExtraSettleSeconds = 0.25f;
        private const int PostFrames = 3;
        private const float CropWidthMeters = 13f, CropHeightMeters = 9f;

        private WharfNightStage _stage;
        private bool _autoBindWas;
        private NpcPotStacks _stacks;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _stacks?.Dispose();
            _stacks = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            NpcPotBoats.AutoBind = _autoBindWas;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator StPeters_MoniquesSettingDay_HerLoadedDeck_SitsLowerThanHerEmptyOne()
        {
#if UNITY_EDITOR
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(DayPath);
#else
            NpcPotDayDef def = null;
            Assert.Ignore("editor only");
#endif
            Assert.IsNotNull(def, DayPath);
            Assert.IsNotNull(NpcPotStacks.Pot, "bake the deck gear: no pot stack def in Resources");
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            _autoBindWas = NpcPotBoats.AutoBind;
            NpcPotBoats.AutoBind = false;
            _stage = new WharfNightStage("StPeters", PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(NoonHour);

            MooredBoat hull = null;
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == def.OwnerId) hull = m;
            Assert.IsNotNull(hull, $"no moored boat for {def.OwnerId}");

            NpcPotDay day = SettingDay(def);
            _stacks = new NpcPotStacks(def, hull);
            var ledger = hull.GetComponent<BoatLoadAboard>();
            var driver = hull.GetComponent<MeshHullDriver>();
            Assert.IsNotNull(ledger, "her stacks mount a load ledger on her");
            Assert.IsNotNull(driver, "her hull is drawn by the mesh drawer");
            Assert.AreSame(hull.Owner.Boat, ledger.Hull, "the ledger resolves for her own hull");

            Vector2 at = hull.transform.position;
            var shots = new[] { ("empty", day.DepartSeconds - 30.0), ("loaded", day.TripDepartSeconds[0] + 1.0) };
            var crops = new Texture2D[shots.Length];
            float emptySink = -1f, emptyRide = 0f;
            for (int s = 0; s < shots.Length; s++)
            {
                (string tag, double t) = shots[s];
                _stacks.Tick(day, t, false);
                ledger.Resolve();
                // The plate's clock is held, so restart the eased picture at rest on this load (a hull set anew
                // snaps it on the next draw) rather than wait out the lag on a clock that does not move.
                ledger.SetHull(null);
                ledger.SetHull(hull.Owner.Boat);
                ledger.Resolve();
                if (_stage.Camera == null) yield return _stage.FrameOn(at);
                else yield return _stage.ReFrameOn(at);
                float until = Time.unscaledTime + GameServices.BoatLoad.FlatSeaSettleSeconds + ExtraSettleSeconds;
                for (int i = 0; Time.unscaledTime < until || i < PostFrames; i++)
                {
                    _stacks.Tick(day, t, false);
                    yield return null;
                }
                IDeckLoad published = hull.GetComponent<IDeckLoad>();
                Debug.Log($"[{PlateDir}] {tag}: aboard {_stacks.AboardShown}, published {published?.DeckLoadKg ?? -1f:0} kg, " +
                          $"ledger {ledger.LoadKg:0} kg, sink {ledger.Effect.SinkMeters * 100f:0.0} cm, trim " +
                          $"{ledger.Effect.TrimDegrees:0.00} deg, drawn sink {driver.LoadSinkMeters * 100f:0.0} cm, " +
                          $"ride {driver.DrawnRideMeters:0.000} m, flat cut {driver.FlatSeaCutDrawnMeters:0.000} m, " +
                          $"afloat {driver.ReadsAfloat()} for {driver.FlatAfloatSeconds:0.00} s");
                Assert.AreEqual(published != null ? published.DeckLoadKg : 0f, ledger.LoadKg, 1e-3f,
                                $"{tag}: the ledger weighs what she publishes");
                crops[s] = Crop(_stage.Capture(), at);
                Save($"monique-{tag}.png", crops[s]);
                if (s == 0)
                {
                    Assert.AreEqual(0, _stacks.AboardShown, "before she casts off her pots are on the wharf");
                    Assert.IsTrue(ledger.Effect.IsNeutral, "an empty deck is exactly the empty boat");
                    emptySink = driver.LoadSinkMeters;
                    emptyRide = driver.DrawnRideMeters;
                }
                else
                {
                    Assert.Greater(_stacks.AboardShown, 0, "her first trip is loaded");
                    Assert.Greater(ledger.Effect.SinkMeters, 0.05f, "a stacked deck draws her visibly lower");
                    Assert.Greater(driver.LoadSinkMeters, emptySink, "the drawer lowers her by it");
                    Assert.Less(driver.DrawnRideMeters, emptyRide, "her drawn ride comes down with the load");
                }
            }
            Save("monique-empty-vs-loaded.png", SideBySide(crops[0], crops[1]));
            foreach (Texture2D t in crops) Object.DestroyImmediate(t);
        }

        private static NpcPotDay SettingDay(NpcPotDayDef def)
        {
            double spd = GameConfig.DefaultSecondsPerDay;
            for (int d = 1; d < 8 * GameConfig.DefaultDaysPerSeason; d++)
            {
                NpcPotDay day = NpcPotDay.Build(def, Seed, d, spd, GameConfig.DefaultDaysPerSeason, GameConfig.DefaultDaysPerSeason);
                if (day.SettingDay) return day;
            }
            Assert.Fail($"{def.Id}: no setting day");
            return null;
        }

        private Texture2D Crop(byte[] frame, Vector2 at)
        {
            Camera cam = _stage.Camera;
            int w = _stage.Width, h = _stage.Height;
            float ppm = h / (2f * cam.orthographicSize);
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));
            int cw = Mathf.Min(w, Mathf.RoundToInt(CropWidthMeters * ppm));
            int ch = Mathf.Min(h, Mathf.RoundToInt(CropHeightMeters * ppm));
            int x0 = Mathf.Clamp(Mathf.RoundToInt(vp.x * w) - cw / 2, 0, w - cw);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(vp.y * h) - ch / 2, 0, h - ch);
            var crop = new byte[cw * ch * 4];
            for (int y = 0; y < ch; y++)
                System.Array.Copy(frame, ((y0 + y) * w + x0) * 4, crop, y * cw * 4, cw * 4);
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(crop);
            tex.Apply();
            return tex;
        }

        private static Texture2D SideBySide(Texture2D a, Texture2D b)
        {
            int h = Mathf.Max(a.height, b.height);
            var tex = new Texture2D(a.width + b.width, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(new Color32[tex.width * h]);
            tex.SetPixels(0, 0, a.width, a.height, a.GetPixels());
            tex.SetPixels(a.width, 0, b.width, b.height, b.GetPixels());
            tex.Apply();
            return tex;
        }

        private static void Save(string name, Texture2D tex)
        {
            string numbers = System.Environment.GetEnvironmentVariable("HH_BOAT_LOAD_FEEL_NUMBERS");
            string dir = !string.IsNullOrEmpty(numbers)
                ? Path.GetDirectoryName(numbers)
                : Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"[{PlateDir}] plate written: {path} ({tex.width}x{tex.height})");
        }
    }
}
