using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Which picture a pallet wears (<see cref="PalletLook"/>, <see cref="PalletPicture"/>): bare when empty,
    /// each mapped goods kind its own look, mixed or unmapped goods the wrapped fallback, full or half by fill,
    /// the facing by heading, the same answer whatever the line order; and the shipped pallet's look data is
    /// complete (every facing, every look, real island goods, pivots on the ground at the pallet centre).
    /// </summary>
    public class PalletLookTests
    {
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string LooksFolder = "Assets/_Project/Data/Vehicles/Pallets/Looks";
        const string GoodsFolder = "Assets/_Project/Data/Resources/IslandSupply/Goods";
        const int Facings = 8;

        readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp() => Liftables.Clear();

        [TearDown]
        public void TearDown()
        {
            Liftables.Clear();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        // ---- fixture ---------------------------------------------------------------------------------

        T Make<T>() where T : ScriptableObject
        {
            var t = ScriptableObject.CreateInstance<T>();
            _made.Add(t);
            return t;
        }

        IslandGoodDef Good(string id, float kgPerUnit, float litresPerUnit)
        {
            var g = Make<IslandGoodDef>();
            g.Id = id;
            g.DailyUnits = 1f;
            g.DailyMassKg = kgPerUnit;
            g.DailyVolumeLitres = litresPerUnit;
            return g;
        }

        Sprite[] Frames(string tag)
        {
            var tex = new Texture2D(2, 2);
            _made.Add(tex);
            var frames = new Sprite[Facings];
            for (int i = 0; i < Facings; i++)
            {
                frames[i] = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.25f), 32f);
                frames[i].name = tag + "_" + i;
                _made.Add(frames[i]);
            }
            return frames;
        }

        PalletLoadLookDef Look(string id, float fullFrom, params IslandGoodDef[] goods)
        {
            var l = Make<PalletLoadLookDef>();
            l.Id = id;
            l.Goods = goods;
            l.FullFromFill = fullFrom;
            l.FullFrames = Frames(id + "_full");
            l.HalfFrames = Frames(id + "_half");
            return l;
        }

        sealed class Kit
        {
            public PalletDef Kind;
            public IslandGoodDef Groceries, Propane, Hardware;
            public PalletLoadLookDef GroceriesLook, PropaneLook, Wrapped;
        }

        Kit BuildKit()
        {
            var carrier = Make<CarrierDef>();
            carrier.Id = "carrier.test_pallet";
            carrier.CapacityKg = 1000f;
            carrier.CapacityLitres = 1000f;
            carrier.RatedKg = 1000f;
            var k = new Kit
            {
                Groceries = Good("islandgood.test_groceries", 1f, 2f),
                Propane = Good("islandgood.test_propane", 2f, 4f),
                Hardware = Good("islandgood.test_hardware", 1f, 1f),
            };
            k.GroceriesLook = Look("palletload.test_groceries", 0.5f, k.Groceries);
            k.PropaneLook = Look("palletload.test_propane", 0.3f, k.Propane);
            k.Wrapped = Look("palletload.test_wrapped", 0.5f);
            k.Kind = Make<PalletDef>();
            k.Kind.Id = "pallet.test";
            k.Kind.Carrier = carrier;
            k.Kind.BareFrames = Frames("bare");
            k.Kind.LoadLooks = new[] { k.GroceriesLook, k.PropaneLook };
            k.Kind.WrappedLoadLook = k.Wrapped;
            return k;
        }

        sealed class Lines : IGoodsLoad
        {
            readonly GoodsLine[] _lines;
            public Lines(params GoodsLine[] lines) => _lines = lines;
            public int LineCount => _lines.Length;
            public GoodsLine LineAt(int index) => _lines[index];
        }

        static GoodsLine L(IslandGoodDef g, float units) => new GoodsLine(g, units);

        // ---- the choice ------------------------------------------------------------------------------

        [Test]
        public void Empty_WearsTheBarePallet()
        {
            Kit k = BuildKit();
            Assert.That(PalletLook.LookFor(k.Kind, new Lines()), Is.Null);
            Assert.That(PalletLook.LookFor(k.Kind, new Lines(L(k.Groceries, 0f))), Is.Null, "a zero line is empty");
            Assert.That(PalletLook.PictureFor(k.Kind, new Lines(), 0f), Is.SameAs(k.Kind.BareFrames[0]));
        }

        [Test]
        public void EachMappedGood_WearsItsOwnLook()
        {
            Kit k = BuildKit();
            Assert.That(PalletLook.LookFor(k.Kind, new Lines(L(k.Groceries, 10f))), Is.SameAs(k.GroceriesLook));
            Assert.That(PalletLook.LookFor(k.Kind, new Lines(L(k.Propane, 10f))), Is.SameAs(k.PropaneLook));
        }

        [Test]
        public void MixedAcrossLooks_WearsTheWrappedLoad()
        {
            Kit k = BuildKit();
            var mixed = new Lines(L(k.Groceries, 120f), L(k.Propane, 40f));
            Assert.That(PalletLook.LookFor(k.Kind, mixed), Is.SameAs(k.Wrapped));
        }

        [Test]
        public void UnmappedGood_FallsBackToTheWrappedLoad()
        {
            Kit k = BuildKit();
            Assert.That(PalletLook.LookFor(k.Kind, new Lines(L(k.Hardware, 10f))), Is.SameAs(k.Wrapped));
            Assert.That(PalletLook.LookFor(k.Kind, new Lines(L(k.Groceries, 10f), L(k.Hardware, 1f))),
                Is.SameAs(k.Wrapped), "one unmapped line is enough");
        }

        [Test]
        public void TheGoodIsMatchedByItsId_NotItsInstance()
        {
            Kit k = BuildKit();
            IslandGoodDef twin = Good(k.Propane.Id, 2f, 4f);
            Assert.That(PalletLook.LookFor(k.Kind, new Lines(L(twin, 10f))), Is.SameAs(k.PropaneLook));
        }

        [Test]
        public void FullOrHalf_FollowsTheFill_ByTheFullerOfWeightAndVolume()
        {
            Kit k = BuildKit();
            // groceries 1 kg and 2 L a unit, capacity 1000 kg / 1000 L: volume is the fuller
            Assert.That(PalletLook.Fill(k.Kind.Carrier, new Lines(L(k.Groceries, 200f))), Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(PalletLook.PictureFor(k.Kind, new Lines(L(k.Groceries, 200f)), 0f),
                Is.SameAs(k.GroceriesLook.HalfFrames[0]));
            Assert.That(PalletLook.PictureFor(k.Kind, new Lines(L(k.Groceries, 250f)), 0f),
                Is.SameAs(k.GroceriesLook.FullFrames[0]), "exactly at the line is full");
            Assert.That(PalletLook.PictureFor(k.Kind, new Lines(L(k.Propane, 70f)), 0f),
                Is.SameAs(k.PropaneLook.HalfFrames[0]));
            Assert.That(PalletLook.PictureFor(k.Kind, new Lines(L(k.Propane, 80f)), 0f),
                Is.SameAs(k.PropaneLook.FullFrames[0]));
        }

        [Test]
        public void TheFacing_FollowsTheHeading_CounterclockwiseFromNorth()
        {
            Assert.That(PalletLook.FacingIndex(0f, Facings), Is.EqualTo(0));
            Assert.That(PalletLook.FacingIndex(45f, Facings), Is.EqualTo(1), "NW");
            Assert.That(PalletLook.FacingIndex(90f, Facings), Is.EqualTo(2), "W");
            Assert.That(PalletLook.FacingIndex(180f, Facings), Is.EqualTo(4), "S");
            Assert.That(PalletLook.FacingIndex(270f, Facings), Is.EqualTo(6), "E");
            Assert.That(PalletLook.FacingIndex(-45f, Facings), Is.EqualTo(7), "NE");
            Assert.That(PalletLook.FacingIndex(22f, Facings), Is.EqualTo(0));
            Assert.That(PalletLook.FacingIndex(23f, Facings), Is.EqualTo(1));
            Assert.That(PalletLook.FacingIndex(359f, Facings), Is.EqualTo(0));
            Assert.That(PalletLook.FacingIndex(720f + 180f, Facings), Is.EqualTo(4));

            Kit k = BuildKit();
            Assert.That(PalletLook.PictureFor(k.Kind, new Lines(L(k.Propane, 80f)), 180f),
                Is.SameAs(k.PropaneLook.FullFrames[4]));
            Assert.That(PalletLook.PictureFor(k.Kind, new Lines(), 270f), Is.SameAs(k.Kind.BareFrames[6]));
        }

        [Test]
        public void TheChoice_IsDeterministic_AndIgnoresLineOrder()
        {
            Kit k = BuildKit();
            var a = new Lines(L(k.Groceries, 120f), L(k.Propane, 40f), L(k.Hardware, 3f));
            var b = new Lines(L(k.Hardware, 3f), L(k.Propane, 40f), L(k.Groceries, 120f));
            for (int h = -360; h <= 720; h += 15)
            {
                Sprite first = PalletLook.PictureFor(k.Kind, a, h);
                Assert.That(PalletLook.PictureFor(k.Kind, a, h), Is.SameAs(first));
                Assert.That(PalletLook.PictureFor(k.Kind, b, h), Is.SameAs(first), "heading " + h);
            }
            var c = new Lines(L(k.Groceries, 300f), L(k.Groceries, 1f));
            var d = new Lines(L(k.Groceries, 1f), L(k.Groceries, 300f));
            Assert.That(PalletLook.PictureFor(k.Kind, c, 90f), Is.SameAs(PalletLook.PictureFor(k.Kind, d, 90f)));
        }

        // ---- the presenter -----------------------------------------------------------------------------

        [Test]
        public void ThePicture_FollowsGoodsSupportAndPose_UprightAndSortedByTheGround()
        {
            Kit k = BuildKit();
            var go = new GameObject("Pallet_look");
            _made.Add(go);
            go.transform.position = new Vector3(3f, 10f, 0f);
            Pallet pallet = go.AddComponent<Pallet>();
            PalletPicture picture = go.GetComponent<PalletPicture>();
            Assert.That(picture, Is.Not.Null, "every pallet carries its picture");
            pallet.Configure(k.Kind, "pallet.look_test");
            picture.Refresh();
            Assert.That(picture.Shown, Is.SameAs(k.Kind.BareFrames[0]), "empty: bare");
            Assert.That(picture.Renderer.sortingOrder, Is.EqualTo(PalletLook.OrderAt(10f)));

            Assert.That(pallet.TryLoad(k.Propane, 80f), Is.True);
            Assert.That(picture.Shown, Is.SameAs(k.PropaneLook.FullFrames[0]), "the goods changed the picture");

            pallet.SetSupport(LoadSupportKind.Forks);
            pallet.SetPose(new Vector2(3f, 8f), 180f, 1.5f);
            Transform child = picture.Renderer.transform;
            Assert.That(picture.Shown, Is.SameAs(k.PropaneLook.FullFrames[4]), "turned south");
            Assert.That(child.rotation, Is.EqualTo(Quaternion.identity), "the picture stays upright");
            Assert.That(child.position.y, Is.EqualTo(8f + 1.5f * IsoGround.HeightScale).Within(1f / 32f),
                "raised up the screen by its lift");
            Assert.That(picture.Renderer.sortingOrder, Is.EqualTo(PalletLook.OrderAt(8f)),
                "raised, it sorts by the ground under it");

            pallet.SetPose(new Vector2(3f, 8f), 180f, 0f);
            pallet.SetSupport(LoadSupportKind.Ground);
            Assert.That(child.position.y, Is.EqualTo(8f).Within(1f / 32f), "set down on the ground");
            Assert.That(picture.Shown, Is.SameAs(k.PropaneLook.FullFrames[4]), "the look kept its goods");
        }

        [Test]
        public void OrderAt_IsTheDecorBandsYSort()
        {
            Assert.That(PalletLook.OrderAt(0f), Is.EqualTo(SortingBands.DecorBase));
            Assert.That(PalletLook.OrderAt(-1f), Is.GreaterThan(PalletLook.OrderAt(0f)), "nearer draws in front");
            Assert.That(PalletLook.OrderAt(1e6f), Is.EqualTo(SortingBands.DecorFloor));
            Assert.That(PalletLook.OrderAt(-1e6f), Is.EqualTo(SortingBands.DecorCeiling));
        }

        // ---- the shipped data ----------------------------------------------------------------------

        [Test]
        public void ShippedPallet_HasEveryFacing_EveryLook_AndRealGoods()
        {
            var kind = AssetDatabase.LoadAssetAtPath<PalletDef>(PalletPath);
            Assert.That(kind, Is.Not.Null, PalletPath);
            AssertFrames(kind.BareFrames, kind.Id + " bare");
            Assert.That(kind.WrappedLoadLook, Is.Not.Null, "the wrapped fallback");
            Assert.That(kind.LoadLooks, Is.Not.Null.And.Not.Empty);

            var goodIds = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:IslandGoodDef", new[] { GoodsFolder }))
                goodIds.Add(AssetDatabase.LoadAssetAtPath<IslandGoodDef>(AssetDatabase.GUIDToAssetPath(guid)).Id);

            var claimed = new Dictionary<string, string>();
            var looks = new List<PalletLoadLookDef>(kind.LoadLooks) { kind.WrappedLoadLook };
            foreach (PalletLoadLookDef look in looks)
            {
                Assert.That(look, Is.Not.Null);
                Assert.That(look.FullFromFill, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), look.Id);
                AssertFrames(look.FullFrames, look.Id + " full");
                AssertFrames(look.HalfFrames, look.Id + " half");
                foreach (IslandGoodDef g in look.Goods)
                {
                    Assert.That(g, Is.Not.Null, look.Id + " names a missing good");
                    Assert.That(goodIds.Contains(g.Id), Is.True, look.Id + " names " + g.Id + ", not in the goods table");
                    Assert.That(claimed.ContainsKey(g.Id), Is.False, g.Id + " is claimed by two looks");
                    claimed[g.Id] = look.Id;
                }
            }
            Assert.That(kind.WrappedLoadLook.Goods, Is.Empty, "the fallback claims no goods");
            foreach (PalletLoadLookDef look in kind.LoadLooks)
                Assert.That(look.Goods, Is.Not.Empty, look.Id + " claims no goods");

            // every look Def in the folder is worn by the pallet (no orphan content)
            foreach (string guid in AssetDatabase.FindAssets("t:PalletLoadLookDef", new[] { LooksFolder }))
            {
                var look = AssetDatabase.LoadAssetAtPath<PalletLoadLookDef>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(looks.Contains(look), Is.True, look.Id + " is not worn by " + kind.Id);
            }
        }

        const string FishTotesLookPath = LooksFolder + "/PalletLoadFishTotes.asset";
        const string GroceriesLookPath = LooksFolder + "/PalletLoadGroceries.asset";
        const string BaitPath = GoodsFolder + "/Bait.asset";
        // The art draft's two fish-tote loads (palletGmaFishTotes.gameplay.json): 12 totes holding 300 kg of
        // bait, and 6 totes holding 150 kg.
        const float DraftFishTotesFullKg = 300f, DraftFishTotesHalfKg = 150f;

        [Test]
        public void ShippedFishTotes_AreWornByBait_FullAndHalfAsTheDraftDrewThem()
        {
            var kind = AssetDatabase.LoadAssetAtPath<PalletDef>(PalletPath);
            var look = AssetDatabase.LoadAssetAtPath<PalletLoadLookDef>(FishTotesLookPath);
            var bait = AssetDatabase.LoadAssetAtPath<IslandGoodDef>(BaitPath);
            Assert.That(kind, Is.Not.Null, PalletPath);
            Assert.That(look, Is.Not.Null, FishTotesLookPath);
            Assert.That(bait, Is.Not.Null, BaitPath);
            Assert.That(look.Id, Is.EqualTo("palletload.fish_totes"));
            Assert.That(System.Array.IndexOf(kind.LoadLooks, look), Is.GreaterThanOrEqualTo(0),
                kind.Id + " does not wear the fish totes");

            Assert.That(PalletLook.LookShowing(kind, bait.Id), Is.SameAs(look), "a pallet of bait wears the fish totes");
            Assert.That(PalletLook.LookFor(kind, new Lines(L(bait, 40f))), Is.SameAs(look));

            // the draft's full load reads full and its half load reads half, against the real carrier
            var full = new Lines(L(bait, DraftFishTotesFullKg));
            var half = new Lines(L(bait, DraftFishTotesHalfKg));
            Assert.That(PalletLook.Fill(kind.Carrier, full), Is.GreaterThanOrEqualTo(look.FullFromFill), "the draft's full load");
            Assert.That(PalletLook.Fill(kind.Carrier, half), Is.LessThan(look.FullFromFill), "the draft's half load");
            for (int d = 0; d < Facings; d++)
            {
                float heading = d * 45f;
                Assert.That(PalletLook.PictureFor(kind, full, heading), Is.SameAs(look.FullFrames[d]), "full, facing " + d);
                Assert.That(PalletLook.PictureFor(kind, half, heading), Is.SameAs(look.HalfFrames[d]), "half, facing " + d);
                Assert.That(look.FullFrames[d].name, Does.StartWith("PalletGmaFishTotes_Full_"));
                Assert.That(look.HalfFrames[d].name, Does.StartWith("PalletGmaFishTotes_Half_"));
            }
        }

        [Test]
        public void ShippedFishTotes_StandOnTheSamePalletAsTheGroceries_FacingByFacing()
        {
            var totes = AssetDatabase.LoadAssetAtPath<PalletLoadLookDef>(FishTotesLookPath);
            var groceries = AssetDatabase.LoadAssetAtPath<PalletLoadLookDef>(GroceriesLookPath);
            Assert.That(totes, Is.Not.Null, FishTotesLookPath);
            Assert.That(groceries, Is.Not.Null, GroceriesLookPath);
            foreach (bool full in new[] { true, false })
            {
                Sprite[] t = totes.FramesFor(full), g = groceries.FramesFor(full);
                for (int d = 0; d < Facings; d++)
                {
                    string what = t[d].name + " vs " + g[d].name;
                    // same pallet under both loads: the picture is as wide and its ground point sits as high
                    Assert.That(t[d].rect.width, Is.EqualTo(g[d].rect.width), what + ": width");
                    Assert.That(t[d].pivot.x, Is.EqualTo(g[d].pivot.x).Within(0.01f), what + ": pivot x");
                    Assert.That(t[d].pivot.y, Is.EqualTo(g[d].pivot.y).Within(0.01f), what + ": pivot y (the ground row)");
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t[d]));
                    var reference = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(g[d]));
                    Assert.That(importer.mipmapEnabled, Is.False, what + ": no mips");
                    Assert.That(importer.alphaIsTransparency, Is.EqualTo(reference.alphaIsTransparency), what);
                    Assert.That(importer.spriteImportMode, Is.EqualTo(reference.spriteImportMode), what);
                    Assert.That(importer.textureCompression, Is.EqualTo(reference.textureCompression), what);
                    Assert.That(importer.filterMode, Is.EqualTo(reference.filterMode), what);
                    Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(reference.spritePixelsPerUnit), what);
                }
            }
        }

        static void AssertFrames(Sprite[] frames, string what)
        {
            Assert.That(frames, Is.Not.Null, what);
            Assert.That(frames.Length, Is.EqualTo(Facings), what + ": one picture per facing");
            for (int i = 0; i < frames.Length; i++)
            {
                Sprite s = frames[i];
                Assert.That(s, Is.Not.Null, what + " facing " + i);
                Assert.That(s.pixelsPerUnit, Is.EqualTo(32f), what + " facing " + i + ": 32 px to the metre");
                Assert.That(s.texture.filterMode, Is.EqualTo(FilterMode.Point), what + " facing " + i);
                string path = AssetDatabase.GetAssetPath(s);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), path);
                // the pivot stands on the ground at the pallet's centre: inside the picture, below its middle
                Assert.That(s.pivot.x, Is.EqualTo(s.rect.width * 0.5f).Within(1f), path + " pivot x");
                Assert.That(s.pivot.y, Is.GreaterThan(0f).And.LessThan(s.rect.height * 0.5f), path + " pivot y");
            }
            string[] names = { "_N", "_NW", "_W", "_SW", "_S", "_SE", "_E", "_NE" };
            for (int i = 0; i < frames.Length; i++)
                Assert.That(frames[i].name.EndsWith(names[i]), Is.True, what + ": facing " + i + " is " + frames[i].name);
        }
    }
}
