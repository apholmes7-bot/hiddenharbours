using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    public static partial class RicePointLayer
    {
        public static void VerifyRefresh()
        {
            Apply();
            var path = RicePointBuilder.LoadPlan().ScenePath;
            var saved = File.ReadAllBytes(path);
            Apply();
            if (!saved.SequenceEqual(File.ReadAllBytes(path)))
                throw new InvalidDataException("Rice Point refresh changed on the second pass.");
            Debug.Log("RPT: identical second refresh");
        }

        [MenuItem("Hidden Harbours/Rice Point/Refresh working coast")]
        public static void Apply()
        {
            var plan = RicePointBuilder.LoadPlan();
            var scene = EditorSceneManager.OpenScene(plan.ScenePath);
            var root = Child(scene.GetRootGameObjects().Single(o => o.name == "LandRegion").transform,
                Root, Vector2.zero).transform;
            Place(root, "Harbour", "wharf");
            if (!File.Exists(VisualPath) || !File.Exists(MeshPath)) BakeWreck();
            RicePointWrecks.Ensure(scene, plan);
            Place(root, "Shore", "beached_trawler");
            Place(root, "Harbour", "harbour_works");
            Place(root, "Landing", "fish_landing");
            Place(root, "Road", "road_in");
            Place(root, "Point", "point_ledges");
            PlaceRoads(root.parent, plan);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(plan.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("RPT: refreshed " + root.GetComponentsInChildren<SpriteRenderer>(true).Length + " pictures");
        }

        static void Place(Transform root, string group, string key)
        {
            var record = AssetDatabase.LoadAssetAtPath<KeySceneDef>(Records + key + ".asset");
            var parent = Child(root, record.Id, Vector2.zero).transform;
            var pieces = Load(group, out var rows);
            if (group == "Landing")
            {
                // The yard gear shares the works' bake, but belongs to the landing record.
                var harbour = Load("Harbour", out var shared);
                foreach (var item in harbour) pieces.Add(item.Key, item.Value);
                rows.AddRange(shared);
            }
            var settings = Read(Settings);
            var placed = new HashSet<string>();
            foreach (var row in rows.Where(r => r.Get("scene").Text == record.Id))
            {
                string id = row.Get("id").Text;
                var source = record.Pieces.Single(p => p.Id == id);
                if (Vector2.Distance(source.At, At(row)) > .002f || !placed.Add(id))
                    throw new InvalidDataException("Stale placement " + id);
                var offset = settings.Get("offsets").Get(id);
                var go = Child(parent, id, At(row) + (offset == null ? Vector2.zero : XY(offset)));
                if (id == "fender.rpt_face")
                    HangFenders(go.transform, "RicePointFace");
                else if (row.Get("run")?.Kind == Json.Of.Object)
                    Run(go, row, pieces);
                else
                {
                    var piece = pieces[row.Get("sprite").Text];
                    if (piece.Layer == "overhead")
                        go.transform.localPosition += Vector3.up * (source.Z -
                            record.Pieces.Single(p => p.Id == source.MountHost).Z) * IsoGround.HeightScale;
                    Draw(go, piece, Number(piece.Info.Get("sort").Get("southEdgeM")));
                    Fit(go, piece, settings);
                    if (group == "Shore")
                    {
                        if (piece.Layer == "ground") CutAtWater(go, source.Z);
                        // The fallen mast, plates and ladder have a ground-contact
                        // pivot. The non-solid sand bank keeps its snow material.
                        else if (piece.Layer == "raised" && piece.Info.Get("walk").Text == "solid")
                            Ensure<TidalFaceWaterline>(go).Configure(go.transform.position.y, source.Z);
                    }
                }
            }
            if (key == "wharf")
            {
                HangFenders(Child(parent, "fender.rpt_end", parent.Find("crib.rpt_end").localPosition).transform,
                    "RicePointEnd");
                foreach (var post in settings.Get("posts").Items)
                    Post(parent, post.Get("id").Text, At(post), settings);
            }
            foreach (var p in record.Pieces)
            {
                if (p.Piece == "lampPole")
                {
                    if (key != "wharf") Post(parent, p.Id, p.At, settings);
                    placed.Add(p.Id);
                }
                else if (!placed.Contains(p.Id) && Reference(parent, p)) placed.Add(p.Id);
            }
            record.Placed = true;
            record.PlacementIds = record.Pieces.Where(p => placed.Contains(p.Id)).Select(p => p.Id).ToArray();
            EditorUtility.SetDirty(record);
        }

        static void HangFenders(Transform parent, string key)
        {
            var run = AssetDatabase.LoadAssetAtPath<WharfFenderRunDef>(
                "Assets/_Project/Data/Regions/Fenders/FenderRun_" + key + ".asset");
            if (!run || run.RegionScene != parent.gameObject.scene.name)
                throw new InvalidDataException("Missing or foreign fender run: " + key);
            var art = WharfFenderBaker.FaceArtFor(run.ArtKey);
            string prefix = "Fender_" + run.Id.Substring(run.Id.IndexOf('.') + 1) + "_";
            for (int i = 0; i < run.HangerXs.Length; ++i)
            {
                // Keep the original timber tiles' scene IDs when fitting the tyre strings.
                var tile = parent.Find("tile_" + i);
                if (tile) tile.name = prefix + i;
                float x = run.HangerXs[i], lip = run.LipYAt(x);
                var go = Child(parent, prefix + i, new Vector2(x, lip) - (Vector2)parent.position);
                var sr = Ensure<SpriteRenderer>(go);
                sr.sprite = art.Sprite;
                sr.sortingOrder = Deck + 2;
                var face = Ensure<TidalFaceWaterline>(go);
                face.Configure(lip, run.DeckElevationMetres);
                face.ConfigureHeight(art.Height, art.MinimumLocalZ, art.HeightRange, -run.DeckElevationMetres);
            }
        }

        static void CutAtWater(GameObject go, float elevation)
        {
            float foot = go.GetComponent<SpriteRenderer>().bounds.min.y;
            Ensure<TidalFaceWaterline>(go).Configure(foot, elevation);
        }

        static void Run(GameObject go, Json row, Dictionary<string, Piece> pieces)
        {
            var run = row.Get("run");
            var tiles = row.Get("tiles").Items;
            bool deck = row.Get("layer").Text == "deck";
            if (tiles.Count != (int)(Number(run.Get("tiles")) / Number(run.Get("every"))) || tiles.Count < 2)
                throw new InvalidDataException("Incomplete " + go.name);
            for (int i = 0; i < tiles.Count; i++)
            {
                Json tile = tiles[i];
                if (Number(tile.Get("k")) != i) throw new InvalidDataException(go.name);
                var piece = pieces[tile.Get("sprite").Text];
                Vector2 at = At(tile);
                var part = Child(go.transform, "tile_" + i, at - At(row));
                Draw(part, piece, 0);
                if (deck) continue;
                var face = Ensure<TidalFaceWaterline>(part);
                face.Configure(at.y, Number(tile.Get("z")));
                var lip = tile.Get("lip").Items;
                if (lip.Count == 2)
                {
                    Vector2 d = XY(lip[1]) - XY(lip[0]);
                    face.ConfigureLine(at.x, d.y / d.x);
                }
                else part.GetComponent<SpriteRenderer>().sortingOrder = Deck - 1;
            }
            if (!deck) return;
            Vector2 a = At(tiles.First()), b = At(tiles.Last());
            Vector2 axis = (b - a).normalized;
            var w = XY(run.Get("w"));
            Vector2 half = axis * (Number(run.Get("L")) / 2);
            Vector2 side = Vector2.Perpendicular(axis);
            var polygon = new[] { a - half + w.x * side, b + half + w.x * side,
                b + half + w.y * side, a - half + w.y * side };
            Ensure<NmcWharfWalkSurface>(go).ConfigureAtGrade(go.name, polygon, a, b,
                Number(tiles.First().Get("z")), Number(tiles.Last().Get("z")));
        }

        static bool Reference(Transform parent, KeyScenePiece p)
        {
            string path;
            switch (p.Piece)
            {
                case "prop.wharf_ladder_nmc": path = "Wharf/Fenders/SetPiece_wharfLadderNmc"; break;
                case "mailbox": case "clothesline": case "picketFence":
                    path = "NineMileCreek/Shore/NmcShore_" + p.Piece + "_1"; break;
                case "vegRows": path = "Yard/Yard_vegRows"; break;
                case "NetFloat": case "RopeScrap": case "Driftwood":
                    path = "Shore/FindsIso/" + p.Piece + "_dry"; break;
                case "standpipe": path = "Utility/standpipe"; break;
                case "pump_sSingle_diesel": path = "FuelStorage/Iso/" + p.Piece; break;
                case "netFrame": case "netReel": case "woodStack": case "bench":
                case "pallet": case "weighScale":
                case "toteStack": case "crateStack": case "trawlDoor": case "netPile":
                    path = "Wharf/Decor/" + p.Piece; break;
                default: return false;
            }
            var go = Child(parent, p.Id, p.At);
            var sr = Ensure<SpriteRenderer>(go);
            sr.sprite = Picture(Art + path + ".png", SetPieceDef.FrameForRigDir(p.Dir));
            if (p.Piece == "prop.wharf_ladder_nmc")
            {
                sr.sortingOrder = Deck + 2;
                Ensure<TidalFaceWaterline>(go).Configure(p.At.y, p.Z);
                var kit = AssetDatabase.LoadAssetAtPath<SetPieceDef>("Assets/_Project/Data/SetPieces/SetPiece_wharfLadderNmc.asset");
                var kind = AssetDatabase.LoadAssetAtPath<WharfLadderDef>("Assets/_Project/Data/Regions/Ladders/WharfLadder_Galvanised.asset");
                var ladder = Ensure<WharfLadder>(go);
                ladder.Configure(p.Id, p.Z, Mathf.Repeat(-45f * p.Dir, 360), kind.RungMetres, kind.StandoffMetres);
                ladder.ConfigureKind(kind, kit.BoundsMax.z - kit.BoundsMin.z);
            }
            else if (path.StartsWith("Shore/FindsIso/", StringComparison.Ordinal))
            {
                sr.sortingOrder = SortingBands.WharfDeckMin;
                CutAtWater(go, p.Z);
            }
            else
            {
                Sort(go, 0);
                Ensure<SpriteShadow>(go);
            }
            return true;
        }
    }
}
