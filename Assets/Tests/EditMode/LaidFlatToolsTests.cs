using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Hand tools lie flat when they are set down</b> (the tools art draft): the bearing choice (eight
    /// cells, clockwise from north), the deck's hull-relative turn, the bucket's empty-or-clams picture, the
    /// data for the four tools, and the fallback to today's look when a picture is missing.
    /// </summary>
    public class LaidFlatToolsTests
    {
        private readonly List<Object> _spawned = new();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            LaidToolDef.ClearCache();
        }

        [TearDown]
        public void TearDown()
        {
            Interactables.Clear();
            GameServices.Reset();
            LaidToolDef.ClearCache();
            for (int i = _spawned.Count - 1; i >= 0; i--) if (_spawned[i] != null) Object.DestroyImmediate(_spawned[i]);
            _spawned.Clear();
        }

        // ---- the pure rules -------------------------------------------------------------------------

        [TestCase(0f, 0)]
        [TestCase(22.4f, 0)]
        [TestCase(22.5f, 1)]
        [TestCase(45f, 1)]
        [TestCase(90f, 2)]
        [TestCase(135f, 3)]
        [TestCase(180f, 4)]
        [TestCase(225f, 5)]
        [TestCase(270f, 6)]
        [TestCase(315f, 7)]
        [TestCase(350f, 0)]
        [TestCase(-45f, 7)]
        [TestCase(405f, 1)]
        public void Cell_is_the_nearest_of_eight_clockwise_from_north(float heading, int cell)
            => Assert.AreEqual(cell, LaidFlatMath.Cell(heading));

        [Test]
        public void Pick_prefers_the_exact_contents_then_any_then_nothing()
        {
            LaidToolDef empty = Def("laidtool.t_empty", "container.t", LaidToolContents.Empty);
            LaidToolDef shell = Def("laidtool.t_shell", "container.t", LaidToolContents.Shellfish);
            LaidToolDef any = Def("laidtool.t_any", "tool.t", LaidToolContents.Any);
            var all = new[] { null, empty, shell, any };

            Assert.AreSame(empty, LaidFlatMath.Pick(all, "container.t", LaidToolContents.Empty));
            Assert.AreSame(shell, LaidFlatMath.Pick(all, "container.t", LaidToolContents.Shellfish));
            Assert.IsNull(LaidFlatMath.Pick(all, "container.t", LaidToolContents.Any), "no Any asset for the container");
            Assert.AreSame(any, LaidFlatMath.Pick(all, "tool.t", LaidToolContents.Empty), "Any answers every contents");
            Assert.IsNull(LaidFlatMath.Pick(all, "tool.missing", LaidToolContents.Any));
            Assert.IsNull(LaidFlatMath.Pick(null, "tool.t", LaidToolContents.Any));
            Assert.IsNull(LaidFlatMath.Pick(all, null, LaidToolContents.Any));
        }

        [Test]
        public void Bucket_contents_read_empty_shellfish_or_no_picture()
        {
            Assert.IsTrue(LaidFlatMath.BucketContents(true, null, out LaidToolContents c));
            Assert.AreEqual(LaidToolContents.Empty, c);
            Assert.IsTrue(LaidFlatMath.BucketContents(false, "shell", out c));
            Assert.AreEqual(LaidToolContents.Shellfish, c);
            Assert.IsFalse(LaidFlatMath.BucketContents(false, "fish", out _), "no laid picture of a bucket of fish");
            Assert.IsFalse(LaidFlatMath.BucketContents(false, "crust", out _));
        }

        // ---- the data -------------------------------------------------------------------------------

        private static readonly (string item, LaidToolContents contents, string id)[] Shipped =
        {
            ("tool.shovel", LaidToolContents.Any, "laidtool.clam_shovel"),
            ("tool.rod", LaidToolContents.Any, "laidtool.rod_cane"),
            ("tool.rod_coast", LaidToolContents.Any, "laidtool.rod_coast"),
            ("tool.rod_deep", LaidToolContents.Any, "laidtool.rod_deep"),
            ("container.bucket", LaidToolContents.Empty, "laidtool.clam_bucket_empty"),
            ("container.bucket", LaidToolContents.Shellfish, "laidtool.clam_bucket_clams"),
            ("fuelstore.gas_jerry_s20", LaidToolContents.Any, "laidtool.gas_can_20"),
        };

        [Test]
        public void Every_tool_has_eight_laid_cells_at_32_ppu_pivoted_in_the_middle()
        {
            foreach (var (item, contents, id) in Shipped)
            {
                LaidToolDef def = LaidToolDef.Find(item, contents);
                Assert.IsNotNull(def, $"{item} ({contents}) has no laid picture");
                Assert.AreEqual(id, def.Id);
                StringAssert.StartsWith(LaidToolDef.IdPrefix, def.Id);
                Assert.AreEqual(LaidFlatMath.Facings, def.Facings.Length, id);
                for (int d = 0; d < LaidFlatMath.Facings; d++)
                {
                    Sprite s = def.SpriteAt(d);
                    Assert.IsNotNull(s, $"{id} cell {d} is missing");
                    StringAssert.EndsWith("_d" + d, s.name, $"{id} cell {d} is the wrong slice");
                    Assert.AreEqual(32f, s.pixelsPerUnit, $"{id} cell {d}");
                    Assert.AreEqual(s.rect.width / 2f, s.pivot.x, 0.01f, $"{id} cell {d} pivot x");
                    Assert.AreEqual(s.rect.height / 2f, s.pivot.y, 0.01f, $"{id} cell {d} pivot y");
                    Assert.AreEqual(FilterMode.Point, s.texture.filterMode, id);
                }

                string path = AssetDatabase.GetAssetPath(def.Facings[0].texture);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path);
                Assert.IsFalse(importer.mipmapEnabled, path);
            }
        }

        // ---- the tool on the ground -----------------------------------------------------------------

        [Test]
        public void Tool_set_down_lies_toward_the_facing_and_picking_it_up_restores_the_held_look()
        {
            CarryHands hands = HandsFacing(HiddenHarbours.Player.Facing.Right, out _);
            CarriableTool shovel = Tool("tool.shovel", out Sprite held);

            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(shovel));

            Assert.IsTrue(shovel.IsLaidFlat);
            Assert.AreEqual(2, shovel.LaidCell, "facing east, the blade points east");
            Assert.AreSame(LaidToolDef.Find("tool.shovel", LaidToolContents.Any).SpriteAt(2),
                           shovel.GetComponent<SpriteRenderer>().sprite);

            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.IsFalse(shovel.IsLaidFlat);
            Assert.AreSame(held, shovel.GetComponent<SpriteRenderer>().sprite, "the held look comes back");
        }

        [Test]
        public void Tool_with_no_laid_picture_keeps_todays_look()
        {
            CarryHands hands = HandsFacing(HiddenHarbours.Player.Facing.Up, out _);
            CarriableTool thing = Tool("tool.no_laid_picture", out Sprite held);

            hands.TryPickUp(thing);
            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(thing));

            Assert.IsFalse(thing.IsLaidFlat);
            Assert.AreSame(held, thing.GetComponent<SpriteRenderer>().sprite);
        }

        [Test]
        public void A_missing_cell_falls_back_to_the_held_look_for_that_bearing()
        {
            LaidToolDef def = Def("laidtool.t_gap", "tool.t", LaidToolContents.Any);
            def.Facings[0] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            _spawned.Add(def.Facings[0]);
            var go = new GameObject("r");
            _spawned.Add(go);
            var renderer = go.AddComponent<SpriteRenderer>();
            Sprite held = Sprite.Create(Texture2D.blackTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            _spawned.Add(held);
            renderer.sprite = held;
            var laid = new LaidFlatSprite();

            Assert.IsTrue(laid.Show(renderer, def, 0f));
            Assert.AreSame(def.Facings[0], renderer.sprite);
            Assert.IsFalse(laid.Show(renderer, def, 90f), "cell 2 is missing");
            Assert.AreSame(held, renderer.sprite);
            Assert.IsFalse(laid.IsLaid);
        }

        [Test]
        public void A_tool_put_in_a_rack_keeps_the_held_look()
        {
            CarryHands hands = HandsFacing(HiddenHarbours.Player.Facing.Down, out _);
            CarriableTool rod = Tool("tool.rod", out Sprite held);
            var holder = new GameObject("RackSlot");
            _spawned.Add(holder);

            hands.TryPickUp(rod);
            hands.TryPlace(rod);
            Assert.IsTrue(rod.IsLaidFlat, "on the ground first");
            hands.TryPickUp(rod);
            Assert.IsTrue(hands.TryStowInto(rod, holder.transform));
            Assert.IsFalse(rod.IsLaidFlat);
            Assert.AreSame(held, rod.GetComponent<SpriteRenderer>().sprite);
        }

        // ---- on a deck: hull-relative ---------------------------------------------------------------

        [Test]
        public void On_a_deck_the_tool_keeps_its_bearing_off_the_bow_and_turns_with_the_hull()
        {
            Boat boat = NewBoat();
            CarryHands hands = HandsFacing(HiddenHarbours.Player.Facing.Down, out _);
            CarriableTool shovel = Tool("tool.shovel", out Sprite held);
            var renderer = shovel.GetComponent<SpriteRenderer>();
            LaidToolDef def = LaidToolDef.Find("tool.shovel", LaidToolContents.Any);

            hands.TryPickUp(shovel);
            // Set down facing 90 degrees off the bow, with the bow north.
            Assert.AreEqual(CarryRefusal.None,
                            hands.TryPlaceOnDeck(shovel, boat.Deck, new Vector3(0f, 1f, 0.5f), 90f));
            Assert.AreEqual(2, shovel.LaidCell);
            Assert.AreSame(def.SpriteAt(2), renderer.sprite);

            boat.Hull.Heading = 20f;      // 110 -> still cell 2 (the step to cell 3 is at 112.5)
            boat.Deck.Draw();
            Assert.AreEqual(2, shovel.LaidCell, "under half a step: the same cell");

            boat.Hull.Heading = 30f;      // 120 -> cell 3
            boat.Deck.Draw();
            Assert.AreEqual(3, shovel.LaidCell, "the hull crossed a step: the next cell");
            Assert.AreSame(def.SpriteAt(3), renderer.sprite);

            boat.Hull.Heading = 180f;     // 270 -> cell 6
            boat.Deck.Draw();
            Assert.AreEqual(6, shovel.LaidCell);

            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.IsFalse(shovel.IsLaidFlat);
            Assert.AreSame(held, renderer.sprite);
        }

        [Test]
        public void A_deck_item_restored_from_the_save_lies_at_its_saved_bearing()
        {
            Boat boat = NewBoat();
            CarriableTool shovel = Tool("tool.shovel", out _);
            boat.Hull.Heading = 30f;

            // The save keeps the bearing off the bow; the load stands it back through Restore.
            boat.Deck.Restore(shovel, new Vector3(0f, 1f, 0.5f), 90f, null);

            Assert.IsTrue(shovel.IsLaidFlat, "a reloaded deck item lies flat");
            Assert.AreEqual(LaidFlatMath.Cell(30f + 90f), shovel.LaidCell, "at the hull's heading plus its saved bearing");
            Assert.AreSame(LaidToolDef.Find("tool.shovel", LaidToolContents.Any).SpriteAt(shovel.LaidCell),
                           shovel.GetComponent<SpriteRenderer>().sprite);
        }

        // ---- the bucket: empty or with clams --------------------------------------------------------

        [Test]
        public void The_bucket_lies_empty_or_with_clams_by_what_it_holds()
        {
            CarryHands hands = HandsFacing(HiddenHarbours.Player.Facing.Left, out _);
            CarriableBucket bucket = Bucket(out BucketFillPresenter presenter, out Sprite standing);
            var renderer = bucket.GetComponent<SpriteRenderer>();
            Sprite empty6 = LaidToolDef.Find("container.bucket", LaidToolContents.Empty).SpriteAt(6);
            Sprite clams6 = LaidToolDef.Find("container.bucket", LaidToolContents.Shellfish).SpriteAt(6);

            hands.TryPickUp(bucket);
            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(bucket));
            presenter.RebuildNow();
            Assert.IsTrue(presenter.LaidShown);
            Assert.AreSame(empty6, renderer.sprite, "facing west, the empty bucket's mouth points west");

            presenter.SetContents(new[] { "clam", "clam" }, 0.1f);
            presenter.RebuildNow();
            Assert.AreSame(clams6, renderer.sprite, "clams spill from the mouth");

            presenter.SetContents(new[] { "herring" }, 0.05f);
            presenter.RebuildNow();
            Assert.IsFalse(presenter.LaidShown, "no laid picture of a bucket of fish");

            presenter.SetContents(null, 0f);
            hands.TryPickUp(bucket);
            presenter.RebuildNow();
            Assert.IsFalse(presenter.IsLaid);
            Assert.AreSame(standing, renderer.sprite, "picked up: the standing bucket again");
        }

        // ---- the fuel can ---------------------------------------------------------------------------

        [Test]
        public void The_fuel_can_lies_on_its_face_and_stands_again_when_lifted()
        {
            var def = AssetDatabase.LoadAssetAtPath<FuelContainerDef>("Assets/_Project/Data/FuelContainers/jerry_s20_gas.asset");
            Assert.IsNotNull(def);
            var go = new GameObject("Can");
            _spawned.Add(go);
            var presenter = go.AddComponent<FuelLevelPresenter>();
            presenter.Container = def;
            var can = go.AddComponent<CarriableFuelContainer>();
            var renderer = go.GetComponent<SpriteRenderer>();
            Sprite standing = renderer.sprite;
            Assert.IsNotNull(standing);

            can.LayFlat(135f);
            Assert.IsTrue(presenter.LaidShown);
            Assert.AreSame(LaidToolDef.Find(def.Id, LaidToolContents.Any).SpriteAt(3), renderer.sprite);

            presenter.Fill = 0.1f;   // a pour while it lies there keeps the laid picture
            Assert.AreSame(LaidToolDef.Find(def.Id, LaidToolContents.Any).SpriteAt(3), renderer.sprite);

            can.OnLifted(null);
            Assert.IsFalse(presenter.IsLaid);
            Assert.AreSame(def.Frame(presenter.FillIndex, presenter.Facing), renderer.sprite);
        }

        // ---- fixtures -------------------------------------------------------------------------------

        private LaidToolDef Def(string id, string item, LaidToolContents contents)
        {
            var d = ScriptableObject.CreateInstance<LaidToolDef>();
            d.Id = id;
            d.ForItem = item;
            d.Contents = contents;
            d.Facings = new Sprite[LaidFlatMath.Facings];
            _spawned.Add(d);
            return d;
        }

        /// <summary>Real hands facing a four-way direction (the walk facing is what draws the fisher when the
        /// iso skin is absent), published the way a live pair publishes itself.</summary>
        private CarryHands HandsFacing(HiddenHarbours.Player.Facing facing, out PlayerWalkController walk)
        {
            var go = new GameObject("Player(hands)");
            _spawned.Add(go);
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            walk = go.AddComponent<PlayerWalkController>();
            walk.Face(facing);
            var hands = go.AddComponent<CarryHands>();
            GameServices.Hands = hands;
            GameServices.CatchHands = hands;
            return hands;
        }

        private CarriableTool Tool(string id, out Sprite held)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = id;
            def.DisplayName = id;
            _spawned.Add(def);
            var go = new GameObject(id);
            _spawned.Add(go);
            var renderer = go.AddComponent<SpriteRenderer>();
            held = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            _spawned.Add(held);
            renderer.sprite = held;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, renderer, id + "#laid-test");
            return tool;
        }

        private CarriableBucket Bucket(out BucketFillPresenter presenter, out Sprite standing)
        {
            var go = new GameObject("Bucket");
            _spawned.Add(go);
            var renderer = go.AddComponent<SpriteRenderer>();
            presenter = go.AddComponent<BucketFillPresenter>();
            standing = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            _spawned.Add(standing);
            var empties = new Sprite[BucketFillPresenter.Facings];
            for (int i = 0; i < empties.Length; i++) empties[i] = standing;
            presenter.Configure(null, empties, null);
            presenter.RebuildNow();
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, renderer, "container.bucket#laid-test");
            return bucket;
        }

        private sealed class Boat
        {
            public DeckSetDownHost Deck;
            public FlatHull Hull;
        }

        /// <summary>A mesh hull as the deck reads it, with no rock and no occupant positions.</summary>
        private sealed class FlatHull : IBoatHullPresenter
        {
            public float Heading;
            public Transform Picture;
            public BoatHullVariant Variant => BoatHullVariant.Mesh;
            public float DrawnHeadingDegrees() => Heading;
            public int FacingCellIndex => 0;
            public int FacingCount => 0;
            public bool FacingsAreCounterClockwise => false;
            public float BakeElevationDegrees => 40f;
            public float WakeSternOffsetMeters => 0f;
            public float WatertightHalfBeamMeters => 0f;
            public float DesignWaterlineMeters => 0f;
            public bool HasRockGrid => false;
            public int RockFrame { get; set; }
            public bool SupportsContinuousRock => true;
            public void SetRockPhaseDegrees(float phaseDegrees) { }
            public float VisualTiltDegrees { get; set; }
            public void SetDisplacedHeaveMeters(float heaveMeters) { }
            public float DrawnRideMeters => 0f;
            public float AppliedRollDegrees => 0f;
            public float AppliedPitchDegrees => 0f;
            public float AppliedHeaveMeters => 0f;
            public void SetDrawnRideMeters(float rideMeters) { }
            public void SetStormRock(float amplitudeScale, float extraRollDegrees, float extraPitchDegrees) { }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => NoDeckOccupantSlots.Instance;
            public Transform Visual => Picture;
            public IBoatHullAnchors Anchors => null;
        }

        /// <summary>A 2 x 4 m flat deck (z 0.5) with its helm at the stern.</summary>
        private Boat NewBoat()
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
            def.HasHelmStation = true;
            def.HelmStationLocalMeters = new Vector3(0f, -1.5f, 0.5f);

            var root = new GameObject("Boat");
            _spawned.Add(root);
            var picture = new GameObject("Visual");
            picture.transform.SetParent(root.transform, false);
            var hull = new FlatHull { Picture = picture.transform };
            var deck = root.AddComponent<DeckSetDownHost>();
            deck.Configure(hull, def);
            return new Boat { Deck = deck, Hull = hull };
        }
    }
}
