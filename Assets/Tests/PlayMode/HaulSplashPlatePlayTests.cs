using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Review plates of a pot breaking the water, through the game's own camera at the game's zoom: the player
    /// hauling a pot from his dory at St Peters, and an NPC lobster boat hauling and setting at Nine Mile Creek.
    /// Each splash is caught a set number of engine frames after it starts (a fixed capture rate), so a before and
    /// an after show the same moment. GPU only, run by name; the plates land under the temporary cache path in a
    /// folder named by HH_PLATE_TAG and are never committed.
    /// </summary>
    public sealed class HaulSplashPlatePlayTests
    {
        private const string PlateDir = "haul-splash";
        private const string TagEnv = "HH_PLATE_TAG";
        private const string LobsterTrapPath = "Assets/_Project/Data/Traps/LobsterTrap.asset";
        private const string NpcDefId = "potday.nmc_doiron_yvette";
        private const float PlateHour = 10f;
        private const float FirstLightHour = 7f, LastLightHour = 17f, HourStep = 0.25f;
        private const int CaptureFps = 60;
        /// <summary>Engine frames after the splash starts at which each plate is taken: the column, then the rings.</summary>
        private static readonly int[] SplashFrames = { 9, 20 };
        /// <summary>The buoy is set this far off the dory toward her deepest water, inside the haul's 4 m reach.</summary>
        private const float BuoyOffM = 2.8f;
        private const float ProbeM = 3f;
        private const int ProbeBearings = 16;

        private WharfNightStage _stage;
        private bool _autoBindWas;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            NpcPotBoats.AutoBind = _autoBindWas;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        [UnityTest, Timeout(600000), Explicit("Review plates; run by name only.")]
        public IEnumerator Plates_ThePlayerHaulsAPotFromHisDory_StPeters()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            _autoBindWas = NpcPotBoats.AutoBind;
            string tag = Tag();

            _stage = new WharfNightStage("StPeters", PlateDir);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();

            TrapHaulController haul = Object.FindFirstObjectByType<TrapHaulController>();
            PlacedTrapService service = Object.FindFirstObjectByType<PlacedTrapService>();
            Assert.IsNotNull(haul, "the dory's haul controller");
            yield return _stage.SetNight(NearestBakedTideHour(haul.GetComponent<IHullTideRide>()));
            Assert.IsNotNull(service, "the trap service");
#if UNITY_EDITOR
            var trap = UnityEditor.AssetDatabase.LoadAssetAtPath<TrapDef>(LobsterTrapPath);
#else
            TrapDef trap = null;
#endif
            Assert.IsNotNull(trap, LobsterTrapPath);
            Vector2 dory = haul.transform.position;
            Vector2 seaward = Deepest(dory);

            // Aboard him: on deck, at her side toward the buoy, as a hauler stands.
            Time.timeScale = 1f;
            ControlSwitcher sw = Object.FindFirstObjectByType<ControlSwitcher>();
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(sw, "the control switcher");
            Assert.IsNotNull(player, "the player");
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = dory;
            player.position = new Vector3(dory.x, dory.y, player.position.z);
            yield return null;
            // Her picture rides the tide: at low water she is drawn well down the screen from her plan.
            IHullTideRide ride = haul.GetComponent<IHullTideRide>();
            Vector2 drawnRise = Vector2.up * ((ride as Object) != null ? ride.ScreenRiseNow() : 0f);
            yield return _stage.FrameOn(dory + drawnRise);
            _stage.SavePlate($"{tag}-player-0-moored.png", _stage.Capture());
            Time.timeScale = 1f;
            bool boarded = sw.TryInteract();
            for (int i = 0; i < 30; i++) yield return null;
            Debug.Log($"[{PlateDir}] boarded {boarded}, mode {sw.Mode}, dory {dory}, seaward {seaward}, " +
                      $"player {player.position}, picture rise {drawnRise.y:0.00}");

            Vector2 buoy = dory + seaward * BuoyOffM;
            Assert.IsNotNull(service.PlaceTrap(trap, null, buoy, "region.st_peters"), "the pot was set");
            for (int i = 0; i < 40; i++) yield return null;   // the set's own splash plays out

            Assert.IsTrue(haul.TryStartHaul(), "the haul started");
            haul.TickHaul(0.8f, holding: true);
            // Between her drawn hull and the buoy (the gear is drawn on its plan), so both are in the plate.
            yield return _stage.FrameOn(dory + 0.5f * drawnRise + seaward * (0.5f * BuoyOffM));
            _stage.SavePlate($"{tag}-player-1-hauling.png", _stage.Capture());

            while (haul.IsHauling) haul.TickHaul(0.5f, holding: true);
            yield return Splash($"{tag}-player-2-break");
        }

        [UnityTest, Timeout(600000), Explicit("Review plates; run by name only.")]
        public IEnumerator Plates_AnNpcLobsterBoatHaulsAndSets_NineMileCreek()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            _autoBindWas = NpcPotBoats.AutoBind;
            string tag = Tag();

            NpcPotBoats.AutoBind = false;
            _stage = new WharfNightStage("NineMileCreek", PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(9f);

            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            NpcPotDayDef def = null;
            foreach (NpcPotDayDef d in library.Days) if (d != null && d.Id == NpcDefId) def = d;
            Assert.IsNotNull(def, NpcDefId);
            MooredBoat hull = null;
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>())
                if (m.Owner != null && m.Owner.Id == def.OwnerId) hull = m;
            Assert.IsNotNull(hull, def.OwnerId);

            NpcPotBoats.AutoBind = true;
            float until = Time.realtimeSinceStartup + 3f;
            while ((NpcPotBoats.Instance == null || !NpcPotBoats.Instance.IsBound(NpcDefId)) && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsTrue(NpcPotBoats.Instance != null && NpcPotBoats.Instance.IsBound(NpcDefId), "she was not bound");

            double day = GameServices.SecondsPerDay;
            int dayIndex = NpcPotDay.DayIndexOf(GameServices.Clock.TotalSeconds, day);
            NpcPotDay today = NpcPotDay.Build(def, GameServices.Environment.WorldSeed, dayIndex, day);
            int mid = today.PotCount / 2;

            // Coming up: the last of the haul, framed and still, then the pot breaks the surface.
            yield return SeekAndSettle(today.HaulEnd[mid] - 0.4);
            yield return _stage.FrameOn(hull.transform.position);
            _stage.SavePlate($"{tag}-npc-1-hauling.png", _stage.Capture());
            GameServices.Clock.SeekTo(today.HaulEnd[mid] + 0.05);
            yield return Splash($"{tag}-npc-2-haul-break");

            // Going over: the set.
            yield return SeekAndSettle(today.SetStart[mid] - 0.4);
            yield return _stage.ReFrameOn(hull.transform.position);
            GameServices.Clock.SeekTo(today.SetStart[mid] + 0.05);
            yield return Splash($"{tag}-npc-3-set");
        }

        /// <summary>Run engine time at a fixed rate from the splash's start and take a plate at each of
        /// <see cref="SplashFrames"/>, holding the world still for each capture.</summary>
        private IEnumerator Splash(string name)
        {
            Time.captureFramerate = CaptureFps;
            Time.timeScale = 1f;
            int frame = 0;
            foreach (int at in SplashFrames)
            {
                while (frame < at) { yield return null; frame++; }
                Time.timeScale = 0f;
                yield return null;
                _stage.SavePlate($"{name}-f{at:00}.png", _stage.Capture());
                Time.timeScale = 1f;
            }
            Time.timeScale = 0f;
            Time.captureFramerate = 0;
        }

        /// <summary>The daylight hour at which her picture sits nearest her plan (the tide at the art's baked
        /// level): the figure on her deck, her hull and the gear are then drawn together, so the plate shows where
        /// the splash lands against all three. At low water the hull is drawn metres down the screen from a figure
        /// staged on her plan, which says nothing about the splash.</summary>
        private static float NearestBakedTideHour(IHullTideRide ride)
        {
            if ((ride as Object) == null || GameServices.Clock == null || GameServices.Config == null) return PlateHour;
            float best = PlateHour, least = float.MaxValue;
            for (float h = FirstLightHour; h <= LastLightHour; h += HourStep)
            {
                GameServices.Clock.SeekTo((1.0 + h / 24.0) * GameServices.Config.SecondsPerDay);
                float rise = Mathf.Abs(ride.ScreenRiseNow());
                if (rise < least) { least = rise; best = h; }
            }
            Debug.Log($"[{PlateDir}] nearest-baked-tide hour {best:0.00} (picture rise {least:0.00})");
            return best;
        }

        private static IEnumerator SeekAndSettle(double t)
        {
            GameServices.Clock.SeekTo(t);
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
        }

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

        private static string Tag()
        {
            string tag = System.Environment.GetEnvironmentVariable(TagEnv);
            return string.IsNullOrEmpty(tag) ? "plate" : tag;
        }
    }
}
