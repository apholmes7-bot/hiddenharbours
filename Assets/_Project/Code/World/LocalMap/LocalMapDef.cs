using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The paper map of one region</b>, drawn ahead of time from the region's own scene and kept as one small
    /// picture a sheet (<c>Local map</c> in the editor's menu draws it again). The notebook only shows it and puts
    /// the mark on it. Nothing here is typed by hand: draw the map again after the scene changes.
    /// </summary>
    public sealed class LocalMapDef : ScriptableObject
    {
        /// <summary>Where these are loaded from, under a Resources folder.</summary>
        public const string ResourcesFolder = "LocalMaps";

        /// <summary>One sign as it was drawn, kept so a check can hold it against the scene.</summary>
        [Serializable]
        public struct Sign
        {
            public LocalPlaceKind Kind;
            public string Name;
            /// <summary>Where the place itself stands, in world metres.</summary>
            public Vector2 At;
        }

        /// <summary>One sheet of paper. A small village has one; a long shore may need several.</summary>
        [Serializable]
        public struct Sheet
        {
            /// <summary>The picture's Resources key.</summary>
            public string Picture;
            /// <summary>The world point at the picture's lower left corner.</summary>
            public Vector2 Origin;
            public float MetresPerPixel;
            public int Width, Height;
            public Sign[] Signs;

            public Vector2 ToPicture(Vector2 world) => (world - Origin) / MetresPerPixel;

            public bool Holds(Vector2 world)
            {
                Vector2 p = ToPicture(world);
                return p.x >= 0f && p.y >= 0f && p.x < Width && p.y < Height;
            }
        }

        /// <summary>Stable id, <c>local_map.snake_case</c>. Append-only.</summary>
        public string Id;
        public string RegionId;
        public Sheet[] Sheets = Array.Empty<Sheet>();

        public static string KeyFor(string regionId) =>
            ResourcesFolder + "/" + (regionId ?? "").Replace("region.", "");
    }
}