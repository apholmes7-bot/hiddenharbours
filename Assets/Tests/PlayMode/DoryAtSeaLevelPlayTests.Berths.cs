using System.Collections;
using System.Collections.Generic;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The berths and the floating marks, in the shipped scenes by the game's own travel.</summary>
    public partial class DoryAtSeaLevelPlayTests
    {
        /// <summary>The narrowest, a lobster boat and the widest the berth at the creek takes.</summary>
        private static readonly string[] CreekHulls = { "Dory", "LobsterInshoreOpenNorthumberland", "CapeIslander" };
        private static readonly string[] RicePointHulls = { "Dory", "LobsterBoat" };

        private static string Tide(float water) => water < 0f ? "low" : water > 0f ? "high" : "middle";

        private float OffTheWall(out PlayerBerth slot)
        {
            var boat = _dory.GetComponent<BoatController>();
            slot = boat.Berths.At(boat.BerthRegionId, _dory.transform.position);
            return slot == null ? float.NaN : slot.DrawnClearance(HullFootprint.FromBowDirection(_dory.transform.position,
                _dory.transform.up, boat.Hull.LengthMeters, HullPresence.HalfBeamOf(boat.Hull)));
        }


        private float PainterEndOffHerPicture()
        {
            foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
            {
                if (line.name != "MooringRope" || !line.enabled || line.positionCount == 0) continue;
                Vector2 end = line.GetPosition(line.positionCount - 1);
                return Vector2.Distance(end, (Vector2)_dory.transform.position + Vector2.up * PictureHeight(_dory));
            }
            return float.PositiveInfinity;
        }

        /// <summary>She has just come in: against the wall as drawn, and ashore and aboard again by the key.</summary>
        private IEnumerator CheckBerth(string where, string hull, bool ladder, List<string> failures)
        {
            float off = OffTheWall(out PlayerBerth slot);
            Say($"{where}, {hull}: arrived at {Fmt(_dory.transform.position)}, {off:0.00} m off the wall's drawn foot");
            // The sixty frames since she was laid let her ride a hand's breadth.
            if (slot == null || off < -SameHeightMetres || off > 0.25f) failures.Add($"{where}, {hull}: {off:0.00} m off the wall's drawn foot");
            yield return new WaitForSeconds(4f);     // the view comes to rest on her
            foreach (float water in Waters)
            {
                yield return Hold(water);
                yield return Shoot($"berth-{where}-{hull}-{Tide(water)}");
                yield return Press(ControlMode.OnDeck);
                bool looks = LooksAshore();
                if (looks) yield return Press(ControlMode.OnFoot);
                bool ashore = _switcher.Mode == ControlMode.OnFoot;
                _switcher.ConfigureDeckFacing(null);
                if (ashore)
                {
                    // The painter in his hand, then dropped: she stays at the wall and he on the wharf.
                    yield return new WaitForSeconds(1f);
                    off = OffTheWall(out _);
                    if (float.IsNaN(off) || off < -SameHeightMetres || off > 1f)
                        failures.Add($"{where}, {hull}, {Tide(water)}: on her painter she lies {off:0.00} m off the wall");
                    float loose = PainterEndOffHerPicture();
                    if (loose > SameHeightMetres) failures.Add($"{where}, {hull}, {Tide(water)}: the painter ends {loose:0.00} m off her as drawn");
                    float middle = Vector2.Distance(_player.position,
                        (Vector2)_dory.transform.position + _dory.GetComponent<BoatController>().BerthPlanSide);
                    bool dropped = _switcher.CanToggleMooring();
                    Say($"{where}, {hull}, {Tide(water)}: {middle:0.00} m from her plan middle, line dropped {dropped}");
                    if (dropped) _switcher.ToggleMooring();
                    yield return new WaitForSeconds(1f);
                    off = OffTheWall(out _);
                    if (!dropped || float.IsNaN(off) || off < -SameHeightMetres || off > 1f)
                        failures.Add($"{where}, {hull}, {Tide(water)}: line dropped {dropped}, she lies {off:0.00} m off the wall");
                    yield return Shoot($"berth-{where}-{hull}-{Tide(water)}-ashore");
                }
                yield return Press(ControlMode.OnDeck);
                bool back = _switcher.Mode == ControlMode.OnDeck;
                Say($"{where}, {hull}, {Tide(water)}: ashore {ashore}, back aboard {back}");
                if (ladder && !(ashore && back)) failures.Add($"{where}, {hull}, {Tide(water)}: ashore {ashore}, back aboard {back}");
                if (!back) Assert.Fail($"{where}, {hull}, {Tide(water)}: he is not back aboard");
                _player.GetComponent<HiddenHarbours.Player.DeckWalkController>()
                    .SnapTo((Vector2)(_switcher.HelmWorldPosition - _dory.transform.position));
                yield return Frames(5);
                if (_switcher.TakesTheHelmOnThisPress()) yield return Press(ControlMode.Aboard);
            }
        }

        [UnityTest, Timeout(2_400_000)]
        public IEnumerator AtTheCreeksWall_EachHullLiesAtItsDrawnFoot_AndTheWayAshoreStillWorks()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            foreach (string hull in CreekHulls)
            {
                PutHer(mark - Vector2.up * LineSpacingMetres);
                yield return Wear(hull);
                yield return TravelTo(NineMileCreekId, NineMileCreek);
                yield return CheckBerth("nine-mile-creek", hull, true, failures);

                // A save made on the old line, half a metre off the face by plan.
                Vector2 laid = _dory.transform.position;
                float beam = _dory.GetComponent<IHullPresence>().Footprint.HalfBeam;
                Object.FindFirstObjectByType<RegionTravelCoordinator>().RestoreBoat(new Whereabouts(NineMileCreekId,
                    new Vector3(NineMileCreekGroundPlan.BerthX, NineMileCreekGroundPlan.FenderLineY - beam, 0f), -90f));
                yield return Frames(5);
                float off = OffTheWall(out _);
                Say($"nine-mile-creek, {hull}: loaded from the old line she lies {off:0.00} m off the wall, was {Fmt(laid)}, is {Fmt(_dory.transform.position)}");
                if (float.IsNaN(off) || Mathf.Abs(off) > SameHeightMetres) failures.Add($"{hull}: loaded from the old line, {off:0.00} m off the wall");
                yield return TravelTo(StPetersId, StPeters);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [UnityTest, Timeout(2_400_000)]
        public IEnumerator AtRicePointsFace_EachHullLiesAlongIt_ClearOfThePlanks()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            foreach (string hull in RicePointHulls)
            {
                PutHer(mark - Vector2.up * LineSpacingMetres);
                yield return Wear(hull);
                yield return TravelTo(RicePointId, RicePoint);
                yield return CheckBerth("rice-point", hull, false, failures);
                yield return TravelTo(StPetersId, StPeters);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>The fastest a boat tied up by hand may be seen to ease off the wall, metres a second.</summary>
        private const float GlideAtMost = 1.5f;
        /// <summary>What the swell and a taut line may add to one look at her, metres.</summary>
        private const float OneLookMetres = 0.03f;

        private float _worstJump;
        private Vector2 _wasAt;
        private float _wasTime;

        /// <summary>Watch where she lies, picture by picture, for some seconds; the furthest she moves past a glide.</summary>
        private IEnumerator WatchHer(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
                float moved = Vector2.Distance(_dory.transform.position, _wasAt);
                _worstJump = Mathf.Max(_worstJump, moved - GlideAtMost * (Time.fixedTime - _wasTime) - OneLookMetres);
                _wasAt = _dory.transform.position;
                _wasTime = Time.fixedTime;
            }
        }

        /// <summary>He rows her in himself and lays her where a hull touches the fenders by plan: drawn over the
        /// planks. Tied up she eases to the wall's drawn foot; a save and a load leave her there.</summary>
        [UnityTest, Timeout(2_400_000)]
        public IEnumerator BroughtInByHandAtTheCreek_SheEasesToTheWall_AndASaveAndLoadLeavesHerThere()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            foreach (string hull in CreekHulls)
            {
                PutHer(mark - Vector2.up * LineSpacingMetres);
                yield return Wear(hull);
                yield return TravelTo(NineMileCreekId, NineMileCreek);
                yield return Hold(0f);
                float beam = _dory.GetComponent<IHullPresence>().Footprint.HalfBeam;
                var byHand = new Vector2(NineMileCreekGroundPlan.BerthX - 1f, NineMileCreekGroundPlan.FenderLineY - beam);
                PutHer(byHand);
                yield return Frames(5);
                yield return Press(ControlMode.OnDeck);
                Vector2 before = _dory.transform.position;
                float over = OffTheWall(out _);
                if (!LooksAshore()) { failures.Add($"{hull}: no way ashore from where he laid her"); continue; }
                _worstJump = 0f;
                _wasAt = before;
                _wasTime = Time.fixedTime;
                _switcher.BeginInteract();
                for (int i = 0; i < 20 && _switcher.Mode != ControlMode.OnFoot; i++) yield return WatchHer(0.5f);
                _switcher.ConfigureDeckFacing(null);
                yield return WatchHer(3f);
                float off = OffTheWall(out _);
                Say($"by hand, {hull}: laid at {Fmt(byHand)}, {over:0.00} m off the wall's drawn foot; ashore {_switcher.Mode == ControlMode.OnFoot}, " +
                    $"she lies {off:0.00} m off at {Fmt(_dory.transform.position)}, worst jump {_worstJump:0.00} m");
                if (_switcher.Mode != ControlMode.OnFoot) failures.Add($"{hull}: he does not get ashore");
                if (_worstJump > 0f) failures.Add($"{hull}: tied up by hand she jumps {_worstJump:0.00} m past a glide");
                if (float.IsNaN(off) || off < -SameHeightMetres || off > 1f) failures.Add($"{hull}: tied up she lies {off:0.00} m off the wall");
                yield return Shoot($"by-hand-{hull}");
                if (!_switcher.ToggleMooring()) failures.Add($"{hull}: he cannot let go her line");
                yield return WatchHer(1f);

                var travel = Object.FindFirstObjectByType<RegionTravelCoordinator>();
                Vector2 saved = _dory.transform.position;
                travel.RestoreBoat(((IWorldWhereabouts)travel).Boat);
                yield return Frames(5);
                float moved = Vector2.Distance(saved, _dory.transform.position);
                if (moved > SameHeightMetres) failures.Add($"{hull}: a save and a load move her {moved:0.00} m");
                // Saved the moment he tied her: still over the planks. She is laid off, not taken along the wall.
                travel.RestoreBoat(new Whereabouts(NineMileCreekId, byHand, -90f));
                yield return Frames(5);
                off = OffTheWall(out _);
                float along = Mathf.Abs(_dory.transform.position.x - byHand.x);
                Say($"by hand, {hull}: save and load moved her {moved:0.00} m; saved over the planks she is {off:0.00} m off, {along:0.00} m along");
                if (float.IsNaN(off) || off < -SameHeightMetres || off > 0.25f || along > 0.1f)
                    failures.Add($"{hull}: saved as he tied her she is laid {off:0.00} m off the wall and {along:0.00} m along it");

                yield return Press(ControlMode.OnDeck);
                if (_switcher.Mode != ControlMode.OnDeck) Assert.Fail($"{hull}: he is not back aboard");
                _player.GetComponent<HiddenHarbours.Player.DeckWalkController>()
                    .SnapTo((Vector2)(_switcher.HelmWorldPosition - _dory.transform.position));
                yield return Frames(5);
                if (_switcher.TakesTheHelmOnThisPress()) yield return Press(ControlMode.Aboard);
                yield return TravelTo(StPetersId, StPeters);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private static void SeekToHour(int day, float hour) =>
            GameServices.Clock.SeekTo((day + hour / 24.0) * GameServices.Config.SecondsPerDay);

        private static List<MooredBoat> MooredIn(string scene)
        {
            var found = new List<MooredBoat>();
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>(FindObjectsSortMode.None))
                if (m.gameObject.scene.name == scene && m.IsPresented) found.Add(m);
            found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return found;
        }

        /// <summary>Before dawn, when the whole fleet is home: every neighbour at the creek's wall lies as the player's
        /// own boat does beside them. Then St Peters: his boat at the ladder and the neighbour's at the landing.</summary>
        [UnityTest, Timeout(2_400_000)]
        public IEnumerator TheNeighboursAtTheWall_LieAsHisOwnBoatDoes()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            PutHer(mark - Vector2.up * LineSpacingMetres);
            yield return Wear("CapeIslander");
            yield return TravelTo(NineMileCreekId, NineMileCreek);
            SeekToHour(31, 3f);
            yield return Hold(0f);
            float his = OffTheWall(out PlayerBerth slot);
            int atTheWall = 0;
            foreach (MooredBoat m in MooredIn(NineMileCreek))
            {
                if (m.Owner == null || m.Owner.LiesAtTheFloat) continue;
                atTheWall++;
                float off = slot.DrawnClearance(m.GetComponent<IHullPresence>().Footprint);
                Say($"{m.name} at {Fmt(m.transform.position)}: {off:0.00} m off the wall's drawn foot, his {his:0.00} m");
                if (Mathf.Abs(off) > SameHeightMetres) failures.Add($"{m.name}: {off:0.00} m off the wall's drawn foot");
            }
            Assert.AreEqual(5, atTheWall, "the wall fleet");
            SeekToHour(31, 18.5f);      // the working boats are home again and it is light
            foreach (float water in Waters)
            {
                yield return Hold(water);
                yield return Shoot($"creek-neighbours-{Tide(water)}");
            }
            yield return TravelTo(StPetersId, StPeters);

            PutHer(mark - Vector2.up * LineSpacingMetres);
            yield return Wear("LobsterInshoreOpenNorthumberland");
            var boat = _dory.GetComponent<BoatController>();
            Vector2 atTheLadder = boat.Berths.At(StPetersId, new Vector2(232.35f, 0.3f)).Centre(boat.Hull);
            Object.FindFirstObjectByType<RegionTravelCoordinator>().RestoreBoat(new Whereabouts(StPetersId, atTheLadder, 90f));
            yield return Frames(20);
            foreach (float water in Waters)
            {
                yield return Hold(water);
                yield return Shoot($"st-peters-his-boat-{Tide(water)}");
            }
            MooredBoat landry = null;
            foreach (MooredBoat m in MooredIn(StPeters)) landry = m;
            Assert.IsNotNull(landry, "the island boat");
            Vector2 berth = StPetersWharf.LandingBerth().position;
            // She comes alongside only to land her catch and otherwise lies to her mooring.
            for (int day = 31; day < 39 && Vector2.Distance(landry.transform.position, berth) > 0.1f; day++)
                for (float hour = 7f; hour < 19f && Vector2.Distance(landry.transform.position, berth) > 0.1f; hour += 0.1f)
                {
                    SeekToHour(day, hour);
                    yield return Frames(4);
                }
            Say($"{landry.name} alongside at {GameServices.Clock.HourOfDay:0.0}");
            Assert.Less(Vector2.Distance(landry.transform.position, berth), 0.1f, "she is not home by daylight");
            PutHer(berth + new Vector2(0f, -8f));
            foreach (float water in Waters)
            {
                yield return Hold(water);
                float hers = PictureHeight(landry.gameObject);
                Say($"{landry.name}, water {water:0.0}: drawn {hers:0.00} m above her place, his {PictureHeight(_dory):0.00} m");
                if (Mathf.Abs(hers - PictureHeight(_dory)) > SameHeightMetres) failures.Add($"{landry.name} at {water:0.0}: drawn {hers:0.00} m up");
                yield return Shoot($"st-peters-landry-{Tide(water)}");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private static float SpriteHeight(Transform mark) => mark.Find("Visual").position.y - mark.position.y;

        /// <summary>The background fishing boats beside their own buoys: lying to them, and under way between them.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator TheBackgroundBoats_RiseWithTheTide_AsTheirBuoysDo()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            Transform boat = null, buoy = null;
            for (int half = 0; half < 24 && buoy == null; half++)
            {
                SeekToHour(31 + half, 9f + 0.25f * half);   // a new day: each is laid where her plan has her
                yield return Frames(20);
                for (int b = 0; b < 4 && buoy == null; b++)
                {
                    GameObject her = GameObject.Find("AmbientFisher_" + b);
                    if (her == null) continue;
                    boat = her.transform;
                    for (int j = 0; j < 2; j++)
                    {
                        GameObject mark = GameObject.Find($"AmbientBuoy_{b}_{j}");
                        if (mark != null && mark.activeInHierarchy && Vector2.Distance(mark.transform.position, boat.position) < 10f)
                            buoy = mark.transform;
                    }
                }
            }
            Assert.IsNotNull(buoy, "no background boat lies by her own buoy at any hour");
            yield return CheckTheBackgroundBoat("hauling", boat, buoy, failures);

            // Walk the clock on, a fifth of a second a picture, until she is well under way.
            Vector2 from = boat.position;
            PutHer((Vector2)boat.position + new Vector2(30f, 0f));
            float until = Time.realtimeSinceStartup + 400f;
            while (Vector2.Distance(from, boat.position) < 6f && Time.realtimeSinceStartup < until)
            {
                GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + 0.2);
                yield return null;
            }
            Say($"under way: {Vector2.Distance(from, boat.position):0.0} m from her buoy, heading {Fmt(boat.up)}");
            Assert.Greater(Vector2.Distance(from, boat.position), 5f, "she never got under way");
            yield return CheckTheBackgroundBoat("under-way", boat, buoy, failures);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private IEnumerator CheckTheBackgroundBoat(string doing, Transform boat, Transform buoy, List<string> failures)
        {
            Vector2 at = boat.position;
            PutHer(at + new Vector2(-4f, -0.5f));
            bool buoyOut = buoy.gameObject.activeInHierarchy;     // she may have hauled it before she left
            float boatLow = 0f, buoyLow = 0f;
            foreach (float water in Waters)
            {
                yield return Hold(water);
                float hers = SpriteHeight(boat), its = SpriteHeight(buoy);
                if (water == Waters[0]) { boatLow = hers; buoyLow = its; }
                float owed = (water - Waters[0]) * IsoGround.HeightScale;
                Say($"background boat {doing}, water {water:0.0}: drawn {hers:0.00} m above her place, buoy {its:0.00} m, sea rose {owed:0.00} m");
                if (Mathf.Abs(hers - boatLow - owed) > SameHeightMetres) failures.Add($"{doing}, water {water:0.0}: she rose {hers - boatLow:0.00} m, the sea {owed:0.00} m");
                if (buoyOut && Mathf.Abs(its - buoyLow - owed) > SameHeightMetres) failures.Add($"{doing}, water {water:0.0}: her buoy rose {its - buoyLow:0.00} m, the sea {owed:0.00} m");
                if (Mathf.Abs(hers - water * IsoGround.HeightScale) > 0.15f) failures.Add($"{doing}, water {water:0.0}: she is drawn {hers:0.00} m up");
                if (Vector2.Distance(at, boat.position) > 1e-3f) failures.Add($"{doing}: her place moved");
                yield return Shoot($"background-{doing}-{Tide(water)}");
            }
        }

        [UnityTest, Timeout(1_200_000)]
        public IEnumerator HaulingAPot_TheBuoyIsDrawnOnTheSeaBesideHer_AndItsPlaceDoesNotMove()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            DeepWaterBuoy(out Vector2 mark);
            PutHer(mark - Vector2.up * LineSpacingMetres);
            var service = Object.FindFirstObjectByType<PlacedTrapService>();
            var haul = Object.FindFirstObjectByType<TrapHaulController>();
            var trap = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            foreach (float water in Waters)
            {
                yield return Hold(water);
                Vector2 set = (Vector2)_player.position + new Vector2(1.2f, 1f);
                PlacedTrap pot = service.PlaceTrap(trap, null, set, StPetersId);
                yield return Frames(10);
                BuoyWaveVisual buoy = null;
                foreach (BuoyWaveVisual b in Object.FindObjectsByType<BuoyWaveVisual>(FindObjectsSortMode.None))
                    if (((Vector2)b.transform.position - set).sqrMagnitude < 1e-4f) buoy = b;
                Assert.IsNotNull(buoy, "the pot's buoy");
                float drawn = buoy.GetComponentInChildren<SpriteRenderer>().transform.position.y - set.y;
                float hers = PictureHeight(_dory), owed = water * IsoGround.HeightScale;
                bool began = haul.TryStartHaul();
                for (int i = 0; i < 12; i++) { haul.TickHaul(1f / 60f, true); yield return null; }
                LineRenderer rope = null;
                foreach (LineRenderer line in haul.GetComponentsInChildren<LineRenderer>(true)) if (line.name == "HaulRope") rope = line;
                float end = rope.GetPosition(rope.positionCount - 1).y - set.y;
                Say($"hauling, water {water:0.0}: buoy drawn {drawn:0.00}, she {hers:0.00}, rope's end {end:0.00}, sea {owed:0.00}, haul began {began}");
                if (!began) failures.Add($"water {water:0.0}: a pot in reach starts no haul");
                if (Mathf.Abs(drawn - hers) > SameHeightMetres) failures.Add($"water {water:0.0}: the buoy is drawn at {drawn:0.00}, she at {hers:0.00}");
                if (Mathf.Abs(end - owed) > SameHeightMetres) failures.Add($"water {water:0.0}: the rope ends at {end:0.00}, the sea is at {owed:0.00}");
                yield return Shoot($"haul-{Tide(water)}", 30);
                haul.CancelHaul();
                service.RemoveTrap(pot);
                yield return Frames(5);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}