using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Nothing he carries is ever lost.</b> A seeded random walk: land a fish, press E beside whatever is
    /// near, set things down, go aboard, cross to another region and back, use the freezers, the rack and the
    /// locker, save, and load. After every step the whole world is counted. Each fish carries its own mark (its
    /// spoil stamp), so a lost one, a doubled one and one that changed are all seen; each tool and container must
    /// be in exactly one place, and in the same place after a load as before it.
    /// </summary>
    public class NothingCarriedIsEverLostPlayTests
    {
        const string ClamId = "fish.soft_shell_clam";
        const string CodId = "fish.atlantic_cod";
        const string Here = "region.walk_here";
        const string There = "region.walk_there";
        const string DeckKey = "boat.walk_dory";
        const string RodId = "tool.walk.rod";
        const string ShovelId = "tool.walk.shovel";
        const string BucketId = "container.walk.bucket";
        const string HodId = "container.walk.hod";
        const string ToteId = "container.walk.tote";
        const string RackId = "storage.walk.rack";
        const string LockerId = "storage.walk.locker";
        const float Mark = 1f / 4096f;

        static readonly Vector2 GinnyAt = new Vector2(0f, 20f), CamperAt = new Vector2(8f, 20f);
        static readonly Vector2 RackAt = new Vector2(16f, 20f), LockerAt = new Vector2(24f, 20f);
        static readonly Vector2 BoatAt = new Vector2(40f, 0f);

        readonly List<Object> _assets = new();
        readonly List<GameObject> _world = new();
        readonly Dictionary<string, Vector2> _spots = new();
        ISaveService _oldSave;
        ICatchItemFactory _oldFactory;
        string _oldRegion;
        Sheet _save;
        ToolDef _rodDef, _shovelDef;
        StowageDef _rackDef, _lockerDef;
        FreezerDef _ginnyDef, _camperDef;
        BoatDeckDef _deckDef;

        CarryHands _hands;
        ClamBucket _belt;
        GinnyFreezer _ginny;
        CamperFreezer _camper;
        StowageRack _rack, _locker;
        DeckSetDownHost _deck;
        GameObject _hereRoot, _thereRoot;
        int _nextMark;
        int _bucketRoom = 6;
        bool _handsTakeTime;
        PlayerHandActs _reach;
        bool _bucketLoaded = true;
        readonly SortedDictionary<int, string> _ledger = new();
        readonly List<string> _story = new();

        sealed class Sheet : ISaveService
        {
            public SaveData Current { get; set; } = SaveMigration.NewGame();
            public string Json;
            public void Save()
            {
                EventBus.Publish(new SaveSnapshotting());
                Json = SaveSerialization.ToJson(Current);
            }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
        }

        sealed class Sea : ICatchItemFactory
        {
            public bool TryCreate(string id, out CatchItem item)
            {
                item = id == ClamId ? Clam(default) : id == CodId ? Cod(12f, default) : default;
                return id == ClamId || id == CodId;
            }
        }

        static CatchItem Clam(FreshnessState f) =>
            new CatchItem(ClamId, "Soft-shell clam", FishCategory.InshoreGroundfish, 0.05f, 1, 0.3f, 1f, f);

        static CatchItem Cod(float kg, FreshnessState f) =>
            new CatchItem(CodId, "Atlantic cod", FishCategory.InshoreGroundfish, kg, 1, 0.3f, 1f, f);

        static int MarkOf(in CatchItem c) => Mathf.RoundToInt(c.Freshness.SpoilAccrued / Mark);

        [SetUp]
        public void SetUp()
        {
            _oldSave = GameServices.Save;
            _oldFactory = GameServices.CatchFactory;
            _oldRegion = GameServices.CurrentRegionId;
            Interactables.Clear();
            InteractChooser.Reset();
            InteractionGate.Reset();
            InteractActionClaim.Reset();
            SavedCarriables.Reset();
            ShellFlow.Reset();
            GameServices.CatchFactory = new Sea();

            _rodDef = Asset<ToolDef>(); _rodDef.Id = ToolDef.RodId; _rodDef.DisplayName = "rod"; _rodDef.Stowage = StowageClass.Rod;
            _shovelDef = Asset<ToolDef>(); _shovelDef.Id = ToolDef.ShovelId; _shovelDef.DisplayName = "shovel"; _shovelDef.Stowage = StowageClass.General;
            _rackDef = Asset<StowageDef>(); _rackDef.Id = "stowage.walk_rack"; _rackDef.DisplayName = "rod rack";
            _rackDef.Accepts = StowageAccepts.Rods; _rackDef.Capacity = 1;
            _lockerDef = Asset<StowageDef>(); _lockerDef.Id = "stowage.walk_locker"; _lockerDef.DisplayName = "locker";
            _lockerDef.Accepts = StowageAccepts.General; _lockerDef.Capacity = 1;
            _camperDef = Asset<FreezerDef>(); _camperDef.Id = "freezer.walk"; _camperDef.DisplayName = "camper's freezer"; _camperDef.CapacityUnits = 5;
            _deckDef = Asset<BoatDeckDef>();
            _deckDef.Areas = new[]
            {
                DeckArea.From("sole", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1f, -2f, 0.5f), new Vector3(1f, -2f, 0.5f), new Vector3(1f, 2f, 0.5f), new Vector3(-1f, 2f, 0.5f),
                }),
            };
            _save = new Sheet();
            _nextMark = 0;
            _bucketRoom = 6;
            _bucketLoaded = true;
            _handsTakeTime = false;
            _ledger.Clear();
            _story.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            ThrowAway();
            HandActs.Reset();
            Time.captureDeltaTime = 0f;
            foreach (Object a in _assets) if (a != null) Object.DestroyImmediate(a);
            _assets.Clear();
            GameServices.Save = _oldSave;
            GameServices.CatchFactory = _oldFactory;
            GameServices.CurrentRegionId = _oldRegion;
            SavedCarriables.Reset();
            Interactables.Clear();
            InteractChooser.Reset();
            InteractionGate.Reset();
            InteractActionClaim.Reset();
            ShellFlow.Reset();
        }

        T Asset<T>() where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            _assets.Add(a);
            return a;
        }

        // ---- the world -------------------------------------------------------------------------------

        GameObject Make(string name, Transform under, Vector2 at)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            if (under != null) go.transform.SetParent(under, false);
            else _world.Add(go);
            go.transform.position = at;
            return go;
        }

        void Build(string region)
        {
            GameServices.Save = _save;
            GameServices.CurrentRegionId = region;
            _hereRoot = new GameObject("Here"); _world.Add(_hereRoot);
            _thereRoot = new GameObject("There"); _world.Add(_thereRoot);

            GameObject player = Make("Player", null, Vector2.zero);
            player.AddComponent<SpriteRenderer>();
            _hands = player.AddComponent<CarryHands>();
            _belt = player.AddComponent<ClamBucket>();
            _belt.Configure(4, false);
            player.SetActive(true);
            if (!_handsTakeTime) HandActs.Reset();   // every press acts at once
            _reach = _handsTakeTime ? player.GetComponent<PlayerHandActs>() : null;

            Tool(RodId, _rodDef, _hereRoot.transform, new Vector2(2f, 0f));
            Tool(ShovelId, _shovelDef, _hereRoot.transform, new Vector2(6f, 0f));
            if (_bucketLoaded) StandTheBucket();
            Bucket(HodId, 3, 1, _thereRoot.transform, new Vector2(14f, 0f));
            Bucket(ToteId, 9, 2, _hereRoot.transform, new Vector2(18f, 0f));

            GameObject ginny = Make("Ginny's freezer", _hereRoot.transform, GinnyAt);
            _ginny = ginny.AddComponent<GinnyFreezer>();
            ginny.SetActive(true);
            GameObject camper = Make("Camper freezer", _hereRoot.transform, CamperAt);
            _camper = camper.AddComponent<CamperFreezer>();
            _camper.Configure(_camperDef);
            camper.SetActive(true);
            _rack = Rack("Rack", _rackDef, RackId, RackAt);
            _locker = Rack("Locker", _lockerDef, LockerId, LockerAt);

            GameObject boat = Make("Boat", null, BoatAt);
            _deck = boat.AddComponent<DeckSetDownHost>();
            _deck.Configure(null, _deckDef);
            _deck.ConfigureDeckKey(DeckKey);
            boat.SetActive(true);

            _hereRoot.SetActive(region == Here);
            _thereRoot.SetActive(region == There);
        }

        void Tool(string id, ToolDef def, Transform root, Vector2 at)
        {
            GameObject go = Make(id, root, at);
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), id);
            go.SetActive(true);
        }

        void StandTheBucket() => Bucket(BucketId, _bucketRoom, 1, _hereRoot.transform, new Vector2(10f, 0f));

        void Bucket(string id, int capacity, int hands, Transform root, Vector2 at)
        {
            GameObject go = Make(id, root, at);
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(capacity, go.AddComponent<SpriteRenderer>(), id, null, hands);
            go.SetActive(true);
        }

        StowageRack Rack(string name, StowageDef def, string id, Vector2 at)
        {
            GameObject go = Make(name, _hereRoot.transform, at);
            var rack = go.AddComponent<StowageRack>();
            rack.Configure(def, null, id);
            go.SetActive(true);
            return rack;
        }

        void ThrowAway()
        {
            foreach (GameObject go in _world) if (go != null) Object.DestroyImmediate(go);
            // A thing set down ashore with no parent left lives at the scene root.
            foreach (string id in Things)
                if (SavedCarriables.TryGet(id, out ISavedCarriable t) && t.Transform != null)
                    Object.DestroyImmediate(t.Transform.gameObject);
            foreach (CarriableCatch fish in Object.FindObjectsByType<CarriableCatch>(FindObjectsInactive.Include))
                Object.DestroyImmediate(fish.gameObject);
            _world.Clear();
            Interactables.Clear();
        }

        bool IsPicture(CarriableCatch fish) => fish.HasItem && !fish.enabled && fish.transform.parent == _hands.transform
                                               && _hands.Slots.SideOf(fish) == CarryHandSide.None && !Interactables.Active.Contains(fish);

        IEnumerable<CarriableCatch> LooseFish()
        {
            // The one shown in his hand on its way from the freezer is a picture: switched off, child of him, never two.
            CarriableCatch[] every = Object.FindObjectsByType<CarriableCatch>(FindObjectsInactive.Exclude);
            Assert.LessOrEqual(every.Count(f => IsPicture(f)), 1, "one fish shown going across: " +
                string.Join("; ", every.Where(f => IsPicture(f)).Select(f => $"{f.name} {f.Item.WeightKg}kg {f.transform.localPosition}")) + "\n" + Story());
            foreach (CarriableCatch fish in every)
                if (!IsPicture(fish) && fish.HasItem && _hands.Slots.SideOf(fish) == CarryHandSide.None) yield return fish;
        }

        static readonly string[] Things = { RodId, ShovelId, BucketId, HodId, ToteId };

        // ---- the count -------------------------------------------------------------------------------

        void CountFish(string after)
        {
            var seen = new SortedDictionary<int, string>();
            void Add(in CatchItem c, string where)
            {
                int mark = MarkOf(c);
                if (seen.ContainsKey(mark)) Assert.Fail($"{after}: fish {mark} is both {seen[mark]} and {where}\n{Story()}");
                seen[mark] = where;
                if (_ledger.TryGetValue(mark, out string species))
                    Assert.AreEqual(species, c.SpeciesId, $"{after}: fish {mark} changed\n{Story()}");
            }
            void Hold(IHold h, string where) { foreach (CatchItem c in h.Items) Add(c, where); }

            if (_hands.TryPeekHand(out CatchItem held)) Add(held, "in his hand");
            Hold(_belt, "on his belt");
            Hold(_ginny, "in Ginny's freezer");
            Hold(_camper, "in the camper freezer");
            foreach (string id in new[] { BucketId, HodId, ToteId }) Hold((IHold)Thing(id, after), "in " + id);
            var lying = new HashSet<string>();
            foreach (CarriableCatch fish in LooseFish())
            {
                Add(fish.Item, "on the ground");
                lying.Add(fish.Id);
                Assert.IsNotNull(GroundItemRows.Find(_save.Current, fish.Id), $"{after}: a fish on the ground with no row\n{Story()}");
            }
            // One left in the region he is not in waits in the save until he goes back.
            var waiting = new List<CatchItem>();
            foreach (GroundItemDto row in _save.Current.GroundItems)
            {
                if (!row.InstanceId.StartsWith("catch.loose.") || lying.Contains(row.InstanceId)) continue;
                Assert.AreNotEqual(GameServices.CurrentRegionId, row.RegionId, $"{after}: {row.InstanceId} should lie here\n{Story()}");
                HoldCatchCodec.Restore(StoredContainers.CatchIn(_save.Current, row.InstanceId), GameServices.CatchFactory, waiting);
                foreach (CatchItem c in waiting) Add(c, "waiting on the ground elsewhere");
            }

            var lost = _ledger.Keys.Except(seen.Keys).ToList();
            var extra = seen.Keys.Except(_ledger.Keys).ToList();
            Assert.IsTrue(lost.Count == 0 && extra.Count == 0,
                $"{after}: lost fish [{string.Join(",", lost)}], extra fish [{string.Join(",", extra)}]\n{Story()}");
        }

        ISavedCarriable Thing(string id, string after)
        {
            Assert.IsTrue(SavedCarriables.TryGet(id, out ISavedCarriable t) && t.Transform != null, $"{after}: {id} is gone\n{Story()}");
            return t;
        }

        /// <summary>Where one thing is, in words: exactly one of a hand, a rack, a deck or the ground.</summary>
        string WhereIs(string id, string after)
        {
            ISavedCarriable t = Thing(id, after);
            var places = new List<string>();
            if (_hands.Slots.SideOf(t) != CarryHandSide.None) places.Add("hand");
            if (ReferenceEquals(_hands.Slung, t)) places.Add("slung");
            if (t is CarriableTool tool)
            {
                if (_rack.Holds(tool)) places.Add("rack");
                if (_locker.Holds(tool)) places.Add("locker");
            }
            if (t is IDeckSetDownItem item && _deck.Holds(item)) places.Add("deck");
            // A rack in the region he is not in reads its row when he goes there; until then the save has it.
            if (places.Count == 0 && !_hereRoot.activeSelf && StoredContainers.ContainerOf(_save.Current, id) is string kept)
                places.Add(kept == RackId ? "rack" : "locker");
            if (places.Count == 0)
            {
                Vector2 at = t.Transform.position;
                // Left in the region he is not in: after a load it waits out of sight, and its row has the spot.
                GroundItemDto row = GroundItemRows.Find(_save.Current, id);
                if (row != null && row.RegionId != GameServices.CurrentRegionId) at = new Vector2(row.X, row.Y);
                places.Add($"ground {at.x:0.0},{at.y:0.0}");
            }
            Assert.AreEqual(1, places.Count, $"{after}: {id} is in two places: {string.Join(" and ", places)}\n{Story()}");
            return places[0];
        }

        string Story() => string.Join("\n", _story.Skip(Mathf.Max(0, _story.Count - 14)));

        // ---- the steps -------------------------------------------------------------------------------

        void Land(System.Random dice)
        {
            int mark = ++_nextMark;
            var fresh = new FreshnessState(mark * Mark, 0d, StorageMode.Ambient);
            CatchItem fish = dice.Next(2) == 0 ? Clam(fresh) : Cod(1f + (float)dice.NextDouble() * 9f, fresh);
            if (_hands.TryPutInHand(fish) || _belt.TryAdd(fish)) _ledger[mark] = fish.SpeciesId;
            _story.Add($"land {mark} {fish.SpeciesId} {fish.WeightKg:0.0} kg, kept {_ledger.ContainsKey(mark)}");
        }

        void StandAt(Vector2 at) => _hands.transform.position = at;

        void Press(string near)
        {
            var actor = new InteractActor(_hands.transform.position, Vector2.up, InteractContext.OnFoot);
            string what = InteractResolver.TryResolveNow(actor, 360f, out IInteractable best) ? best.Id + " " + best.VerbLabel : "nothing";
            bool was = _reach != null && _reach.IsReaching;
            string before = _reach != null ? Held() : null;
            bool did = InteractVerb.TryPerform(actor, 360f);
            string how = _reach == null ? "" : was ? " (kept for after)" : _reach.IsReaching ? " (bends)" : did ? " (at once)" : InteractionGate.IsBlocked ? " (blocked)" : " (refused)";
            _story.Add($"E near {near}: {what}{how}, hands {before}");
            if (_reach != null && !was && !_reach.IsReaching)
                Assert.AreEqual(before, Held(), $"it changed hands and he never moved\n{Story()}");
        }

        string Held() => $"{_hands.Slots.Left?.DefId ?? "-"}/{_hands.Slots.Right?.DefId ?? "-"}";

        IEnumerator Step(System.Random dice)
        {
            switch (dice.Next(14))
            {
                case 0: case 1: Land(dice); break;
                case 2: case 3: case 4:
                {
                    string id = Things[dice.Next(Things.Length)];
                    ISavedCarriable t = Thing(id, "walking");
                    if (t.Transform.gameObject.activeInHierarchy) StandAt(t.Transform.position);
                    Press(id);
                    break;
                }
                case 5: StandAt(RackAt); Press("the rack"); break;
                case 6: StandAt(LockerAt); Press("the locker"); break;
                case 7: StandAt(CamperAt); Press("the camper freezer"); break;
                case 8: StandAt(GinnyAt); Press("Ginny's freezer"); break;
                case 9:
                {
                    ICarriable held = dice.Next(2) == 0 ? _hands.Slots.Right : _hands.Slots.Left;
                    if (held == null) break;
                    if (dice.Next(2) == 0)
                        _story.Add($"deck {held.DefId}: {_hands.TryPlaceOnDeck(held, _deck, new Vector3(0f, -1f + dice.Next(3), 0.5f), 0f)}");
                    else
                    {
                        StandAt(new Vector2(dice.Next(20), -6f));
                        _story.Add($"ground {held.DefId}: {_hands.TryPlace(held)}");
                    }
                    break;
                }
                case 10:
                {
                    bool here = !_hereRoot.activeSelf;
                    _hereRoot.SetActive(here);
                    _thereRoot.SetActive(!here);
                    GameServices.CurrentRegionId = here ? Here : There;
                    _story.Add("cross to " + GameServices.CurrentRegionId);
                    break;
                }
                case 11:
                    if (!_hands.TryPeekHand(out _)) break;
                    StandAt(new Vector2(dice.Next(20), -9f));
                    _story.Add($"set the fish down: {_hands.TryPlaceAhead((ICarriable)_hands.Slots.FirstOf(HandLoad.Catch))}");
                    break;
                case 12:
                {
                    CarriableCatch fish = LooseFish().FirstOrDefault();
                    if (fish == null) break;
                    StandAt(fish.transform.position);
                    Press("a loose fish");
                    break;
                }
                default: yield return SaveAndLoad(); break;
            }
            yield return null;
        }

        IEnumerator SaveAndLoad()
        {
            var before = new Dictionary<string, string>();
            foreach (string id in Things) before[id] = WhereIs(id, "before the save");
            Vector2 stood = _hands.transform.position;
            string region = GameServices.CurrentRegionId;
            _save.Save();
            _story.Add("save and load");
            ThrowAway();
            _save.Current = SaveSerialization.FromJson(_save.Json);
            Build(region);
            StandAt(stood);
            EventBus.Publish(new GameLoaded());
            yield return null;
            yield return null;
            foreach (string id in Things)
            {
                string want = before[id], got = WhereIs(id, "after the load");
                if (want == "slung" && !CarriedItemRows.MayBeOnBack(Thing(id, "after the load").DefId))   // the save has no row for it there: at his feet
                    Assert.AreEqual($"ground {stood.x:0.0},{stood.y:0.0}", got, $"{id} was tucked under his arm\n{Story()}");
                else Assert.AreEqual(want, got, $"{id} is not where he left it after the load\n{Story()}");
            }
        }

        [UnityTest]
        public IEnumerator ARandomWalkThroughEveryContainer_LosesNothingAndDoublesNothing(
            [Values(11, 12, 13, 14, 15, 16)] int seed)
        {
            var dice = new System.Random(seed);
            Build(Here);
            EventBus.Publish(new GameLoaded());
            yield return null;
            int landed = 0, loads = 0;
            for (int i = 0; i < 400; i++)
            {
                yield return Step(dice);
                string after = $"seed {seed}, step {i} ({(_story.Count > 0 ? _story[_story.Count - 1] : "")})";
                CountFish(after);
                foreach (string id in Things) WhereIs(id, after);
                loads = _story.Count(s => s == "save and load");
                landed = _ledger.Count;
            }
            Assert.Greater(landed, 8, "the walk really landed fish");
            Assert.Greater(loads, 8, "the walk really saved and loaded");
        }

        /// <summary>The same walk with his hands taking their time: every press bends him down, and the walk goes on
        /// in the middle of it, by landing, crossing, putting down, saving and loading, or walking off.</summary>
        [UnityTest]
        public IEnumerator TheSameWalk_BrokenOffInTheMiddleOfEveryReach_LosesNothingAndDoublesNothing(
            [Values(21, 22, 23, 24)] int seed)
        {
            var dice = new System.Random(seed);
            _handsTakeTime = true;
            Time.captureDeltaTime = 0.05f;
            Build(Here);
            EventBus.Publish(new GameLoaded());
            yield return null;
            int begun = 0, brokenOff = 0, finished = 0, lists = 0;
            for (int i = 0; i < 400; i++)
            {
                bool was = _reach.IsReaching;
                yield return Step(dice);
                if (InteractChooser.IsOpen)   // a press kept for after found several things: he picks one, or none
                {
                    bool picks = dice.Next(3) > 0;
                    _story.Add(picks ? "picks the first in the list" : "puts the list down");
                    if (!picks || !InteractChooser.Confirm()) InteractChooser.Cancel();
                    lists++;
                }
                if (was && !_reach.IsReaching) brokenOff++;
                string after = $"seed {seed}, step {i} ({(_story.Count > 0 ? _story[_story.Count - 1] : "")})";
                int frames = _reach.IsReaching ? dice.Next(16) : 0;   // the whole of it is about eleven
                if (_reach.IsReaching) begun++;
                for (int f = 0; f <= frames; f++)
                {
                    CountFish(after + ", frame " + f);
                    foreach (string id in Things) WhereIs(id, after + ", frame " + f);
                    if (f < frames) yield return null;
                }
                if (frames > 0 && !_reach.IsReaching) finished++;
            }
            Debug.Log($"[hands] seed {seed}: {begun} reaches, {finished} seen through, {brokenOff} broken off, {lists} lists answered, {_ledger.Count} fish\n{string.Join("\n", _story)}");
            Assert.Greater(finished, 20, "some were seen through");
            Assert.Greater(begun - finished, 10, "some were broken into");
            Assert.Greater(_ledger.Count, 8, "the walk really landed fish");
        }

        // ---- the cases the walk rarely meets ---------------------------------------------------------

        T Get<T>(string id) where T : class, ISavedCarriable
        {
            Assert.IsTrue(SavedCarriables.TryGet(id, out ISavedCarriable t), id);
            return (T)t;
        }

        CatchItem Marked(string species, float kg)
        {
            int mark = ++_nextMark;
            _ledger[mark] = species;
            var fresh = new FreshnessState(mark * Mark, 0d, StorageMode.Ambient);
            return species == ClamId ? Clam(fresh) : Cod(kg, fresh);
        }

        IEnumerator Load(string region)
        {
            _save.Save();
            ThrowAway();
            _save.Current = SaveSerialization.FromJson(_save.Json);
            Build(region);
            EventBus.Publish(new GameLoaded());
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ASmallFishBesideTheRod_IsStillInHisHandAfterALoad_ThoughItsKindRunsBig()
        {
            Build(Here);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(Get<CarriableTool>(RodId)));
            Assert.IsTrue(_hands.TryPutInHand(Marked(CodId, 1f)), "a small cod goes in the free hand");
            Assert.IsTrue(HandSlots.NeedsBothHands(CatchSize.LengthMeters(Cod(12f, default)),
                                                   GameServices.MaxOneHandFishLengthMeters), "its kind's usual size does not");
            yield return Load(Here);
            CountFish("after the load");
            Assert.AreEqual("hand", WhereIs(RodId, "after the load"));
            Assert.IsTrue(_hands.TryPeekHand(out _), "the fish is in his other hand");
        }

        [UnityTest]
        public IEnumerator ABucketWhoseRegionLoadsLate_KeepsItsCatch_ThoughHeHasFilledThatHand([Values] bool savedAgainMeanwhile)
        {
            Build(Here);
            var bucket = Get<CarriableBucket>(BucketId);
            for (int i = 0; i < 3; i++) Assert.IsTrue(bucket.TryAdd(Marked(ClamId, 0f)));
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(bucket));
            _hereRoot.SetActive(false);
            _bucketLoaded = false;
            yield return Load(There);
            Assert.AreEqual(1, _hands.WaitingRestores, "its region is not loaded yet");
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(Get<CarriableBucket>(HodId)));
            yield return null;
            if (savedAgainMeanwhile) yield return Load(There);
            StandTheBucket();
            _hereRoot.SetActive(true);
            yield return null;
            yield return null;
            CountFish("once its region is there");
            Assert.AreEqual("ground 10.0,0.0", WhereIs(BucketId, "once its region is there"));
        }

        [UnityTest]
        public IEnumerator ABucketMadeSmallerSinceTheSave_StillGivesBackEverythingInIt()
        {
            Build(Here);
            for (int i = 0; i < 6; i++) Assert.IsTrue(Get<CarriableBucket>(BucketId).TryAdd(Marked(ClamId, 0f)));
            _bucketRoom = 4;
            yield return Load(Here);
            CountFish("after the load");
            Assert.IsFalse(Get<CarriableBucket>(BucketId).TryAdd(Clam(default)), "and it takes no more");
        }

        // ---- a tool on his back, saved ---------------------------------------------------------------

        sealed class Shore : ITidalTerrain, IEnvironmentService
        {
            public float ElevationAt(Vector2 p) => p.y < -20f ? -5f : 5f;   // the water is south of y = -20
            public int WorldSeed => 0;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        enum Stands { Ashore, Aboard, InTheWater, WhereItsOwnRegionIsNotLoaded }

        [UnityTest]
        public IEnumerator ATool_OnHisBack_IsThereAfterALoad_AndOnlyOnce(
            [Values(0, 1, 2, 3)] int how,
            [Values(0, 1)] int tool, [Values] bool hasItsOwnRow)
        {
            var where = (Stands)how;
            string id = tool == 0 ? RodId : ShovelId;
            // A kind the save has no row on his back for is written lying where he can find it.
            if (!hasItsOwnRow) (tool == 0 ? _rodDef : _shovelDef).Id = "gear.walk";
            _rodDef.StowOnBack = _shovelDef.StowOnBack = true;
            _handsTakeTime = true;   // the deck asks the bodies that act
            ITidalTerrain oldTerrain = GameServices.TidalTerrain;
            IEnvironmentService oldSea = GameServices.Environment;
            var shore = new Shore();
            GameServices.TidalTerrain = shore;
            GameServices.Environment = shore;
            try
            {
                Build(Here);
                EventBus.Publish(new GameLoaded());
                yield return null;
                Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(Get<CarriableTool>(id)));
                Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(Get<CarriableBucket>(ToteId)));
                Assert.AreEqual("slung", WhereIs(id, "with the tote in his arms"));
                string region = Here;
                if (where == Stands.WhereItsOwnRegionIsNotLoaded)
                {
                    region = There;
                    _hereRoot.SetActive(false);
                    _thereRoot.SetActive(true);
                    GameServices.CurrentRegionId = There;
                }
                StandAt(new Vector2(7f, -8f));
                yield return null;
                if (where == Stands.Aboard)
                {
                    _hands.transform.SetParent(_deck.transform, true);
                    _hands.transform.localPosition = Vector3.zero;
                }
                else if (where != Stands.Ashore) StandAt(new Vector2(9f, -30f));   // in the water
                yield return null;

                _save.Save();
                int rows = _save.Current.GroundItems.Count(r => r.InstanceId == id) + _save.Current.DeckItems.Count(r => r.InstanceId == id)
                           + _save.Current.HeldItems.Count(r => r.InstanceId == id);
                Assert.AreEqual(1, rows, "written once");
                Assert.AreEqual("slung", WhereIs(id, "saving moves nothing"));
                string saved = _save.Json;
                _hands.transform.SetParent(null, true);
                ThrowAway();
                _save.Current = SaveSerialization.FromJson(_save.Json);
                Build(region);
                EventBus.Publish(new GameLoaded());
                yield return null;
                yield return null;
                if (where == Stands.WhereItsOwnRegionIsNotLoaded)
                {
                    // He goes to its own region, where it must not also be, and back.
                    _hereRoot.SetActive(true); _thereRoot.SetActive(false); GameServices.CurrentRegionId = Here;
                    yield return null;
                    yield return null;
                    // Where he was written with it, or on his back; its first spot is empty.
                    if (Thing(id, "at home").Transform.gameObject.activeInHierarchy)
                        Assert.AreEqual("ground 7.0,-8.0", WhereIs(id, "at home"), "not at its first spot too");
                    _hereRoot.SetActive(false); _thereRoot.SetActive(true); GameServices.CurrentRegionId = There;
                    yield return null;
                    yield return null;
                    if (!hasItsOwnRow) Assert.IsTrue(Thing(id, "back").Transform.gameObject.activeInHierarchy, "he can see it");
                }
                Assert.AreEqual(hasItsOwnRow ? "slung" : where == Stands.Aboard ? "deck" : "ground 7.0,-8.0", WhereIs(id, "after the load"));
                Assert.AreEqual("hand", WhereIs(ToteId, "after the load"));
                if (hasItsOwnRow)
                {
                    _save.Save();
                    Assert.AreEqual(saved, _save.Json, "saved, loaded and saved again it is the same file");
                }
            }
            finally
            {
                GameServices.TidalTerrain = oldTerrain;
                GameServices.Environment = oldSea;
            }
        }

        [UnityTest]
        public IEnumerator TwoTools_SavedOnOneBack_OneIsThereAndTheOtherAtItsOwnSpot()
        {
            Build(Here);
            _save.Save();
            ThrowAway();
            SaveData save = SaveSerialization.FromJson(_save.Json);
            save.HeldItems.Add(new HeldItemDto { KindId = ToolDef.RodId, InstanceId = RodId });
            save.HeldItems.Add(new HeldItemDto { KindId = ToolDef.ShovelId, InstanceId = ShovelId });
            _save.Current = SaveSerialization.FromJson(SaveSerialization.ToJson(save));
            Build(Here);
            EventBus.Publish(new GameLoaded());
            Assert.AreEqual("slung", WhereIs(RodId, "after the load"));
            Assert.AreEqual("ground 6.0,0.0", WhereIs(ShovelId, "after the load"));
            yield break;
        }

        /// <summary>The long walk again, with a rod and a shovel that go on his back whenever his hands are wanted.</summary>
        [UnityTest]
        public IEnumerator TheWalk_WithToolsThatGoOnHisBack_LosesNothingAndDoublesNothing([Values(31, 32, 33)] int seed, [Values] bool handsTakeTime)
        {
            _rodDef.StowOnBack = _shovelDef.StowOnBack = true;
            _handsTakeTime = handsTakeTime;
            Time.captureDeltaTime = 0.05f;
            var dice = new System.Random(seed);
            Build(Here);
            EventBus.Publish(new GameLoaded());
            yield return null;
            int onHisBack = 0;
            for (int i = 0; i < 400; i++)
            {
                yield return Step(dice);
                if (InteractChooser.IsOpen && !InteractChooser.Confirm()) InteractChooser.Cancel();
                if (i % 10 == 0 && _hands.PutLongToolOnBack(atOnce: true)) _story.Add("a tool on his back");
                for (int f = _reach != null && _reach.IsReaching ? dice.Next(16) : 0; f >= 0; f--)
                {
                    string after = $"seed {seed}, step {i} ({(_story.Count > 0 ? _story[_story.Count - 1] : "")}), {f} to go";
                    CountFish(after);
                    foreach (string id in Things) WhereIs(id, after);
                    if (_hands.Slung != null) onHisBack++;
                    if (f > 0) yield return null;
                }
            }
            Assert.Greater(onHisBack, 20, "it really went on his back");
        }
    }
}
