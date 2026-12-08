#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The restaurant's OPEN sign: a neon lit-sign record on a contemporary building (owner, 2026-12-06), drawn from the
    /// restaurant's day picture and the kit's glow sheet cut alike, under its own stable id; and the step that stands
    /// it over the placed restaurant, applied to the committed scene (owner, 2026-12-06).
    /// </summary>
    public class NmcRestaurantOpenSignTests
    {
        const string RestaurantDefPath = "Assets/_Project/Data/SetPieces/SetPiece_restaurant.asset";

        static LitSignDef Sign => NineMileCreekWharfLandSide.OpenSign();

        [Test]
        public void TheSignHasItsStableIdAndIsNeonOnAContemporaryBuilding()
        {
            Assert.That(Sign.Id, Is.EqualTo("sign.nmc_restaurant_open"));
            Assert.That(Sign.Style, Is.EqualTo(LitSignStyle.Neon));
            Assert.That(Sign.Era, Is.EqualTo(LitSignEra.Contemporary));
            Assert.That(Sign.StyleSuitsEra, Is.True, "the era rules must allow neon on this building");
        }

        [Test]
        public void TheRestaurantsRecordCarriesTheSameEraAndTheSignsColours()
        {
            var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(RestaurantDefPath);
            Assert.That(def.GameplayJson, Does.Contain("\"era\":\"contemporary\""));
            Assert.That(def.GameplayJson, Does.Not.Contain("\"era\":\"mid\""));
            object sign = DeckSidecarJson.AsArray(DeckSidecarJson.Member(DeckSidecarJson.Member(
                DeckSidecarJson.Parse(def.GameplayJson), "anchors"), "signs")).Single();
            Assert.That(DeckSidecarJson.String(DeckSidecarJson.Member(sign, "id")), Is.EqualTo(Sign.Id));
            string colour = DeckSidecarJson.String(DeckSidecarJson.AsArray(DeckSidecarJson.Member(sign, "colours")).Single());
            Assert.That(ColorUtility.TryParseHtmlString(colour, out Color tube), Is.True, colour);
            Assert.That(Sign.DominantColours, Has.Length.EqualTo(1));
            Assert.That((Color32)Sign.DominantColours[0], Is.EqualTo((Color32)tube), "the tube colour is the kit record's");
            string cast = DeckSidecarJson.String(DeckSidecarJson.Member(sign, "castColour"));
            Assert.That(ColorUtility.TryParseHtmlString(cast, out Color castColour), Is.True, cast);
            Assert.That((Color32)Sign.CastColour, Is.EqualTo((Color32)castColour), "the cast colour is the kit record's");
        }

        [Test]
        public void TheDayAndGlowPicturesShareRectAndPivot()
        {
            Assert.That(Sign.DaySprite, Is.Not.Null);
            Assert.That(Sign.GlowSprite, Is.Not.Null);
            Assert.That(Sign.DaySprite.name, Is.EqualTo("SetPiece_restaurant_0"));
            Assert.That(Sign.GlowSprite.name, Is.EqualTo("SetPiece_restaurant_glow_0"));
            Assert.That(Sign.GlowSprite.rect, Is.EqualTo(Sign.DaySprite.rect));
            Assert.That(Sign.GlowSprite.pivot, Is.EqualTo(Sign.DaySprite.pivot));
            Assert.That(Sign.GlowSprite.pixelsPerUnit, Is.EqualTo(Sign.DaySprite.pixelsPerUnit));
            Assert.That(LitSignSidecar.GlowMatchesDay(Sign.DaySprite, Sign.GlowSprite), Is.True);
        }

        [Test]
        public void TheSignIsInTheIdentityLedger()
        {
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(Sign, out string guid, out long _), Is.True);
            var ledger = DefIdentityLedger.Load();
            Assert.That(ledger.Types, Does.Contain(typeof(LitSignDef).FullName));
            var rows = ledger.Entries.Where(e => e.Id == Sign.Id).ToArray();
            Assert.That(rows, Has.Length.EqualTo(1));
            Assert.That(rows[0].Type, Is.EqualTo(typeof(LitSignDef).FullName));
            Assert.That(rows[0].Guid, Is.EqualTo(guid));
        }

        [Test]
        public void TheSignIsLitAtNightWhileOpenAndDarkByDay()
        {
            Assert.That(Sign.Schedule, Is.EqualTo(LitSignScheduleKind.OpeningHours));
            Assert.That(Sign.IsLit(12f, isNight: false), Is.False, "never by day");
            Assert.That(Sign.IsLit(22.5f, isNight: true), Is.True, "at night while open");
            Assert.That(Sign.IsLit(Sign.CloseHour + 0.5f, isNight: true), Is.False, "dark once closed");
        }

        [Test]
        public void TheCommittedScene_IsTheStepsPlan_ASecondPlanIsEmpty()
        {
            List<LayerPatch> patches = NineMileCreekWharfLandSide.PlanOpenSign(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), out _);
            Assert.That(patches, Has.Count.EqualTo(1));
            foreach (LayerPatch p in patches) Assert.IsTrue(p.IsEmpty, "the scene differs from the step's plan:\n" + p.Summary());
        }

        [Test]
        public void TheCommittedScene_StandsOneLitSignOnTheRestaurantsGroundPoint_BoundToTheRecord()
        {
            SceneYaml placed = SceneYaml.Parse(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath));
            Doc root = placed.RootNamed(NineMileCreekWharfLandSide.OpenSignRootName);
            Assert.That(root, Is.Not.Null, "the scene holds the sign's root");
            Doc[] signs = placed.Docs.Where(d => d.ClassId == 114 && d.IsScript("HiddenHarbours.Art.LitSign")).ToArray();
            Assert.That(signs, Has.Length.EqualTo(1), "one lit sign in the scene");
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(Sign, out string guid, out long _), Is.True);
            Assert.That(signs[0].Field("_def"), Does.Contain(guid));

            Doc go = placed.Get(signs[0].FieldRef("m_GameObject"));
            Assert.That(go.Field("m_Name"), Is.EqualTo(Sign.Id), "the sign's object carries the record's id");
            Vector3 at = ParseVec3(placed.TransformOf(go).Field("m_LocalPosition"));
            Vector2 restaurant = NineMileCreekWharfLandSide.RestaurantInScene(placed);
            Assert.That(((Vector2)at - restaurant).magnitude, Is.LessThan(0.5f / 32f), "the glow lies on the drawn tubes");
            Assert.That(((Vector2)at - NineMileCreekWharfLandSide.OpenSignAt()).magnitude, Is.LessThan(0.5f / 32f), "on the restaurant row's ground point");
        }
    }
}
#endif
