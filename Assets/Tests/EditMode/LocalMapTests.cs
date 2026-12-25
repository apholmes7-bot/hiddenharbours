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