using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The notebook's local maps: what is saved fits its picture, and the drawing is the same every time.</summary>
    public class LocalMapTests
    {
        static LocalMapDef[] Maps => Resources.LoadAll<LocalMapDef>(LocalMapDef.ResourcesFolder);

        [Test]
        public void EveryMap_HasItsPicture_AndEverySignStandsOnTheSheet()
        {
            Assert.IsNotEmpty(Maps);
            foreach (LocalMapDef map in Maps)
            {
                Assert.AreSame(map, Resources.Load<LocalMapDef>(LocalMapDef.KeyFor(map.RegionId)), "found by its region's id");
                foreach (LocalMapDef.Sheet sheet in map.Sheets)
                {
                    var picture = Resources.Load<Texture2D>(sheet.Picture);
                    Assert.IsNotNull(picture, sheet.Picture);
                    Assert.AreEqual(sheet.Width, picture.width);
                    Assert.AreEqual(sheet.Height, picture.height);
                    foreach (LocalMapDef.Sign sign in sheet.Signs) Assert.IsTrue(sheet.Holds(sign.At), map.Id + ": " + sign.Name);
                }
            }
        }

        [Test]
        public void EveryNamedPlaceOfAMappedRegion_IsOnItsMap()
        {
            foreach (LocalMapDef map in Maps)
            {
                string[] drawn = map.Sheets.SelectMany(s => s.Signs).Select(s => s.Name).ToArray();
                foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:LocalPlaceDef"))
                {
                    var place = UnityEditor.AssetDatabase.LoadAssetAtPath<LocalPlaceDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                    if (place.RegionId == map.RegionId) CollectionAssert.Contains(drawn, place.Name, place.Id + ": draw the maps again");
                }
            }
        }

        /// <summary>The scene is read again as it was when its map was drawn. A building, road, wharf or signed place that has
        /// moved, come or gone since makes the map wrong, and is named here.</summary>
        [TestCase("region.st_peters"), TestCase("region.nine_mile_creek"), TestCase("region.rice_point"), TestCase("region.cumberland")]
        public void TheMapShowsTheRegionAsItStandsNow(string region)
        {
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                LocalMapBaker.Open(region);
                long opened = watch.ElapsedMilliseconds;
                string[] now = Lines(LocalMapScene.Stands(region)), drawn = Lines(System.IO.File.ReadAllText(LocalMapBaker.DrawnFrom(region)));
                Debug.Log($"[local map] {region}: opened in {opened} ms, read in {watch.ElapsedMilliseconds - opened} ms, {now.Length} things");
                string[] gone = drawn.Except(now).ToArray(), come = now.Except(drawn).ToArray();
                Assert.IsTrue(gone.Length + come.Length == 0, OutOfDate(region, gone, come));
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); }
        }

        static string[] Lines(string text) => text.Replace("\r", "").Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);

        static string OutOfDate(string region, string[] gone, string[] come) =>
            $"The map of {region} is out of date: draw the local maps again (menu Hidden Harbours > World > Draw The Local Maps).\n" +
            (gone.Any(l => l.StartsWith(LocalMapScene.HeightLine)) ? "The shore or the height of its ground has changed.\n" : "") +
            (gone.Any(l => l.StartsWith(LocalMapScene.PaintLine)) ? "The paint on its ground has changed.\n" : "") +
            $"{gone.Length} drawn and no longer so:\n  {string.Join("\n  ", gone.Take(12))}\n{come.Length} not drawn yet:\n  {string.Join("\n  ", come.Take(12))}";

        /// <summary>A new shore and new paint each show in the check, and a building's new name in the scene does not.</summary>
        [Test]
        public void AChangedGroundPutsItsMapOutOfDate_AndARenamedBuildingDoesNot()
        {
            const string Region = "region.rice_point";
            try
            {
                LocalMapBaker.Open(Region);
                string[] drawn = Lines(System.IO.File.ReadAllText(LocalMapBaker.DrawnFrom(Region)));
                Assert.IsTrue(drawn[0].StartsWith(LocalMapScene.HeightLine) && drawn[1].StartsWith(LocalMapScene.PaintLine), "both are written down when it is drawn");

                Transform house = GameObject.Find("structure.rpt_brook_house").transform;
                house.name = "structure.the_house_by_the_brook";
                house.parent.name = "another group";
                string[] renamed = Lines(LocalMapScene.Stands(Region));
                CollectionAssert.AreEquivalent(drawn, renamed, "the same building in the same place");

                var surface = new UnityEditor.SerializedObject(Object.FindAnyObjectByType<HiddenHarbours.Art.TerrainSplatSurface>());
                UnityEditor.SerializedProperty height = surface.FindProperty("_heightTexture"), paint = surface.FindProperty("_splatA");
                Object shore = height.objectReferenceValue;
                height.objectReferenceValue = paint.objectReferenceValue;
                surface.ApplyModifiedPropertiesWithoutUndo();
                CheckOnly(LocalMapScene.HeightLine);

                height.objectReferenceValue = shore;
                paint.objectReferenceValue = surface.FindProperty("_splatB").objectReferenceValue;
                surface.ApplyModifiedPropertiesWithoutUndo();
                CheckOnly(LocalMapScene.PaintLine);

                void CheckOnly(string line)
                {
                    string[] now = Lines(LocalMapScene.Stands(Region)), gone = drawn.Except(now).ToArray(), come = now.Except(drawn).ToArray();
                    Assert.AreEqual(1, gone.Length, string.Join("\n", gone));
                    Assert.AreEqual(1, come.Length, string.Join("\n", come));
                    StringAssert.StartsWith(line, gone[0]);
                    StringAssert.Contains("draw the local maps again", OutOfDate(Region, gone, come));
                }
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); }
        }

        [Test]
        public void ABuildWithoutTheOtherRegions_LeavesTheirMapsOut()
        {
            string[] files = System.IO.Directory.GetFiles(LocalMapBaker.Folder).Select(f => f.Replace('\\', '/')).Where(f => !f.EndsWith(".meta")).ToArray();
            System.Reflection.MethodInfo excluded = System.Type.GetType("HiddenHarbours.Tools.Editor.DemoPayload, HiddenHarbours.Tools.Editor", true).GetMethod("Excluded");
            string[] kept = files.Where(f => !(bool)excluded.Invoke(null, new object[] { f })).ToArray();
            CollectionAssert.AreEquivalent(files.Where(f => f.Contains("/StPeters")), kept);
            Assert.AreEqual(3, kept.Length, "her map, its picture and her bed");
        }

        /// <summary>One name on a map is one place. The chandlery on the main street stands there without a counter, so its sign has
        /// no words, and only the shop on the wharf road is called The Chandlery.</summary>
        [Test]
        public void NoTwoPlacesOfARegion_HaveNamesThatCouldBeMixedUp()
        {
            foreach (LocalMapDef map in Maps)
            {
                // A sign that stands on two sheets is one place.
                var places = map.Sheets.SelectMany(s => s.Signs).Where(s => s.Name.Length > 0).GroupBy(s => (s.Name, s.At)).Select(g => Plain(g.Key.Name)).ToArray();
                CollectionAssert.AllItemsAreUnique(places, map.Id);
            }
            LocalMapDef creek = Maps.Single(m => m.RegionId == "region.nine_mile_creek");
            Assert.AreEqual(1, creek.Sheets.SelectMany(s => s.Signs).Where(s => s.Name.Contains("Chandlery")).Select(s => s.At).Distinct().Count());
            LocalMapDef.Sign[] silent = creek.Sheets.SelectMany(s => s.Signs).Where(s => s.Name.Length == 0).ToArray();
            Assert.IsNotEmpty(silent, "the one on the main street still has its sign");
            Assert.IsTrue(silent.All(s => s.Number == 0 && s.Words.width == LocalMapSigns.Size), "no words, so no row in the list");

            string Plain(string name) => name.ToLowerInvariant().StartsWith("the ") ? name.ToLowerInvariant().Substring(4) : name.ToLowerInvariant();
        }

        /// <summary>The store's sign promises that one can buy something there today.</summary>
        [Test]
        public void OnlySellersAreDrawnAsStores()
        {
            string[] sellers = UnityEditor.AssetDatabase.FindAssets("t:SellerDef")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Economy.SellerDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)).DisplayName).ToArray();
            foreach (LocalMapDef.Sign sign in Maps.SelectMany(m => m.Sheets).SelectMany(s => s.Signs))
                if (sign.Kind == LocalPlaceKind.Store || sign.Kind == LocalPlaceKind.BoatYard) CollectionAssert.Contains(sellers, sign.Name);
            LocalPlaceKind Of(string name) => Maps.SelectMany(m => m.Sheets).SelectMany(s => s.Signs).First(s => s.Name == name).Kind;
            Assert.AreEqual(LocalPlaceKind.BoatYard, Of("Boatyard"));
            Assert.AreEqual(LocalPlaceKind.Store, Of("Hector's Barrel"));
        }

        /// <summary>Words on a map never touch a road, a path, a building, a deck, a cliff or the shore line. The picture itself is
        /// read: round each sign's words, just outside the ground that was wiped for them, there is no pen line but
        /// the sign's own.</summary>
        [Test]
        public void NoWordsTouchAnythingDrawn_OnAnyMap()
        {
            foreach (LocalMapDef map in Maps)
                foreach (LocalMapDef.Sheet sheet in map.Sheets)
                {
                    var picture = new Texture2D(2, 2);
                    picture.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(Resources.Load<Texture2D>(sheet.Picture))));
                    Color32[] px = picture.GetPixels32();
                    Object.DestroyImmediate(picture);
                    foreach (LocalMapDef.Sign sign in sheet.Signs)
                    {
                        Assert.Greater(sign.Words.width, 0, sign.Name);
                        if (sign.Number > 0) continue;      // a row of the list, which is laid over the drawing with its own frame
                        if (sign.Name.Length == 0) continue; // a sign without words stands close, as a number does
                        int lines = 0;
                        for (int y = sign.Words.yMin - LocalMapPainter.Bared; y < sign.Words.yMax + LocalMapPainter.Bared; y++)
                            for (int x = sign.Words.xMin - LocalMapPainter.Bared; x < sign.Words.xMax + LocalMapPainter.Bared; x++)
                            {
                                if (sign.Words.Contains(new Vector2Int(x, y))) continue;
                                Color32 c = px[y * sheet.Width + x];
                                if (c.r < 0x5a) lines++;      // ink or pencil
                            }
                        Assert.LessOrEqual(lines, 2, $"{map.Id}: '{sign.Name}' has a pen line against its words");
                        foreach (LocalMapDef.Sign other in sheet.Signs)
                            Assert.IsTrue(other.Name == sign.Name || !other.Words.Overlaps(sign.Words), sign.Name + " and " + other.Name);
                    }
                }
        }

        [Test]
        public void InACrowdedPlace_TheWordsStandFurtherOff_RatherThanOnARoad()
        {
            LocalMapPlan plan = Plan();
            for (int y = 10; y < 118; y += 9)
                plan.Ways.Add(new LocalMapWay { Kind = LocalMapWayKind.Lane, Width = 4f, Points = new[] { new LocalMapPoint(2, y), new LocalMapPoint(118, y) } });
            LocalMapPainter.Paint(plan, out string said);
            StringAssert.DoesNotContain("NO ROOM", said);
            Assert.GreaterOrEqual(plan.Signs[0].WordsX, 120, "out over the water, with a line");
        }

        [Test]
        public void ASignThatIsNotAlwaysTrue_IsAPictureOfItsOwn()
        {
            LocalMapPlan plan = Plan(), bare = Plan();
            plan.Signs[0].Live = "bed";
            bare.Signs.Clear();
            int[] drawn = LocalMapPainter.Paint(plan, out _), empty = LocalMapPainter.Paint(bare, out _);
            LocalMapSign s = plan.Signs[0];
            for (int y = s.WordsY; y < s.WordsY + s.WordsHeight; y++)
                for (int x = s.WordsX; x < s.WordsX + s.WordsWidth; x++)
                    Assert.AreEqual(empty[y * plan.Width + x], drawn[y * plan.Width + x], "its room is empty on the sheet");
            Assert.IsTrue(s.LivePixels.Any(p => p == 0x22303c), "and its words are in its own picture");
        }
        [Test]
        public void TheSamePlan_GivesTheSamePicture_AndAPlaceIsDrawnWhereItStands()
        {
            int[] first = LocalMapPainter.Paint(Plan(), out string said), again = LocalMapPainter.Paint(Plan(), out _);
            CollectionAssert.AreEqual(first, again);
            StringAssert.DoesNotContain("NO ROOM", said);
            // The hut's middle is at 60, 50 metres: pixel 60, 50 of a sheet drawn at a metre a pixel.
            Assert.AreEqual(0xa8654c, first[50 * 200 + 60], "a named building in the second ink");
            Assert.AreNotEqual(first[50 * 200 + 60], first[50 * 200 + 160], "bare water");
        }

        static LocalMapPlan Plan()
        {
            var plan = new LocalMapPlan { Width = 200, Height = 120, MetresPerPixel = 1f, Rise = new float[200 * 120], Ground = new LocalMapGround[200 * 120] };
            for (int i = 0; i < plan.Rise.Length; i++) plan.Rise[i] = i % 200 < 120 ? 3f : -3f;
            plan.Buildings.Add(new LocalMapShape
            {
                Name = "Hut", Named = true,
                Corners = new[] { new LocalMapPoint(55, 46), new LocalMapPoint(66, 46), new LocalMapPoint(66, 55), new LocalMapPoint(55, 55) },
            });
            plan.Signs.Add(new LocalMapSign { Kind = (int)LocalPlaceKind.Hall, Name = "Hut", At = new LocalMapPoint(60, 50) });
            return plan;
        }
    }
}