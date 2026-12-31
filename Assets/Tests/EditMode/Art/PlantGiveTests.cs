using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>Who stands before and behind whom inside one patch, and how plants are pressed and spring back.</summary>
    public class PlantGiveTests
    {
        const string GivePath = "Assets/_Project/Data/Plants5/PlantGive_StPeters.asset";
        const string FieldPath = "Assets/_Project/Data/Plants5/StPetersPlantField.asset";

        static PlantBody Person(float x = 0, float y = 0) => new PlantBody
        { Foot = new Vector2(x, y), SortY = y, Nose = Vector2.up, HalfWidth = .2f, HalfPicture = .5f, Near = .13f, Cover = .69f };

        static PlantBody Quad(float compass)
        {
            var nose = new Vector2(Mathf.Sin(compass * Mathf.Deg2Rad), Mathf.Cos(compass * Mathf.Deg2Rad));
            return new PlantBody { Nose = nose, HalfWidth = .64f, HalfLength = 1.08f, HalfPicture = 1.3f, Near = .7f, Cover = .1f };
        }

        [Test] public void InOnePatch_NearerStalksCoverThePerson_FurtherOnesDoNot_AndNoneGrowsThroughTheFeet()
        {
            var b = Person(3, 5);
            Assert.That(PlantGiveMath.SideOf(b, new Vector2(3, 4.7f)), Is.EqualTo(PlantSide.InFront));
            Assert.That(PlantGiveMath.SideOf(b, new Vector2(3.3f, 5.3f)), Is.EqualTo(PlantSide.Behind));
            Assert.That(PlantGiveMath.SideOf(b, new Vector2(3.1f, 5.02f)), Is.EqualTo(PlantSide.Beneath));
        }

        [Test] public void ThePatchIsShared_WhileAnyOfItCouldBeOnBothSides()
        {
            var b = Person();
            Assert.That(PlantGiveMath.Shares(b, new Vector2(1, -.3f)), Is.True, "he stands in it");
            Assert.That(PlantGiveMath.Shares(b, new Vector2(0, 1)), Is.False, "wholly behind him: its own order is right");
            Assert.That(PlantGiveMath.Shares(b, new Vector2(0, -1.5f)), Is.False, "wholly before him: its own order is right");
            Assert.That(PlantGiveMath.Shares(b, new Vector2(4, 0)), Is.False, "too far aside to touch his picture");
        }

        [Test] public void EveryPatchFitsTheShareBox()
        {
            var field = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(FieldPath);
            foreach (var group in field.Groups)
            {
                Assert.That(group.DepthM * IsoGround.GroundDepthScale, Is.LessThan(PlantGiveMath.SiteDepth), group.name);
                foreach (var cell in group.Cells)
                    Assert.That(Mathf.Max(cell.Pivot.x, cell.Rect.width - cell.Pivot.x) / 32f, Is.LessThan(PlantGiveMath.SiteHalfWidth + .5f), group.name);
            }
        }

        [Test] public void AMachine_IsJudgedByHerFootprint_WhicheverWaySheFaces([Values(0, 30, 90, 135, 200, 315)] int compass)
        {
            var b = Quad(compass);
            Assert.That(PlantGiveMath.SideOf(b, new Vector2(.1f, .05f)), Is.EqualTo(PlantSide.Beneath));
            int before = 0, behind = 0;
            for (float x = -1.2f; x <= 1.2f; x += .1f)
            {
                // Up the screen across her: first the stalks before her, then what she stands on, then those behind.
                var last = PlantSide.InFront; bool changed = false;
                for (float y = -1.2f; y <= 1.2f; y += .02f)
                {
                    var side = PlantGiveMath.SideOf(b, new Vector2(x, y));
                    if (side == PlantSide.InFront) { Assert.That(last, Is.EqualTo(PlantSide.InFront), $"{x} {y}"); before++; }
                    if (side == PlantSide.Beneath) Assert.That(last, Is.Not.EqualTo(PlantSide.Behind), $"{x} {y}");
                    if (side == PlantSide.Behind) behind++;
                    changed |= side != last; last = side;
                }
                Assert.That(changed, Is.True);
            }
            Assert.That(before, Is.GreaterThan(500)); Assert.That(behind, Is.GreaterThan(500));
        }

        [Test] public void ThrownForward_SwingsBackPastUpright_AndSettles()
        {
            const float period = 1f, settle = .8f;
            Assert.That(PlantGiveMath.Swing(0, period, settle), Is.EqualTo(1).Within(1e-5f));
            Assert.That(PlantGiveMath.Swing(.5f, period, settle), Is.InRange(-.8f, -.3f), "the overshoot");
            Assert.That(PlantGiveMath.Swing(1, period, settle), Is.InRange(.1f, .5f), "and a smaller one forward");
            Assert.That(Mathf.Abs(PlantGiveMath.Swing(5, period, settle)), Is.LessThan(.01f), "settled");
        }

        [Test] public void ARunStirsMoreThanAWalk_AndAQuadMoreThanARun()
        {
            var give = AssetDatabase.LoadAssetAtPath<PlantGiveDef>(GivePath);
            float Throw(float speed, float weight) => PlantGiveMath.Throw(speed, weight, give.FullSpeed, give.SpeedCurve);
            float walk = Throw(2.5f, give.PersonWeight), run = Throw(5, give.PersonWeight), quad = Throw(8, give.MachineWeight);
            Assert.That(Throw(0, 1), Is.Zero);
            Assert.That(walk, Is.GreaterThan(.1f)); Assert.That(run, Is.GreaterThan(walk * 1.4f)); Assert.That(quad, Is.GreaterThan(run * 1.4f));
        }

        [Test] public void PressedGrowthRisesSlowly_AndAWheelsLineLastsLonger()
        {
            var give = AssetDatabase.LoadAssetAtPath<PlantGiveDef>(GivePath);
            Assert.That(PlantGiveMath.Pressed(0, 2), Is.EqualTo(1)); Assert.That(PlantGiveMath.Pressed(2, 2), Is.Zero);
            float last = 1;
            for (float t = 0; t <= 2; t += .05f) { float now = PlantGiveMath.Pressed(t, 2); Assert.That(now, Is.LessThanOrEqualTo(last)); last = now; }
            Assert.That(give.MachinePressSeconds, Is.GreaterThan(give.PersonPressSeconds * 2));
            Assert.That(give.PersonPressShare, Is.InRange(.1f, .6f), "feet part growth, wheels flatten it");
        }

        [Test] public void EveryLandPlantHasOneKind_AndOnlyTheTallBushesAreSolid()
        {
            var field = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(FieldPath);
            Assert.That(field.Give, Is.SameAs(AssetDatabase.LoadAssetAtPath<PlantGiveDef>(GivePath)));
            foreach (var species in field.Species)
            {
                int kinds = field.Give.Kinds.Count(k => k.Species.Contains(species.SpeciesKey));
                bool weed = species.Habitat == "fringe" || species.Habitat == "mid";
                Assert.That(kinds, Is.EqualTo(weed ? 0 : 1), species.SpeciesKey);
                if (!weed && field.Give.KindOf(species).Solid > 0) Assert.That(species.StandingHeightM, Is.GreaterThan(1.2f), species.SpeciesKey);
            }
        }

        [Test] public void NoPlantCoversAFaceOrAMachinesTop()
        {
            var give = AssetDatabase.LoadAssetAtPath<PlantGiveDef>(GivePath);
            Assert.That(give.CoversPersonTo, Is.LessThan(give.PersonHeight * .7f), "below the shoulders");
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleMeshDef"))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (mesh.HasCollider && mesh.ColliderMaxMeters.x > .4f) Assert.That(give.CoversMachineTo, Is.LessThan(mesh.ColliderMaxMeters.z), mesh.name);
            }
        }

        [Test] public void TheShadersNumbersAreTheCodes()
        {
            string law = File.ReadAllText("Assets/_Project/Art/Shaders/Include/PlantGive.hlsl");
            float Define(string name) => float.Parse(Regex.Match(law, "#define " + name + @" ([\d.]+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Define("MOVERS_N"), Is.EqualTo(PlantGiveMath.MaxMovers)); Assert.That(Define("WAY_N"), Is.EqualTo(PlantGiveMath.WayPoints));
            Assert.That(Define("SITE_HALF"), Is.EqualTo(PlantGiveMath.SiteHalfWidth)); Assert.That(Define("SITE_DEPTH"), Is.EqualTo(PlantGiveMath.SiteDepth));
            Assert.That(Define("SITE_RUNG"), Is.EqualTo(PlantGiveMath.SiteRung)); Assert.That(Define("HEIGHT_UP"), Is.EqualTo(PlantGiveMath.HeightUp));
            Assert.That(Define("GROUND_DEPTH"), Is.EqualTo(IsoGround.GroundDepthScale).Within(1e-5f));
        }
    }
}
