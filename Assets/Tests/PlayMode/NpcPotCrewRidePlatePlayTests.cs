using System.Collections;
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
    /// Plates of a hand riding an NMC lobster boat in the real Nine Mile Creek scene, through the game's own camera:
    /// aboard at the wharf before she leaves, under way, at a hauling stop, and stepped off at home. GPU only; CI
    /// skips it. The plates land under the temporary cache path and are never committed.
    /// </summary>
    public sealed class NpcPotCrewRidePlatePlayTests
    {
        private const string SceneName = "NineMileCreek";
        private const string PlateDir = "npc-crew-ride";
        private const string DefId = "potday.nmc_doiron_yvette";
        private const string PlayerId = "player.plate";
        private const float SettleRealSeconds = 0.5f;
        private const float StepTimeoutSeconds = 5f;

        private WharfNightStage _stage;
        private bool _autoBindWas;
        private bool _framed;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            NpcPotBoats.AutoBind = _autoBindWas;
            NpcPotCrewRide ride = NpcPotCrewRide.Instance;
            if (ride != null) ride.ConfigureActingPlayer(null);
            GameServices.CrewAboard.SignOff(PlayerId);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AHand_AboardAtTheWharf_UnderWay_AtAPot_AndAshoreAgain()
        {
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "a plate run never writes the player's save");
            _autoBindWas = NpcPotBoats.AutoBind;

            NpcPotBoats.AutoBind = true;
            _stage = new WharfNightStage(SceneName, PlateDir);
            yield return _stage.Load();
            yield return _stage.SetNight(9f);

            NpcPotDayLibrary library = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            NpcPotDayDef def = null;
            foreach (NpcPotDayDef d in library.Days) if (d != null && d.Id == DefId) def = d;
            Assert.IsNotNull(def, DefId);

            float until = Time.realtimeSinceStartup + 3f;
            while ((NpcPotBoats.Instance == null || !NpcPotBoats.Instance.IsBound(DefId)) && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsTrue(NpcPotBoats.Instance != null && NpcPotBoats.Instance.IsBound(DefId), "she was not bound in the real scene");
            NpcPotCrewRide ride = NpcPotCrewRide.Instance;
            Assert.IsNotNull(ride);

            Transform player = GameServices.PlayerTransform;
            if (player == null)
            {
                // A region loaded on its own has its player on foot but no boot scene to publish him.
                var walk = Object.FindAnyObjectByType<HiddenHarbours.Player.PlayerWalkController>();
                if (walk != null) { player = walk.transform; GameServices.PlayerTransform = player; }
            }
            Assert.IsNotNull(player, "the region spawned no player");

            IGameClock clock = GameServices.Clock;
            double day = GameServices.SecondsPerDay;
            int dayIndex = NpcPotDay.DayIndexOf(clock.TotalSeconds, day);
            NpcPotDay today = NpcPotDay.Build(def, GameServices.Environment.WorldSeed, dayIndex, day);

            // Signed on (a test call; the sign-on talk is a later piece), standing at the top of her ladder.
            VoyageVerdict verdict = GameServices.CrewAboard.SignOnPlayer(def.OwnerId, PlayerId);
            Assert.IsTrue(verdict.Allowed, $"sign on refused: {verdict.Reason} {verdict.Detail}");
            ride.ConfigureActingPlayer(PlayerId);

            clock.SeekTo(today.DepartSeconds - 60.0);
            Vector2 wharf = def.LandingRoute[0];
            var body = player.GetComponentInParent<Rigidbody2D>();
            player.position = new Vector3(wharf.x, wharf.y, player.position.z);
            if (body != null) body.position = wharf;
            for (int i = 0; i < 3; i++) yield return null;

            Assert.IsTrue(ride.TryBoard(DefId), "he could not step aboard at her berth");
            until = Time.realtimeSinceStartup + StepTimeoutSeconds;
            while (!ride.IsAboard && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(ride.IsAboard, "the hop aboard never landed");

            // Daylight plates: the last pot of her day and her passage home are the latest she is out, so the
            // light is full there. The pre-departure plate is before dawn by her timetable; the daylight berth
            // plate is taken when she is home again, before he steps off.
            int lastPot = today.PotCount - 1;
            double haulAtLight = (today.HaulStart[lastPot] + today.HaulEnd[lastPot]) * 0.5;
            double lastSet = today.SetEnd.Length > 0 ? today.SetEnd[today.SetEnd.Length - 1] : today.HaulEnd[lastPot];
            double homeward = lastSet + (today.ReturnSeconds - lastSet) * HomewardFraction;

            yield return Shoot("r2-0-aboard-at-the-wharf-predawn.png", today.DepartSeconds - 30.0, player, ride);
            Assert.IsTrue(ride.IsAboard);
            yield return Shoot("r2-1-under-way.png", homeward, player, ride);
            Assert.AreEqual(NpcPotBoatStage.PassageHome, today.PoseAt(homeward).Stage, "under way, homeward");
            Assert.IsTrue(ride.IsAboard, "he went with her");
            yield return Shoot("r2-2-at-a-hauling-stop.png", haulAtLight, player, ride);
            Assert.IsTrue(ride.IsAboard, "he is still aboard at the pot");
            Assert.IsFalse(ride.CanStepAshore, "no way off at sea");

            yield return Shoot("r2-4-aboard-at-the-berth-daylight.png", today.ReturnSeconds + 5.0, player, ride);
            Assert.AreEqual(NpcPotBoatStage.AtBerth, today.PoseAt(today.ReturnSeconds + 5.0).Stage);
            // A plate leaves engine time frozen (the stage's FrameOn, law 1) and the hop plays on engine time:
            // run it again or he hangs mid-hop.
            Time.timeScale = 1f;
            Assert.IsTrue(ride.TryStepAshore(), "he could not step off at home");
            until = Time.realtimeSinceStartup + StepTimeoutSeconds;
            while (ride.IsRiding && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsFalse(ride.IsRiding, "the hop ashore never landed");
            yield return Shoot("r2-3-home-stepped-ashore.png", today.ReturnSeconds + 5.0, player, ride);
        }

        private const float HomewardFraction = 0.4f;   // part way home: clear of her last pot and of the wharf
        private const string MeshFigureName = "MeshCharacter";   // DeckRiderMeshPresenter's aboard figure root

        private IEnumerator Shoot(string name, double clockSeconds, Transform player, NpcPotCrewRide ride)
        {
            GameServices.Clock.SeekTo(clockSeconds);
            Time.timeScale = 1f;
            float until = Time.realtimeSinceStartup + SettleRealSeconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            Vector2 at = player.position;
            if (_framed) yield return _stage.ReFrameOn(at);
            else { yield return _stage.FrameOn(at); _framed = true; }
            AssertDrawnIfAboard(name, player, ride);
            _stage.SavePlate(name, _stage.Capture());
            Debug.Log($"[{PlateDir}] {name}: clock {GameServices.Clock.HourOfDay:0.00} h, player {player.position}");
            // What draws him at this plate: every renderer on his rig, on or off, and where.
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
                Debug.Log($"[{PlateDir}] {name} renderer '{r.name}' ({r.GetType().Name}) on={r.enabled && r.gameObject.activeInHierarchy} " +
                          $"layer={r.sortingLayerName}/{r.sortingOrder} at {r.transform.position}");
        }

        /// <summary>While he rides, the real scene's rig draws him on her: his deck rider is drawing, and its
        /// figure (the mesh inside her hull's own pass, or the rider sprite over her group) is on.</summary>
        private static void AssertDrawnIfAboard(string name, Transform player, NpcPotCrewRide ride)
        {
            var rider = player.GetComponentInParent<HiddenHarbours.Player.DeckRiderVisual>();
            Assert.IsNotNull(rider, $"{name}: the region's player has a deck rider");
            if (!ride.IsAboard)
            {
                Assert.IsFalse(rider.IsDrawing, $"{name}: ashore the rider is dark");
                return;
            }
            Assert.IsTrue(rider.IsCarried && rider.IsDrawing, $"{name}: his rider draws him aboard her");
            NpcPotBoats.Instance.TryGetBoat(DefId, out _, out MooredBoat hull, out _);
            var group = hull.GetComponent<UnityEngine.Rendering.SortingGroup>();
            var sprite = rider.RiderTransform.GetComponent<SpriteRenderer>();
            Debug.Log($"[{PlateDir}] {name}: rider sprite on={sprite.enabled} order={sprite.sortingOrder} " +
                      $"suppressed-by-mesh={rider.SpriteSuppressed} hull group={(group != null ? group.sortingOrder : 0)} " +
                      $"slot={rider.DeckOccupantSlot} occluder=[{rider.DeckOccluderId * 255f:0},{rider.DeckOccluderIdTop * 255f:0}] " +
                      $"stand={rider.DeckStandRigLocal}");
            if (rider.SpriteSuppressed)
            {
                // The mesh figure draws inside her hull's facet pass: her z-buffer hides him behind her house.
                Renderer mesh = null;
                foreach (Renderer r in hull.GetComponentsInChildren<Renderer>())
                    for (Transform t = r.transform; t != null && t != hull.transform && mesh == null; t = t.parent)
                        if (t.name == MeshFigureName) mesh = r;
                Assert.IsNotNull(mesh, $"{name}: his mesh figure stands inside her hull");
                Assert.IsTrue(mesh.enabled, $"{name}: and is drawn");
                return;
            }
            Assert.IsTrue(sprite.enabled, $"{name}: his rider sprite is on");
            Assert.IsNotNull(group, $"{name}: her hull sorts as one group");
            Assert.Greater(sprite.sortingOrder, group.sortingOrder, $"{name}: over her deck");
        }
    }
}
