using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using Facing = HiddenHarbours.Core.Placing.Facing;
using Object = UnityEngine.Object;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The ground round the camper at St Peters, with the switch on for the case and off again after: the same village,
    /// player, keys, clock and coins. He is stood where the work is; the rest is the key, or the pad.
    /// </summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        private const string LotPlaceId = "lotplace.st_peters_camper";
        private GameConfig _lotConfig;
        private bool _lotWas;
        private LotHere _lot;
        private double _opened;

        [TearDown]
        public void TheSwitchIsPutBack()
        {
            if (_lotConfig != null) _lotConfig.CamperLotInGame = _lotWas;
            _lotConfig = null;
            _lot = null;
        }

        private IEnumerator OpenTheLot(bool his = true)
        {
            _lotConfig = GameServices.Config;
            _lotWas = _lotConfig.CamperLotInGame;
            _lotConfig.CamperLotInGame = true;
            if (his) HomeDeeds.Grant("home.st_peters_small_camper");
            double worst = 0;
            for (int i = 0; i < 5; i++)
            {
                double began = Time.realtimeSinceStartupAsDouble;
                yield return null;
                worst = System.Math.Max(worst, Time.realtimeSinceStartupAsDouble - began);
            }
            _opened = worst * 1000.0;
            Say($"opening the lot: longest frame {_opened:0} ms");
            _lot = Object.FindFirstObjectByType<LotInGame>().At(LotPlaceId);
            Assert.IsNotNull(_lot, "the lot is open");
        }

        private PlayerWorkActs Work => _hands.GetComponent<PlayerWorkActs>();

        private Vector2 OnLot(float across, float down)
        {
            _lot.Frame.ToWorld(across, down, out float x, out float y);
            return new Vector2(x, y);
        }

        /// <summary>He is stood on the lot and turned by a touch of the key.</summary>
        private IEnumerator StandOnLot(float across, float down, Key toward)
        {
            Vector2 at = OnLot(across, down);
            yield return StandAt(at);
            Hold(toward);
            yield return Frames(3);
            Hold();
            yield return Frames(3);
            var body = _player.GetComponent<Rigidbody2D>();
            _player.position = new Vector3(at.x, at.y, _player.position.z);
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            Physics2D.SyncTransforms();
            yield return Frames(6);
            InteractActor now = InteractActorProbe.Current;
            _lot.Frame.ToFloor(now.Position.x, now.Position.y, out float a, out float d);
            Assert.Less(Vector2.Distance(new Vector2(a, d), new Vector2(across, down)), 0.3f, $"he can stand at ({across:0.0}, {down:0.0}), and is at ({a:0.00}, {d:0.00})");
            Say($"stood at ({across:0.0}, {down:0.0}): is at ({a:0.00}, {d:0.00}) looking {now.Facing}, the lot offers {_lot.Offers}, key {InteractVerb.CurrentCandidateId}, hands {Held()}");
        }

        private IEnumerator HoldTheKey(System.Func<bool> until, int most, string what)
        {
            Hold(Key.E);
            int frame = 0;
            for (; frame < most && !until(); frame++) yield return null;
            Hold();
            Assert.Less(frame, most, what + ": never done");
            for (int i = 0; i < 240 && Work.IsWorking; i++) yield return null;
            yield return Frames(6);
        }

        [UnityTest, Timeout(300_000)]
        public IEnumerator Lot_SwitchedOff_NothingOfItIsThere()
        {
            yield return Begin(onTheSlip: false);
            Assert.IsFalse(GameServices.Config.CamperLotInGame, "off as it is shipped");
            HomeDeeds.Grant("home.st_peters_small_camper");
            yield return Frames(20);
            Assert.IsNull(Object.FindFirstObjectByType<LotInGame>().At(LotPlaceId));
            Assert.IsFalse(GroundClearings.Any);
            Assert.IsFalse(Interactables.Active.Any(i => i.Id.StartsWith("lotplace")));
            yield return StandAt(new Vector2(86f, 38f));
            yield return Shoot("lot-00-off", _player.position);
        }

        /// <summary>The lot appears with a quad where the stone heap is and him where a bramble is. Both stand clear and can go.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator Lot_AppearsRoundAMachineAndHim_BothStandClear()
        {
            yield return Begin(onTheSlip: false);
            LotPlaceDef place = Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder).Single();
            var frame = new FloorFrame(0, IsoGround.GroundDepthScale, place.Corner.x, place.Corner.y);
            Vector2 At(float across, float down) { frame.ToWorld(across, down, out float x, out float y); return new Vector2(x, y); }
            ParkedVehicle[] machines = Object.FindObjectsByType<ParkedVehicle>(FindObjectsSortMode.None);
            ParkedVehicle quad = machines.Single(v => v.InstanceId == "vehicle.st_peters_quad");
            OwnLotDef.StartingPiece heap = place.Lot.Start.Single(s => s.Piece.Id == "lotpiece.heap_corner"), bush = place.Lot.Start.First(s => s.Piece.Id == "lotpiece.bramble");
            Vector2 on = At(heap.Col + 0.5f, heap.Row + 0.5f), him = At(bush.Col + 0.5f, bush.Row + 0.5f);
            void Put(Vector2 where)
            {
                quad.transform.position = new Vector3(where.x, where.y, quad.transform.position.z);
                quad.GetComponent<Rigidbody2D>().position = where;
                Physics2D.SyncTransforms();
            }
            Put(on);
            Assert.Less(Vector2.Distance(quad.transform.position, on), 0.01f, "premise");
            float heading = quad.transform.eulerAngles.z;
            _player.position = new Vector3(him.x, him.y, _player.position.z);
            _player.GetComponent<Rigidbody2D>().position = him;
            Physics2D.SyncTransforms();
            yield return OpenTheLot();

            Rect whole = Rect.MinMaxRect(At(0f, 0f).x, At(0f, 10f).y, At(12f, 0f).x, At(0f, 0f).y);
            IStandsOnGround she = null;
            for (int i = 0; i < GroundStanders.Count; i++)
                if (GroundStanders.Get(i).TryOutline(new List<Vector2>()) && GroundStanders.IsOn(GroundStanders.Get(i), new Rect((Vector2)quad.transform.position - Vector2.one * 0.05f, Vector2.one * 0.1f))) she = GroundStanders.Get(i);
            Assert.IsNotNull(she);
            Say($"the quad went {Vector2.Distance(on, quad.transform.position):0.0} m, he {Vector2.Distance(him, _player.position):0.00} m");
            Assert.IsFalse(GroundStanders.IsOn(she, whole), "she is off the lot");
            Assert.Less(Vector2.Distance(on, quad.transform.position), 14f);
            Assert.AreEqual(heading, quad.transform.eulerAngles.z, 0.1f);
            _lot.Frame.ToFloor(_player.position.x, _player.position.y, out float across, out float down);
            var cell = new FloorCell(Mathf.FloorToInt(across), Mathf.FloorToInt(down));
            Assert.IsNull(_lot.Lot.Floor.On(cell), "nothing stands on his square");
            Assert.IsTrue(_lot.Lot.NearestWithAWay(cell, out FloorCell to));
            Assert.AreEqual(cell, to, "and it has a way to the door");
            yield return Frames(90);
            yield return Shoot("lot-appears-round-them", _player.position);

            // A piece is not set down on her.
            LotPieceDef block = place.Lot.FindPiece("lotpiece.chop_block");
            FloorCell free = default;
            bool found = false;
            for (int row = 4; row < 10 && !found; row++)
                for (int col = 3; col < 9 && !found; col++)
                    if (!new FloorCell(col, row).Equals(cell)) { _lot.Lot.Grass.Mow(new FloorCell(col, row), _lot.Lot.Day); _lot.Lot.Grass.Gather(new FloorCell(col, row)); found = _lot.Lot.CanSetDown(block, free = new FloorCell(col, row), Facing.Up) == LotAct.None; }
            Assert.IsTrue(found, "premise: a free square");
            Put(At(free.Col + 0.5f, free.Row + 0.5f));
            yield return null;
            Assert.AreEqual(LotAct.DoesNotFit, _lot.Lot.CanSetDown(block, free, Facing.Up));

            // Left on a free square, she is where she was when the lot opens again.
            Vector2 left = quad.transform.position;
            _lotConfig.CamperLotInGame = false;
            yield return Frames(5);
            _lotConfig.CamperLotInGame = true;
            yield return Frames(5);
            Assert.Less(Vector2.Distance(left, quad.transform.position), 0.05f);
        }

        /// <summary>A trailer standing on a heap goes off the lot, by itself and behind the quad that has it in tow.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator Lot_AppearsRoundATrailer([Values(false, true)] bool towed)
        {
            yield return Begin(onTheSlip: false);
            LotPlaceDef place = Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder).Single();
            var frame = new FloorFrame(0, IsoGround.GroundDepthScale, place.Corner.x, place.Corner.y);
            Vector2 At(float across, float down) { frame.ToWorld(across, down, out float x, out float y); return new Vector2(x, y); }
            OwnLotDef.StartingPiece heap = place.Lot.Start.Single(s => s.Piece.Id == "lotpiece.heap_corner");
            Vector2 on = At(heap.Col + 0.5f, heap.Row + 0.5f);
            ParkedVehicle quad = Object.FindObjectsByType<ParkedVehicle>(FindObjectsSortMode.None).Single(v => v.InstanceId == "vehicle.st_peters_quad");
            var go = new GameObject("trailer on the lot");
            go.transform.position = on;
            var trailer = go.AddComponent<TowedBody>();
            trailer.Configure(quad.Vehicle.Mesh);   // any body will do: it is the ground she covers that counts
            if (towed)
            {
                quad.transform.SetPositionAndRotation(new Vector3(on.x, on.y + 2.5f, quad.transform.position.z), Quaternion.identity);
                quad.GetComponent<Rigidbody2D>().position = quad.transform.position;
                quad.Controller.SetTow(default, trailer);
                var hitch = quad.gameObject.AddComponent<VehicleHitch>();
                hitch.enabled = false;   // only the bond is wanted here, not the hitch at work
                typeof(TowedBody).GetProperty(nameof(TowedBody.CoupledTo)).SetValue(trailer, hitch);
            }
            Vector2 apart = quad.transform.position - go.transform.position;
            Physics2D.SyncTransforms();
            yield return OpenTheLot();
            Rect whole = Rect.MinMaxRect(At(0f, 0f).x, At(0f, 10f).y, At(12f, 0f).x, At(0f, 0f).y);
            Say($"the trailer went {Vector2.Distance(on, go.transform.position):0.0} m");
            Assert.Greater(Vector2.Distance(on, go.transform.position), 0.4f);
            Assert.IsFalse(whole.Contains(go.transform.position), "off the lot");
            if (towed)
            {
                Assert.Less(Vector2.Distance(apart, quad.transform.position - go.transform.position), 0.1f, "still behind her");
                Assert.IsFalse(whole.Contains(quad.transform.position), "and so is she");
            }
            Object.Destroy(go);
        }

        /// <summary>Boards he bought are counted with the lot's own when he comes onto it.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator Lot_BoughtBoards_AreCountedOnceHeIsThere()
        {
            yield return Begin(onTheSlip: false);
            yield return OpenTheLot();
            int had = _lot.Lot.Boards;
            SupplyLocker.Add(GameServices.Save.Current, _lot.Place.BoardSupply, 4);
            yield return StandAt(OnLot(4.5f, 14f));
            yield return Frames(40);
            Assert.AreEqual(had, _lot.Lot.Boards, "not from the road");
            yield return StandAt(OnLot(4.5f, 6.5f));
            yield return Frames(60);
            Assert.AreEqual(had + 4, _lot.Lot.Boards);
            Assert.AreEqual(0, SupplyLocker.Count(GameServices.Save.Current, _lot.Place.BoardSupply));
        }

        [UnityTest, Timeout(300_000)]
        public IEnumerator Lot_NotHisYet_ItIsSeenAndNotWorked()
        {
            yield return Begin(onTheSlip: false);
            yield return OpenTheLot(his: false);
            Assert.IsFalse(_lot.IsHis);
            Assert.Greater(_lot.ThingsDrawn, 8);
            yield return StandOnLot(4.5f, 6.5f, Key.D);
            Assert.AreEqual(LotAct.None, _lot.Offers);
            yield return Shoot("lot-01-not-his-yet", _player.position);
        }

        [UnityTest, Timeout(600_000)]
        public IEnumerator Lot_ClearedWithBothHands([Values(false, true)] bool pad)
        {
            _wantsPad = pad;
            yield return Begin(onTheSlip: false);
            yield return OpenTheLot();
            Lot lot = _lot.Lot;
            string tag = pad ? "pad-" : "";

            // Grass, walking on with the key down.
            yield return StandOnLot(4.5f, 8.5f, Key.D);
            Assert.AreEqual(LotAct.Mow, _lot.Offers, "tall grass before him");
            float x = _player.position.x;
            int strokes = lot.StrokesLeft;
            if (!pad) Film("lot-mow");
            Hold(Key.E);
            for (int i = 0; i < 400 && Work.ToolsDrawn == 0; i++) yield return null;
            Assert.Greater(Work.ToolsDrawn, 0, "the scythe is in his hands");
            yield return Frames(70);
            yield return Shoot("lot-" + tag + "02-mowing", _player.position);
            yield return HoldTheKey(() => lot.StrokesLeft <= strokes - 3, 400, "three strokes of the scythe");
            StopFilm();
            Assert.Greater(_player.position.x, x + 0.5f, "he goes forward as he mows");
            Assert.IsTrue(lot.Grass.HayAt(new FloorCell(5, 8)) || lot.Grass.HayAt(new FloorCell(6, 8)), "and the hay lies behind him");

            // The hay, gathered, set down in the open, taken up again and thrown on the heap.
            yield return StandOnLot(4.5f, 8.5f, Key.D);
            Assert.AreEqual(LotAct.Gather, _lot.Offers);
            yield return TapAndSee();
            Assert.AreEqual(LotGoods.Hay, lot.Carrying);
            Assert.IsTrue(_lot.HeldLoad != null && _lot.HeldLoad.IsCarried, "an armful of hay");
            yield return Shoot("lot-" + tag + "03-hay", _player.position);
            yield return StandOnLot(4.5f, 6.5f, Key.W);
            yield return TapAndSee();
            yield return Frames(40);
            Assert.AreEqual(LotGoods.None, lot.Carrying, "set down on the path: " + Held());
            Assert.AreEqual(1, _lot.LoadsLyingAbout);
            yield return TapAndSee();
            yield return Frames(40);
            Assert.AreEqual(LotGoods.Hay, lot.Carrying, "and taken up again: " + Held());
            yield return ToTheHeap(lot);
            Assert.Greater(lot.First(LotKind.HeapCorner).Count(LotGoods.Hay), 0);

            // The stump: the axe, then the bar, then carried off.
            LotThing stump = Enumerable.Range(0, lot.ThingCount).Select(lot.ThingAt).First(t => t.Def.Id == "lotpiece.stump");
            yield return StandOnLot(5.4f, 5.5f, Key.D);
            Assert.AreEqual(LotAct.Clear, _lot.Offers);
            if (!pad) Film("lot-stump");
            Hold(Key.E);
            for (int i = 0; i < 400 && Work.ToolsDrawn == 0; i++) yield return null;
            yield return Frames(45);
            yield return Shoot("lot-" + tag + "04-axe", _player.position);
            yield return HoldTheKey(() => stump.Step == LotStep.Half, 900, "the stump half out");
            Hold(Key.E);
            for (int i = 0; i < 400 && Work.ToolsDrawn == 0; i++) yield return null;
            yield return Frames(70);
            yield return Shoot("lot-" + tag + "05-bar", _player.position);
            yield return HoldTheKey(() => stump.IsLoose, 900, "the stump loose");
            StopFilm();
            yield return StandOnLot(5.4f, 5.5f, Key.D);
            yield return TapAndSee();
            Assert.AreEqual(LotGoods.Stump, lot.Carrying, Held());
            yield return Shoot("lot-" + tag + "06-the-stump", _player.position);
            yield return ToTheHeap(lot);

            // Brush, by the same movement.
            LotThing bramble = Enumerable.Range(0, lot.ThingCount).Select(lot.ThingAt).First(t => t.Def.Id == "lotpiece.bramble" && t.Piece.At.Col == 0);
            yield return StandOnLot(3.45f, 7.5f, Key.A);
            Assert.AreEqual(LotAct.Clear, _lot.Offers);
            yield return HoldTheKey(() => bramble.IsLoose, 900, "the bramble cut");
            yield return StandOnLot(3.45f, 7.5f, Key.A);
            yield return TapAndSee();
            Assert.AreEqual(LotGoods.Brushwood, lot.Carrying, Held());
            yield return Shoot("lot-" + tag + "07-brushwood", _player.position);
            yield return ToTheHeap(lot);
            if (pad) OnlyThePadWasTouched();
        }

        private IEnumerator ToTheHeap(Lot lot)
        {
            yield return StandOnLot(2.5f, 6.5f, Key.W);
            Assert.AreEqual(LotAct.PutIn, _lot.Offers, "the heap takes it");
            yield return TapAndSee();
            Assert.AreEqual(LotGoods.None, lot.Carrying, "on the heap: " + Held());
            Assert.IsTrue(_lot.HeldLoad == null && _hands.Slots.IsEmpty, "and his arms are empty: " + Held());
        }

        [UnityTest, Timeout(600_000)]
        public IEnumerator Lot_SetOutWithTheClipboard([Values(false, true)] bool pad)
        {
            _wantsPad = pad;
            yield return Begin(onTheSlip: false);
            yield return OpenTheLot();
            Lot lot = _lot.Lot;
            string tag = pad ? "pad-" : "";
            BareTheGround(lot);

            yield return StandOnLot(6.5f, 3.5f, Key.W);
            yield return TapAndSee();
            Assert.IsTrue(_lot.HasClipboard, "taken from its nail: " + InteractVerb.CurrentCandidateId);
            Assert.IsTrue(_lot.SquaresShown);
            yield return StandOnLot(5.5f, 8.5f, Key.W);
            int boards = lot.Boards;
            yield return TapAndSee("Drying rack");
            Assert.AreEqual("lotpiece.drying_rack", _lot.Chosen?.Id);
            yield return Frames(5);
            Assert.IsTrue(_lot.GhostShown);
            Assert.AreEqual(LotAct.None, _lot.ChosenAnswer);
            yield return Shoot("lot-" + tag + "10-where-it-would-stand", _player.position);
            yield return TapAndSee("set it down");
            LotThing rack = lot.First(LotKind.DryRack);
            Assert.IsNotNull(rack, "set down");
            Assert.AreEqual(boards - rack.Def.CostBoards, lot.Boards);
            yield return Shoot("lot-" + tag + "11-set-down", _player.position);

            // Pushed one square, himself walking after it.
            FloorCell was = rack.Piece.At;
            yield return StandOnLot(5.5f, 8.45f, Key.W);
            float y = _player.position.y;
            if (!pad) Film("lot-push");
            yield return TapAndSee("push it");
            yield return Frames(20);
            Assert.IsTrue(Work.IsWorking, "he leans on it");
            for (int i = 0; i < 300 && Work.IsWorking; i++) yield return null;
            StopFilm();
            yield return Frames(20);
            Assert.AreEqual(was.Step(Facing.Up), rack.Piece.At, "one square on");
            Assert.Greater(_player.position.y, y + 0.3f);
            Assert.IsNull(rack.Piece.Pusher, "and let go of");
            yield return Shoot("lot-" + tag + "12-pushed", _player.position);
            yield return StandOnLot(5.5f, 5.4f, Key.S);
            yield return TapAndSee("turn");
            Assert.AreEqual(Facing.Down, rack.Piece.Facing);

            yield return StandOnLot(6.5f, 3.5f, Key.W);
            yield return TapAndSee();
            Assert.IsFalse(_lot.HasClipboard, "hung up again");
            Assert.IsFalse(_lot.SquaresShown);
            Assert.IsTrue(_hands.Slots.IsEmpty, Held());
            if (pad) OnlyThePadWasTouched();
        }

        // Grass and everything wild out of the way, for the cases that are about something else.
        private static void BareTheGround(Lot lot)
        {
            for (int row = 0; row < lot.Def.Rows; row++)
                for (int col = 0; col < lot.Def.Cols; col++) { var at = new FloorCell(col, row); lot.Grass.Mow(at, lot.Day); lot.Grass.Gather(at); }
            LotThing Wild() => Enumerable.Range(0, lot.ThingCount).Select(lot.ThingAt).FirstOrDefault(t => t.Def.Strokes > 0);
            for (LotThing heap = Wild(); heap != null; heap = Wild())
            {
                while (!heap.IsLoose) Assert.AreEqual(LotAct.Clear, lot.Do(heap, false), heap.Def.Id);
                Assert.AreEqual(LotAct.Take, lot.Do(heap, false), heap.Def.Id);
                if (lot.Carrying == LotGoods.None) continue;
                LotThing takes = Enumerable.Range(0, lot.ThingCount).Select(lot.ThingAt).FirstOrDefault(t => lot.WouldDo(t, false) == LotAct.PutIn);
                Assert.IsNotNull(takes, "nowhere for the " + lot.Carrying);
                lot.Do(takes, false);
            }
        }

        [UnityTest, Timeout(600_000)]
        public IEnumerator Lot_TheNightsWork_FishBedAndHens([Values(false, true)] bool pad)
        {
            _wantsPad = pad;
            string tag = pad ? "pad-" : "";
            yield return Begin(onTheSlip: false);
            yield return OpenTheLot();
            Lot lot = _lot.Lot;
            BareTheGround(lot);
            GameServices.Wallet.Add(50);
            LotThing Free(string id, int col, int row)
            {
                LotPieceDef def = lot.Def.ToSetDown.First(d => d.Id == id);
                int boards = def.CostBoards;
                def.CostBoards = 0;
                LotAct no = lot.SetDown(def, new FloorCell(col, row), Facing.Right, out LotThing thing);
                def.CostBoards = boards;
                Assert.AreEqual(LotAct.None, no, id);
                return thing;
            }
            LotThing salt = Free("lotpiece.salt_barrel", 6, 8), rack = Free("lotpiece.drying_rack", 5, 6), bed = Free("lotpiece.raised_bed", 5, 4), hens = Free("lotpiece.hen_house", 9, 7);
            yield return Frames(5);

            // One cod straight from his hand, salted, hung.
            Assert.IsTrue(GameServices.CatchHands.TryPutInHand(ACod(1.6f)), "a cod in his hand");
            yield return StandOnLot(5.6f, 8.5f, Key.D);
            Assert.AreEqual(LotAct.PutIn, _lot.Offers, InteractVerb.CurrentCandidateId);
            yield return TapAndSee();
            Assert.AreEqual(1, salt.Count(LotGoods.RawFish));
            Assert.IsTrue(_hands.Slots.IsEmpty, "out of his hand: " + Held());
            yield return TapAndSee();
            Assert.AreEqual(1, salt.Count(LotGoods.SaltedFish));
            yield return StandOnLot(5.6f, 8.5f, Key.D);
            yield return TapAndSee();
            Assert.AreEqual(LotGoods.SaltedFish, lot.Carrying);
            yield return StandOnLot(5.5f, 7.6f, Key.W);
            yield return TapAndSee();
            Assert.AreEqual(1, rack.HungCount, "hung");

            // The bed, sown and watered.
            yield return StandOnLot(5.5f, 5.55f, Key.W);
            Assert.AreEqual(LotAct.Sow, _lot.Offers);
            yield return TapAndSee();
            Assert.GreaterOrEqual(bed.Sown, 0);
            yield return TapAndSee();
            Assert.IsTrue(lot.IsWatered(bed));
            yield return Shoot("lot-" + tag + "20-the-first-evening", _player.position);

            double day = GameServices.Config.SecondsPerDay;
            int first = GameServices.Clock.DayIndex;
            for (int night = 1; night < 12 && !lot.IsRipe(bed); night++)
            {
                GameServices.Clock.SeekTo((first + night + 10.0 / 24.0) * day);
                yield return Frames(30);
                if (_lot.Offers == LotAct.Water) yield return TapAndSee();
                Say($"day {night}: grown {lot.GrownNights(bed)}, dry {lot.DryCount(rack)}, eggs {lot.Eggs(hens)}, damp last night {lot.Foggy(lot.Day - 1)}");
            }
            Assert.IsTrue(lot.IsRipe(bed), "ripe in its time");
            Assert.AreEqual(1, lot.DryCount(rack), "and the fish is dry");
            yield return StandOnLot(5.5f, 5.55f, Key.W);
            yield return TapAndSee();
            Assert.AreEqual(bed.Crop, lot.Carrying, "pulled");
            Assert.IsTrue(_lot.HeldLoad.IsCarried);
            yield return Shoot("lot-" + tag + "21-a-crate-of-the-crop", _player.position);
            foreach ((Key way, string name) in new[] { (Key.S, "south"), (Key.D, "east"), (Key.A, "west") })
            {
                yield return StandAt(OnLot(way == Key.D ? 7.4f : 8.5f, way == Key.S ? 6.2f : 8.3f));
                Hold(way);
                yield return Frames(14);
                yield return Shoot("lot-" + tag + "22-crate-" + name, _player.position);
                Hold();
                yield return Frames(4);
            }
            yield return StandOnLot(4.5f, 6.5f, Key.S);
            yield return TapAndSee();
            yield return Frames(40);
            Assert.AreEqual(1, _lot.LoadsLyingAbout, "the crate stands on the path");
            yield return Shoot("lot-" + tag + "23-crate-set-down", _player.position);

            LotThing house = hens;
            Rect ground = new Rect(house.Piece.At.Col, house.Piece.At.Row, house.Def.Length, house.Def.Depth);
            yield return StandOnLot(ground.center.x, ground.yMax + 0.6f, Key.W);
            Assert.AreEqual(LotAct.Take, _lot.Offers, "eggs");
            yield return TapAndSee();
            Assert.AreEqual(LotGoods.Egg, lot.Carrying);
            yield return StandAt(OnLot(7.4f, 9.2f));
            Hold(Key.D);
            yield return Frames(14);
            yield return Shoot("lot-" + tag + "24-eggs", _player.position);
            Hold();
            yield return Frames(4);

            if (pad) { OnlyThePadWasTouched(); yield break; }

            // The same ground by day, in the rain and at night.
            yield return StandOnLot(5.5f, 7.5f, Key.S);
            yield return Shoot("lot-30-day", _player.position);
            var view = (IVisibilitySource)GameServices.Environment;
            var wind = (IWaveWindSource)GameServices.Environment;
            double from = GameServices.Clock.TotalSeconds, wet = -1;
            float worst = 1f;
            for (int h = 1; h < 24 * 60; h++)
            {
                double at = from + h * day / 24.0;
                double hour = at % day / day * 24.0;
                float seen = view.VisibilityAt(at);
                if (hour < 9 || hour > 16 || wind.WaveWindAt(at).SeaState01 < 0.6f || seen >= worst) continue;
                worst = seen; wet = at;
            }
            Say($"the wettest noon: view {worst:0.00}");
            if (wet > 0)
            {
                GameServices.Clock.SeekTo(wet);
                yield return Frames(240);
                yield return Shoot("lot-31-rain", _player.position);
            }
            GameServices.Clock.SeekTo((System.Math.Floor(GameServices.Clock.TotalSeconds / day) + 21.5 / 24.0) * day);
            yield return Frames(240);
            yield return Shoot("lot-32-night", _player.position);
        }

        // ---- how long it takes ----

        private sealed class FrameWatch : MonoBehaviour
        {
            public double Longest;
            private double _last;
            private void OnEnable() => _last = Time.realtimeSinceStartupAsDouble;
            private void Update()
            {
                double now = Time.realtimeSinceStartupAsDouble;
                Longest = System.Math.Max(Longest, (now - _last) * 1000.0);
                _last = now;
            }
        }

        private double _longestHome;

        private IEnumerator HomeAgain(string what, bool switchOn = false)
        {
            yield return TravelTo(NineMileCreekId, NineMileCreek);
            if (switchOn) _lotConfig.CamperLotInGame = true;
            var watch = new GameObject("FrameWatch").AddComponent<FrameWatch>();
            Object.DontDestroyOnLoad(watch.gameObject);
            yield return TravelTo(StPetersId, StPeters);
            _longestHome = watch.Longest;
            Object.Destroy(watch.gameObject);
            Say($"{what}: longest frame {_longestHome:0} ms");
        }

        /// <summary>Coming home to St Peters without the lot and with it, and the lot opened where he stands.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Lot_OpensWithoutAHitch()
        {
            yield return Begin(onTheSlip: false);
            double plain = 0, first = 0, later = 0;
            yield return HomeAgain("home, switched off, not counted");
            for (int i = 0; i < 3; i++) { yield return HomeAgain("home, switched off"); plain = System.Math.Max(plain, _longestHome); }

            double Took(System.Action what)
            {
                double from = Time.realtimeSinceStartupAsDouble;
                what();
                return (Time.realtimeSinceStartupAsDouble - from) * 1000.0;
            }
            object nobody = new object();
            double all = Took(() => Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder));
            double gone = Took(() => GroundClearings.Set(nobody, new Rect(79.7f, 36.54f, 12f, 6.42f))), back = Took(() => GroundClearings.Clear(nobody));
            Say($"reading the lot's file {all:0} ms, the meadow off its ground {gone:0.0} ms, and back {back:0.0} ms");

            yield return OpenTheLot();
            double live = _opened;
            _lotConfig.CamperLotInGame = false;
            yield return Frames(5);
            Assert.IsNull(Object.FindFirstObjectByType<LotInGame>().At(LotPlaceId));
            yield return HomeAgain("home, the lot laid out on the way", switchOn: true); first = _longestHome;
            for (int i = 0; i < 2; i++) { yield return HomeAgain("home, the lot there already"); later = System.Math.Max(later, _longestHome); }
            Assert.IsNotNull(Object.FindFirstObjectByType<LotInGame>().At(LotPlaceId));
            Say($"longest frames: plain {plain:0}, laid out {first:0}, later {later:0}, opened where he stands {live:0} ms");
            // The same machine's own plain load is the measure; a quarter over it is the noise between two of them.
            Assert.Less(live, plain, "opened where he stands");
            Assert.Less(first, plain * 1.25 + 30, "laid out on the way");
            Assert.Less(later, plain * 1.25 + 30, "coming home later");
        }

        // ---- from every side ----

        private string _hisTop;

        // Whether a camera saw it is only known where pictures are drawn. The mask tells the leaves where he is; it is no picture of him.
        private int OrderOfHim()
        {
            int order = int.MinValue;
            _hisTop = null;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r.forceRenderingOff || r.name == HiddenHarbours.Art.SilhouetteMaskSource.MaskChildName || (_rt != null && !r.isVisible) || r.sortingOrder > SortingBands.DecorCeiling || r.bounds.SqrDistance(_player.position) > 1f) continue;
                var group = r.GetComponentInParent<UnityEngine.Rendering.SortingGroup>();
                int its = group != null && group.enabled ? group.sortingOrder : r.sortingOrder;
                if (its <= SortingBands.DecorCeiling && its > order) { order = its; _hisTop = r.name; }
            }
            return order;
        }

        /// <summary>He walks up to every piece from all four sides: his feet stop off its ground, and he is drawn before or behind it.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Lot_FromAllFourSides()
        {
            yield return Begin(onTheSlip: false);
            yield return OpenTheLot();
            Lot lot = _lot.Lot;
            LotPieceDef[] wild = lot.Def.Start.Select(s => s.Piece).Where(d => d.Strokes > 0).Distinct().ToArray();
            BareTheGround(lot);
            var wrong = new System.Collections.Generic.List<string>();
            foreach (LotPieceDef def in lot.Def.ToSetDown.Concat(wild))
                foreach (Facing facing in def.Strokes > 0 ? new[] { Facing.Right } : new[] { Facing.Right, Facing.Down })
                {
                    yield return StandAt(OnLot(4.5f, 8.5f));   // off the ground it is to stand on
                    int boards = def.CostBoards, coins = def.CostCoins;
                    def.CostBoards = def.CostCoins = 0;
                    LotAct no = lot.SetDown(def, At(def, facing), facing, out LotThing thing);
                    def.CostBoards = boards; def.CostCoins = coins;
                    Assert.AreEqual(LotAct.None, no, def.Id);
                    yield return Frames(20);
                    Rect ground = LotHere.Ground(thing.Piece);
                    foreach ((Key way, Vector2 from, string side) in new[]
                    {
                        (Key.W, new Vector2(ground.center.x, ground.yMax + 1.3f), "south"), (Key.S, new Vector2(ground.center.x, ground.yMin - 1.3f), "north"),
                        (Key.D, new Vector2(ground.xMin - 1.2f, ground.center.y), "west"), (Key.A, new Vector2(ground.xMax + 1.2f, ground.center.y), "east"),
                    })
                    {
                        yield return StandAt(OnLot(from.x, from.y));
                        Hold(way);
                        yield return Frames(30);
                        _lot.Frame.ToFloor(_player.position.x, _player.position.y, out float across, out float down);
                        int he = OrderOfHim(), it = _lot.PictureOf(thing.Id).sortingOrder;
                        string name = $"{def.Id.Replace("lotpiece.", "")}-{(facing == Facing.Right ? "across" : "down")}-{side}";
                        yield return Shoot("side-" + name, _player.position);
                        Hold();
                        yield return Frames(3);
                        var feet = new Vector2(across, down);
                        float off = Vector2.Distance(feet, new Vector2(Mathf.Clamp(across, ground.xMin, ground.xMax), Mathf.Clamp(down, ground.yMin, ground.yMax)));
                        Say($"{name}: feet ({across:0.00}, {down:0.00}), {off:0.00} squares off it, he {he} ({_hisTop}), it {it}");
                        if (!thing.Piece.WalkedOver && off < 0.2f) wrong.Add(name + $": he stands in it ({off:0.00})");
                        if (he == it) wrong.Add(name + ": level with it");
                        if (side == "south" && he <= it) wrong.Add(name + ": he is before it and drawn behind");
                        if (side == "north" && !thing.Piece.WalkedOver && he >= it) wrong.Add(name + ": he is behind it and drawn before");
                    }
                    lot.Floor.TakeAway(thing.Piece);
                    yield return Frames(3);
                }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // In the middle of the open ground, a little way from everything else.
        private static FloorCell At(LotPieceDef def, Facing facing) => facing == Facing.Right ? new FloorCell(7, 6) : new FloorCell(8, 5);

        /// <summary>Two things with one square between them: he can go through.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator Lot_ThroughAGapOfOneSquare()
        {
            yield return Begin(onTheSlip: false);
            yield return OpenTheLot();
            Lot lot = _lot.Lot;
            BareTheGround(lot);
            LotPieceDef def = lot.Def.ToSetDown.First(d => d.Id == "lotpiece.drying_rack");
            int boards = def.CostBoards;
            def.CostBoards = 0;
            LotAct a = lot.SetDown(def, new FloorCell(6, 5), Facing.Right, out _), b = lot.SetDown(def, new FloorCell(6, 7), Facing.Right, out _);
            def.CostBoards = boards;
            Assert.AreEqual(LotAct.None, a);
            Assert.AreEqual(LotAct.None, b);
            yield return Frames(10);
            yield return StandAt(OnLot(5.4f, 6.5f));
            Hold(Key.D);
            yield return Frames(45);
            yield return Shoot("lot-40-between-two", _player.position);
            yield return Frames(75);
            Hold();
            _lot.Frame.ToFloor(_player.position.x, _player.position.y, out float across, out _);
            Assert.Greater(across, 9f, "through and out at the other end");
        }
    }
}
