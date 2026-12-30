#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Stage = HiddenHarbours.Tests.PlayMode.ZzLocalMapPlatePlayTests;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The notebook's map off the shore, in the running game</b>: carried to her pots on Monique's boat, in the water, and
    /// in her own dory into another region. It never tells where she is; it opens at the shore she left until she stands
    /// ashore again. With <c>LOCAL_MAP_EVIDENCE</c> and a graphics card each moment is also kept as a picture.
    /// </summary>
    public class LocalMapOffTheShorePlayTests
    {
        private const string HerDay = "potday.stp_landry_monique", Home = "region.st_peters", Creek = "region.nine_mile_creek";
        private const string Hand = "player.map";
        private bool _autoBind;

        [SetUp]
        public void SetUp()
        {
            _autoBind = NpcPotBoats.AutoBind;
            NpcPotBoats.AutoBind = true;
            LogAssert.ignoreFailingMessages = true;      // the regions log complaints of their own
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (NpcPotCrewRide.Instance != null) NpcPotCrewRide.Instance.ConfigureActingPlayer(null);
            if (GameServices.CrewAboard != null) GameServices.CrewAboard.SignOff(Hand);
            NpcPotBoats.AutoBind = _autoBind;
            yield return Stage.PutAway();
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator OnMoniquesBoat_TheMapStaysAtTheWharf()
        {
            yield return Stage.AtHome(new Stage.MemorySave());
            yield return Stage.Until(() => NpcPotBoats.Instance != null && NpcPotBoats.Instance.IsBound(HerDay));
            Assert.IsTrue(NpcPotBoats.Instance.TryGetBoat(HerDay, out NpcPotDayDef def, out MooredBoat hull, out _), "Monique's boat works from the island");
            NpcPotCrewRide ride = NpcPotCrewRide.Instance;
            IGameClock clock = GameServices.Clock;
            GameConfig config = GameServices.Config;
            double day = config.SecondsPerDay;
            NpcPotDay today = null;
            for (int d = NpcPotDay.DayIndexOf(clock.TotalSeconds, day); today == null || !today.Fishing; d++)
                today = NpcPotDay.Build(def, GameServices.Environment.WorldSeed, d, day, config.DaysPerSeason, config.StartDayOfYear);

            Assert.IsTrue(GameServices.CrewAboard.SignOnPlayer(def.OwnerId, Hand).Allowed);
            ride.ConfigureActingPlayer(Hand);
            clock.SeekTo(today.DepartSeconds - 60.0);
            Vector2 wharf = def.LandingRoute[0];
            yield return Stage.Stand(wharf);
            wharf = GameServices.PlayerTransform.position;
            Reads(LocalMapStanding.Ashore, Home, wharf, NotebookPageStrings.MapHere);

            Assert.IsTrue(ride.TryBoard(HerDay), "he steps aboard at her berth");
            yield return Stage.Until(() => ride.IsAboard);
            Assert.IsTrue(ride.IsAboard);
            Reads(LocalMapStanding.Aboard, Home, wharf, NotebookPageStrings.MapAboard);

            int pot = today.PotCount - 1;
            clock.SeekTo((today.HaulStart[pot] + today.HaulEnd[pot]) * 0.5);
            yield return new WaitForSecondsRealtime(2f);
            Assert.IsTrue(ride.IsAboard, "he is still aboard at her pots");
            Assert.Greater(Vector2.Distance(hull.transform.position, wharf), 40f, "far from the wharf");
            Assert.AreEqual(InteractContext.OnFoot, InteractActorProbe.Current.Context, "his own controls still say on foot: that is the trap");
            Reads(LocalMapStanding.Aboard, Home, wharf, NotebookPageStrings.MapAboard);
            yield return Picture("off-1-on-moniques-boat-at-her-pots");

            clock.SeekTo(today.ReturnSeconds + 5.0);
            yield return new WaitForSecondsRealtime(1f);
            Time.timeScale = 1f;
            Assert.IsTrue(ride.TryStepAshore(), "he steps off at home");
            yield return Stage.Until(() => !ride.IsRiding);
            yield return new WaitForSecondsRealtime(1.5f);
            Reads(LocalMapStanding.Ashore, Home, GameServices.PlayerTransform.position, NotebookPageStrings.MapHere);
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator OverTheSide_AndInHerOwnBoatToAnotherRegion_AndAshoreThere()
        {
            var save = new Stage.MemorySave();
            yield return Stage.AtHome(save);
            var switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            GameObject dory = GameObject.Find("Dory");
            Stage.Put(dory, StPetersBuilder.DoryMooredPos);
            Rect deck = StPetersWharf.WholeFootprint();
            yield return Stage.Stand(new Vector2(deck.xMax - StPetersLandingLayout.StandingInset, deck.yMax - StPetersLandingLayout.StandingInset));
            Vector2 wharf = GameServices.PlayerTransform.position;
            Reads(LocalMapStanding.Ashore, Home, wharf, NotebookPageStrings.MapHere);
            switcher.BeginInteract();
            yield return Stage.Until(() => switcher.Mode == ControlMode.OnDeck);
            Assert.AreEqual(ControlMode.OnDeck, switcher.Mode);
            Reads(LocalMapStanding.Aboard, Home, wharf, NotebookPageStrings.MapAboard);
            yield return Picture("off-2-aboard-at-the-wharf");

            Stage.Put(dory, StPetersBuilder.DoryMooredPos + new Vector3(60f, -70f, 0f));
            yield return Stage.Frames(30);
            yield return OverTheSide(switcher, dory.transform);
            Reads(LocalMapStanding.InTheWater, Home, wharf, NotebookPageStrings.MapInTheWater);
            yield return Picture("off-3-over-the-side");
            switcher.BeginInteract();
            yield return Stage.Until(() => switcher.Mode == ControlMode.OnDeck);
            Assert.AreEqual(ControlMode.OnDeck, switcher.Mode, "she climbs back aboard");
            yield return new WaitForSecondsRealtime(1.5f);
            Reads(LocalMapStanding.Aboard, Home, wharf, NotebookPageStrings.MapAboard);

            yield return Stage.Travel(Creek, "NineMileCreek");
            Assert.AreNotEqual(ControlMode.OnFoot, switcher.Mode, "she comes there on her own boat");
            Reads(LocalMapStanding.Aboard, Home, wharf, NotebookPageStrings.MapAboard);
            Assert.IsFalse(save.GetFlag(ReachedRegions.FlagFor(Creek)), "sailed into, not reached");
            yield return Picture("off-4-own-boat-in-another-region");

            // She lies at the landing there: the same press, looking at it, steps her ashore.
            switcher.ConfigureInteractVerb(false, 360f);
            var walk = GameServices.PlayerTransform.GetComponent<DeckWalkController>();
            BoatController boat = Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None)
                .OrderBy(b => Vector2.Distance(b.transform.position, GameServices.PlayerTransform.position)).First();
            for (int look = 0; look < 8 && !switcher.IsBoardingMove && switcher.Mode == ControlMode.OnDeck; look++)
            {
                walk.TryDeckBox(boat.transform, out Vector2 middle, out Vector2 half);
                walk.SnapToDeckLocal(middle + new Vector2(0f, half.y * 0.6f));
                float bearing = look * 45f;
                switcher.ConfigureDeckFacing(() => bearing);
                yield return null;
                if (switcher.StepAshoreOnThisPress()) switcher.BeginInteract();
                yield return null;
            }
            yield return Stage.Until(() => switcher.Mode == ControlMode.OnFoot);
            switcher.ConfigureDeckFacing(null);
            switcher.ConfigureInteractVerb(true, 360f);
            Assert.AreEqual(ControlMode.OnFoot, switcher.Mode, "she steps ashore");
            yield return new WaitForSecondsRealtime(1.5f);
            Reads(LocalMapStanding.Ashore, Creek, GameServices.PlayerTransform.position, NotebookPageStrings.MapHere);
            Assert.IsTrue(save.GetFlag(ReachedRegions.FlagFor(Creek)));
            yield return Picture("off-5-ashore-again");
        }
        /// <summary>Her own two presses: up on the rail, then facing the sea. She stands forward, away from the wheel, and
        /// the ice box and the fuel cap within reach of every place in a dory are left alone for it.</summary>
        private static IEnumerator OverTheSide(ControlSwitcher switcher, Transform boat)
        {
            var walk = GameServices.PlayerTransform.GetComponent<DeckWalkController>();
            switcher.ConfigureInteractVerb(false, 360f);
            for (int press = 0; press < 6 && switcher.Mode != ControlMode.OnFoot; press++)
            {
                walk.TryDeckBox(boat, out Vector2 middle, out Vector2 half);
                if (switcher.Mode == ControlMode.OnDeck && !switcher.OnWashboard) walk.SnapToDeckLocal(middle + new Vector2(-half.x, half.y * 0.6f));
                yield return Stage.Frames(2);
                Vector2 outward = OverTheSideMath.OutwardNormalOnBox(middle, half, walk.DeckLocalPosition);
                if (outward.sqrMagnitude < 1e-6f) outward = Vector2.left;
                float bearing = Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg;
                switcher.ConfigureDeckFacing(() => bearing);
                yield return null;
                bool took = switcher.BeginInteract();
                yield return Stage.Frames(5);
                Debug.Log($"[map plates] press {press + 1}: {took}, {switcher.Mode}, on the rail {switcher.OnWashboard}, deck {walk.DeckLocalPosition}");
            }
            switcher.ConfigureDeckFacing(null);
            switcher.ConfigureInteractVerb(true, 360f);
            Assert.AreEqual(ControlMode.OnFoot, switcher.Mode, "over the side");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.Greater(StandableSurfaces.OnFootDepthNow(GameServices.PlayerTransform.position), 0f, "and in the water");
        }
        /// <summary>The page as the book opens it now.</summary>
        private static void Reads(LocalMapStanding standing, string region, Vector2 at, string words)
        {
            NotebookPresenter book = Stage.OpenAtTheMap();
            LocalMapSpot spot = book.Whereabouts.Now();
            Assert.AreEqual(standing, spot.Standing);
            Assert.AreEqual(region, spot.Region);
            Assert.IsTrue(spot.Known);
            Assert.LessOrEqual(Vector2.Distance(at, spot.At), 1.5f, "the mark's place");
            Assert.AreEqual(region, book.Drawing.Map.Map.RegionId, "the region it opens at");
            Assert.AreEqual(words, book.MapWords);
            Assert.IsNotNull(book.MapMark);
            book.Close();
        }

        private static IEnumerator Picture(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("LOCAL_MAP_EVIDENCE");
            if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            Directory.CreateDirectory(folder);
            yield return Stage.Plate(folder, name);
        }
    }
}
#endif