using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>Where one of the player's boats lies when the game knows no other place for her:</b> she was got since he
    /// last slept, the save is from before places were kept, or the kept place cannot be used. Everywhere else she
    /// lies where he left her (<see cref="BoatPlaceDto"/>). One asset per boat, or per
    /// seller's yard, in Resources/BoatHomes.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boats/Boat Home", fileName = "BoatHome")]
    public sealed class BoatHomeDef : ScriptableObject
    {
        public const string ResourcesFolder = "BoatHomes";

        [Tooltip("Stable id, append-only (boat_home.snake_case).")]
        public string Id = "boat_home.example";

        [Tooltip("The boat whose home this is.")]
        public BoatHullDef Hull;

        [Tooltip("More boats whose home it is too, by id: a seller's yard, where every boat he sells lies. Ids and not " +
                 "the boats themselves, so that this small asset does not pull every hull's picture into the game.")]
        public string[] AlsoHomeOf = Array.Empty<string>();

        [Tooltip("A named berth. Each boat then lies at it as it lays her, or in its deep water if she is too big for " +
                 "it, and the position and heading below are not used.")]
        public PlayerBerth Berth;

        [Tooltip("The region it is in (a RegionDef id).")]
        public string RegionId = "";

        [Tooltip("Her middle as she lies there, in the region's own metres. She must float or lie dry at every tide.")]
        public Vector2 Position;

        [Tooltip("The compass heading of her bow there: 0 = North, clockwise.")]
        [Range(0f, 360f)] public float HeadingDegrees;

        [Tooltip("She lies here before she is his too, because this is where she is sold.")]
        public bool LiesHereForSale;

        [Tooltip("Her bow line goes to TiedTo.")]
        public bool IsTied;

        [Tooltip("The point ashore her line goes to, in the region's own metres.")]
        public Vector2 TiedTo;

        /// <summary>The boat's stable id, or empty.</summary>
        public string BoatId => Hull != null ? Hull.Id ?? "" : "";

        /// <summary>Is this the home of the boat with this id?</summary>
        public bool IsHomeOf(string boatId)
        {
            if (string.IsNullOrEmpty(boatId)) return false;
            if (BoatId == boatId) return true;
            return AlsoHomeOf != null && Array.IndexOf(AlsoHomeOf, boatId) >= 0;
        }

        /// <summary>Her home as a place to lie.</summary>
        public BoatPlaceDto Place() => PlaceFor(Hull);

        /// <summary>The home as a place for <paramref name="hull"/> to lie.</summary>
        public BoatPlaceDto PlaceFor(BoatHullDef hull)
        {
            Vector2 at = Berth == null ? Position : Berth.Fits(hull) ? Berth.Centre(hull) : Berth.Roads;
            return new BoatPlaceDto
            {
                BoatId = hull != null ? hull.Id : "", RegionId = RegionId, X = at.x, Y = at.y,
                Heading = Berth == null ? HeadingDegrees : Berth.Heading,
                Lies = (int)(IsTied ? BoatLie.LineToTheGround : BoatLie.Loose), HeldX = TiedTo.x, HeldY = TiedTo.y,
            };
        }

        /// <summary>Null when it is whole; otherwise the first thing wrong.</summary>
        public string ValidationError()
        {
            if (Id == null || !Id.StartsWith("boat_home.", StringComparison.Ordinal) || Id.Length <= 10) return "Expected a boat_home.* id.";
            if (Hull == null && (AlsoHomeOf == null || AlsoHomeOf.Length == 0)) return "No boat.";
            if (RegionId == null || !RegionId.StartsWith("region.", StringComparison.Ordinal)) return "Expected a region.* id.";
            if (Berth != null && Berth.RegionId != RegionId) return "The berth is in another region.";
            foreach (string id in AlsoHomeOf ?? Array.Empty<string>())
                if (string.IsNullOrEmpty(id)) return "An empty line among the other boats.";
            return null;
        }
    }
}
