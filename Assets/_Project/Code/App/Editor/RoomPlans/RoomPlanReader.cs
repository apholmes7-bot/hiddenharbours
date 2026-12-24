#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    /// <summary>Reads the common room form into <see cref="RoomPlan"/>. It places nothing: no scene, no asset.</summary>
    public static class RoomPlanReader
    {
        public const string Folder = "docs/art/rigs/room-plans-1/plans";
        const int Form = 1;

        public static List<RoomPlan> ReadAll() =>
            Directory.GetFiles(Folder, "*.json").OrderBy(f => f, StringComparer.Ordinal).Select(ReadFile).ToList();

        public static RoomPlan ReadFile(string path) => Read(File.ReadAllText(path), path);

        public static RoomPlan Read(string text, string what)
        {
            Json j = Json.Parse(text, what);
            if (Need(j, "form", what).Int(what) != Form)
            {
                throw new FormatException($"{what} is not form {Form}.");
            }

            Json from = Need(j, "from", what), screen = Need(j, "screen", what);
            return new RoomPlan
            {
                Id = Text(j, "id"), Place = Text(j, "place"), Building = Text(j, "building"), Name = Text(j, "name"),
                Use = Text(j, "use"), Record = Text(j, "record"), Kit = Text(from, "kit"), Dialect = Text(from, "dialect"),
                Facing = Need(screen, "facing", what).Int(what), ScreenRight = Point(screen, "right"),
                ScreenDown = Point(screen, "down"), Size = Point(j, "size"), Ground = Point(j, "ground"),
                Floor = Number(j, "floor"), Storeys = Each(j, "storeys", StoreyOf),
            };
        }

        static RoomPlan.Storey StoreyOf(Json j)
        {
            Json lit = Need(j, "lit", "a storey"), sets = Need(j, "sets", "a storey");
            return new RoomPlan.Storey
            {
                Id = Text(j, "id"), Rise = Number(j, "rise"),
                Pictures = Each(j, "pictures", q => new RoomPlan.Picture
                {
                    File = Text(q, "file"), StripsFile = Text(q, "strips"), Size = Vector2Int.RoundToInt(Point(q, "size")),
                    Pivot = Point(q, "pivot"), PivotZ = Number(q, "pivotZ"),
                }),
                Strips = Each(j, "strips", q => new RoomPlan.Strip
                {
                    Id = Text(q, "id"), Picture = Has(q, "picture") ? q.Get("picture").Int("a strip") : 0,
                    Cell = CellOf(q), Pivot = Point(q, "pivot"), Near = Number(q, "near"),
                }),
                Outline = Each(j, "outline", q => q.Items.Select(PointOf).ToArray()),
                Rooms = Each(j, "rooms", q => new RoomPlan.Room
                {
                    Id = Text(q, "id"), Name = Text(q, "name"), Kind = Text(q, "kind"), Floor = Text(q, "floor"),
                    Wall = Text(q, "wall"), Areas = Each(q, "areas", RectOf),
                }),
                Partitions = Each(j, "partitions", q => new RoomPlan.Partition
                {
                    Rect = RectOf(q.Get("rect")), High = Number(q, "high"), Near = Number(q, "near"), Strip = Text(q, "strip"),
                }),
                Doorways = Each(j, "doorways", q => new RoomPlan.Doorway
                {
                    At = Point(q, "at"), Clear = Number(q, "clear"), AlongX = Text(q, "along") == "x",
                    Hatch = Text(q, "kind") == "hatch",
                }),
                Doors = Each(j, "doors", DoorOf),
                Windows = Each(j, "windows", q => new RoomPlan.Window
                {
                    Wall = Text(q, "wall"), At = Number(q, "at"), Width = Number(q, "width"), Sill = Number(q, "sill"),
                    Head = Number(q, "head"), Drawn = Yes(q, "drawn"),
                }),
                Stairs = Each(j, "stairs", q => new RoomPlan.Stair
                {
                    Rect = RectOf(q.Get("rect")), Foot = Point(q, "foot"), Rise = Number(q, "rise"), To = Text(q, "to"),
                }),
                Holes = Each(j, "holes", q => new RoomPlan.Hole { Rect = RectOf(q.Get("rect")), Arrive = Point(q, "arrive") }),
                FixedThings = Each(j, "fixed", q => new RoomPlan.Fixed
                {
                    What = Text(q, "what"), Rect = RectOf(q.Get("rect")), High = Number(q, "high"), Blocks = Yes(q, "blocks"),
                }),
                Rows = Each(j, "rows", RowOf), Places = Each(j, "places", SpotOf), Lamps = Each(j, "lamps", LampOf),
                LitEvening = Each(lit, "evening", q => q.Str("a lamp")), LitNight = Each(lit, "night", q => q.Str("a lamp")),
                Sets = sets.Fields.Select(f => SetOf(f.Key, f.Value)).ToList(),
                Festive = SetOf("festive", Need(j, "festive", "a storey")),
            };
        }

        static RoomPlan.ExtraSet SetOf(string name, Json j) => new RoomPlan.ExtraSet
        {
            Name = name, Note = Text(j, "note"),
            TakeAway = Has(j, "takeAway") ? Each(j, "takeAway", q => q.Str("a row")) : new List<string>(),
            Rows = Each(j, "rows", RowOf), Places = Each(j, "places", SpotOf), Lamps = Each(j, "lamps", LampOf),
        };

        static RoomPlan.Row RowOf(Json j) => new RoomPlan.Row
        {
            Id = Text(j, "id"), Kit = Text(j, "kit"), Key = Text(j, "key"), Name = Text(j, "name"), Way = Text(j, "way"),
            Options = Has(j, "options") ? j.Get("options").Compact() : null, Picture = Text(j, "picture"),
            Faces = Text(j, "faces"), Mount = Text(j, "mount"), On = Text(j, "on"),
            Frame = Has(j, "frame") ? j.Get("frame").Int("a frame") : 0, At = Point(j, "at"), Z = Number(j, "z"),
            High = Number(j, "high"), Near = Has(j, "near") ? Number(j, "near") : 0f, Rect = RectOf(j.Get("rect")),
            Blocks = Yes(j, "blocks"), Layer = LayerOf(Text(j, "layer")),
        };

        static RoomPlan.Layer LayerOf(string word)
        {
            switch (word)
            {
                case "floor": return RoomPlan.Layer.Floor;
                case "wall": return RoomPlan.Layer.Wall;
                case "stand": return RoomPlan.Layer.Stand;
                case "on": return RoomPlan.Layer.On;
                default: throw new FormatException($"'{word}' is not a layer.");
            }
        }

        static RoomPlan.Spot SpotOf(Json j) => new RoomPlan.Spot
        {
            Use = Text(j, "use"), On = Text(j, "on"), Faces = Text(j, "faces"), Pillow = Text(j, "pillow"),
            Room = Text(j, "room"), At = Point(j, "at"), Z = Has(j, "z") ? Number(j, "z") : 0f,
            Stand = Has(j, "stand") ? Point(j, "stand") : (Vector2?)null,
        };

        static RoomPlan.Lamp LampOf(Json j) => new RoomPlan.Lamp
        {
            Id = Text(j, "id"), At = Point(j, "at"), Z = Number(j, "z"), Drawn = Yes(j, "drawn"),
        };

        static RoomPlan.Door DoorOf(Json j)
        {
            Json line = Need(j, "line", "a door");
            return new RoomPlan.Door
            {
                Wall = Text(j, "wall"), Room = Text(j, "room"), At = Point(j, "at"), From = PointOf(line.Items[0]),
                To = PointOf(line.Items[1]), Clear = Number(j, "clear"), Drawn = Number(j, "drawn"),
                Shut = Yes(j, "shut"), Main = Yes(j, "main"),
            };
        }

        static RectInt CellOf(Json j)
        {
            int[] v = Need(j, "cell", "a strip").Items.Select(q => q.Int("a cell")).ToArray();
            return new RectInt(v[0], v[1], v[2], v[3]);
        }

        // ---- the small parts ------------------------------------------------------------------------------

        static Json Need(Json j, string key, string what) =>
            j?.Get(key) ?? throw new FormatException($"{what} has no '{key}'.");

        static bool Has(Json j, string key) => j.Get(key) != null && j.Get(key).Kind != Json.Of.Null;

        static bool Yes(Json j, string key) => Has(j, key) && j.Get(key).IsTrue;

        /// <summary>Null where the form says null, or says nothing.</summary>
        static string Text(Json j, string key) => Has(j, key) ? j.Get(key).Str(key) : null;

        /// <summary>NaN where the form says null: a height nobody measured.</summary>
        static float Number(Json j, string key)
        {
            Json v = Need(j, key, "an entry");
            return v.Kind == Json.Of.Null ? float.NaN : v.Float(key);
        }

        static Vector2 Point(Json j, string key) => PointOf(Need(j, key, "an entry"));

        static Vector2 PointOf(Json j) => new Vector2(j.Items[0].Float("x"), j.Items[1].Float("y"));

        static Rect RectOf(Json j) => Rect.MinMaxRect(j.Items[0].Float("x0"), j.Items[1].Float("y0"),
            j.Items[2].Float("x1"), j.Items[3].Float("y1"));

        static List<T> Each<T>(Json j, string key, Func<Json, T> read) =>
            Need(j, key, "an entry").Items.Select(read).ToList();
    }
}
#endif
