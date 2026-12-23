using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    /// <summary>Refresh only Rice Point's exterior layer. Keep scene object IDs across refreshes.</summary>
    public static partial class RicePointLayer
    {
        const string Art = "Assets/_Project/Art/Sprites/";
        const string Kit = "docs/art/rigs/rice-point-kit/";
        const string Records = "Assets/_Project/Data/KeyScenes/KeyScene_rpt_";
        public const string Root = "RicePointExteriors";
        const int Deck = SortingBands.WharfDeckMin + 3;

        static Json Read(string path) => Json.Parse(File.ReadAllText(path), path);
        static float Number(Json n) => n.Float("Rice Point");
        static Vector2 XY(Json n) => new(Number(n.Items[0]), Number(n.Items[1]));
        static Vector2 At(Json row) => XY(row.Get("at"));

        static GameObject Child(Transform parent, string id, Vector2 local)
        {
            var t = parent.Find(id);
            if (!t)
            {
                t = new GameObject(id).transform;
                t.SetParent(parent, false);
            }
            t.localPosition = local;
            return t.gameObject;
        }

        static T Ensure<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

        static Sprite Picture(string path, int facing = 0)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            if (sprites.Length == 0) throw new InvalidDataException(path);
            return sprites[facing % sprites.Length];
        }

        static Sprite Checked(string dir, Json spec, string field)
        {
            string path = dir + spec.Get(field).Text;
            var s = Picture(path);
            Vector2 size = new(Number(spec.Get("w")), Number(spec.Get("h")));
            Vector2 pivot = XY(spec.Get("pivotPx"));
            pivot.y = size.y - pivot.y;
            if (s.rect.size != size || Vector2.Distance(s.pivot, pivot) > .01f ||
                s.texture.filterMode != FilterMode.Point || s.pixelsPerUnit != 32)
                throw new InvalidDataException("Check sprite rect, pivot, PPU and filter: " + path);
            return s;
        }

        sealed class Piece
        {
            public Sprite Day, Glass;
            public Json Info;
            public string Layer => Info.Get("layer").Text;
        }

        static Dictionary<string, Piece> Load(string group, out List<Json> rows)
        {
            string dir = Art + "RicePoint/" + group + "/";
            Json manifest = Read(dir + "rpt" + group + ".today.json");
            var pieces = new Dictionary<string, Piece>();
            foreach (var spec in manifest.Get("sprites").Items)
            {
                string key = spec.Get("name").Text;
                var info = Read(Kit + spec.Get("sidecar").Text);
                if (info.Get("key").Text != key) throw new InvalidDataException(key);
                pieces.Add(key, new Piece {
                    Day = Checked(dir, spec, "file"),
                    Glass = spec.Get("night")?.Kind != Json.Of.String ? null : Checked(dir, spec, "night"),
                    Info = info
                });
            }
            rows = manifest.Get("rows").Items;
            return pieces;
        }

        static void Draw(GameObject go, Piece piece, float sortOffset)
        {
            var sr = Ensure<SpriteRenderer>(go);
            sr.sprite = piece.Day;
            switch (piece.Layer)
            {
                case "ground": sr.sortingOrder = SortingBands.WharfDeckMin; break;
                case "face": sr.sortingOrder = Deck - 2; break;
                case "deck":
                    sr.sortingOrder = Deck;
                    // Undo only the plan foreshortening. One source pixel of overlap hides
                    // independent nearest-neighbour rounding along the diagonal joins.
                    var size = sr.sprite.rect.size;
                    go.transform.localScale = new Vector3(1 + 1 / size.x,
                        (1 + 1 / size.y) / IsoGround.GroundDepthScale, 1);
                    break;
                case "deckFlat": sr.sortingOrder = Deck + 1; break;
                case "overhead": sr.sortingOrder = SortingBands.AboveDecor; break;
                case "raised":
                    Sort(go, sortOffset);
                    if (piece.Info.Get("walk").Text == "solid")
                    {
                        // Static pieces such as the truck dock must obey the same exclusions as the
                        // installer. A refresh also has to retire a caster saved by an older layer.
                        var rules = Resources.Load<SunCasterRules>(nameof(SunCasterRules));
                        if (!rules) throw new InvalidDataException("Missing SunCasterRules");
                        if (!rules.IsExcludedArt(sr)) Ensure<SpriteShadow>(go);
                        else if (go.TryGetComponent<SpriteShadow>(out var stale))
                            UnityEngine.Object.DestroyImmediate(stale);
                    }
                    break;
                default: throw new InvalidDataException(piece.Layer);
            }
            var walls = piece.Info.Get("colliders").Items;
            if (walls.Count == 0) return;
            var solid = Ensure<PolygonCollider2D>(go);
            solid.pathCount = walls.Count;
            for (int i = 0; i < walls.Count; i++)
                solid.SetPath(i, walls[i].Get("pts").Items.Select(XY).ToArray());
        }

        static void Sort(GameObject go, float offset)
        {
            Ensure<YSortSprite>(go).SortPivotYOffset = offset;
            go.GetComponent<SpriteRenderer>().sortingOrder = YSortSprite.OrderFor(
                go.transform.position.y + offset, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
        }
    }
}
