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
            int midPot = today.PotCount / 2;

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

            yield return Shoot("0-aboard-at-the-wharf.png", today.DepartSeconds - 30.0, player);
            Assert.IsTrue(ride.IsAboard);
            yield return Shoot("1-under-way.png", (today.DepartSeconds + today.GaffStart[0]) * 0.5, player);
            Assert.IsTrue(ride.IsAboard, "he went with her");
            yield return Shoot("2-at-a-hauling-stop.png", (today.HaulStart[midPot] + today.HaulEnd[midPot]) * 0.5, player);
            Assert.IsTrue(ride.IsAboard, "he is still aboard at the pot");
            Assert.IsFalse(ride.CanStepAshore, "no way off at sea");

            clock.SeekTo(today.ReturnSeconds + 5.0);
            Time.timeScale = 1f;
            until = Time.realtimeSinceStartup + SettleRealSeconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(ride.TryStepAshore(), "he could not step off at home");
            until = Time.realtimeSinceStartup + StepTimeoutSeconds;
            while (ride.IsRiding && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsFalse(ride.IsRiding, "the hop ashore never landed");
            yield return Shoot("3-home-stepped-ashore.png", today.ReturnSeconds + 5.0, player);
        }

        private IEnumerator Shoot(string name, double clockSeconds, Transform player)
        {
            GameServices.Clock.SeekTo(clockSeconds);
            Time.timeScale = 1f;
            float until = Time.realtimeSinceStartup + SettleRealSeconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            Vector2 at = player.position;
            if (_framed) yield return _stage.ReFrameOn(at);
            else { yield return _stage.FrameOn(at); _framed = true; }
            _stage.SavePlate(name, _stage.Capture());
            Debug.Log($"[{PlateDir}] {name}: clock {GameServices.Clock.HourOfDay:0.00} h, player {player.position}");
            // What draws him at this plate: every renderer on his rig, on or off, and where.
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
                Debug.Log($"[{PlateDir}] {name} renderer '{r.name}' ({r.GetType().Name}) on={r.enabled && r.gameObject.activeInHierarchy} " +
                          $"layer={r.sortingLayerName}/{r.sortingOrder} at {r.transform.position}");
        }
    }
}
