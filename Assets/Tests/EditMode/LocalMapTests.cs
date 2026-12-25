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