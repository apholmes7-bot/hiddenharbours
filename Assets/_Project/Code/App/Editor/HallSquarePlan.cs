using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    // The artist's plan is the source of placement positions, including reserved tree sites.
    public sealed class HallSquarePlan
    {
        const string Path = HallSquareSheets.Source + "st-peters-village-1.plan.json";
        public readonly Json Data = Json.Parse(File.ReadAllText(Path), Path);
        public readonly Dictionary<string, HallSquareSheets.Sheet> Sheets =
            HallSquareSheets.Read().ToDictionary(s => s.name);
        public static List<Json> Stations => Json.Parse(File.ReadAllText(HallSquareSheets.Source +
            "stations.json"), "Hall Square stations").Items;

        public List<Json> Rows(string field) => Data.Get(field).Items;
        public Json Row(string field, string key) => Rows(field).Single(r => r.Get("id").Text == key);
        public static Vector2 Point(Json a) => new Vector2(a.Items[0].Float("x"), a.Items[1].Float("y"));
        public static Vector2 At(Json row) => Point(row.Get("at"));
        public static Vector2[] Line(Json points) => points.Items.Select(Point).ToArray();

        public static string Key(Json row)
        {
            var art = row.Get("art");
            if (art.Has("game")) return null;
            string id = row.Get("id").Text;
            string piece = art.Get("piece")?.Text ?? art.Get("house")?.Text ?? art.Get("yard").Text;
            var options = art.Get("o");
            int facing = (row.Get("cell") ?? art.Get("cell"))?.Int("cell") ?? 4;
            string kind = piece switch
            {
                "islandHall" => "islandHall_tired",
                "fogBell" => "fogBell_worn",
                "fuelShedShut" => "fuelShed_worn",
                "leanTo" => id == "harbour_gable_leanTo" ? "leanTo_harbourGable" : "leanTo_cream",
                "stormPorch" => "stormPorch_sage",
                "backKitchen" => "backKitchen_redSaltbox",
                "flowerBorder" or "beanPoles" => piece + "_summer",
                "kitchenGarden" => options.Get("crop").Text + "_" + options.Get("stage").Text,
                "seesaw" => "seesaw_level",
                "horseshoePit" when options != null => "horseshoePit_shoes",
                "gateLeaf" => "gate_" + options.Get("kind").Text + "_open",
                _ => piece
            };
            if (piece == "basket") return options?.Get("crop")?.Text == "cabbage" ?
                "Yard_basket_cabbage" : "Yard_basket_potato";
            if (piece == "stool") return "Yard_stool";
            return (row.Has("group") ? "Yard_" : "Village_") + kind + "_d" + facing;
        }

        public static Sprite Load(string key)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(HallSquareSheets.Root + key + ".png");
            return sprite != null ? sprite : throw new InvalidDataException("Missing baked cell " + key);
        }

        public static Sprite SpriteFor(Json row)
        {
            var art = row.Get("art");
            if (!art.Has("game")) return Load(Key(row));
            string path = art.Get("game").Text;
            var cell = art.Get("cell");
            if (cell == null || cell.Kind == Json.Of.Null) return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .SingleOrDefault(s => s.name.EndsWith(cell.Text, StringComparison.Ordinal))
                ?? throw new InvalidDataException(path + " missing " + cell.Text);
        }
    }
}
