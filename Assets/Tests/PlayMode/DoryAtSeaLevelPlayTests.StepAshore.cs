using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The way ashore at every wharf ladder, the neighbours' boats a hand steps aboard, and the pictures of the
    /// anchor and the weed.</summary>
    public partial class DoryAtSeaLevelPlayTests
    {
        /// <summary>His boots stand at least this far in from the edge as it is drawn.</summary>
        private const float FeetInsideMetres = 0.45f;
        /// <summary>His boots take this much room.</summary>
        private const float BootsMetres = 0.1f;
        /// <summary>A hull laid by hand touches the fenders by plan this far off the face.</summary>
        private const float FenderMetres = 0.5f;
        private const string HandId = "player.test";

        private static Vector2 Seaward(PlayerBerth slot)
        {
            float b = slot.WallBearing * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(b), -Mathf.Sin(b));
        }

        /// <summary>How far his boots stand in from the edge of the wharf's top, as the wharf is drawn.</summary>
        private static float InsideTheEdge(Vector2 feet, Vector2 ladder, Vector2 seaward, float drawnLift) =>
            Vector2.Dot(feet - ladder, -seaward) - drawnLift * Mathf.Abs(seaward.y);

        private string InAProp(Vector2 feet)
        {
            foreach (Collider2D solid in Physics2D.OverlapCircleAll(feet, BootsMetres))
                if (!solid.isTrigger && !solid.transform.IsChildOf(_player) && !solid.transform.IsChildOf(_dory.transform))
                    return solid.name;
            return null;
        }

        private string WhyNotAboard() => $"he {Fmt(_player.position)}, she {Fmt(_dory.transform.position)}, in reach " +
            $"{_switcher.CanInteract()}, over the side {_switcher.ClimbAccessFromHere()}, moving {_switcher.IsBoardingMove}, " +
            $"by ladder {_switcher.IsLadderBoarding}, line held {_dory.GetComponent<BoatMooring>().IsHeld}";

        /// <summary>From her deck, lying here: ashore by the key, where he stands, and aboard again by the key.</summary>
        private IEnumerator StepAshoreAndBack(string where, float water, System.Func<Vector2, string> wrong, string picture,
            List<string> failures)
        {
            Vector2 lies = _dory.transform.position;
            Quaternion heading = _dory.transform.rotation;
            yield return Hold(water);
            string when = $"{where}, {Tide(water)}";
            if (!LooksAshore())
            {
                failures.Add($"{when}: no way ashore");
                _switcher.ConfigureDeckFacing(null);
                yield break;
            }
            yield return Press(ControlMode.OnFoot);
            _switcher.ConfigureDeckFacing(null);
            if (_switcher.Mode != ControlMode.OnFoot) { failures.Add($"{when}: the press does not take him ashore"); yield break; }
            Vector2 feet = _player.position;
            string fault = wrong(feet) ?? (InAProp(feet) is string prop ? $"he stands in {prop}" : null);
            if (picture != null) yield return Shoot(picture);
            yield return Press(ControlMode.OnDeck);
            bool back = _switcher.Mode == ControlMode.OnDeck;
            Say($"{when}: she lies at {Fmt(lies)}, he came ashore at {Fmt(feet)}; {fault ?? "on the top"}; back aboard {back}");
            if (fault != null) failures.Add($"{when}: at {Fmt(feet)} {fault}");
            if (!back) Assert.Fail($"{when}: from {Fmt(feet)} he does not get back aboard ({WhyNotAboard()})");
            yield return Frames(5);
            _dory.transform.rotation = heading;
            PutHer(lies);
        }

        /// <summary>At every ladder of the wharf his boat may lie at, laid as she is drawn at the wall and laid by hand.</summary>
        private IEnumerator EveryLadder(string where, float drawnLift, bool byHandToo, string pictureAt, List<string> failures)
        {
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>(FindObjectsSortMode.None)) m.gameObject.SetActive(false);
            var boat = _dory.GetComponent<BoatController>();
            var slots = Resources.LoadAll<PlayerBerth>("PlayerBerths")
                .Where(b => b.RegionId == boat.BerthRegionId && b.HasDrawnWall).ToArray();
            var ladders = Object.FindObjectsByType<WharfLadder>(FindObjectsSortMode.None)
                .Where(l => l.gameObject.scene.name == where && l.TopElevationMeters > 3f).OrderBy(l => l.WorldPosition.x).ToArray();
            Assert.IsNotEmpty(ladders, where);
            int walls = 0;
            foreach (WharfLadder ladder in ladders)
            {
                Vector2 at = ladder.WorldPosition;
                PlayerBerth slot = slots.OrderBy(b => Mathf.Abs(Vector2.Dot(at - b.Face, Seaward(b)))).First();
                Vector2 out_ = Seaward(slot);
                if (GameServices.TidalTerrain.ElevationAt(at + out_ * 3f) > -2.5f)
                {
                    Say($"{where}, ladder {Fmt(at)}: no water for her there at spring low");
                    continue;
                }
                walls++;
                _dory.transform.rotation = Quaternion.Euler(0f, 0f, -slot.Heading);
                PutHer(at + slot.Centre(boat.Hull) - slot.Face);
                yield return Frames(3);
                if (_dory.GetComponent<BoatMooring>().BerthRefused())
                {
                    Say($"{where}, ladder {Fmt(at)}: a working boat's berth, his boat is refused there");
                    walls--;
                    continue;
                }
                float beam = _dory.GetComponent<IHullPresence>().Footprint.HalfBeam;
                var lies = new List<(string, Vector2)> { ("as drawn", at + slot.Centre(boat.Hull) - slot.Face) };
                if (byHandToo) lies.Add(("by hand", at + out_ * (FenderMetres + beam)));
                foreach ((string how, Vector2 lie) in lies)
                    foreach (float water in Waters)
                    {
                        _dory.transform.rotation = Quaternion.Euler(0f, 0f, -slot.Heading);
                        PutHer(lie);
                        yield return Frames(3);
                        string shot = how != "as drawn" ? null
                            : Vector2.Distance(at, slot.Face) < 5f || water == 0f ? $"{pictureAt}-{at.x:0}-{Tide(water)}" : null;
                        yield return StepAshoreAndBack($"{where}, ladder {Fmt(at)}, {how}", water, feet =>
                        {
                            float inside = InsideTheEdge(feet, at, out_, drawnLift);
                            return inside < FeetInsideMetres ? $"he stands {inside:0.00} m inside the drawn edge" : null;
                        }, shot, failures);
                    }
            }
            Assert.Greater(walls, 1, "ladders she can lie at");
        }

        [UnityTest, Timeout(3_600_000)]
        public IEnumerator AtEveryLadderAndWater_HeComesOutOnTheWharfsTop_AndStepsBackAboard()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            PlayerBerth southSide = _dory.GetComponent<BoatController>().Berths.At(StPetersId, new Vector2(232.35f, 0.3f));
            foreach ((string name, Vector2 at) in new (string, Vector2)[] { ("the pier's ladder", StPetersBuilder.DoryMooredPos),
                         ("the slip", Station().LaunchBerth),
                         ("the pier's south side", southSide.Centre(_dory.GetComponent<BoatController>().Hull)) })
                foreach (float water in Waters)
                {
                    PutHer(at);
                    yield return Frames(3);
                    if (name == "the slip" && !AshoreFrom()) { Say($"{name}, {Tide(water)}: no landing in reach"); continue; }
                    yield return StepAshoreAndBack("StPeters, " + name, water, feet =>
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            Vector2 beside = feet + (Vector2)(Quaternion.Euler(0f, 0f, 45f * i) * Vector2.up) * FeetInsideMetres;
                            if (!StandableSurfaces.IsDrawnUnderfootNow(beside)
                                && TidalWalkability.DepthNow(beside) > 0f) return $"the sea is drawn {FeetInsideMetres} m from his boots";
                        }
                        return null;
                    }, $"ashore-st-peters-{name.Replace("the ", "").Replace(' ', '-').Replace("'", "")}-{Tide(water)}", failures);
                }

            PutHer(StPetersBuilder.DoryMooredPos);
            yield return TakeTheOars();
            yield return TravelTo(NineMileCreekId, NineMileCreek);
            yield return Press(ControlMode.OnDeck);
            float lift = NineMileCreekGroundPlan.DeckElevation * IsoGround.HeightScale;
            yield return EveryLadder(NineMileCreek, lift, true, "ashore-creek", failures);
            _player.GetComponent<DeckWalkController>().SnapTo((Vector2)(_switcher.HelmWorldPosition - _dory.transform.position));
            yield return Frames(5);
            if (_switcher.TakesTheHelmOnThisPress()) yield return Press(ControlMode.Aboard);

            yield return TravelTo(RicePointId, RicePoint);
            SeekToHour(31, 9f);          // the trawler is at sea, and her face is free
            yield return Press(ControlMode.OnDeck);
            var landing = new Vector2(-55.7f, -109.1f);      // the wharf's edge at the landing, and its ladder
            PutHer(landing + Seaward(Resources.Load<PlayerBerth>("PlayerBerths/RicePointFace")) * 5f);
            yield return new WaitForSeconds(4f);
            foreach (float water in Waters)
            {
                yield return Hold(water);
                yield return Shoot($"rice-point-landing-{Tide(water)}");
            }
            yield return EveryLadder(RicePoint, 0f, false, "ashore-rice-point", failures);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private bool AshoreFrom()
        {
            bool any = LooksAshore();
            _switcher.ConfigureDeckFacing(null);
            return any;
        }

        /// <summary>Rice Point with the trawler home: his boat lies clear of her, and he gets ashore and back.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator AtRicePoint_WithTheTrawlerHome_HisBoatLiesClearOfHer()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            foreach (string hull in new[] { "Dory", "CapeIslander" })
            {
                PutHer(mark - Vector2.up * LineSpacingMetres);
                yield return Wear(hull);
                yield return TravelTo(RicePointId, RicePoint);
                var fleet = NpcTrawlBoats.Instance;
                Assert.IsNotNull(fleet, "no trawlers");
                Transform trawler = null;
                HullFootprint hers = default;
                foreach (float hour in new[] { 18.5f, 17f, 16f, 4f })
                {
                    SeekToHour(31, hour);
                    yield return Frames(60);
                    foreach (var t in Resources.Load<NpcTrawlFleet>(NpcTrawlFleet.ResourcesPath).Trawlers)
                    {
                        Transform at = fleet.IsShown(t.Day.Id) ? fleet.HullOf(t.Day.Id) : null;
                        if (at == null || Vector2.Distance(at.position, t.Day.BerthPosition) > 0.1f) continue;
                        trawler = at;
                        hers = HullFootprint.FromHeading(at.position, t.Day.BerthHeadingDegrees, t.Hull.LengthMeters,
                            HullPresence.HalfBeamOf(t.Hull));
                    }
                    if (trawler != null) break;
                }
                Assert.IsNotNull(trawler, "the trawler is never home");
                float gap = _dory.GetComponent<IHullPresence>().Footprint.SignedGapTo(hers);
                Say($"rice-point, {hull}: {gap:0.00} m from the trawler at hour {GameServices.Clock.HourOfDay:0.0}");
                if (gap < 2f) failures.Add($"{hull}: {gap:0.00} m from the trawler");
                yield return new WaitForSeconds(4f);
                foreach (float water in Waters)
                {
                    yield return Hold(water);
                    yield return Shoot($"rice-point-trawler-home-{hull}-{Tide(water)}");
                }
                yield return TravelTo(StPetersId, StPeters);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>Signed on to a neighbour he reaches her from the top of her ladder, steps aboard and steps ashore again,
        /// at low, middle and high water: every boat with a working day.</summary>
        [UnityTest, Timeout(3_600_000)]
        public IEnumerator ASignedOnHand_ReachesEveryNeighboursBoat_AtEveryWater()
        {
            yield return Begin();
            var failures = new List<string>();
            int boats = 0;
            yield return BoardAtThePier();
            yield return StepOff();
            yield return EveryNeighbour(StPeters, n => boats += n, failures);
            yield return BoardAtThePier();
            yield return TakeTheOars();
            yield return TravelTo(NineMileCreekId, NineMileCreek);
            yield return Press(ControlMode.OnDeck);
            LayAt(NineMileCreekId, new Vector2(86.2f, 83f));
            yield return Frames(5);
            yield return StepOff();
            yield return EveryNeighbour(NineMileCreek, n => boats += n, failures);
            Assert.AreEqual(4, boats, "boats with a working day");
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private void LayAt(string region, Vector2 near)
        {
            var boat = _dory.GetComponent<BoatController>();
            PlayerBerth slot = boat.Berths.At(region, near);
            Assert.IsNotNull(slot, region);
            _dory.transform.rotation = Quaternion.Euler(0f, 0f, -slot.Heading);
            PutHer(slot.Centre(boat.Hull));
        }

        private IEnumerator StepOff()
        {
            Assert.IsTrue(LooksAshore(), "a way ashore from his own boat");
            yield return Press(ControlMode.OnFoot);
            _switcher.ConfigureDeckFacing(null);
            Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode);
            if (_switcher.CanToggleMooring()) _switcher.ToggleMooring();   // her line out of his hand
            yield return Frames(5);
        }

        private IEnumerator EveryNeighbour(string scene, System.Action<int> count, List<string> failures)
        {
            var fleet = NpcPotBoats.Instance;
            Assert.IsNotNull(fleet, "no working fleet");
            var ride = fleet.GetComponent<NpcPotCrewRide>();
            ride.ConfigureActingPlayer(HandId);
            SeekToHour(31, 3f);          // before they let go
            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { "Assets/_Project/Data" }))
            {
                var day = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (day.RegionSceneName != scene) continue;
                MooredBoat hull = MooredIn(scene).FirstOrDefault(m => m.Owner != null && m.Owner.Id == day.OwnerId);
                Assert.IsNotNull(hull, day.Id);
                count(1);
                bool bound = fleet.TryBind(day, hull);
                Assert.IsTrue(GameServices.CrewAboard.SignOnPlayer(day.OwnerId, HandId).Allowed, day.OwnerId);
                foreach (float water in Waters)
                {
                    string when = $"{day.OwnerId}, {Tide(water)}";
                    Vector2 top = day.LandingRoute[0];
                    var body = _player.GetComponent<Rigidbody2D>();
                    if (body != null) body.position = top;
                    _player.position = new Vector3(top.x, top.y, _player.position.z);
                    yield return Hold(water);
                    yield return new WaitForSecondsRealtime(0.5f);
                    // One who lies to a mooring comes in under the ladder only a little before she sails.
                    if (day.LiesToMooring && !ride.CanBoard(day.Id))
                    {
                        GameConfig config = GameServices.Config;
                        NpcPotDay sails = Enumerable.Range(31, config.DaysPerSeason * 4).Select(d => NpcPotDay.Build(day,
                            _sea.WorldSeed, d, config.SecondsPerDay, config.DaysPerSeason, config.StartDayOfYear)).First(d => d.Fishing);
                        GameServices.Clock.SeekTo((sails.AlongsideFromSeconds + sails.DepartSeconds) * 0.5);
                        yield return new WaitForSecondsRealtime(1f);
                    }
                    if (InAProp(top) is string prop) failures.Add($"{when}: the ladder's top is in {prop}");
                    if (!StandableSurfaces.IsDrawnUnderfootNow(top)) failures.Add($"{when}: no wharf is drawn at the ladder's top");
                    IInteractable offer = Interactables.Active.FirstOrDefault(o => o.Id == NpcPotCrewRide.StepAboardIdPrefix + day.Id);
                    if (offer == null || !offer.IsAvailable) { failures.Add($"{when}: no step aboard is offered"); continue; }
                    float away = Vector2.Distance(offer.WorldPosition, _player.position);
                    if (away > offer.ReachMeters) failures.Add($"{when}: she is {away:0.00} m off, his reach {offer.ReachMeters:0.00} m");
                    offer.Interact(default);
                    yield return Until(() => ride.IsAboard, 20f);
                    bool aboard = ride.IsAboard;
                    yield return Frames(5);
                    float off = Vector2.Distance(_player.position, (Vector2)hull.transform.position + Vector2.up * PictureHeight(hull.gameObject));
                    yield return Shoot($"hand-{day.OwnerId.Replace("owner.", "")}-{Tide(water)}");
                    if (aboard) ride.TryStepAshore();
                    yield return Until(() => !ride.IsRiding, 20f);
                    Vector2 feet = _player.position;
                    Say($"{when}: reach {away:0.00} of {offer.ReachMeters:0.00} m, aboard {aboard} ({off:0.0} m from her drawn middle), ashore at {Fmt(feet)}");
                    if (!aboard) failures.Add($"{when}: he does not get aboard");
                    else if (off > hull.Owner.Boat.LengthMeters * 0.5f + 1f) failures.Add($"{when}: he is drawn {off:0.0} m from her");
                    if (ride.IsRiding || Vector2.Distance(feet, top) > 0.05f) failures.Add($"{when}: he does not land at her ladder");
                }
                GameServices.CrewAboard.SignOff(HandId);
                if (bound) fleet.Unbind(day.Id);
            }
            ride.ConfigureActingPlayer(null);
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float until = Time.time + seconds;
            yield return Stepped(() => !done() && Time.time < until);
        }

        /// <summary>The anchor's rope and the weed on a buoy at low and high water, in the shipped scene.</summary>
        [UnityTest, Timeout(1_800_000)]
        public IEnumerator TheAnchorRopeAndTheWeed_LieOnTheDrawnSea()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            PutHer(mark - Vector2.up * LineSpacingMetres);
            var anchor = _dory.GetComponent<BoatAnchor>();
            yield return Hold(0f);
            Assert.AreEqual(AnchorDrop.Set, anchor.TryDrop());
            PutHer(anchor.DropPoint + new Vector2(-3f, 0.5f));
            foreach (float water in Waters)
            {
                yield return Hold(water);
                LineRenderer rope = Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).First(l => l.name == "AnchorRode" && l.enabled);
                float hers = rope.GetPosition(0).y - _dory.transform.position.y, sea = rope.GetPosition(1).y - anchor.DropPoint.y;
                Say($"anchor, water {water:0.0}: her end {hers:0.00} m up, she {PictureHeight(_dory):0.00}, the far end {sea:0.00}, the sea {water * IsoGround.HeightScale:0.00}");
                if (Mathf.Abs(hers - PictureHeight(_dory)) > SameHeightMetres) failures.Add($"anchor at {water:0.0}: her end is {hers:0.00} m up");
                if (Mathf.Abs(sea - water * IsoGround.HeightScale) > SameHeightMetres) failures.Add($"anchor at {water:0.0}: the far end is {sea:0.00} m up");
                yield return Shoot($"anchor-{Tide(water)}");
            }
            anchor.Weigh();

            // A pot of his set where the weed drifts, and time let run till a piece fouls the buoy.
            var service = Object.FindFirstObjectByType<PlacedTrapService>();
            var trap = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            var presenter = Object.FindFirstObjectByType<SeaweedPresenter>();
            Assert.IsNotNull(presenter, "no weed in the shipped game");
            GameServices.Environment = _sea;
            PutHer(new Vector2(5f, -30f));
            yield return new WaitForSeconds(3f);
            var bed = presenter.BedsForTests.First(b => b.Active);
            // The pot is set in the bed's most open water, and a grown piece is laid just up-drift of it.
            Vector2 open = bed.BedRect.center;
            float best = float.PositiveInfinity;
            for (float x = bed.BedRect.xMin; x <= bed.BedRect.xMax; x += 1f)
                for (float y = bed.BedRect.yMin; y <= bed.BedRect.yMax; y += 1f)
                {
                    float highest = float.NegativeInfinity;
                    for (int k = 0; k < 24; k++)
                        highest = Mathf.Max(highest, GameServices.TidalTerrain.ElevationAt(new Vector2(x, y)
                            + (Vector2)(Quaternion.Euler(0f, 0f, 45f * k) * Vector2.up) * (2f + 2f * (k / 8))));
                    if (highest < best && GameServices.TidalTerrain.ElevationAt(new Vector2(x, y)) < Waters[0] - 0.5f) { best = highest; open = new Vector2(x, y); }
                }
            SeekToHour(31, 8f);
            PlacedTrap pot = null;
            int piece = -1, frames = 0;
            float until = Time.realtimeSinceStartup + 300f;
            while (piece < 0 && Time.realtimeSinceStartup < until)
            {
                int grown = -1;
                for (int i = 0; i < bed.Pos.Length && grown < 0; i++)
                    if (bed.State[i] == SeaweedMath.StateDrifting && bed.Renderers[i].color.a > 0.9f) grown = i;
                if (grown >= 0 && frames++ % 120 == 0)
                {
                    if (pot == null) pot = service.PlaceTrap(trap, null, open, StPetersId);
                    bed.Pos[grown] = open - bed.Drift[grown].normalized * 0.4f;
                }
                GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + Time.deltaTime * 2f);
                yield return null;
                for (int i = 0; i < bed.Pos.Length; i++) if (bed.State[i] == SeaweedMath.StateSnagged) piece = i;
            }
            Say($"the pot at {Fmt(open)}, the highest bottom near it {best:0.0}, hour {GameServices.Clock.HourOfDay:0.0}");
            Assert.GreaterOrEqual(piece, 0, "no weed fouls the buoy");
            PutHer(bed.Pos[piece] + new Vector2(-4f, 0f));
            float low = 0f;
            foreach (float water in Waters)
            {
                yield return Hold(water);
                BuoyWaveVisual buoy = Object.FindObjectsByType<BuoyWaveVisual>(FindObjectsSortMode.None)
                    .OrderBy(b => Vector2.Distance(b.transform.position, bed.SnagPoint[piece])).First();
                float weed = bed.Renderers[piece].transform.position.y - bed.Pos[piece].y;
                float its = buoy.GetComponentInChildren<SpriteRenderer>().transform.position.y - buoy.transform.position.y;
                if (water < 0f) low = weed;
                float owed = (water - Waters[0]) * IsoGround.HeightScale;
                Say($"weed, water {water:0.0}: drawn {weed:0.00} m above its place {Fmt(bed.Pos[piece])}, {bed.Renderers[piece].sprite.bounds.size.x:0.0} m of {bed.Renderers[piece].color}, the buoy {its:0.00} m, caught {bed.State[piece] == SeaweedMath.StateSnagged}");
                if (Mathf.Abs(weed - its) > 0.15f) failures.Add($"weed at {water:0.0}: it is drawn {weed:0.00} m up, its buoy {its:0.00} m");
                if (Mathf.Abs(weed - low - owed) > 0.15f) failures.Add($"weed at {water:0.0}: it rose {weed - low:0.00} m, the sea {owed:0.00} m");
                yield return Shoot($"weed-{Tide(water)}");
            }
            if (pot != null) service.RemoveTrap(pot);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}