using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>Read the rig directly so that the import and the placement share one contract.</summary>
    public static partial class NmcOutskirtsLayer
    {
        public const string Rig = "docs/art/rigs/nmc-outskirts-1/";
        public const string Art = "Assets/_Project/Art/Sprites/NmcOutskirts/";
        static JObject Plan => JObject.Parse(File.ReadAllText(Rig + "bake/outskirts.json"));
        static Vector2 Pair(JToken p) => new Vector2((float)p[0], (float)p[1]);
        static string NameOf(JToken p) => Path.GetFileNameWithoutExtension((string)p["file"]);
        public static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png")
            ?? throw new InvalidDataException("Missing outskirts sprite " + name);

        public static IEnumerable<(string name, Vector2 size, Vector2 pivot)> Pictures()
        {
            foreach (var p in Plan.Descendants().OfType<JObject>().Where(p => p["file"] != null))
            {
                Vector2 top = Pair(p["pivotPx"]);
                yield return (NameOf(p), new Vector2((int)p["w"], (int)p["h"]), new Vector2(top.x, (int)p["h"] - top.y));
            }
        }

        public static IEnumerable<(string name, float front, Sprite day)> Buildings()
        {
            foreach (var p in ((JObject)Plan["buildings"]).Properties())
                yield return (p.Name, (float)p.Value["frontM"], Load(NameOf(p.Value["day"])));
        }

        internal static List<(string id, Vector2 offset)> ShopLamps(string key) =>
            Plan["buildings"][key]["lamps"].Select(l => ((string)l["id"], Pair(l["atM"]))).ToList();

        public static IEnumerable<(string id, Vector2 drawn, Vector2 offset, float height)> Lamps()
        {
            foreach (var b in ((JObject)Plan["buildings"]).Properties().Select(p => p.Value))
                foreach (var l in b["lamps"])
                    yield return ((string)l["id"], Vector2.Scale(Pair(l["px"]) - Pair(b["day"]["pivotPx"]),
                        new Vector2(1, -1)) / 32, Pair(l["atM"]), (float)l["heightM"]);
        }

        public static IEnumerable<(string name, Rect foot)> Feet()
        {
            foreach (var p in ((JObject)Plan["groups"]).Properties())
                foreach (var foot in FeetOf(p.Value)) yield return (p.Name, foot);
        }

        static IEnumerable<Rect> FeetOf(JToken group)
        {
            var points = (JArray)group["colliderWorld"];
            for (int i = 0; i < points.Count; i += 2)
                yield return new Rect(Pair(points[i]), Pair(points[i+1]) - Pair(points[i]));
        }
    }
}
