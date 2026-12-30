using System.Collections.Generic;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The owner's ruling: a full fish tray, a tote of clams and a lobster crate are liftable and need BOTH
    /// hands. The three containers are content (one <see cref="DeckContainerDef"/> each, hands, capacity,
    /// weights and pictures as data); the lifting is the pail component and the two-hand slot rule that
    /// already ship. These tests drive the shipped Defs through the real carrier and the real resolver.
    /// </summary>
    public class TwoHandContainerTests
    {
        private const string Root = "Assets/_Project/Data/Boats/Containers/";
        private static readonly string[] Files = { "FishTray", "ClamTote", "LobsterCrate" };
        private static readonly string[] Ids = { "container.fish_tray", "container.clam_tote", "container.lobster_crate" };

        private readonly List<Object> _spawned = new();
        private readonly List<string> _notices = new();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            SavedCarriables.Reset();
            EventBus.Clear<DevNotice>();
            EventBus.Subscribe<DevNotice>(OnNotice);
            _notices.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<DevNotice>();
            Interactables.Clear();
            SavedCarriables.Reset();
            GameServices.Reset();
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        private void OnNotice(DevNotice n) => _notices.Add(n.Text);

        private static DeckContainerDef Load(string file)
        {
            var def = AssetDatabase.LoadAssetAtPath<DeckContainerDef>(Root + file + ".asset");
            Assert.IsNotNull(def, file);
            return def;
        }

        private CarryHands Hands()
        {
            CarryHands hands = ToolInHand.Empty(_spawned);
            hands.transform.position = Vector2.zero;
            return hands;
        }

        private CarriableBucket Place(string file, Vector2 at)
        {
            CarriableBucket c = CarriedContainerBuilder.Place(Load(file), null, at, file + "#two-hand-test");
            Assert.IsNotNull(c, file);
            _spawned.Add(c.gameObject);
            Interactables.Register(c);           // EditMode fires no OnEnable
            return c;
        }

        private CarriableTool Shovel(Vector2 at)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = ToolDef.ShovelId;
            def.DisplayName = "shovel";
            _spawned.Add(def);
            var go = new GameObject("Shovel");
            _spawned.Add(go);
            go.transform.position = at;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), "tool.shovel#two-hand-test");
            tool.RefreshRegistration();
            return tool;
        }

        private static IInteractable Press(CarryHands hands)
        {
            InteractActor actor = InteractActor.For(hands.transform.position, Vector2.up, ControlMode.OnFoot);
            Assert.IsTrue(InteractResolver.TryResolveNow(actor, InteractResolver.DefaultFacingArcDegrees,
                                                         out IInteractable best), "nothing answered the press");
            best.Interact(actor);
            return best;
        }

        private static CatchItem Clam() => Catch("fish.soft_shell_clam");

        private static CatchItem Catch(string speciesId)
            => new CatchItem(speciesId, speciesId, FishCategory.Shellfish, 0.05f, 1, 0.5f, 1f, default);

        /// <summary>A catch this container takes: the first species its Def lists, or a clam for one that takes
        /// anything.</summary>
        private static CatchItem ItemFor(CarriableBucket c)
        {
            string[] ok = c.Container != null ? c.Container.AcceptedSpeciesIds : null;
            return ok != null && ok.Length > 0 ? Catch(ok[0]) : Clam();
        }

        // ---- the data --------------------------------------------------------------------------------

        [Test]
        public void TheThreeContainers_AreTwoHandedLiftableContentWithStableIds()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < Files.Length; i++)
            {
                DeckContainerDef def = Load(Files[i]);
                Assert.AreEqual(Ids[i], def.Id);
                Assert.IsTrue(seen.Add(def.Id));
                Assert.IsTrue(ContentIdentityPolicy.HasExpectedPrefix(typeof(DeckContainerDef).FullName, def.Id), def.Id);
                Assert.AreEqual(2, def.HandsNeeded, def.Id + " needs both hands, empty or full");
                Assert.IsTrue(def.IsLiftable, def.Id);
                Assert.Greater(def.CarryCapacityUnits, 0, def.Id);
                Assert.Greater(def.EmptyWeightKg, 0f, def.Id);
                Assert.Greater(def.FullWeightKg, def.EmptyWeightKg, def.Id);
                Assert.AreEqual(DeckContainerDef.StandingFacings, def.StandingEmptySprites.Length, def.Id);
                foreach (Sprite s in def.StandingEmptySprites)
                {
                    Assert.IsNotNull(s, def.Id);
                    Assert.AreEqual(32f, s.pixelsPerUnit, def.Id);
                    Assert.AreEqual(FilterMode.Point, s.texture.filterMode, def.Id);
                }
                foreach (Sprite[] state in new[] { def.StandingPartSprites, def.StandingFullSprites })
                {
                    if (state == null || state.Length == 0) continue;   // not drawn: falls back to empty
                    Assert.AreEqual(DeckContainerDef.StandingFacings, state.Length, def.Id + " a drawn state has every facing");
                    foreach (Sprite s in state) Assert.IsNotNull(s, def.Id + " no holes in a drawn state");
                }
                Assert.AreEqual(def.GripLeftMeters.x, -def.GripRightMeters.x, 1e-5f, def.Id + " grips mirror across the pivot");
                Assert.Greater(def.GripLeftMeters.x, 0f, def.Id + " the left hand is at +x");
                Assert.AreEqual(def.EmptyWeightKg, def.WeightKgFor(0), 1e-4f);
                Assert.AreEqual(def.FullWeightKg, def.WeightKgFor(def.CarryCapacityUnits), 1e-4f);
            }
        }

        [Test]
        public void FillPicture_IsEmptyOnlyWhenEmpty_FullFromTheDataThreshold()
        {
            Assert.AreEqual(CarriedContainerFill.Empty, CarriedContainerFillMath.FillFor(0, 12, 0.75f));
            Assert.AreEqual(CarriedContainerFill.Part, CarriedContainerFillMath.FillFor(1, 12, 0.75f));
            Assert.AreEqual(CarriedContainerFill.Part, CarriedContainerFillMath.FillFor(8, 12, 0.75f));
            Assert.AreEqual(CarriedContainerFill.Full, CarriedContainerFillMath.FillFor(9, 12, 0.75f));
            Assert.AreEqual(CarriedContainerFill.Full, CarriedContainerFillMath.FillFor(12, 12, 1f), "at capacity is full at any threshold");
        }

        [Test]
        public void Facing_TurnsWithTheCarrier_HalfATurnFromTheFrames()
        {
            Assert.AreEqual(0, DeckContainerDef.FrameForCarrierFacing(4), "facing south he sees frame 0 (carrier on the north side)");
            Assert.AreEqual(4, DeckContainerDef.FrameForCarrierFacing(0));
            Assert.AreEqual(1, DeckContainerDef.FrameForCarrierFacing(5));
            Assert.AreEqual(7, DeckContainerDef.FrameForCarrierFacing(-5));
        }

        [Test]
        public void Picture_FollowsTheHold_AndFallsBackWhereThereIsNoArt()
        {
            CarriableBucket tote = Place("ClamTote", new Vector2(0.3f, 0f));
            var presenter = tote.GetComponent<CarriedContainerPresenter>();
            var sr = tote.GetComponent<SpriteRenderer>();
            DeckContainerDef def = tote.Container;
            Assert.AreSame(def.StandingEmptySprites[0], sr.sprite);

            Assert.IsTrue(tote.TryAdd(Clam()));
            presenter.RefreshNow();
            Assert.AreEqual(CarriedContainerFill.Part, presenter.Fill);
            Assert.AreSame(def.StandingPartSprites[0], sr.sprite);
            while (tote.UsedUnits < tote.CapacityUnits) Assert.IsTrue(tote.TryAdd(Clam()));
            Assert.IsFalse(tote.TryAdd(Clam()), "capacity is the Def's");
            presenter.RefreshNow();
            Assert.AreEqual(CarriedContainerFill.Full, presenter.Fill);
            Assert.AreSame(def.StandingFullSprites[0], sr.sprite);
            Assert.AreEqual(def.FullWeightKg, tote.WeightKg, 1e-4f);

            tote.ShowFacing(4);
            Assert.AreSame(def.StandingFullSprites[0], sr.sprite, "facing south: frame 0");
            tote.ShowFacing(6);
            Assert.AreSame(def.StandingFullSprites[2], sr.sprite);

            DeckContainerDef crate = Load("LobsterCrate");
            Assert.AreSame(crate.StandingEmptySprites[3], crate.StandingSpriteFor(CarriedContainerFill.Full, 3),
                "a state with no pictures shows the empty one rather than nothing");
        }

        // ---- lift, refuse, set down --------------------------------------------------------------------

        [TestCase("FishTray")]
        [TestCase("ClamTote")]
        [TestCase("LobsterCrate")]
        public void AFullContainer_LiftsWithBothHands_AndSetsDownFreeingBoth(string file)
        {
            CarryHands hands = Hands();
            CarriableBucket c = Place(file, new Vector2(0.3f, 0f));
            while (c.UsedUnits < c.CapacityUnits) Assert.IsTrue(c.TryAdd(ItemFor(c)));
            Assert.AreEqual(2, c.HandsNeeded);
            Assert.IsTrue(HandSlots.NeedsBothHands(c));
            StringAssert.Contains(c.Container.DisplayName.ToLowerInvariant(), c.VerbLabel);

            Assert.AreSame(c, Press(hands), "the press lifts it");
            Assert.IsTrue(hands.Slots.SpansBoth, "both hands");
            Assert.AreEqual(2, hands.Slots.UsedHands);
            Assert.AreEqual(c.CapacityUnits, c.UsedUnits, "the catch rides with it");

            CarriableTool shovel = Shovel(new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.HandsFull, hands.TryPickUp(shovel), "nothing joins a two-handed load");

            Assert.AreSame(c, Press(hands), "the press sets it down");
            Assert.IsTrue(hands.Slots.IsEmpty, "both hands free again");
            Vector2 inFront = (Vector2)hands.transform.position + new Vector2(0f, 0.6f);   // he faces north here
            Assert.Less(Vector2.Distance(inFront, c.transform.position), 0.01f, "on the ground in front of him");
            Assert.AreEqual(c.CapacityUnits, c.UsedUnits, "nothing spilled");
        }

        [TestCase("FishTray")]
        [TestCase("ClamTote")]
        [TestCase("LobsterCrate")]
        public void WithAHandBusy_ItIsRefused_AndSaysItNeedsBothHands(string file)
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Shovel(new Vector2(0.1f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            CarriableBucket c = Place(file, new Vector2(0.3f, 0f));
            while (c.UsedUnits < c.CapacityUnits) Assert.IsTrue(c.TryAdd(ItemFor(c)));

            Assert.AreEqual(InteractPriority.Takeable, c.Priority, "it claims the press so the refusal is spoken");
            Assert.AreSame(c, Press(hands));
            Assert.IsFalse(CarriedItem.IsHeld(hands, c));
            Assert.IsTrue(CarriedItem.IsHeld(hands, shovel), "the shovel stays where it was");
            Assert.AreEqual(1, hands.Slots.UsedHands);
            Assert.AreEqual("That one needs both hands.", _notices[_notices.Count - 1]);
        }

        [Test]
        public void AnEmptyContainer_IsTwoHandedToo()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Shovel(new Vector2(0.1f, 0f));
            hands.TryPickUp(shovel);
            CarriableBucket tray = Place("FishTray", new Vector2(0.3f, 0f));
            Assert.AreEqual(0, tray.UsedUnits);
            Assert.AreEqual(CarryRefusal.NeedsBothHands, hands.TryPickUp(tray));
            hands.TryPlace(shovel);
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(tray));
            Assert.IsTrue(hands.Slots.SpansBoth);
        }

        [Test]
        public void APail_KeepsItsOwnWordsAndOneHand()
        {
            var go = new GameObject("Bucket");
            _spawned.Add(go);
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, go.AddComponent<SpriteRenderer>(), "container.bucket#two-hand-test");
            Assert.IsNull(bucket.Container);
            Assert.AreEqual(1, bucket.HandsNeeded);
            Assert.AreEqual("Pick up the bucket", bucket.VerbLabel);
            Assert.AreEqual("container.bucket", bucket.DefId);
        }

        // ---- the save (v30 held-item rows, no format change) ------------------------------------------

        private sealed class ClamFactory : ICatchItemFactory
        {
            public bool TryCreate(string speciesId, out CatchItem item)
            {
                item = string.IsNullOrEmpty(speciesId) ? default : Catch(speciesId);
                return !string.IsNullOrEmpty(speciesId);
            }
        }

        /// <summary>Throw away the containers and the hands, as a load does, keeping nothing but the save.</summary>
        private void ThrowTheWorldAway()
        {
            foreach (Object o in _spawned) if (o != null && !(o is ScriptableObject)) Object.DestroyImmediate(o);
            _spawned.RemoveAll(o => o == null);
            Interactables.Clear();
        }

        [TestCase("FishTray")]
        [TestCase("ClamTote")]
        [TestCase("LobsterCrate")]
        public void AHeldContainer_RoundTripsThroughTheHeldItemRows_ByItsKindId(string file)
        {
            GameServices.CatchFactory = new ClamFactory();
            CarryHands hands = Hands();
            CarriableBucket c = Place(file, new Vector2(0.3f, 0f));
            for (int i = 0; i < 3; i++) Assert.IsTrue(c.TryAdd(ItemFor(c)));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(c));
            Assert.IsTrue(hands.Slots.SpansBoth);

            SaveData save = SaveMigration.NewGame();
            hands.WriteHeld(save);
            save = SaveSerialization.FromJson(SaveSerialization.ToJson(save));   // through the file format
            Assert.AreEqual(1, save.HeldItems.Count, "one row for both hands");
            HeldItemDto row = save.HeldItems[0];
            Assert.AreEqual((int)CarryHandSide.Both, row.Hand);
            Assert.AreEqual(c.Container.Id, row.KindId, "the row names the container's own kind id");
            Assert.AreEqual(file + "#two-hand-test", row.InstanceId);
            int saved = 0;
            foreach (HeldCatchDto r in row.Catch) saved += r.Quantity;
            Assert.AreEqual(3, saved, "its catch rides in the existing catch rows");

            ThrowTheWorldAway();
            CarryHands back = Hands();
            CarriableBucket again = Place(file, new Vector2(0.3f, 0f));   // the region builds it at its spot again
            Assert.AreEqual(0, again.UsedUnits);
            back.RestoreHeld(save);

            Assert.AreEqual(0, back.WaitingRestores);
            Assert.IsTrue(back.Slots.SpansBoth, "back across both hands");
            Assert.AreSame(again, back.Slots.Left, "THAT container, lifted from its spot");
            Assert.AreSame(again.Container, c.Container, "still the same Def: two hands, its capacity, its pictures");
            Assert.AreEqual(2, again.HandsNeeded);
            Assert.AreEqual(3, again.UsedUnits, "every clam back");
            Assert.AreEqual(c.Container.Id, again.DefId);
        }

        [Test]
        public void AHeldContainerWhoseRegionIsNotLoaded_WaitsSafely_AndANoIdContainerIsNotWritten()
        {
            GameServices.CatchFactory = new ClamFactory();
            CarryHands hands = Hands();
            CarriableBucket c = Place("ClamTote", new Vector2(0.3f, 0f));
            Assert.IsTrue(c.TryAdd(Clam()));
            hands.TryPickUp(c);
            SaveData save = SaveMigration.NewGame();
            hands.WriteHeld(save);

            ThrowTheWorldAway();
            CarryHands back = Hands();
            Assert.DoesNotThrow(() => back.RestoreHeld(save));
            Assert.IsTrue(back.Slots.IsEmpty, "nothing is made from the row: the placed container is found, never invented");
            Assert.AreEqual(1, back.WaitingRestores, "the row waits for the container's region");
            SaveData next = SaveMigration.NewGame();
            back.WriteHeld(next);
            Assert.AreEqual(c.Container.Id, next.HeldItems[0].KindId, "and is written again, not lost");

            // A container placed with no authored id cannot be found again, so it writes no row.
            ThrowTheWorldAway();
            CarryHands third = Hands();
            CarriableBucket loose = CarriedContainerBuilder.Place(Load("FishTray"), null, new Vector2(0.3f, 0f), null);
            _spawned.Add(loose.gameObject);
            Interactables.Register(loose);
            Assert.AreEqual(CarryRefusal.None, third.TryPickUp(loose));
            SaveData none = SaveMigration.NewGame();
            third.WriteHeld(none);
            Assert.AreEqual(0, none.HeldItems.Count);
        }

        // ---- what each container takes (owner decision: data on the Def) ------------------------------

        [Test]
        public void TheToteTakesClamsMusselsAndOysters_TheCrateLobsterAndCrab_TheTrayAnything()
        {
            DeckContainerDef tote = Load("ClamTote"), crate = Load("LobsterCrate"), tray = Load("FishTray");
            foreach (string id in new[] { "fish.soft_shell_clam", "fish.atlantic_surf_clam", "fish.northern_quahog",
                                          "fish.blue_mussel", "fish.american_oyster" })
            {
                Assert.IsTrue(tote.Accepts(id), "tote takes " + id);
                Assert.IsFalse(crate.Accepts(id), "crate refuses " + id);
            }
            foreach (string id in new[] { "fish.lobster", "fish.rock_crab", "fish.green_crab" })
            {
                Assert.IsTrue(crate.Accepts(id), "crate takes " + id);
                Assert.IsFalse(tote.Accepts(id), "tote refuses " + id);
            }
            Assert.IsFalse(tote.Accepts("fish.atlantic_cod"));
            Assert.IsFalse(crate.Accepts(null));
            Assert.IsTrue(tray.Accepts("fish.atlantic_cod"), "no list: the tray takes any catch");

            // Every listed id is a real species asset: a typo would quietly refuse the catch it meant.
            var species = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:FishSpeciesDef"))
            {
                var def = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def != null) species.Add(def.Id);
            }
            foreach (DeckContainerDef c in new[] { tote, crate })
                foreach (string id in c.AcceptedSpeciesIds)
                    Assert.IsTrue(species.Contains(id), $"{c.Id} lists {id}, which no FishSpeciesDef has");
        }

        [Test]
        public void ACarriedContainerRefusesACatchItDoesNotTake_AndAPailTakesAnything()
        {
            CarriableBucket crate = Place("LobsterCrate", new Vector2(0.3f, 0f));
            Assert.IsFalse(crate.TryAdd(Clam()), "no clams in the lobster crate");
            Assert.IsTrue(crate.TryAdd(Catch("fish.rock_crab")));
            CarriableBucket tote = Place("ClamTote", new Vector2(-0.3f, 0f));
            Assert.IsFalse(tote.TryAdd(Catch("fish.lobster")), "no lobster in the clam tote");
            Assert.IsTrue(tote.TryAdd(Catch("fish.blue_mussel")));

            var go = new GameObject("Bucket");
            _spawned.Add(go);
            var pail = go.AddComponent<CarriableBucket>();
            pail.Configure(20, go.AddComponent<SpriteRenderer>(), "container.bucket#accept-test");
            Assert.IsTrue(pail.TryAdd(Catch("fish.lobster")), "the pail is unchanged: any catch");
        }

        [Test]
        public void PuttingTheWrongCatchIn_SaysSo_AndTheCatchStaysInHand()
        {
            CarryHands hands = Hands();
            GameServices.Hands = hands;
            GameServices.CatchHands = hands;
            CarriableBucket tote = Place("ClamTote", new Vector2(0.3f, 0f));
            Assert.IsTrue(hands.TryPutInHand(Catch("fish.lobster")));

            Assert.AreSame(tote, Press(hands), "holding a catch, the tote claims the press");
            Assert.AreEqual(0, tote.UsedUnits);
            Assert.IsTrue(hands.TryPeekHand(out CatchItem still));
            Assert.AreEqual("fish.lobster", still.SpeciesId, "the lobster is still in his hand");
            StringAssert.Contains("doesn't go in the", _notices[_notices.Count - 1]);
        }

        // ---- a container and a laid tool on one deck ----------------------------------------------------

        private const string DeckKey = "boat.two_hand_test";

        private DeckSetDownHost Deck()
        {
            var def = ScriptableObject.CreateInstance<BoatDeckDef>();
            _spawned.Add(def);
            def.Areas = new[]
            {
                DeckArea.From("sole", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1f, -2f, 0.5f), new Vector3(1f, -2f, 0.5f),
                    new Vector3(1f, 2f, 0.5f), new Vector3(-1f, 2f, 0.5f),
                }),
            };
            var boat = new GameObject("Boat");
            _spawned.Add(boat);
            DeckSetDownHost deck = boat.AddComponent<DeckSetDownHost>();
            deck.Configure(null, def);
            deck.ConfigureDeckKey(DeckKey);
            return deck;
        }

        private static bool ShowsAStandingPicture(CarriableBucket c)
        {
            Sprite shown = c.GetComponent<SpriteRenderer>().sprite;
            DeckContainerDef def = c.Container;
            foreach (Sprite[] set in new[] { def.StandingEmptySprites, def.StandingPartSprites, def.StandingFullSprites })
                if (set != null && System.Array.IndexOf(set, shown) >= 0) return shown != null;
            return false;
        }

        [Test]
        public void OnOneDeck_TheToolLiesFlat_TheContainerStands_AndBothComeBackFromTheSave()
        {
            HiddenHarbours.Art.LaidToolDef.ClearCache();
            GameServices.CatchFactory = new ClamFactory();
            CarryHands hands = Hands();
            DeckSetDownHost deck = Deck();
            CarriableBucket tote = Place("ClamTote", new Vector2(0.3f, 0f));
            Assert.IsTrue(tote.TryAdd(ItemFor(tote)));
            Assert.IsTrue(tote.TryAdd(ItemFor(tote)));
            CarriableTool shovel = Shovel(new Vector2(0.2f, 0f));
            var toteSpot = new Vector3(0.3f, 0.6f, 0.5f);
            var shovelSpot = new Vector3(-0.4f, 1.2f, 0.5f);

            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(tote));
            Assert.AreEqual(CarryRefusal.None, hands.TryPlaceOnDeck(tote, deck, toteSpot, 40f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.AreEqual(CarryRefusal.None, hands.TryPlaceOnDeck(shovel, deck, shovelSpot, 90f));
            Assert.IsTrue(shovel.IsLaidFlat, "the shovel lies flat on the deck");
            Assert.IsTrue(ShowsAStandingPicture(tote), "the tote stands: a container is never laid on its side");
            Assert.IsNull(tote.GetComponent<HiddenHarbours.Art.BucketFillPresenter>());

            SaveData save = SaveMigration.NewGame();
            deck.WriteRows(save);
            save = SaveSerialization.FromJson(SaveSerialization.ToJson(save));
            Assert.AreEqual(2, save.DeckItems.Count);
            Assert.IsTrue(save.DeckItems.Exists(r => r.KindId == "container.clam_tote"), "the tote's row names its kind");

            ThrowTheWorldAway();
            HiddenHarbours.Art.LaidToolDef.ClearCache();
            Hands();
            DeckSetDownHost deckBack = Deck();
            CarriableBucket toteBack = Place("ClamTote", new Vector2(0.3f, 0f));
            CarriableTool shovelBack = Shovel(new Vector2(0.2f, 0f));
            deckBack.RestoreFromSave(save);

            Assert.IsTrue(deckBack.Holds(toteBack) && deckBack.Holds(shovelBack), "both back on the deck");
            Assert.IsTrue(deckBack.TryGetBearing(toteBack, out float tb));
            Assert.AreEqual(40f, tb);
            Assert.IsTrue(deckBack.TryGetBearing(shovelBack, out float sb));
            Assert.AreEqual(90f, sb);
            Assert.AreEqual(2, toteBack.UsedUnits, "the tote's clams came back");
            Assert.IsTrue(shovelBack.IsLaidFlat, "the reloaded shovel lies flat at its bearing");
            Assert.IsTrue(ShowsAStandingPicture(toteBack), "the reloaded tote still stands");
        }

        [Test]
        public void SetDownOnTheGround_AContainerKeepsItsStandingPicture()
        {
            CarryHands hands = Hands();
            CarriableBucket crate = Place("LobsterCrate", new Vector2(0.3f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(crate));
            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(crate));
            crate.LayFlat(90f);   // what the hands call after a ground set-down
            Assert.IsTrue(ShowsAStandingPicture(crate));
        }

        [Test]
        public void ANotLiftableDef_BuildsNothing()
        {
            var def = ScriptableObject.CreateInstance<DeckContainerDef>();
            _spawned.Add(def);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("not liftable"));
            Assert.IsNull(CarriedContainerBuilder.Place(def, null, Vector2.zero, "x"));
        }
    }
}
