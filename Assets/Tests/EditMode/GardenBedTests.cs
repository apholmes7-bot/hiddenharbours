using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The kitchen garden bed's picture: which sprite each farm stage shows, the authored starting stage, and
    /// that the authored stage agrees with the farm model on the first morning. No farming is driven here.
    /// </summary>
    public class GardenBedTests
    {
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        private readonly List<Object> _made = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private Sprite NewSprite(string name)
        {
            var tex = new Texture2D(2, 2);
            _made.Add(tex);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            s.name = name;
            _made.Add(s);
            return s;
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static T FindById<T>(System.Func<T, string> id, string want) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project/Data" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && id(asset) == want) return asset;
            }
            Assert.Fail("no " + typeof(T).Name + " " + want);
            return null;
        }

        [Test]
        public void EachStage_ShowsItsPicture_AndAnUnknownCropShowsTheBareBed()
        {
            var art = ScriptableObject.CreateInstance<GardenBedArtDef>();
            _made.Add(art);
            art.Bare = NewSprite("bare");
            var potato = new GardenBedCropArt { CropId = "crop.potato", Seedlings = NewSprite("s"), Grown = NewSprite("g"), Ready = NewSprite("r") };
            art.Crops = new[] { potato };
            var want = new Dictionary<FarmStage, Sprite>
            {
                { FarmStage.Fallow, art.Bare }, { FarmStage.Tilled, art.Bare }, { FarmStage.Planted, art.Bare },
                { FarmStage.Sprouting, potato.Seedlings }, { FarmStage.Growing, potato.Grown },
                { FarmStage.Ready, potato.Ready }, { FarmStage.Stubble, art.Bare },
            };
            foreach (FarmStage stage in System.Enum.GetValues(typeof(FarmStage)))
            {
                Assert.IsTrue(want.ContainsKey(stage), "a new stage needs a picture: " + stage);
                Assert.AreSame(want[stage], art.SpriteFor(stage, "crop.potato"), stage.ToString());
                Assert.AreSame(art.Bare, art.SpriteFor(stage, "crop.unknown"), "unknown crop, " + stage);
            }
            potato.Grown = null;
            Assert.AreSame(art.Bare, art.SpriteFor(FarmStage.Growing, "crop.potato"), "a missing picture falls back to bare");
        }

        [Test]
        public void TheIslandBedArt_HasEveryRotationCrop()
        {
            var art = Load<GardenBedArtDef>(StPetersIslandYardBuilder.GardenArtPath);
            Assert.AreEqual("gardenart.island_bed", art.Id);
            Assert.IsNotNull(art.Bare);
            FarmPlotDef plot = FindById<FarmPlotDef>(p => p.Id, "plot.ginny_kitchen");
            var shown = new HashSet<string>(art.Crops.Select(c => c.CropId));
            CollectionAssert.AreEquivalent(new[] { "crop.potato", "crop.carrot", "crop.cabbage" }, shown, "the draft's three crops");
            // The draft drew no turnip rows: a turnip year shows the bare bed until art arrives. Named, so new
            // art (or a new rotation crop) shows up here.
            var noArt = new HashSet<string>();
            for (int year = 0; year < 8; year++)
            {
                string crop = FarmMath.CropIdForYear(plot, year);
                if (crop == null || shown.Contains(crop)) continue;
                noArt.Add(crop);
                foreach (FarmStage stage in System.Enum.GetValues(typeof(FarmStage)))
                    Assert.AreSame(art.Bare, art.SpriteFor(stage, crop), crop + " falls back to the bare bed");
            }
            CollectionAssert.AreEquivalent(new[] { "crop.turnip" }, noArt, "rotation crops with no bed pictures yet");
            Vector2 size = art.Bare.rect.size, pivot = art.Bare.pivot;
            foreach (GardenBedCropArt c in art.Crops)
                foreach (Sprite s in new[] { c.Seedlings, c.Grown, c.Ready })
                {
                    Assert.IsNotNull(s, c.CropId);
                    Assert.AreEqual(size, s.rect.size, s.name + " shares the bed's size");
                    Assert.AreEqual(pivot, s.pivot, s.name + " shares the bed's pivot, so a stage swap never moves it");
                }
        }

        [Test]
        public void GinnysBed_ShowsSproutingPotatoes_AsTheFarmModelHasThemOnTheFirstMorning()
        {
            var bed = Load<GardenBedDef>(StPetersIslandYardBuilder.GardenBedPath);
            Assert.AreEqual("gardenbed.st_peters_ginny_kitchen", bed.Id);
            Assert.AreEqual(StPetersIslandYardBuilder.RegionId, bed.RegionId);
            Assert.AreEqual("plot.ginny_kitchen", bed.PlotId);
            Assert.AreEqual("crop.potato", bed.ShownCropId);
            Assert.AreEqual(FarmStage.Sprouting, bed.ShownStage);
            Assert.AreSame(bed.Art.Find("crop.potato").Seedlings, bed.ShownSprite);

            var config = Load<GameConfig>(ConfigPath);
            int len = Mathf.Max(1, config.DaysPerSeason);
            FarmPlotDef plot = FindById<FarmPlotDef>(p => p.Id, bed.PlotId);
            int year = FarmMath.DayAt(0, len, config.StartDayOfYear).Year;
            Assert.AreEqual(bed.ShownCropId, FarmMath.CropIdForYear(plot, year), "the bed shows the crop the plot sows in the first year");
            CropDef crop = FindById<CropDef>(c => c.Id, bed.ShownCropId);
            var counts = new Dictionary<FarmStage, int>();
            for (int seed = 0; seed < 200; seed++)
            {
                FarmStage s = FarmMath.StateAt(plot, crop, seed * 7919 - 300, 0, len, config.StartDayOfYear).Stage;
                counts[s] = counts.TryGetValue(s, out int n) ? n + 1 : 1;
            }
            string spread = string.Join(", ", counts.Select(kv => kv.Key + " " + kv.Value));
            TestContext.WriteLine("first-morning stages over 200 seeds: " + spread);
            // The plot's sowing day is seeded, so on the first morning the rows are either just planted (a bare
            // bed) or just showing green. The bed shows the green: a stage the model really gives on day 0, for a
            // large share of worlds, and the only one of the two with a picture of its own.
            CollectionAssert.IsSubsetOf(counts.Keys, new[] { FarmStage.Planted, FarmStage.Sprouting }, "first-morning stages: " + spread);
            Assert.That(counts.TryGetValue(bed.ShownStage, out int shownCount) ? shownCount : 0, Is.GreaterThanOrEqualTo(50),
                "the authored stage is a common first-morning stage (" + spread + ")");
        }

        [Test]
        public void TheGardenPrefab_CarriesTheBed_AndShowsItsStage()
        {
            var prefab = Load<GameObject>(StPetersIslandYardBuilder.GardenPrefab);
            var bed = Load<GardenBedDef>(StPetersIslandYardBuilder.GardenBedPath);
            var garden = prefab.GetComponent<GardenBed>();
            Assert.IsNotNull(garden);
            Assert.AreSame(bed, garden.Bed);
            Assert.AreSame(bed.ShownSprite, prefab.GetComponent<SpriteRenderer>().sprite);
            Assert.IsNotNull(prefab.GetComponent<PolygonCollider2D>(), "the bed has a footprint");
            Assert.AreEqual(FarmStage.Sprouting, garden.Stage);
        }

        [Test]
        public void Show_SwapsThePicture_AndNeverWritesTheDef()
        {
            var prefab = Load<GameObject>(StPetersIslandYardBuilder.GardenPrefab);
            var bed = Load<GardenBedDef>(StPetersIslandYardBuilder.GardenBedPath);
            GameObject go = Object.Instantiate(prefab);
            _made.Add(go);
            var garden = go.GetComponent<GardenBed>();
            Vector3 before = go.transform.position;
            garden.Show(FarmStage.Ready, "crop.carrot");
            Assert.AreSame(bed.Art.Find("crop.carrot").Ready, go.GetComponent<SpriteRenderer>().sprite);
            Assert.AreEqual(FarmStage.Ready, garden.Stage);
            Assert.AreEqual("crop.carrot", garden.CropId);
            Assert.AreEqual(before, go.transform.position);
            Assert.AreEqual(FarmStage.Sprouting, bed.ShownStage, "the Def is untouched");
            Assert.AreEqual("crop.potato", bed.ShownCropId);
        }
    }
}
