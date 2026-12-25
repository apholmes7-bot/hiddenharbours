using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The St Peters dory is drawn from sea level (director, 2026-12-03). From the landing deck's datum
    /// (5.354 m, above every tide) her picture always drew 2.4 m to 5.8 m south of her plan, under the deck
    /// she lay behind, and it was gone once she was rowed along the north face. Drawn from sea level at low
    /// water her picture sinks south over the deck's rect, so the pier now sorts her by her length rather
    /// than her root: a hull whose stern is still behind the deck stays behind it as her root passes the head.
    /// </summary>
    public sealed class StPetersDoryBerthPictureTests
    {
        private static Rect Pier => StPetersWharf.WholeFootprint();

        [Test]
        public void TheDory_IsDrawnFromSeaLevel_AndTheArrivalKeepsTheDeckDatum()
        {
            Assert.AreEqual(0f, StPetersBuilder.DoryPictureDatumElevation, "sea level, as every other region");
            string dock = File.ReadAllText("Assets/_Project/Code/App/Editor/StPetersLayerRefresh.Dock.cs");
            StringAssert.Contains("_bakedWaterlineElevation: \" + F(StPetersBuilder.DoryPictureDatumElevation)", dock,
                "the refresh that writes her HullTideRide writes the sea-level datum");
            StringAssert.Contains("string datum = F(StPetersLandingLayout.DatumElevation);", dock,
                "the arrival boat at the south face keeps the deck datum: from sea level she rises onto the planks");
        }

        [Test]
        public void AHullNorthOfThePier_IsBehindIt_WhileAnyOfHerLengthIsBetweenItsEnds()
        {
            float half = StPetersBuilder.DoryLengthMetres * 0.5f;
            float northOfIt = StPetersBuilder.DoryMooredY;

            Assert.IsTrue(StPetersPierBoatSorting.Behind(Pier, StPetersBuilder.DoryMooredPos, half), "moored, she is behind it");

            Vector2 rootPastTheHead = new Vector2(Pier.xMax + half * 0.5f, northOfIt);
            Assert.IsFalse(StPetersPierBoatSorting.Behind(Pier, rootPastTheHead),
                "the precondition: measured at her root she is past the pier head");
            Assert.IsTrue(StPetersPierBoatSorting.Behind(Pier, rootPastTheHead, half),
                "her stern still lies behind the deck, so she sorts behind it: drawn over the planks otherwise");

            Vector2 clearEast = new Vector2(Pier.xMax + half + 0.1f, northOfIt);
            Assert.IsFalse(StPetersPierBoatSorting.Behind(Pier, clearEast, half), "wholly past the head");
            Vector2 south = new Vector2(Pier.center.x, Pier.yMin - 2f);
            Assert.IsFalse(StPetersPierBoatSorting.Behind(Pier, south, half), "south of the pier she is in front");
        }

        [Test]
        public void HerReach_IsHerOutlinesWidestCorner_EastAndWest()
        {
            float half = StPetersBuilder.DoryLengthMetres * 0.5f, beam = StPetersBuilder.DoryHalfBeamMetres;
            var alongTheFace = HullFootprint.FromBowDirection(Vector2.zero, Vector2.left, half * 2f, beam);
            var headingNorth = HullFootprint.FromBowDirection(Vector2.zero, Vector2.up, half * 2f, beam);

            Assert.AreEqual(half, StPetersPierBoatSorting.HalfExtentX(alongTheFace), 1e-4f);
            Assert.AreEqual(beam, StPetersPierBoatSorting.HalfExtentX(headingNorth), 1e-4f);
        }
    }
}
