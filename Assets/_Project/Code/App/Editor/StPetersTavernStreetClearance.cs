#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>No plant grows through the tavern street's floors.</b> Plants draw by their root's y and a standing piece by
    /// its pivot, so a plant rooted inside a footprint, in front of the pivot, paints over the wall or the prop as if
    /// it grew through it. This keeps the ground under each piece of <see cref="StPetersLayerRefresh.TavernStreetStep"/>
    /// clear, and a margin round it: the footprint polygon (the collider of a solid piece, the drawn width and a strip
    /// of ground at the pivot for a prop, the trunk for the tree) grown by <see cref="BuildingMarginMetres"/>,
    /// <see cref="PropMarginMetres"/> or <see cref="TrunkRadiusMetres"/>.
    ///
    /// <para><b>The edge is not a cut line.</b> Outside the footprint each ground cell's distance is moved by up to
    /// <see cref="EdgeJitterMetres"/>, fixed per cell by a hash, as <see cref="StPetersFlatsHeadClearance"/> does; the
    /// footprint itself is always closed (every margin is at least the jitter).</para>
    ///
    /// <para><b>How.</b> The same post-derivation clearing as the island's other worked places: the plant field's
    /// ground grid is closed (<c>255</c>) under the zone, so no recipe seeds there, and a plant set down by hand inside
    /// it is taken off the authored list. The painted terrain is not touched (its maps are frozen and hash-pinned).
    /// Idempotent: a second run closes nothing and removes nothing.</para>
    /// </summary>
    public static class StPetersTavernStreetClearance
    {
        /// <summary>Kept clear round a building's footprint (the woodshed, the loft, the privy) and the dory's, m.</summary>
        public const float BuildingMarginMetres = 0.75f;

        /// <summary>Kept clear round a prop's footprint, m.</summary>
        public const float PropMarginMetres = 0.35f;

        /// <summary>The width of the walk kept clear from Basil's door to the road: a village house walk's
        /// (every <c>route.stpeters.*_walk</c> is a 1.1 m footpath), m.</summary>
        public const float HouseWalkWidthMetres = 1.1f;

        /// <summary>A prop's footprint depth at its pivot (its drawn width is its width), m.</summary>
        public const float PropDepthMetres = 0.6f;

        /// <summary>Kept clear round the cedar's trunk foot, m.</summary>
        public const float TrunkRadiusMetres = 0.6f;

        /// <summary>How far a ground cell's edge test is moved either way, m.</summary>
        public const float EdgeJitterMetres = 0.3f;

        const uint EdgeSalt = 0x74617673u;

        /// <summary>One piece's kept ground: its footprint polygon (world) and its margin.</summary>
        public sealed class Zone
        {
            public string Name;
            public Vector2[] Corners;
            public float Margin;

            /// <summary>Signed distance to the zone's outer edge (footprint grown by the margin): negative inside.</summary>
            public float Distance(Vector2 p) => (Inside(p) ? 0f : Edge(p)) - Margin;

            /// <summary>Distance to the footprint itself, 0 inside.</summary>
            public float ToFootprint(Vector2 p) => Inside(p) ? 0f : Edge(p);

            float Edge(Vector2 p)
            {
                float best = float.MaxValue;
                for (int i = 0; i < Corners.Length; i++)
                {
                    Vector2 a = Corners[i], b = Corners[(i + 1) % Corners.Length], ab = b - a;
                    float t = ab.sqrMagnitude < 1e-12f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
                }
                return best;
            }

            bool Inside(Vector2 p)
            {
                if (Corners.Length < 3) return false;
                bool c = false;
                for (int i = 0, j = Corners.Length - 1; i < Corners.Length; j = i++)
                    if ((Corners[i].y > p.y) != (Corners[j].y > p.y) &&
                        p.x < (Corners[j].x - Corners[i].x) * (p.y - Corners[i].y) / (Corners[j].y - Corners[i].y) + Corners[i].x)
                        c = !c;
                return c;
            }
        }

        /// <summary>Every placed piece's zone, from the site Defs and their prefabs.</summary>
        public static List<Zone> Zones()
        {
            var zones = new List<Zone>();
            foreach (IslandYardSiteDef site in StPetersLayerRefresh.PlacedTavernStreetSites())
            {
                StPetersTavernStreetBuilder.Piece piece = StPetersTavernStreetBuilder.Pieces.FirstOrDefault(p => p.Name == site.ObjectName)
                    ?? throw new InvalidOperationException($"{site.Id}: no tavern street piece named {site.ObjectName}.");
                GameObject prefab = site.Prefab;
                var poly = prefab.GetComponent<PolygonCollider2D>();
                Vector2[] corners;
                float margin;
                if (piece.Kind == StPetersTavernStreetBuilder.PieceKind.Walk)
                {
                    // A stone walk is a floor: a plant rooted on it would draw over the stones. Its full drawn width.
                    StPetersTavernStreetKit.Walk walk = StPetersTavernStreetBuilder.WalkOf(piece);
                    corners = WalkStrip(walk.Line[0], walk.Line[walk.Line.Length - 1],
                                        walk.WidthMetres + StPetersTavernStreetKit.WalkFeatherMetres);
                    margin = PropMarginMetres;
                }
                else if (piece.Kind == StPetersTavernStreetBuilder.PieceKind.Hedge)
                {
                    // A hedge's solid band, kept as a prop's: grass at its foot reads as grass at a hedge's foot.
                    corners = poly.GetPath(0).Select(c => c + poly.offset + site.Position).ToArray();
                    margin = PropMarginMetres;
                }
                else if (piece.Kind == StPetersTavernStreetBuilder.PieceKind.Tree ||
                         piece.Kind == StPetersTavernStreetBuilder.PieceKind.FruitTree)
                {
                    corners = new[] { site.Position };
                    margin = TrunkRadiusMetres;
                }
                else if (piece.Kind == StPetersTavernStreetBuilder.PieceKind.House)
                {
                    // The house's walls are its room's footprint (the stander's walls, with the doorway in them), and
                    // its walk runs from the door straight down to the road where his lane meets it.
                    InteriorFootprint room = StPetersBasilHouse.Footprint();
                    corners = room.Corners();
                    margin = BuildingMarginMetres;
                    zones.Add(new Zone { Name = site.ObjectName + "_walk", Corners = HouseWalk(room.DoorWorld), Margin = PropMarginMetres });
                }
                else if (poly != null && poly.pathCount > 0)
                {
                    corners = poly.GetPath(0).Select(c => c + poly.offset + site.Position).ToArray();
                    margin = BuildingMarginMetres;
                }
                else
                {
                    var sr = prefab.GetComponentInChildren<SpriteRenderer>();
                    if (sr == null || sr.sprite == null) throw new InvalidOperationException($"{site.Id}: no sprite to measure.");
                    float x0 = sr.sprite.bounds.min.x, x1 = sr.sprite.bounds.max.x, h = PropDepthMetres * 0.5f;
                    corners = new[] { new Vector2(x0, -h), new Vector2(x1, -h), new Vector2(x1, h), new Vector2(x0, h) }
                        .Select(c => c + site.Position).ToArray();
                    margin = PropMarginMetres;
                }
                zones.Add(new Zone { Name = site.ObjectName, Corners = corners, Margin = margin });
            }
            return zones;
        }

        /// <summary>The walk from Basil's door to the road: a <see cref="HouseWalkWidthMetres"/> strip from the door down
        /// to the first bend of his lane, the road point nearest his door.</summary>
        public static Vector2[] HouseWalk(Vector2 door)
        {
            StPetersRoutines.LaneTable table = StPetersRoutines.BuildLaneTable();
            int at = table.IndexOf(StPetersRoutines.LaneBasilHouse);
            if (at < 0 || table.ViaCount[at] == 0) throw new InvalidOperationException("Basil's lane has no way down to the road.");
            Vector2 road = table.Via[table.ViaStart[at]];
            Vector2 along = (road - door).normalized, across = new Vector2(-along.y, along.x) * (HouseWalkWidthMetres * 0.5f);
            return new[] { door - across, door + across, road + across, road - across };
        }

        /// <summary>A straight strip of ground <paramref name="width"/> across, from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static Vector2[] WalkStrip(Vector2 a, Vector2 b, float width)
        {
            Vector2 along = (b - a).normalized, across = new Vector2(-along.y, along.x) * (width * 0.5f);
            return new[] { a - across, a + across, b + across, b - across };
        }

        public static float Distance(IReadOnlyList<Zone> zones, Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Zone z in zones) best = Mathf.Min(best, z.Distance(p));
            return best;
        }

        /// <summary>The cell's fixed edge shift in [-<see cref="EdgeJitterMetres"/>, +<see cref="EdgeJitterMetres"/>].</summary>
        public static float Jitter(int x, int y)
        {
            uint h = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u ^ EdgeSalt;
            h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
            return ((h & 0xffffu) / 65535f * 2f - 1f) * EdgeJitterMetres;
        }

        /// <summary>A cell closes when its centre is inside the jittered edge, or when the footprint itself reaches the
        /// cell (its centre within half a cell's diagonal of it), so no cell under a floor stays open.</summary>
        public static bool Closes(IReadOnlyList<Zone> zones, int x, int y, Vector2 centre, float cellSize)
        {
            if (Distance(zones, centre) + Jitter(x, y) < 0f) return true;
            foreach (Zone z in zones) if (z.ToFootprint(centre) <= cellSize * HalfDiagonal) return true;
            return false;
        }

        const float HalfDiagonal = 0.7072f;

        public static bool Holds(IReadOnlyList<Zone> zones, Vector2 at) =>
            Distance(zones, at) + Jitter(Mathf.RoundToInt(at.x * 100f), Mathf.RoundToInt(at.y * 100f)) < 0f;

        public sealed class Plan
        {
            public readonly List<int> CellsToClose = new List<int>();
            public readonly List<string> AuthoredToRemove = new List<string>();
            public int CellsInZones;
            public int Zones;

            public string Describe() =>
                $"tavern street: {Zones} piece(s), {CellsInZones} ground cell(s) kept clear, {CellsToClose.Count} still to close, " +
                $"{AuthoredToRemove.Count} hand-set plant(s) still to remove" +
                (AuthoredToRemove.Count > 0 ? " (" + string.Join(", ", AuthoredToRemove) + ")" : "");
        }

        public static Plan Work(PlantFieldDefinition definition, PlantFieldGroundData ground, IReadOnlyList<Zone> zones)
        {
            if (definition == null || ground == null) throw new InvalidOperationException("The St Peters plant field does not load.");
            var plan = new Plan { Zones = zones.Count };
            byte[] map = ground.Decode();
            float cell = ground.CellSize;
            var seen = new HashSet<int>();
            foreach (Zone z in zones)
            {
                float pad = z.Margin + EdgeJitterMetres + cell;
                float minX = z.Corners.Min(c => c.x) - pad, maxX = z.Corners.Max(c => c.x) + pad;
                float minY = z.Corners.Min(c => c.y) - pad, maxY = z.Corners.Max(c => c.y) + pad;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((minX - ground.Origin.x) / cell));
                int x1 = Mathf.Min(ground.Width - 1, Mathf.FloorToInt((maxX - ground.Origin.x) / cell));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((minY - ground.Origin.y) / cell));
                int y1 = Mathf.Min(ground.Height - 1, Mathf.FloorToInt((maxY - ground.Origin.y) / cell));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int at = y * ground.Width + x;
                    if (seen.Contains(at)) continue;
                    var centre = new Vector2(ground.Origin.x + (x + 0.5f) * cell, ground.Origin.y + (y + 0.5f) * cell);
                    if (!Closes(new[] { z }, x, y, centre, cell)) continue;
                    seen.Add(at);
                    plan.CellsInZones++;
                    if (map[at] != 255) plan.CellsToClose.Add(at);
                }
            }
            foreach (var row in definition.Authored)
                if (row != null && Holds(zones, row.At)) plan.AuthoredToRemove.Add(row.Id);
            return plan;
        }

        [MenuItem("Hidden Harbours/World/St Peters/Keep the Tavern Street's Ground Clear (dry run)")]
        static void DryRunMenu() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters/Keep the Tavern Street's Ground Clear")]
        static void ApplyMenu() => Run(true);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernStreetClearance.DryRunBatch</c>;
        /// <c>-tsResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunBatch() => Batch(false);

        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            string report; bool ok;
            try { report = Run(apply); ok = true; }
            catch (Exception e) { report = "[tavern-street-clearance] FAILED: " + e; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-tsResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static string Run(bool apply)
        {
            var definition = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath);
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            List<Zone> zones = Zones();
            var log = new StringBuilder();
            Plan plan = Work(definition, ground, zones);
            log.AppendLine((apply ? "APPLY " : "DRY RUN ") + plan.Describe());
            if (apply)
            {
                if (plan.CellsToClose.Count > 0)
                {
                    byte[] map = ground.Decode();
                    foreach (int at in plan.CellsToClose) map[at] = 255;
                    ground.Payload = StPetersBuildingClearance.Encode(map);
                    EditorUtility.SetDirty(ground);
                    AssetDatabase.SaveAssetIfDirty(ground);
                }
                if (plan.AuthoredToRemove.Count > 0)
                {
                    var gone = new HashSet<string>(plan.AuthoredToRemove);
                    definition.Authored = definition.Authored.Where(r => r == null || !gone.Contains(r.Id)).ToArray();
                    EditorUtility.SetDirty(definition);
                    AssetDatabase.SaveAssetIfDirty(definition);
                }
                Plan again = Work(definition, ground, zones);
                if (again.CellsToClose.Count > 0 || again.AuthoredToRemove.Count > 0)
                    throw new InvalidOperationException("A second run still has work: " + again.Describe());
                log.AppendLine("second run: " + again.Describe());
            }
            Debug.Log("[StPetersTavernStreetClearance]\n" + log);
            return log.ToString();
        }
    }
}
#endif
