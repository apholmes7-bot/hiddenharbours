using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using static HiddenHarbours.Tests.EditMode.NineMileCreekLiveGround;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The shore estates as they are walked and driven. A clipped hedge and a planted bed are drawn at their own row's
    /// length and depth, so their solid is that drawn box and nothing more (a 2.8 m hedge once carried a 20 m wall, a
    /// 33.6 m one stopped 7 m short of its end); and every estate drive, court, path and walk the creek's road network
    /// lays for the south shore houses runs clear of every solid the scene loads, except the contacts named in
    /// <see cref="Waiting"/>, each with the reason it stands. A new contact fails, and so does a named one that has
    /// gone, so the list is kept true. The wholesalers' keepers walk home through nothing solid.
    /// </summary>
    public sealed class NmcShoreDrivesAndHedgesTests
    {
        const string ManifestPath = "Assets/_Project/Art/Sprites/NineMileCreek/Shore/nmcShore.today.json";
        const string SidecarFolder = "docs/art/rigs/nmc-shore-kit/";
        const string EstateLots = "lots.south_shore_houses";
        static readonly string[] SizedPieces = { "hedge", "gardenBed" };

        /// <summary>The drawn box and the placed collider agree to the millimetre.</summary>
        const float Placed = 0.001f;
        /// <summary>The picture is the drawn box plus its soft edge: within half a metre of it end to end.</summary>
        const float PictureSlack = 0.5f;
        /// <summary>Sweep stations along a route's centre line, as the scene route tests sweep.</summary>
        const float Station = 0.25f;

        /// <summary>Contacts between an estate way and a solid that stand for now, as (way, solid) with the reason.</summary>
        static readonly Dictionary<(string way, string solid), string> Waiting = new Dictionary<(string, string), string>
        {
            [("drive.nmc_south_shore_1", "prop.nmc_south_shore_1_wall_e")] =
                "the drive's bend runs east of the gate through the whole east wall; it wants a G3 drive line through the gate piers (or a wall with an opening)",
            [("drive.nmc_south_shore_4", "prop.nmc_south_shore_4_piers")] =
                "the painted gravel neck between the piers is the real opening; the drive's plan line runs through the west pier, west of the neck's centre, and moving it needs a floor re-bake",
            [("drive.nmc_south_shore_4", "prop.nmc_south_shore_4_wall_e")] =
                "the east wall joins the piers where they stand on the painted neck; the same off-centre plan line grazes its end (a floor re-bake to move)",
            [("drive.nmc_south_shore_5", "structure.nmc_south_shore_house_5")] =
                "the drive's last bend cuts the house's north-east corner by half a metre; it wants a G3 drive edit, the house does not move",
            [("court.nmc_south_shore_1", "prop.nmc_south_shore_1_bed_w")] = "the planters stand at the court's two ends, marking them",
            [("court.nmc_south_shore_1", "prop.nmc_south_shore_1_bed_e")] = "the planters stand at the court's two ends, marking them",
            [("court.nmc_south_shore_1", "prop.nmc_south_shore_1_wall_w")] = "the court's north-west corner tucks under the road wall's end",
            [("court.nmc_south_shore_3", "structure.nmc_south_shore_house_3")] = "the forecourt is laid up to the house front",
            [("court.nmc_south_shore_3", "NmcHouseCentreGable/Walls")] = "the forecourt is laid up to the house front (its interior shell's walls)",
            [("court.nmc_south_shore_4", "prop.nmc_south_shore_4_lamp_e")] = "lamp posts stand on the gravel forecourt",
            [("court.nmc_south_shore_4", "prop.nmc_south_shore_4_lamp_w")] = "lamp posts stand on the gravel forecourt",
            [("court.nmc_south_shore_4", "prop.nmc_south_shore_4_bikes")] = "the bike rack stands in the forecourt's corner",
            [("path.nmc_shore_lane_8_gate", "structure.nmc_shore_lane_8")] = "the gate path ends at the house wall",
        };

        [Serializable] sealed class Manifest { public SpriteRow[] sprites; public PlacedRow[] rows; }
        [Serializable] sealed class SpriteRow { public string name, piece, sidecar; public int w; }
        [Serializable] sealed class PlacedRow { public string id, sprite; public float[] at; }
        [Serializable] sealed class Sidecar { public Bounds3 bounds; }
        [Serializable] sealed class Bounds3 { public float[] e, n; }

        const float PixelsPerMetre = 32f;

        static string Repo(string relative) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", relative));
        static Manifest TheManifest => JsonUtility.FromJson<Manifest>(File.ReadAllText(Repo(ManifestPath)));

        static IEnumerable<(SpriteRow sprite, Sidecar sidecar)> SizedSprites()
        {
            foreach (SpriteRow s in TheManifest.sprites.Where(s => SizedPieces.Contains(s.piece)))
                yield return (s, JsonUtility.FromJson<Sidecar>(File.ReadAllText(Repo(SidecarFolder + s.sidecar))));
        }

        [Test]
        public void EveryHedgeAndBed_IsSolidExactlyWhereItIsDrawn()
        {
            SolidOutlines(out List<(Vector2[] path, string who)> polygons);
            Manifest m = TheManifest;
            // rows the scene places (a record row the step leaves out, such as an unbuilt yard's bed, has no body to check)
            var placedRows = new HashSet<string>(Scene.Docs.Where(d => d.ClassId == 1 && !d.Stripped).Select(Name));
            var sized = SizedSprites().ToList();
            Assert.That(sized.Count(s => s.sprite.piece == "hedge"), Is.GreaterThan(0), "the shore kit draws no hedge");
            var faults = new List<string>();
            foreach ((SpriteRow sprite, Sidecar car) in sized)
            {
                float halfLength = car.bounds.e[1], halfDepth = car.bounds.n[1];
                float pictureLength = sprite.w / PixelsPerMetre;
                if (Mathf.Abs(pictureLength - 2f * halfLength) > PictureSlack)
                    faults.Add($"{sprite.name}: drawn {Shown(pictureLength)} m long, solid box {Shown(2f * halfLength)} m");
                foreach (PlacedRow row in m.rows.Where(r => r.sprite == sprite.name && placedRows.Contains(r.id)))
                {
                    var mine = polygons.Where(p => p.who.StartsWith(row.id + " &", StringComparison.Ordinal)).ToList();
                    if (mine.Count == 0) { faults.Add($"{row.id}: no collider placed"); continue; }
                    Vector2[] all = mine.SelectMany(p => p.path).ToArray();
                    var at = new Vector2(row.at[0], row.at[1]);
                    var want = new[] { at.x - halfLength, at.x + halfLength, at.y - halfDepth, at.y + halfDepth };
                    var have = new[] { all.Min(v => v.x), all.Max(v => v.x), all.Min(v => v.y), all.Max(v => v.y) };
                    if (want.Zip(have, (a, b) => Mathf.Abs(a - b)).Any(d => d > Placed))
                        faults.Add($"{row.id}: solid x {Shown(have[0])}..{Shown(have[1])} y {Shown(have[2])}..{Shown(have[3])}, " +
                                   $"drawn x {Shown(want[0])}..{Shown(want[1])} y {Shown(want[2])}..{Shown(want[3])}");
                }
            }
            Assert.That(faults, Is.Empty, string.Join("\n", faults));
        }

        [Test]
        public void EveryEstateWay_RunsClearOfEverySolid_SaveTheNamedOnes()
        {
            var outlines = SolidOutlines(out List<(Vector2[] path, string who)> polygons);
            var ways = NineMileCreekRoadNetwork.Load().Routes
                .Where(r => r.From != null && r.From.StartsWith(EstateLots, StringComparison.Ordinal)).ToList();
            Assert.That(ways.Count(w => w.Id.StartsWith("drive.", StringComparison.Ordinal)), Is.GreaterThan(0), "no estate drive in the network");

            var contacts = new Dictionary<(string way, string solid), float>();
            foreach (var way in ways)
                foreach (Vector2 p in Stations(way.Points))
                {
                    foreach (var poly in polygons)
                        if (Inside(poly.path, p)) Keep(contacts, way.Id, poly.who, -way.HalfWidth);
                    foreach (var o in outlines)
                    {
                        float clear = DistanceToSegment(p, o.a, o.b) - o.radius - way.HalfWidth;
                        if (clear < 0f) Keep(contacts, way.Id, o.who, clear);
                    }
                }

            var lines = new List<string>();
            foreach (var c in contacts.OrderBy(c => c.Key.way).ThenBy(c => c.Key.solid))
                if (!Waiting.ContainsKey(c.Key))
                    lines.Add($"NEW  {c.Key.way} runs into {c.Key.solid} by {Shown(-c.Value)} m");
            foreach (var w in Waiting.Keys.Where(k => !contacts.ContainsKey(k)))
                lines.Add($"GONE {w.way} no longer meets {w.solid}: take it off the list");
            Assert.That(lines, Is.Empty, string.Join("\n", lines));
        }

        /// <summary>The wholesalers' keepers walk home from their doorstep by their own lane: no leg of it may pass
        /// through a solid the scene loads (the boat-gear keeper's once ended 0.6 m inside the decker next door).</summary>
        [Test]
        public void EachWholesalerKeepersWalkHome_PassesThroughNoSolid()
        {
            var outlines = SolidOutlines(out List<(Vector2[] path, string who)> polygons);
            var faults = new List<string>();
            foreach (NmcWholesalerKeepers.Keeper k in NmcWholesalerKeepers.All)
            {
                InteriorFootprint room = NmcBuildingShells.FootprintOf(k.Shell);
                NmcWholesalerKeepers.Lanes(k, room, out Vector2[] nodes, out int[] parents, out string[] names);
                for (int i = 0; i < nodes.Length; i++)
                {
                    if (parents[i] < 0) continue;
                    var leg = new[] { nodes[parents[i]], nodes[i] };
                    foreach (Vector2 p in Stations(leg))
                    {
                        string hit = polygons.Where(poly => Inside(poly.path, p)).Select(poly => poly.who).FirstOrDefault()
                                     ?? outlines.Where(o => DistanceToSegment(p, o.a, o.b) < o.radius).Select(o => o.who).FirstOrDefault();
                        if (hit == null) continue;
                        faults.Add($"{k.KeeperRoot}: {names[parents[i]]} -> {names[i]} passes through {hit} at ({Shown(p.x)}, {Shown(p.y)})");
                        break;
                    }
                }
            }
            Assert.That(faults, Is.Empty, string.Join("\n", faults));
        }

        [Test]
        public void EveryVillagerLaneClearsTownFurnitureInEverySeason()
        {
            var scene = EditorSceneManager.OpenPreviewScene(NineMileCreekLayerRefresh.ScenePath);
            try
            {
                var villagers = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<VillagerRoutine>(true)).ToArray();
                Assert.That(villagers.Length, Is.GreaterThanOrEqualTo(NmcWholesalerKeepers.All.Length));
                var solids = NmcTownLayer.Furniture().Where(p => p.blocks).ToArray();
                foreach (var villager in villagers)
                {
                    var lanes = villager.Lanes;
                    Assert.NotNull(lanes, villager.name);
                    for (int i = 0; i < lanes.NodeCount; i++)
                    {
                        int parent = lanes.NodeParents[i];
                        if (parent < 0) continue;
                        Vector2 start = lanes.NodePositions[parent], delta = lanes.NodePositions[i] - start;
                        foreach (var p in solids)
                        {
                            var bounds = new Bounds(p.At, new Vector3(p.Size.x, p.Size.y, 1));
                            if (bounds.Contains(start) || bounds.IntersectRay(new Ray(start, delta), out float distance)
                                && distance <= delta.magnitude)
                                Assert.Fail($"{villager.name}: {lanes.NodeNames[parent]} to {lanes.NodeNames[i]} overlaps {p.id} ({p.season})");
                        }
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        static void Keep(Dictionary<(string, string), float> contacts, string way, string who, float clear)
        {
            int cut = who.IndexOf(" &", StringComparison.Ordinal);
            var key = (way, cut < 0 ? who : who.Substring(0, cut));
            if (!contacts.TryGetValue(key, out float was) || clear < was) contacts[key] = clear;
        }

        static IEnumerable<Vector2> Stations(Vector2[] line)
        {
            for (int i = 1; i < line.Length; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(line[i - 1], line[i]) / Station));
                for (int j = 0; j <= n; j++) yield return Vector2.Lerp(line[i - 1], line[i], j / (float)n);
            }
        }
    }
}
