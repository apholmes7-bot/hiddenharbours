using System.Collections.Generic;
using System.IO;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The tavern's step throws a step's shadow (2026-12-20). The shell takes its sun shadow at run time from the sun
    /// caster rules; its pivot is the centre of its ground footprint, so the planked entry steps, drawn out below the
    /// front wall's foot, raked south like a wall-high slab and laid a dark rectangle across the road. The shell now
    /// names a cast floor at the wall's foot (<see cref="SunCastFloor"/>, stood by the named
    /// <see cref="StPetersTavernStepShadow"/>), the installer hands it to the shadow, and the shader casts nothing below
    /// it. The treads below the floor still receive the wall's shade like the adjoining path.
    /// Every caster that names no floor casts exactly as before.
    /// </summary>
    public class TavernStepShadowTests
    {
        readonly List<Object> _owned = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = _owned.Count - 1; i >= 0; i--) Object.DestroyImmediate(_owned[i]);
            _owned.Clear();
        }

        // ---- the pure map -----------------------------------------------------------------------------------

        [Test]
        public void TheFloor_IsInCasterHeightsBelowThePivot_AndNoFloorIsFarBelowAnyPicture()
        {
            Assert.That(SpriteShadow.CastFloorUpFrac(2f, 10f), Is.EqualTo(-0.2f).Within(1e-6f));
            Assert.That(SpriteShadow.CastFloorUpFrac(0f, 10f), Is.EqualTo(0f).Within(1e-6f));
            foreach (float none in new[] { float.PositiveInfinity, float.NaN, -1f })
                Assert.That(SpriteShadow.CastFloorUpFrac(none, 10f), Is.EqualTo(SpriteShadow.NoCastFloor), none.ToString());
            Assert.That(SpriteShadow.CastFloorUpFrac(2f, 0f), Is.EqualTo(SpriteShadow.NoCastFloor), "no height");
            // Far below any picture: a whole caster height under the pivot is -1, and no sprite is a thousand tall.
            Assert.That(SpriteShadow.NoCastFloor, Is.LessThan(-1000f));
        }

        [Test]
        public void AShadow_HasNoFloorUntilOneIsNamed_AndANegativeFloorIsNone()
        {
            var go = new GameObject("Caster");
            _owned.Add(go);
            var shadow = go.AddComponent<SpriteShadow>();
            Assert.That(float.IsPositiveInfinity(shadow.CastFloorBelowPivot), "a caster starts with no floor");
            shadow.CastFloorBelowPivot = 1.5f;
            Assert.That(shadow.CastFloorBelowPivot, Is.EqualTo(1.5f));
            shadow.CastFloorBelowPivot = -1f;
            Assert.That(float.IsPositiveInfinity(shadow.CastFloorBelowPivot), "a negative floor is no floor");
        }

        [Test]
        public void TheShader_ExcludesOnlyTheStandingPartOfTheShellFromItsOwnShade()
        {
            string shader = File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursSpriteShadow.shader");
            StringAssert.Contains("if (IN.upFrac < _ShadowCastFloor) discard;", shader,
                "The planks would project a wall-height shadow across the road.");
            StringAssert.Contains("float selfUpFrac = uvSelf.y * _ShadowUV.x + _ShadowUV.y;", shader,
                "Measure the receiving texel from the same pivot as the casting texel.");
            StringAssert.Contains("if (selfUpFrac >= _ShadowCastFloor &&", shader,
                "Excluding the whole sprite leaves a sunlit cutout on the steps in the wall's shade.");
        }

        // ---- the installer hands it over ------------------------------------------------------------------------

        SpriteRenderer Building(string name)
        {
            var texture = new Texture2D(16, 64);
            _owned.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 64), new Vector2(0.5f, 0.3f), 32f);
            sprite.name = name;
            _owned.Add(sprite);
            var go = new GameObject(name);
            _owned.Add(go);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = SortingBands.DecorBase;
            renderer.sprite = sprite;
            return renderer;
        }

        [Test]
        public void TheInstaller_GivesANamedFloorToItsShadow_AndNoneToABuildingThatNamesNone()
        {
            var rules = Object.Instantiate(Resources.Load<SunCasterRules>(nameof(SunCasterRules)));
            _owned.Add(rules);
            var hostGo = new GameObject("InstallerFixture");
            _owned.Add(hostGo);
            var host = hostGo.AddComponent<SunCasterInstaller>();
            host.Configure(rules);

            SpriteRenderer tavern = Building("StepHouse");
            tavern.gameObject.AddComponent<SunCastFloor>().Configure(0.5f);
            SpriteRenderer plain = Building("PlainHouse");

            SpriteShadow withFloor = host.Consider(tavern), without = host.Consider(plain);
            Assert.IsNotNull(withFloor, "a house casts");
            Assert.IsNotNull(without, "a house casts");
            Assert.That(withFloor.CastFloorBelowPivot, Is.EqualTo(0.5f), "the named floor reaches the shadow");
            Assert.That(float.IsPositiveInfinity(without.CastFloorBelowPivot), "a house that names no floor casts as before");
        }

        // ---- the tavern ------------------------------------------------------------------------------------------

        static GameObject TavernPrefab() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath)
            ?? throw new AssertionException("no tavern prefab at " + StPetersTavern.PrefabPath);

        [Test]
        public void TheTavernShell_NamesItsFrontWallsFoot_AsTheStepStandsIt()
        {
            GameObject tavern = TavernPrefab();
            var floor = tavern.GetComponent<SunCastFloor>();
            Assert.IsNotNull(floor, "the tavern shell names no cast floor; run the TavernStepShadow step");
            Assert.That(floor.MetresBelowPivot, Is.EqualTo(StPetersTavernStepShadow.MeasureFloor(tavern)).Within(1e-5f),
                "the floor is the door's threshold under the pivot, as measured");
            var interior = tavern.GetComponent<BuildingInterior>();
            float pixel = 1f / tavern.GetComponent<SpriteRenderer>().sprite.pixelsPerUnit;
            float floorY = tavern.transform.position.y - floor.MetresBelowPivot;
            Assert.That(floorY, Is.LessThanOrEqualTo(interior.DoorWorld.y + 1e-4f).And.GreaterThan(interior.DoorWorld.y - pixel),
                "the floor lies on the door's threshold, at most one art pixel under it and never above it");
            Assert.AreEqual(0, StPetersTavernStepShadow.RunPrefab(false, new StringBuilder()),
                "the step would still write to the prefab: it is not settled");
        }

        /// <summary>Below the floor the shell's picture is only the entry: its opaque texels there sit in a narrow run of
        /// columns through the door, while the row just above the floor is the whole front wall.</summary>
        [Test]
        public void BelowTheFloor_TheShellDrawsOnlyTheEntrySteps()
        {
            GameObject tavern = TavernPrefab();
            var shell = tavern.GetComponent<SpriteRenderer>();
            Sprite sprite = shell.sprite;
            float ppu = sprite.pixelsPerUnit;
            string path = Path.Combine(Directory.GetCurrentDirectory(), AssetDatabase.GetAssetPath(sprite.texture));
            var sheet = new Texture2D(2, 2);
            _owned.Add(sheet);
            Assert.IsTrue(sheet.LoadImage(File.ReadAllBytes(path)), "the shell sheet does not load: " + path);
            Rect cell = sprite.rect;
            float floorMetres = tavern.GetComponent<SunCastFloor>().MetresBelowPivot;
            int floorRow = Mathf.RoundToInt(sprite.pivot.y - floorMetres * ppu);   // rows below this cast nothing
            Assert.That(floorRow, Is.GreaterThan(0).And.LessThan((int)cell.height), "the floor is not inside the picture");
            float doorCol = sprite.pivot.x +
                            (tavern.GetComponent<BuildingInterior>().DoorWorld.x - tavern.transform.position.x) * ppu;

            // The columns with anything opaque in rows [fromRow, toRow) of the cell.
            HashSet<int> Columns(int fromRow, int toRow)
            {
                var cols = new HashSet<int>();
                for (int y = fromRow; y < toRow; y++)
                    for (int x = 0; x < (int)cell.width; x++)
                        if (sheet.GetPixel((int)cell.x + x, (int)cell.y + y).a > 0.5f) cols.Add(x);
                return cols;
            }

            HashSet<int> below = Columns(0, floorRow), wall = Columns(floorRow, floorRow + 1);
            Assert.That(below.Count, Is.GreaterThan(0), "nothing is drawn below the floor: the steps are gone?");
            Assert.That(wall.Count, Is.GreaterThan(3 * below.Count),
                $"the row on the floor ({wall.Count} columns) is not the whole front wall over the steps ({below.Count} columns below it)");
            Assert.That(below.Contains(Mathf.FloorToInt(doorCol)), "what is drawn below the floor is not under the door");
        }
    }
}
