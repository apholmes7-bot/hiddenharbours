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
            /// <summary>Its words and small drawing on the picture, in pixels from the lower left corner.</summary>
            public RectInt Words;
            /// <summary>On a crowded sheet its number, with the words in the sheet's list; zero where they stand by the place.</summary>
            public int Number;
            /// <summary>Where that number stands on the picture, so it can be shown again beside a mark that hides it.</summary>
            public RectInt Tag;

            [Header("Only for a sign that is not always true")]
            /// <summary>The bed it names. It is shown only while the player sleeps there.</summary>
            public string BedId;
            /// <summary>Its own small picture, laid on the sheet at <see cref="Area"/> while it is true.</summary>
            public string Picture;
            public RectInt Area;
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
        /// <summary>The region's name, written at the head of the page.</summary>
        public string Title;
        public Sheet[] Sheets = Array.Empty<Sheet>();

        /// <summary>Written the way every other file of a region is, <c>region.rice_point</c> as <c>RicePoint</c>, because a
        /// build with fewer regions leaves the others' files out by that name.</summary>
        public static string FileFor(string regionId)
        {
            var name = new System.Text.StringBuilder();
            foreach (string word in (regionId ?? "").Replace("region.", "").Split('_'))
                if (word.Length > 0) name.Append(char.ToUpperInvariant(word[0])).Append(word, 1, word.Length - 1);
            return name.ToString();
        }

        public static string KeyFor(string regionId) => ResourcesFolder + "/" + FileFor(regionId);
    }
}