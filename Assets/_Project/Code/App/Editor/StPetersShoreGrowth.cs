#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The cliff-foot growth scatter</b>: where the loose rockweed, moss, mussel and barnacle decals
    /// (<see cref="ShoreGrowthDef"/>) would lie along the toes of St Peters' cliff walls. Pure and deterministic: a
    /// function of the walls' toes, the one painted height map and the scatter's tunables
    /// (<see cref="ShoreGrowthScatterDef"/>), with every roll a hash of a world cell and the scatter's fixed seed (no
    /// <c>System.Random</c>, rule 5). Planned twice it is the same patch, byte for byte.
    ///
    /// <para><b>Wet and dry come from the ground, as for every other shore dressing.</b> A site's kind is chosen from the
    /// bands that hold the height of the ground under it (<see cref="StPetersShorePlants"/> zones the same map the same
    /// way), and the pieces draw at <see cref="SortingBands.UnderHulls"/>: over the painted seabed, under the sea plane,
    /// which draws nothing on dry ground and reads over the growth where the tide reaches it. So the flood covers the
    /// low growth first and the ebb bares it, with nothing about the tide stored here.</para>
    ///
    /// <para><b>Never a row.</b> A jittered world grid is laid over the toe and each cell takes the toe point nearest its
    /// target; cells group into patches of which a share stays bare; a growing cell may take a satellite beside it;
    /// pieces are drawn by weight and mirrored by hash, and stand a hashed distance seaward of the toe and along it.</para>
    /// </summary>
    public static class StPetersShoreGrowth
    {
        /// <summary>One wall's toe, its brow (for the seaward direction), and its id.</summary>
        public sealed class WallToe
        {
            public string Id;
            public Vector2[] Toe;
            public Vector2[] Brow;
            /// <summary>The face's drop at each station (m); its picture hangs that far down-screen past the toe.</summary>
            public float[] Drop;
        }

        /// <summary>One scatterable decal: its id, kind, size and weight within its kind.</summary>
        public sealed class Decal
        {
            public string Id;
            public string Kind;
            public Vector2Int SizePx;
            public int Weight;
            public Vector2 SizeMetres => new Vector2(SizePx.x / ShoreGrowthDef.PixelsPerMetre, SizePx.y / ShoreGrowthDef.PixelsPerMetre);
        }

        /// <summary>One planned piece: where its centre stands, the ground's height there, which piece and which wall.</summary>
        public struct Site
        {
            public int N;
            public string PieceId;
            public string Kind;
            public string WallId;
            public Vector2 At;
            public float Elevation;
            /// <summary>The painted ground under the picture's centre, or null when planned without a ground rule.</summary>
            public string Ground;
            public bool FlipX;
            public Vector2 SizeMetres;
            public bool Satellite;
            /// <summary>The toe's seaward direction where the site was taken (unit).</summary>
            public Vector2 Seaward;
            public int CellX, CellY;

            /// <summary>The scene object's name: stable for the same plan.</summary>
            public string Name => "Growth_" + N.ToString("0000", CultureInfo.InvariantCulture) + "_" +
                                  (PieceId ?? "").Replace("decor.cliff_foot_", "");
        }

        struct ToeSample
        {
            public Vector2 P, Seaward, Along;
            public string WallId;
        }

        // Streams: one per independent roll, so changing one tunable re-deals only what it governs.
        const int StreamJitterX = 1, StreamJitterY = 2, StreamPatch = 3, StreamAlong = 4, StreamSeaward = 5,
                  StreamKind = 6, StreamPiece = 7, StreamMirror = 8, StreamSatellite = 9, StreamSatAngle = 10,
                  StreamSatRadius = 11, StreamSatPiece = 13, StreamSatMirror = 14;

        /// <summary>The roll for one stream of one cell, 0..1, from the scatter's fixed seed.</summary>
        public static float Roll(int seed, int x, int y, int stream)
        {
            unchecked { return StPetersShoreMap.Hash01(x, y, seed * 7919 + stream * 104729); }
        }

        /// <summary>
        /// Every decal site along the given toes. <paramref name="clear"/> answers whether a point may be dressed (the
        /// shore's own clearings: berth, dock, crossing); null keeps every point.
        /// </summary>
        public static List<Site> Plan(IReadOnlyList<WallToe> walls, ITidalTerrain terrain, IReadOnlyList<Decal> decals,
            ShoreGrowthScatterDef t, Func<Vector2, bool> clear) => Plan(walls, terrain, decals, t, clear, null);

        /// <summary>
        /// As above, with <paramref name="groundAt"/> naming the painted ground at a point (the terrain's material
        /// name, e.g. "Talus" or "Sand"). A kind lies only on the grounds its band allows
        /// (<see cref="ShoreGrowthBand.Grounds"/>), checked under the picture's centre and its four inset corners.
        /// Null skips the ground rule.
        /// </summary>
        public static List<Site> Plan(IReadOnlyList<WallToe> walls, ITidalTerrain terrain, IReadOnlyList<Decal> decals,
            ShoreGrowthScatterDef t, Func<Vector2, bool> clear, Func<Vector2, string> groundAt)
        {
            var sites = new List<Site>();
            if (walls == null || terrain == null || decals == null || t == null) return sites;
            float cell = Mathf.Max(0.25f, t.CellMetres);

            // 1. Each cell of the grid keeps the toe sample nearest its jittered target.
            var best = new Dictionary<(int, int), (ToeSample s, float d)>();
            foreach (WallToe wall in walls.OrderBy(w => w.Id, StringComparer.Ordinal))
            foreach (ToeSample s in Samples(wall, t.ToeSampleMetres))
            {
                // A toe whose sea lies up-screen is the foot of a face turned away from the camera: the face's own
                // picture stands over that ground, so growth there would be a draw call nobody sees.
                if (s.Seaward.y > t.MaxSeawardUpScreen) continue;
                int cx = Mathf.FloorToInt(s.P.x / cell), cy = Mathf.FloorToInt(s.P.y / cell);
                Vector2 target = CellTarget(t, cx, cy, cell);
                float d = Vector2.Distance(s.P, target);
                if (!best.TryGetValue((cx, cy), out var held) || d < held.d) best[(cx, cy)] = (s, d);
            }

            var taken = new Dictionary<(int, int), List<Vector2>>();
            float spacing = Mathf.Max(0f, t.MinSpacingMetres);
            float bucket = Mathf.Max(0.25f, spacing);

            // 2. Cells in a fixed order: x, then y.
            foreach (var key in best.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2))
            {
                var (s, d) = best[key];
                int cx = key.Item1, cy = key.Item2;
                if (d > t.ToeReach * cell) continue;

                Vector2 centre = new Vector2((cx + 0.5f) * cell, (cy + 0.5f) * cell);
                int px = Mathf.FloorToInt(centre.x / Mathf.Max(0.5f, t.PatchMetres));
                int py = Mathf.FloorToInt(centre.y / Mathf.Max(0.5f, t.PatchMetres));
                if (Roll(t.Seed, px, py, StreamPatch) < t.BareShare) continue;

                Vector2 at = s.P
                             + s.Along * ((Roll(t.Seed, cx, cy, StreamAlong) * 2f - 1f) * t.AlongJitterMetres)
                             + s.Seaward * Mathf.Lerp(t.SeawardMetres.x, t.SeawardMetres.y, Roll(t.Seed, cx, cy, StreamSeaward));
                // One kind per patch, where its band allows: beds come whole, and mussels and rockweed do not share a rock.
                float kindRoll = Roll(t.Seed, px, py, StreamKind);
                if (!TryPlace(at, cx, cy, false, kindRoll, StreamPiece, StreamMirror, s, terrain, decals, t, clear,
                        groundAt, taken, spacing, bucket, sites, out Site first))
                    continue;

                if (Roll(t.Seed, cx, cy, StreamSatellite) >= t.SatelliteChance) continue;
                float angle = Roll(t.Seed, cx, cy, StreamSatAngle) * Mathf.PI * 2f;
                float radius = Mathf.Lerp(t.SatelliteMetres.x, t.SatelliteMetres.y, Roll(t.Seed, cx, cy, StreamSatRadius));
                Vector2 sat = first.At + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                TryPlace(sat, cx, cy, true, kindRoll, StreamSatPiece, StreamSatMirror, s, terrain, decals, t, clear,
                    groundAt, taken, spacing, bucket, sites, out _);
            }

            for (int i = 0; i < sites.Count; i++) { var x = sites[i]; x.N = i; sites[i] = x; }
            return sites;
        }

        static bool TryPlace(Vector2 at, int cx, int cy, bool satellite, float kindRoll, int pieceStream, int mirrorStream,
            ToeSample s, ITidalTerrain terrain, IReadOnlyList<Decal> decals, ShoreGrowthScatterDef t,
            Func<Vector2, bool> clear, Func<Vector2, string> groundAt, Dictionary<(int, int), List<Vector2>> taken,
            float spacing, float bucket, List<Site> sites, out Site site)
        {
            site = default;
            // The kind is chosen from the ground under the unsnapped point; the snap moves it less than a texel.
            float e = terrain.ElevationAt(at);
            string ground = groundAt?.Invoke(at);
            string kind = PickKind(t, decals, e, groundAt == null ? null : ground, kindRoll);
            if (kind == null) return false;
            Decal piece = PickPiece(decals, kind, Roll(t.Seed, cx, cy, pieceStream));
            if (piece == null) return false;
            Vector2 snapped = SnapToPixels(at, piece.SizePx);
            float snappedE = terrain.ElevationAt(snapped);
            if (!BandHolds(t, kind, snappedE)) return false;   // the snap must not carry it out of its band
            if (groundAt != null && !FootprintOnGround(t, kind, snappedE, snapped, piece.SizeMetres, groundAt)) return false;
            if (clear != null && !clear(snapped)) return false;
            if (!SpacingClear(taken, snapped, spacing, bucket)) return false;
            site = new Site
            {
                PieceId = piece.Id, Kind = kind, WallId = s.WallId, At = snapped, Elevation = snappedE,
                Ground = groundAt?.Invoke(snapped),
                FlipX = Roll(t.Seed, cx, cy, mirrorStream) < t.MirrorChance, SizeMetres = piece.SizeMetres,
                Satellite = satellite, Seaward = s.Seaward, CellX = cx, CellY = cy,
            };
            var k = (Mathf.FloorToInt(snapped.x / bucket), Mathf.FloorToInt(snapped.y / bucket));
            if (!taken.TryGetValue(k, out var list)) taken[k] = list = new List<Vector2>();
            list.Add(snapped);
            sites.Add(site);
            return true;
        }

        static bool SpacingClear(Dictionary<(int, int), List<Vector2>> taken, Vector2 p, float spacing, float bucket)
        {
            if (spacing <= 0f) return true;
            int bx = Mathf.FloorToInt(p.x / bucket), by = Mathf.FloorToInt(p.y / bucket);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (taken.TryGetValue((bx + dx, by + dy), out var list))
                    foreach (Vector2 q in list)
                        if (Vector2.Distance(p, q) < spacing) return false;
            return true;
        }

        static Vector2 CellTarget(ShoreGrowthScatterDef t, int cx, int cy, float cell)
        {
            float jx = (Roll(t.Seed, cx, cy, StreamJitterX) * 2f - 1f) * t.CellJitter;
            float jy = (Roll(t.Seed, cx, cy, StreamJitterY) * 2f - 1f) * t.CellJitter;
            return new Vector2((cx + 0.5f + jx) * cell, (cy + 0.5f + jy) * cell);
        }

        /// <summary>The kind for ground at <paramref name="elevation"/>: drawn by weight among the bands that hold it and
        /// have a decal to scatter, or null where none does.</summary>
        public static string PickKind(ShoreGrowthScatterDef t, IReadOnlyList<Decal> decals, float elevation, float roll) =>
            PickKind(t, decals, elevation, null, roll);

        /// <summary>As above, among the bands that also allow <paramref name="ground"/> (null: the ground rule is off).</summary>
        public static string PickKind(ShoreGrowthScatterDef t, IReadOnlyList<Decal> decals, float elevation, string ground, float roll)
        {
            if (t.Bands == null) return null;
            bool Fits(ShoreGrowthBand b) => b.Weight > 0 && b.Holds(elevation) && HasDecal(decals, b.Kind) &&
                                            (ground == null || b.AllowsGround(ground));
            int total = 0;
            foreach (var b in t.Bands)
                if (Fits(b)) total += b.Weight;
            if (total <= 0) return null;
            float pick = roll * total;
            foreach (var b in t.Bands)
            {
                if (!Fits(b)) continue;
                if (pick < b.Weight) return b.Kind;
                pick -= b.Weight;
            }
            return t.Bands.Last(Fits).Kind;
        }

        /// <summary>Whether one of <paramref name="kind"/>'s bands holds ground at <paramref name="elevation"/>.</summary>
        public static bool BandHolds(ShoreGrowthScatterDef t, string kind, float elevation)
        {
            if (t.Bands == null) return false;
            foreach (var b in t.Bands)
                if (b.Weight > 0 && b.Kind == kind && b.Holds(elevation)) return true;
            return false;
        }

        /// <summary>Whether a band of <paramref name="kind"/> holding <paramref name="elevation"/> lets it lie on
        /// <paramref name="ground"/>.</summary>
        public static bool BandAllowsGround(ShoreGrowthScatterDef t, string kind, float elevation, string ground)
        {
            if (t.Bands == null) return false;
            foreach (var b in t.Bands)
                if (b.Weight > 0 && b.Kind == kind && b.Holds(elevation) && b.AllowsGround(ground)) return true;
            return false;
        }

        /// <summary>The points a picture's ground is checked at: its centre and its four corners, drawn in by
        /// <see cref="ShoreGrowthScatterDef.GroundCheckInset"/>.</summary>
        public static IEnumerable<Vector2> FootprintProbes(Vector2 centre, Vector2 sizeMetres, float inset)
        {
            Vector2 h = sizeMetres * 0.5f * (1f - Mathf.Clamp01(inset));
            yield return centre;
            yield return centre + new Vector2(-h.x, -h.y);
            yield return centre + new Vector2(h.x, -h.y);
            yield return centre + new Vector2(-h.x, h.y);
            yield return centre + new Vector2(h.x, h.y);
        }

        /// <summary>Whether every probe of the picture lies on ground the kind's band allows.</summary>
        public static bool FootprintOnGround(ShoreGrowthScatterDef t, string kind, float elevation, Vector2 centre,
            Vector2 sizeMetres, Func<Vector2, string> groundAt)
        {
            foreach (Vector2 p in FootprintProbes(centre, sizeMetres, t.GroundCheckInset))
                if (!BandAllowsGround(t, kind, elevation, groundAt(p))) return false;
            return true;
        }

        static bool HasDecal(IReadOnlyList<Decal> decals, string kind)
        {
            foreach (Decal d in decals) if (d.Weight > 0 && d.Kind == kind) return true;
            return false;
        }

        /// <summary>A decal of <paramref name="kind"/>, drawn by weight, in ordinal id order.</summary>
        public static Decal PickPiece(IReadOnlyList<Decal> decals, string kind, float roll)
        {
            var pool = decals.Where(d => d.Kind == kind && d.Weight > 0).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
            int total = pool.Sum(d => d.Weight);
            if (total <= 0) return null;
            float pick = roll * total;
            foreach (Decal d in pool)
            {
                if (pick < d.Weight) return d;
                pick -= d.Weight;
            }
            return pool[pool.Count - 1];
        }

        /// <summary>
        /// The centre that puts the picture's corner on the pixel grid (1/32 m), so an odd-sized decal does not land
        /// half a texel off the ground it lies on.
        /// </summary>
        public static Vector2 SnapToPixels(Vector2 centre, Vector2Int sizePx)
        {
            float ppm = ShoreGrowthDef.PixelsPerMetre;
            Vector2 half = new Vector2(sizePx.x / ppm, sizePx.y / ppm) * 0.5f;
            Vector2 corner = centre - half;
            corner = new Vector2(Mathf.Round(corner.x * ppm) / ppm, Mathf.Round(corner.y * ppm) / ppm);
            return corner + half;
        }

        static IEnumerable<ToeSample> Samples(WallToe wall, float step)
        {
            if (wall.Toe == null || wall.Toe.Length == 0) yield break;
            step = Mathf.Max(0.05f, step);
            // The face's picture hangs down-screen from its brow past the plan toe (CliffWallGeometry.ToeScreen), and
            // the ground drawn just below the face is the ground at the DRAWN toe. Growth stands from there.
            Vector2 Drawn(int i) => wall.Toe[i] - new Vector2(0f,
                (wall.Drop != null && i < wall.Drop.Length ? Mathf.Max(0f, wall.Drop[i]) : 0f) * SpriteLightMath.HeightScale);
            Vector2 SeawardAt(int i)
            {
                Vector2 v = wall.Brow != null && i < wall.Brow.Length ? wall.Toe[i] - wall.Brow[i] : Vector2.down;
                return v.sqrMagnitude > 1e-8f ? v.normalized : Vector2.down;
            }
            if (wall.Toe.Length == 1)
            {
                Vector2 sea = SeawardAt(0);
                yield return new ToeSample { P = Drawn(0), Seaward = sea, Along = new Vector2(-sea.y, sea.x), WallId = wall.Id };
                yield break;
            }
            for (int i = 0; i + 1 < wall.Toe.Length; i++)
            {
                Vector2 a = Drawn(i), b = Drawn(i + 1);
                float len = Vector2.Distance(a, b);
                Vector2 along = len > 1e-6f ? (b - a) / len : new Vector2(-SeawardAt(i).y, SeawardAt(i).x);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / step));
                bool last = i + 2 == wall.Toe.Length;
                for (int k = 0; k <= (last ? n : n - 1); k++)
                {
                    float f = (float)k / n;
                    Vector2 sea = Vector2.Lerp(SeawardAt(i), SeawardAt(i + 1), f);
                    sea = sea.sqrMagnitude > 1e-8f ? sea.normalized : SeawardAt(i);
                    yield return new ToeSample { P = Vector2.Lerp(a, b, f), Seaward = sea, Along = along, WallId = wall.Id };
                }
            }
        }

        /// <summary>One line per site, invariant culture: the plan's fingerprint, and what the dry run writes out.</summary>
        public static string Describe(IEnumerable<Site> sites)
        {
            var sb = new StringBuilder();
            foreach (Site s in sites)
                sb.Append(s.Name).Append(" at (")
                  .Append(s.At.x.ToString("0.#####", CultureInfo.InvariantCulture)).Append(", ")
                  .Append(s.At.y.ToString("0.#####", CultureInfo.InvariantCulture)).Append(") ground ")
                  .Append(s.Elevation.ToString("0.###", CultureInfo.InvariantCulture)).Append(" m, ")
                  .Append(s.PieceId).Append(s.FlipX ? " mirrored" : "").Append(s.Satellite ? " satellite" : "")
                  .Append(s.Ground != null ? ", on " + s.Ground : "")
                  .Append(", wall ").Append(s.WallId).Append('\n');
            return sb.ToString();
        }

        /// <summary>Whether two sites' pictures overlap (axis-aligned rectangles about their centres).</summary>
        public static bool PicturesOverlap(Site a, Site b) =>
            Mathf.Abs(a.At.x - b.At.x) * 2f < a.SizeMetres.x + b.SizeMetres.x &&
            Mathf.Abs(a.At.y - b.At.y) * 2f < a.SizeMetres.y + b.SizeMetres.y;
    }
}
#endif
