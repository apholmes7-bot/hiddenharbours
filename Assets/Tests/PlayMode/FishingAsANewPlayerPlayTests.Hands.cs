using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>What he takes up and puts down, watched frame by frame: it goes with his hand, never by itself.</summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        // A thing 1.7 m tall fills more than a third of the picture.
        private const float CloseMeters = 4f;
        // In his hand it is measured against the palm the body is drawn with: two pixels of the game's thirty-two a metre.
        private const float FromThePalm = 2f / 32f;
        // From where it lay to his grip, on the one frame it changes hands.
        private const float FromTheGround = 0.2f;
        private const float BucketHandleMeters = 0.41f;
        // On the line she is hauled out of the water to the rod's tip, faster than any hand.
        private const float LongestStepOnTheLine = 0.6f;

        private ICarriable _watched;
        private Vector2 _was;
        private enum With { Nobody, Line, Hand }
        private With _with;
        private float _farthest, _handOver, _longest;
        private string _farthestAt, _longestAt;
        private int _inHandFrames;
        private string _wrong;   // the first frame that could not be measured
        private const string RodToolId = "tool.rod";

        // Where it is held by, where the palm that holds it is drawn, and who has it. False = it is not drawn there.
        private With Where(ICarriable thing, out Vector2 grip, out Vector2 palm, out string socket)
        {
            grip = palm = thing.Transform.position;
            socket = null;
            if (_hands.Slots.SideOf(thing) == CarryHandSide.None)
            {
                // A bucket stands on its foot and is taken by its handle.
                if (thing is CarriableBucket) grip += Vector2.up * (BucketHandleMeters * IsoGround.HeightScale);
                return With.Nobody;
            }
            var fight = _hands.GetComponent<RodFightPresenter>();
            IsoCharacterFigureRenderer figure = _hands.GetComponent<DeckRiderMeshPresenter>().AshoreFigure;
            HeldCatchMesh hung = thing is CarriableBucket ? _hands.PailMesh : null;
            if (thing is CarriableCatch)
            {
                hung = _hands.CatchMesh;
                if (fight != null && fight.DrawsLandedCatch && fight.LandMesh != null && fight.LandMesh.Drawing)
                {
                    HeldCatchMesh land = fight.LandMesh;
                    socket = land.MountBoneId;
                    // Held by the jaw: the fist is that far down from her mouth, toward the tail.
                    grip = land.MouthWorld + (land.GripWorld - land.MouthWorld).normalized * land.GripFromMouthWorldM;
                    if (fight.LandedOnLine) return With.Line;
                    Assert.IsTrue(HeldCatchMesh.TrySocketWorld(figure, socket, out palm), "no palm " + socket);
                    return With.Hand;
                }
            }
            if (hung != null && hung.Drawing)
            {
                socket = hung.MountBoneId;
                grip = hung.GripWorld;
                Assert.IsTrue(HeldCatchMesh.TrySocketWorld(figure, socket, out palm), "no palm " + socket);
            }
            else if (thing is CarriableTool && ((thing.DefId == RodToolId ? fight.MeshRod : _hands.ToolMesh) is { Drawing: true } held))
            {
                grip = held.GripWorld;
                Assert.IsTrue(HeldCatchMesh.TrySocketWorld(figure, HeldPropSockets.RightHandTool, out Vector2 right));
                Assert.IsTrue(HeldCatchMesh.TrySocketWorld(figure, HeldPropSockets.LeftHandTool, out Vector2 left));
                if (held.PassingHands)
                {
                    // From one hand to the other: on the line between them, and done before the reaching hand arrives.
                    HandActRun run = _hands.GetComponent<PlayerHandActs>().Run;
                    Assert.IsFalse(run.Active && run.Now == HandActRun.Stage.Rising, "still passing it across after contact");
                    float along = Mathf.Clamp01(Vector2.Dot(grip - left, right - left) / Mathf.Max(1e-6f, (right - left).sqrMagnitude));
                    palm = Vector2.Lerp(left, right, along);
                    socket = "between his hands";
                    return With.Hand;
                }
                bool inRight = Vector2.Distance(grip, right) <= Vector2.Distance(grip, left);
                palm = inRight ? right : left;
                socket = inRight ? HeldPropSockets.RightHandTool : HeldPropSockets.LeftHandTool;
            }
            else Assert.Fail(thing.DefId + " is his and not drawn in his hand");
            return With.Hand;
        }

        private void Watch(ICarriable thing)
        {
            _watched = thing;
            _farthest = _handOver = _longest = 0f;
            _farthestAt = _longestAt = "";
            _inHandFrames = 0;
            _wrong = null;
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();
            bool first = true;
            string wasSocket = null;
            _runner.Watch = () =>
            {
                if (_watched == null || _watched is Object o && o == null) return;
                With with;
                Vector2 at, palm;
                string socket;
                try { with = Where(_watched, out at, out palm, out socket); }
                catch (AssertionException e) { _wrong ??= $"film {_filmFrame}: {e.Message}"; return; }
                if (with == With.Hand)
                {
                    float gap = Vector2.Distance(at, palm);
                    _inHandFrames++;
                    if (gap > _farthest) { _farthest = gap; _farthestAt = $"{socket}, film {_filmFrame}"; }
                    if (!first && _with == With.Hand && socket != wasSocket) Say($"    from {wasSocket} to {socket} at film {_filmFrame}, {Vector2.Distance(_was, at):0.00} m");
                }
                if (!first)
                {
                    float step = Vector2.Distance(at, _was);
                    if (with != _with)
                    {
                        Say($"    from {_with} to {with} at film {_filmFrame}: {_was} to {at}, {step:0.00} m");
                        if (_with == With.Nobody || with == With.Nobody)
                        {
                            _handOver = Mathf.Max(_handOver, step);
                            // The hand that has it is the hand that reached.
                            HandActRun run = _hands.GetComponent<PlayerHandActs>().Run;
                            string held = with == With.Hand ? socket : wasSocket;
                            string reached = run.Hand == CarryHandSide.Left ? "_L" : "_R";   // tool_ or carry_, one palm
                            if (run.Active && run.Hand != CarryHandSide.Both && !held.EndsWith(reached, System.StringComparison.Ordinal))
                                _wrong ??= $"film {_filmFrame}: he reached with {reached} and it was in {held}";
                        }
                    }
                    else if (with != With.Hand && step > _longest) { _longest = step; _longestAt = $"{with}, {_was} to {at}, film {_filmFrame}"; }
                }
                first = false;
                _was = at; _with = with; wasSocket = socket;
            };
        }

        private void NoJump(string what)
        {
            _runner.Watch = null;
            Say($"  {what}: {_inHandFrames} frames in his hand, never more than {_farthest * 32f:0.00} px from his palm ({_farthestAt}); " +
                $"changing hands {_handOver:0.00} m; out of his hand its longest step {_longest:0.000} m ({_longestAt})");
            Assert.IsNull(_wrong, what);
            Assert.Greater(_inHandFrames, 0, what + ": never seen in his hand");
            Assert.LessOrEqual(_farthest, FromThePalm, $"{what}: it left his palm, {_farthestAt}");
            Assert.LessOrEqual(_handOver, FromTheGround, $"{what}: his hand was not at it when it changed hands");
            Assert.LessOrEqual(_longest, LongestStepOnTheLine, $"{what}: it jumped, {_longestAt}");
        }

        /// <summary>The key, and then until his hands have finished.</summary>
        private IEnumerator TapAndSee()
        {
            var acts = _hands.GetComponent<PlayerHandActs>();
            Assert.IsNotNull(acts);
            yield return Tap(Key.E);
            for (int i = 0; i < 90 && acts.IsReaching; i++) yield return null;
            yield return Frames(8);
        }

        private Vector2 OpenLawn => new Vector2(StPetersBuilder.StartSpawnPos.x - 4f, StPetersBuilder.StartSpawnPos.y - 3.5f);

        /// <summary>From the grass and back to it, close to: a fish, the bucket, the shovel.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_FromTheGroundAndBack()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            Vector2 lawn = OpenLawn;
            yield return StandAt(lawn);
            Assert.IsTrue(_hands.TryPutInHand(ACod(1.6f)));
            var cod = (CarriableCatch)_hands.Slots.FirstOf(HandLoad.Catch);
            yield return Frames(20);

            FilmClose("hands-fish");
            Watch(cod);
            yield return Pick("down");
            Assert.IsFalse(_hands.TryPeekHand(out _), "down on the grass");
            yield return Frames(15);
            NoJump("the fish, down");
            // From each side of it, and from a step away.
            foreach (Vector2 side in new[] { Vector2.zero, new Vector2(0.9f, 0f), new Vector2(0f, 0.9f), new Vector2(-0.9f, -0.2f) })
            {
                if (side != Vector2.zero) yield return StandAt((Vector2)cod.Transform.position + side);
                Watch(cod);
                yield return TapAndSee();
                NoJump("the fish, up from " + side);
                Assert.IsTrue(_hands.TryPeekHand(out _), "in his hand from " + side);
                yield return Pick("down");
                Assert.IsFalse(_hands.TryPeekHand(out _));
                yield return Frames(6);
            }

            // Walking off before his hand is there leaves it; a second press is remembered.
            yield return StandAt((Vector2)cod.Transform.position + Vector2.down * 0.5f);
            yield return Tap(Key.E);
            Hold(Key.A);
            yield return Frames(12);
            Hold();
            Assert.IsFalse(_hands.TryPeekHand(out _), "he walked off before he had it");
            Assert.IsTrue(cod.HasItem);
            yield return Frames(10);
            StopFilm();

            int down = 0;
            foreach (ICarriable thing in new ICarriable[] { Thing<CarriableBucket>(BucketId), Thing<CarriableTool>(ShovelId), Thing<CarriableTool>(RodId) })
            {
                string name = thing.DefId;
                yield return StandAt(OpenLawn + Vector2.left * 6f);
                var item = (IInteractable)thing;
                // From the side where the key means this thing and not its neighbour.
                foreach (Vector2 side in new[] { Vector2.down, Vector2.left, Vector2.right, Vector2.up })
                {
                    yield return StandAt(item.WorldPosition + side * 0.6f);
                    if (InteractVerb.CurrentCandidateId == item.Id) break;
                }
                FilmClose("hands-" + name);
                Watch(thing);
                yield return TapAndSee();
                NoJump(name + ", up");
                Assert.AreNotEqual(CarryHandSide.None, _hands.Slots.SideOf(thing), name + " in his hand");
                StopFilm();
                // Clear of the fish and the other things by the landing, which a free hand would take first.
                yield return StandAt(OpenLawn + Vector2.left * (4f + 2.5f * ++down));
                FilmClose("hands-" + name + "-down");
                Watch(thing);
                yield return TapAndSee();
                NoJump(name + ", down");
                Assert.AreEqual(CarryHandSide.None, _hands.Slots.SideOf(thing), name + " on the ground");
                yield return Frames(10);
                StopFilm();
            }
        }

        /// <summary>While one hand takes a thing up or puts it down, the rod or the bucket in the other stays there.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_WhatIsInTheOtherHandStaysThere()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            CarriableTool rod = Thing<CarriableTool>(RodId);
            var bucket = Thing<CarriableBucket>(BucketId);
            var shovel = Thing<CarriableTool>(ShovelId);
            foreach ((ICarriable held, ICarriable moved) in new (ICarriable, ICarriable)[] { (rod, bucket), (bucket, shovel), (shovel, bucket) })
            {
                foreach (ICarriable thing in new ICarriable[] { rod, bucket, shovel })
                    if (_hands.Slots.SideOf(thing) != CarryHandSide.None) Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(thing, false));
                Vector2 lawn = OpenLawn + Vector2.left * 6f;
                yield return StandAt(lawn);
                Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(held));
                moved.Transform.position = lawn + new Vector2(-0.7f, -0.1f);
                yield return Frames(20);
                string name = $"{held.DefId}-while-{moved.DefId}";
                Assert.AreEqual(((IInteractable)moved).Id, InteractVerb.CurrentCandidateId, name);
                FilmClose("hands-" + name);
                Watch(held);
                yield return TapAndSee();
                Assert.AreNotEqual(CarryHandSide.None, _hands.Slots.SideOf(moved), name + ": up");
                yield return Frames(10);
                StopFilm();
                Assert.AreEqual(0f, _handOver, name);
                NoJump(name);
            }
        }

        /// <summary>A fish into Ginny's freezer and out again, and the rod onto her rack and off, close to.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtGinnysFreezerAndRack()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            GinnyFreezer freezer = Object.FindFirstObjectByType<GinnyFreezer>();
            yield return StandAt((Vector2)freezer.transform.position + Vector2.down);
            Assert.IsTrue(_hands.TryPutInHand(ACod(1.6f)));
            yield return Frames(20);
            Assert.AreEqual(freezer.Id, InteractVerb.CurrentCandidateId);
            FilmClose("hands-freezer");
            var fish = (ICarriable)_hands.Slots.FirstOf(HandLoad.Catch);
            Watch(fish);
            yield return TapAndSee();
            NoJump("the fish into the freezer");
            Assert.AreEqual(1, freezer.UsedUnits);
            yield return Frames(10);
            yield return TapAndSee();
            Assert.AreEqual(0, freezer.UsedUnits, "and out again: " + Held());
            yield return Frames(15);
            StopFilm();

            // His rack stands in his room upstairs, which is switched on only while he is on that floor.
            StowageRack rack = Object.FindObjectsByType<StowageRack>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(r => r.Id.Contains("rack"));
            Assert.IsNotNull(rack, "Ginny's rod rack");
            BuildingInterior house = rack.GetComponentInParent<BuildingInterior>(true);
            Assert.IsNotNull(house, "the house the rack is in");
            yield return StandAt(OpenLawn + Vector2.left * 8f);
            yield return LetGoOfTheFish();
            CarriableTool rod = Thing<CarriableTool>(RodId);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(rod));
            yield return StandAt(house.Footprint.Centre);
            yield return Frames(30);
            Assert.IsTrue(house.TryGoToLevel(InteriorLevelLayout.UpperLevel), "up the stairs");
            for (float until = Time.time + 20f; house.IsClimbing && Time.time < until;) yield return null;
            Assert.AreEqual(InteriorLevelLayout.UpperLevel, house.Level);
            Assert.IsTrue(rack.isActiveAndEnabled, "the room is on");
            yield return StandAt(rack.WorldPosition + Vector2.down * 0.7f);
            Say($"at {rack.Id}: offered {InteractVerb.CurrentCandidateId}, {InteractOffer.Current.Label}, hands {Held()}");
            FilmClose("hands-rack");
            Watch(rod);
            yield return TapAndSee();
            yield return Frames(10);
            Say($"after one press: hands {Held()}, offered {InteractVerb.CurrentCandidateId}");
            yield return TapAndSee();
            yield return Frames(15);
            // The rack stands against the wall, a step beyond his hand: the hand and the palm are what is checked.
            _runner.Watch = null;
            Assert.IsNull(_wrong, "the rod, to the rack and back");
            Assert.LessOrEqual(_farthest, FromThePalm, _farthestAt);
            Say($"after two: hands {Held()}, never more than {_farthest * 32f:0.00} px from his palm, changing hands {_handOver:0.00} m");
            StopFilm();
        }

        private IEnumerator LetGoOfTheFish()
        {
            if (!_hands.TryPeekHand(out _)) yield break;
            yield return Pick("down");
            yield return Frames(10);
        }

        /// <summary>A real cast from the pier, watched from the water to his hand and on into the bucket.</summary>
        [UnityTest, Timeout(1_200_000)]
        public IEnumerator Seen_FromTheHookToTheHandToTheBucket()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            CarriableTool rod = Thing<CarriableTool>(RodId);
            var bucket = Thing<CarriableBucket>(BucketId);
            foreach (bool bucketInHand in new[] { false, true })
            {
                if (bucketInHand && !rod.IsCarried) yield return PickUp(rod.Id, rod.WorldPosition);
                if (!bucket.IsCarried) yield return PickUp(bucket.Id, bucket.WorldPosition);
                ShoreSpotDef pier = Resources.Load<ShoreSpotLibrary>("ShoreSpotLibrary").Spots.First(s => s.RegionId == StPetersId);
                Vector2 stand = pier.StandPosition + Vector2.left * 3f;   // clear of the villager who fishes there
                yield return StandAt(stand);
                if (!bucketInHand)
                {
                    yield return TapAndSee();
                    Assert.IsFalse(bucket.IsCarried, "the bucket beside him");
                    yield return PickUp(rod.Id, rod.WorldPosition);
                    yield return StandAt(stand);
                }
                Say($"casting with {Held()}");
                string name = bucketInHand ? "hook-bucket-in-hand" : "hook";
                for (int cast = 0; cast < 16 && !_hands.TryPeekHand(out _); cast++)
                {
                    FilmClose(name);   // the cast that lands one is the one kept
                    _runner.Watch = null;
                    yield return FishOnceWatching(Vector2.up);
                }
                Assert.IsTrue(_hands.TryPeekHand(out _), "a fish within sixteen casts");
                yield return Frames(75);
                NoJump(name + ", water to hand");
                int had = bucket.UsedUnits;
                var fish = (CarriableCatch)_hands.Slots.FirstOf(HandLoad.Catch);
                Watch(fish);
                yield return TapAndSee();
                yield return Frames(20);
                StopFilm();
                NoJump(name + ", hand to bucket");
                Say($"bucket {had} to {bucket.UsedUnits}, belt {GameServices.PlayerHold?.UsedUnits}, hands {Held()}");
                Assert.IsFalse(_hands.TryPeekHand(out _));
            }
        }

        /// <summary>The landed fish and the palm that holds her, on every frame from the line to the bucket: cast to
        /// each of the eight ways, with the bucket in either hand.</summary>
        [UnityTest, Timeout(2_400_000)]
        public IEnumerator TheLandedFish_IsInHisPalm_WhicheverWayHeCast()
        {
            yield return Begin(onTheSlip: true);
            CarriableTool rod = Thing<CarriableTool>(RodId);
            var bucket = Thing<CarriableBucket>(BucketId);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            yield return PickUp(rod.Id, rod.WorldPosition);
            ShoreSpotDef pier = Resources.Load<ShoreSpotLibrary>("ShoreSpotLibrary").Spots.First(s => s.RegionId == StPetersId);
            yield return StandAt(pier.StandPosition + Vector2.left * 3f);
            var animator = _hands.GetComponent<PlayerFishingAnimator>();
            var iso = _hands.GetComponent<IsoCharacterSprite>();
            var measured = new System.Collections.Generic.List<string>();
            foreach (CarryHandSide side in new[] { CarryHandSide.Left, CarryHandSide.Right })
            {
                for (int way = 0; way < 8; way++)
                {
                    if (!Holding(bucket, side, rod)) { Say($"the bucket cannot be in his {side} hand with the rod: {Held()}"); break; }
                    float r = way * 45f * Mathf.Deg2Rad;
                    var toward = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
                    for (int cast = 0; cast < 6 && !_hands.TryPeekHand(out _); cast++) yield return FishOnceWatching(toward);
                    if (!_hands.TryPeekHand(out _)) { Say($"way {way * 45}, bucket {side}: nothing landed"); continue; }
                    float from = iso.HeadingDegrees;
                    for (int i = 0; i < 120 && animator.LandingRunning; i++) yield return null;
                    yield return Frames(30);
                    string what = $"cast {way * 45}, bucket {side}, he stands {from:0} then {iso.HeadingDegrees:0}";
                    NoJump(what);
                    measured.Add(what);
                    Watch((ICarriable)_hands.Slots.FirstOf(HandLoad.Catch));
                    yield return TapAndSee();
                    _runner.Watch = null;
                    Assert.IsFalse(_hands.TryPeekHand(out _), "into the bucket");
                    bucket.Clear();
                    (GameServices.PlayerHold as ClamBucket)?.Clear();
                }
            }
            Say("MEASURED: " + string.Join(" | ", measured));
            Assert.GreaterOrEqual(measured.Count, 6, "too few landings to say anything");
        }

        private bool Holding(CarriableBucket bucket, CarryHandSide side, CarriableTool rod)
        {
            if (_hands.Slots.SideOf(bucket) == side) return true;
            CarryHandSide other = side == CarryHandSide.Left ? CarryHandSide.Right : CarryHandSide.Left;
            _hands.Slots.Release(bucket);
            _hands.Slots.Release(rod);
            bool took = _hands.Slots.TryTake(bucket, false, side, out CarryHandSide a) == HandSlotRefusal.None && a == side;
            return _hands.Slots.TryTake(rod, false, other, out CarryHandSide b) == HandSlotRefusal.None && took && b == other;
        }

        private IEnumerator FishOnceWatching(Vector2 toward)
        {
            IEnumerator cast = FishOnce(toward, false);
            bool watching = false;
            while (cast.MoveNext())
            {
                if (!watching && _hands.Slots.FirstOf(HandLoad.Catch) is ICarriable fish) { watching = true; Watch(fish); }
                yield return cast.Current;
            }
        }

        /// <summary>Twenty clams into the bucket, and how long it takes in the game's own seconds.</summary>
        [UnityTest, Timeout(1_200_000)]
        public IEnumerator Timed_TwentyClams()
        {
            yield return Begin(onTheSlip: true);
            GameServices.Licenses.Grant("license.clam");
            CarriableTool shovel = Thing<CarriableTool>(ShovelId);
            var bucket = Thing<CarriableBucket>(BucketId);
            yield return PickUp(shovel.Id, shovel.WorldPosition);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            ClamDig[] holes = Holes();
            yield return GoToWater(t => holes.Count(h => GameServices.TidalTerrain.ElevationAt(h.SpotPos) > GameServices.Environment.WaterLevelAt(t)) >= 3);
            int dug = 0, frames = 0;
            var acts = Object.FindFirstObjectByType<PlayerFishingAnimator>();
            int seen = 0, risen = 0;
            for (int round = 0; round < 40 && dug < 20; round++)
            {
                ClamDig hole = Holes().FirstOrDefault(h => h.IsExposedNow() && !h.Consumed);
                if (hole == null) { yield return GoToWater(_ => Holes().Any(h => h.IsExposedNow() && !h.Consumed)); continue; }
                yield return StandAt(hole.SpotPos);
                int had = Everything(bucket);
                if (round == 0) { _close = CloseMeters; FilmClose("clam"); }
                int from = Time.frameCount, framesBefore = frames, seenBefore = seen, risenBefore = risen;
                Hold(Key.E); yield return null; Hold();
                while (Time.frameCount - from < 90 && !_hands.TryPeekHand(out _)) yield return null;
                seen += Time.frameCount - from;
                yield return Frames(2);
                while (Time.frameCount - from < 200 && acts.HasBodyPerformance) yield return null;   // the shovel comes up
                risen += Time.frameCount - from;
                Hold(Key.E); yield return null; Hold();
                while (Time.frameCount - from < 260 && _hands.TryPeekHand(out _)) yield return null;
                frames += Time.frameCount - from;
                if (round == 0) { yield return Frames(15); StopFilm(); }
                yield return Frames(20);
                if (Everything(bucket) > had) dug++;
                else
                {
                    // The key meant something else there: no clam, so no clam's time.
                    Say($"round {round}: no clam, hands {Held()}, offered {InteractVerb.CurrentCandidateId}");
                    frames = framesBefore; seen = seenBefore; risen = risenBefore;
                    if (!bucket.IsCarried) yield return PickUp(bucket.Id, bucket.WorldPosition);
                    if (!shovel.IsCarried) yield return PickUp(shovel.Id, shovel.WorldPosition);
                }
                if (Everything(bucket) >= 18 && dug < 20) { bucket.Clear(); (GameServices.PlayerHold as ClamBucket)?.Clear(); }
            }
            Say($"TWENTY CLAMS: {dug} in {frames / 30f:0.00} s of digging and dropping in, walking left out; in hand after {seen / 30f / dug:0.00}, shovel up after {risen / 30f / dug:0.00}, gone after {frames / 30f / dug:0.00} s each");
            Assert.AreEqual(20, dug);
        }

        // Every frame, close to.
        private void FilmClose(string name)
        {
            Film(name);
            _filmEvery = 1;
        }
    }
}
