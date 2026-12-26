using System;
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>One stack's place on a deck: where its bottom pot stands and how it lies.</summary>
    [Serializable]
    public struct PotColumn
    {
        /// <summary>The bottom pot's origin (ground under its centre), hull-local metres, on the deck surface.</summary>
        public Vector3 BaseLocalMeters;

        /// <summary>True when the pot's length lies along the keel; false when it lies across the beam.</summary>
        public bool AlongHull;

        /// <summary>The most pots this stack may hold.</summary>
        public int MaxTiers;

        /// <summary>The surface it stands on.</summary>
        public DeckStackSurface Surface;

        /// <summary>It stands on the lid of a casing on her deck: loaded last, taken first.</summary>
        public bool OnLid;

        /// <summary>The half extents of its plan in the hull frame (x abeam, y along).</summary>
        public Vector2 HalfExtentsMeters;

        public Rect PlanRect => new Rect(BaseLocalMeters.x - HalfExtentsMeters.x, BaseLocalMeters.y - HalfExtentsMeters.y,
                                         2f * HalfExtentsMeters.x, 2f * HalfExtentsMeters.y);
    }

    /// <summary>
    /// <b>Packs a hull's deck with pot stacks</b>: a regular grid of columns inside each stowage area's outline,
    /// clear of every reserve, each column a pot's true plan plus the clearance. Pure and deterministic: the same
    /// deck, stowage and pot give the same columns in the same order on every machine.
    ///
    /// <para>The grid is tried both ways round (unless the stowage names one) and from a few starting edges, and
    /// the layout with the most columns wins; a tie keeps the earlier candidate, so the answer never depends on
    /// floating-point luck. Columns come back ordered aft to fore, port to starboard.</para>
    /// </summary>
    public static class DeckPotPacker
    {
        /// <summary>Every column <paramref name="stowage"/> allows on <paramref name="deck"/>, for <paramref name="pot"/>.</summary>
        public static List<PotColumn> Pack(BoatDeckDef deck, DeckPotStowageDef stowage, PotStackDef pot)
        {
            if (deck == null) throw new ArgumentNullException(nameof(deck));
            if (stowage == null) throw new ArgumentNullException(nameof(stowage));
            if (pot == null) throw new ArgumentNullException(nameof(pot));

            var reserves = new List<Rect>();
            var railReserves = new List<Rect>();   // what a washboard keeps clear: all but the lanes on her sole
            if (stowage.Reserves != null)
                foreach (PotStowageReserve r in stowage.Reserves)
                {
                    if (r == null) continue;
                    Rect q = Rect.MinMaxRect(r.Min.x, r.Min.y, r.Max.x, r.Max.y);
                    reserves.Add(q);
                    if (!r.DeckOnly) railReserves.Add(q);
                }

            // Her casings (the engine under its lid) stand on the deck: no stack goes through one.
            var withoutCasings = new List<Rect>(reserves);
            Vector2 clear = stowage.ClearanceMeters * Vector2.one;
            foreach (DeckCasing casing in deck.Casings ?? Array.Empty<DeckCasing>())
            {
                if (casing == null) continue;
                reserves.Add(new Rect(casing.PlanRect.position - clear, casing.PlanRect.size + 2f * clear));
            }

            var all = new List<PotColumn>();
            for (int a = 0; a < deck.Areas.Length; a++)
            {
                DeckArea area = deck.Areas[a];
                if (area == null || area.Kind != DeckAreaKind.Deck || !area.IsUsable()) continue;
                if (Array.IndexOf(stowage.AreaIds ?? Array.Empty<string>(), area.Id) < 0) continue;
                var holes = new List<Vector2[]>();
                if (area.Holes != null) foreach (DeckAreaHole h in area.Holes) if (h?.Outline != null && h.Outline.Length >= 3) holes.Add(h.Outline);
                int index = a;
                bool measured = stowage.SoleOutlineMeters != null && stowage.SoleOutlineMeters.Length >= 3;
                all.AddRange(PackArea(measured ? stowage.SoleOutlineMeters : area.Outline, measured ? null : holes, p => deck.HeightAt(index, p), reserves, pot.FootprintMeters,
                                      stowage.ClearanceMeters, stowage.Orientation, pot.MaxTiersOn(DeckStackSurface.Deck),
                                      stowage.EdgeInsetMeters));
            }

            // The washboards, after the deck: a rail stack never takes a deck stack's place.
            int deckColumns = all.Count;
            for (int a = 0; a < deck.Areas.Length; a++)
            {
                DeckArea area = deck.Areas[a];
                if (area == null || area.Kind != DeckAreaKind.Washboard || !area.IsUsable()) continue;
                if (Array.IndexOf(stowage.WashboardAreaIds ?? Array.Empty<string>(), area.Id) < 0) continue;
                int index = a;
                all.AddRange(PackWashboard(area.Outline, p => deck.HeightAt(index, p), railReserves, all.GetRange(0, deckColumns),
                                           pot.FootprintMeters, stowage.ClearanceMeters, pot.MaxTiersOn(DeckStackSurface.Washboard)));
            }

            foreach (DeckCasing casing in deck.Casings ?? Array.Empty<DeckCasing>())
                if (casing != null && Array.IndexOf(stowage.LidCasingIds ?? Array.Empty<string>(), casing.Id) >= 0)
                    all.AddRange(PackLid(deck, casing, withoutCasings, stowage, pot));
            return all;
        }

        /// <summary>
        /// The stacks on a casing's lid: whole on the lid, clear of every reserve, and as many pots lower than a deck
        /// stack as the casing is pots high, so their tops stand level.
        /// </summary>
        private static List<PotColumn> PackLid(BoatDeckDef deck, DeckCasing casing, IReadOnlyList<Rect> reserves,
                                               DeckPotStowageDef stowage, PotStackDef pot)
        {
            Rect r = casing.PlanRect;
            int area = Array.FindIndex(deck.Areas, x => x != null && x.Kind == DeckAreaKind.Deck && Array.IndexOf(stowage.AreaIds, x.Id) >= 0);
            float high = area >= 0 ? casing.TopMeters - deck.HeightAt(area, r.center) : 0f;
            int tiers = pot.MaxTiersOn(DeckStackSurface.Deck) - Mathf.Max(0, Mathf.RoundToInt(high / Mathf.Max(0.01f, pot.StepMeters)));
            if (area < 0 || tiers <= 0) return new List<PotColumn>();
            var outline = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            List<PotColumn> lid = PackArea(outline, null, _ => casing.TopMeters, reserves, pot.FootprintMeters,
                                           stowage.ClearanceMeters, stowage.Orientation, tiers);
            for (int i = 0; i < lid.Count; i++) { PotColumn c = lid[i]; c.OnLid = true; lid[i] = c; }
            return lid;
        }

        /// <summary>Half the width of the strip down a washboard's middle a rail stack's runners must stand on, metres.</summary>
        public const float RailProbeHalfMeters = 0.12f;

        /// <summary>
        /// A washboard's stacks: pots lying along the rail (a board is narrower than a pot is long), in a row down
        /// its length, each with its outer side flush with the board's outer edge so nothing hangs over the water.
        /// A slot is used when a strip down the board's middle the pot's length long lies inside the outline, the pot's
        /// plan is clear of every reserve, and it does not run into a deck stack. It stands at the board's highest
        /// point under its runners (the board is cambered). The row's start slides in eighths of the slack and the
        /// start with the most stacks wins; a tie keeps the earlier start.
        /// </summary>
        public static List<PotColumn> PackWashboard(Vector2[] outline, Func<Vector2, float> height, IReadOnlyList<Rect> reserves,
                                                    IReadOnlyList<PotColumn> deckColumns, Vector2 footprint, float clearance,
                                                    int maxTiers)
        {
            var best = new List<PotColumn>();
            if (outline == null || outline.Length < 3 || maxTiers <= 0) return best;
            Vector4 bounds = DeckAreaMath.BoundsOf(outline);
            float slot = footprint.x + 2f * clearance;
            int n = Mathf.FloorToInt((bounds.w - bounds.y) / slot + 1e-4f);
            if (n < 1) return best;
            Vector2 plan = new Vector2(footprint.y, footprint.x);
            float slack = (bounds.w - bounds.y) - n * slot;
            foreach (float oy in SlideOffsets(slack))
            {
                var row = new List<PotColumn>();
                for (int i = 0; i < n; i++)
                {
                    float y = bounds.y + oy + (i + 0.5f) * slot;
                    if (!SpanAt(outline, y, out float x0, out float x1)) continue;
                    float mid = 0.5f * (x0 + x1);
                    Rect probe = new Rect(mid - RailProbeHalfMeters, y - 0.5f * footprint.x, 2f * RailProbeHalfMeters, footprint.x);
                    if (!Fits(probe, outline, null)) continue;
                    // Outer side flush with the board's outer edge (the edge farther from her centreline).
                    bool starboard = mid > 0f;
                    float outer = starboard ? x1 : x0;
                    float cx = outer - (starboard ? 1f : -1f) * 0.5f * plan.x;
                    var c = new Vector2(cx, y);
                    Rect r = new Rect(c - 0.5f * plan, plan);
                    if (HitsAny(r, reserves) || HitsAnyColumn(r, deckColumns)) continue;
                    float z = float.MinValue;
                    if (height != null)
                        foreach (Vector2 p in new[] { new Vector2(probe.xMin, probe.yMin), new Vector2(probe.xMax, probe.yMin),
                                                      new Vector2(probe.xMin, probe.yMax), new Vector2(probe.xMax, probe.yMax), probe.center })
                            z = Mathf.Max(z, height(p));
                    row.Add(new PotColumn
                    {
                        BaseLocalMeters = new Vector3(c.x, c.y, height != null ? z : 0f),
                        AlongHull = true,
                        MaxTiers = maxTiers,
                        Surface = DeckStackSurface.Washboard,
                        HalfExtentsMeters = 0.5f * plan,
                    });
                }
                if (row.Count > best.Count) best = row;
            }
            return best;
        }

        /// <summary>The outline's extent across at <paramref name="y"/>: its lowest and highest crossing.</summary>
        public static bool SpanAt(Vector2[] poly, float y, out float x0, out float x1)
        {
            x0 = float.MaxValue; x1 = float.MinValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > y) == (b.y > y)) continue;
                float x = a.x + (y - a.y) * (b.x - a.x) / (b.y - a.y);
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
            }
            return x1 > x0;
        }

        private static bool HitsAnyColumn(Rect r, IReadOnlyList<PotColumn> columns)
        {
            if (columns == null) return false;
            const float e = 1e-4f;
            foreach (PotColumn c in columns)
            {
                Rect q = c.PlanRect;
                if (r.xMin < q.xMax - e && r.xMax > q.xMin + e && r.yMin < q.yMax - e && r.yMax > q.yMin + e) return true;
            }
            return false;
        }

        /// <summary>
        /// The pure core: columns of a pot <paramref name="footprint"/> (x along the pot, y across it) packed into
        /// one outline, outside its holes and every reserve.
        /// </summary>
        public static List<PotColumn> PackArea(Vector2[] outline, IReadOnlyList<Vector2[]> holes, Func<Vector2, float> height,
                                               IReadOnlyList<Rect> reserves, Vector2 footprint, float clearance,
                                               PotStowageOrientation orientation, int maxTiers, float edgeInset = 0f)
        {
            if (outline == null || outline.Length < 3) return new List<PotColumn>();
            Vector4 bounds = DeckAreaMath.BoundsOf(outline);
            List<PotColumn> best = null;
            foreach (bool along in new[] { true, false })
            {
                if (orientation == PotStowageOrientation.AlongHull && !along) continue;
                if (orientation == PotStowageOrientation.Athwartships && along) continue;
                // The cell a column takes in the hull frame: its plan plus the clearance on every side.
                Vector2 plan = along ? new Vector2(footprint.y, footprint.x) : footprint;
                Vector2 cell = plan + 2f * clearance * Vector2.one;
                int nx = Mathf.FloorToInt((bounds.z - bounds.x) / cell.x + 1e-4f);
                int ny = Mathf.FloorToInt((bounds.w - bounds.y) / cell.y + 1e-4f);
                if (nx < 1 || ny < 1) continue;
                float slackX = (bounds.z - bounds.x) - nx * cell.x, slackY = (bounds.w - bounds.y) - ny * cell.y;
                foreach (float oy in RowOffsets(slackY))
                {
                    var cols = new List<PotColumn>();
                    // Each row slides athwartships on its own (in eighths of the slack), so a row aft where the hull
                    // narrows, or beside the hauler station, keeps as many stacks as it can hold.
                    for (int j = 0; j < ny; j++)
                    {
                        List<PotColumn> rowBest = null;
                        foreach (float ox in SlideOffsets(slackX))
                        {
                            var row = new List<PotColumn>();
                            for (int i = 0; i < nx; i++)
                            {
                                var c = new Vector2(bounds.x + ox + (i + 0.5f) * cell.x, bounds.y + oy + (j + 0.5f) * cell.y);
                                Rect r = new Rect(c - 0.5f * plan, plan);
                                // Kept in from the area's edge by the inset as well: a tall stack stands inside the
                                // bulwarks, never on the line of the transom or the coaming.
                                Vector2 kept = cell + 2f * Mathf.Max(0f, edgeInset) * Vector2.one;
                                Rect withClearance = new Rect(c - 0.5f * kept, kept);
                                if (!Fits(withClearance, outline, holes)) continue;
                                if (HitsAny(r, reserves)) continue;
                                row.Add(new PotColumn
                                {
                                    BaseLocalMeters = new Vector3(c.x, c.y, height != null ? height(c) : 0f),
                                    AlongHull = along,
                                    MaxTiers = maxTiers,
                                    Surface = DeckStackSurface.Deck,
                                    HalfExtentsMeters = 0.5f * plan,
                                });
                            }
                            if (rowBest == null || row.Count > rowBest.Count) rowBest = row;
                        }
                        if (rowBest != null) cols.AddRange(rowBest);
                    }
                    if (best == null || cols.Count > best.Count) best = cols;
                }
            }
            return best ?? new List<PotColumn>();
        }

        /// <summary>The grid's fore-and-aft starts inside its slack: flush aft, centred, flush forward.</summary>
        private static IEnumerable<float> RowOffsets(float slack)
        {
            yield return 0f;
            if (slack > 1e-4f) { yield return 0.5f * slack; yield return slack; }
        }

        /// <summary>A row's athwartships starts: the slack in eighths, port edge first.</summary>
        private static IEnumerable<float> SlideOffsets(float slack)
        {
            if (slack <= 1e-4f) { yield return 0f; yield break; }
            for (int k = 0; k <= 8; k++) yield return k * slack / 8f;
        }

        /// <summary>True when the whole rectangle lies inside the outline and outside every hole: its corners and edge
        /// midpoints inside, and no outline edge crossing it.</summary>
        public static bool Fits(Rect r, Vector2[] outline, IReadOnlyList<Vector2[]> holes)
        {
            Vector2[] probe =
            {
                new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax),
                new Vector2(r.center.x, r.yMin), new Vector2(r.xMax, r.center.y), new Vector2(r.center.x, r.yMax),
                new Vector2(r.xMin, r.center.y), r.center,
            };
            foreach (Vector2 p in probe) if (!Inside(p, outline)) return false;
            if (EdgeCrosses(r, outline)) return false;
            if (holes != null)
                foreach (Vector2[] h in holes)
                {
                    if (EdgeCrosses(r, h)) return false;
                    foreach (Vector2 p in probe) if (Inside(p, h)) return false;
                    if (h.Length > 0 && r.Contains(h[0])) return false;
                }
            return true;
        }

        private static bool HitsAny(Rect r, IReadOnlyList<Rect> reserves)
        {
            if (reserves == null) return false;
            const float e = 1e-4f;
            foreach (Rect q in reserves)
                if (r.xMin < q.xMax - e && r.xMax > q.xMin + e && r.yMin < q.yMax - e && r.yMax > q.yMin + e) return true;
            return false;
        }

        /// <summary>Even-odd point in polygon.</summary>
        public static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) c = !c;
            }
            return c;
        }

        private static bool EdgeCrosses(Rect r, Vector2[] poly)
        {
            Vector2[] q = { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                for (int k = 0; k < 4; k++)
                    if (SegmentsCross(poly[j], poly[i], q[k], q[(k + 1) % 4])) return true;
            return false;
        }

        private static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float d1 = Cross(d - c, a - c), d2 = Cross(d - c, b - c), d3 = Cross(b - a, c - a), d4 = Cross(b - a, d - a);
            return ((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f));
        }

        private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        /// <summary>Every pot the columns hold when full.</summary>
        public static int Capacity(IReadOnlyList<PotColumn> columns)
        {
            int n = 0;
            if (columns != null) foreach (PotColumn c in columns) n += Mathf.Max(0, c.MaxTiers);
            return n;
        }

        /// <summary>
        /// How many pots stand in each column when <paramref name="pots"/> are aboard. The deck is loaded from its
        /// middle out and set from the edges in: deck stacks nearest the middle of the deck's stacks fill first,
        /// the rail (washboard) stacks last, so as she sets, the stacks at the rails and the transom go first and
        /// the last ones aboard stand well inboard. A stack on a casing's lid comes after them all: up to there the lid
        /// is free, and it is the first to go. Ties go to the stack farther from the hauler, then to the earlier
        /// column. Each column fills to its cap before the next.
        /// </summary>
        public static int[] Fill(IReadOnlyList<PotColumn> columns, Vector2 haulerLocal, int pots)
        {
            int n = columns?.Count ?? 0;
            var tiers = new int[n];
            if (n == 0 || pots <= 0) return tiers;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            Vector2 middle = Vector2.zero;
            int onDeck = 0;
            for (int i = 0; i < n; i++)
                if (columns[i].Surface != DeckStackSurface.Washboard && !columns[i].OnLid) { middle += (Vector2)columns[i].BaseLocalMeters; onDeck++; }
            if (onDeck > 0) middle /= onDeck;
            Array.Sort(order, (a, b) =>
            {
                if (columns[a].OnLid != columns[b].OnLid) return columns[a].OnLid ? 1 : -1;
                bool ra = columns[a].Surface == DeckStackSurface.Washboard, rb = columns[b].Surface == DeckStackSurface.Washboard;
                if (ra != rb) return ra ? 1 : -1;
                float ma = Mathf.Round(((Vector2)columns[a].BaseLocalMeters - middle).sqrMagnitude * 1000f);
                float mb = Mathf.Round(((Vector2)columns[b].BaseLocalMeters - middle).sqrMagnitude * 1000f);
                int c = ma.CompareTo(mb);
                if (c != 0) return c;
                float da = ((Vector2)columns[a].BaseLocalMeters - haulerLocal).sqrMagnitude;
                float db = ((Vector2)columns[b].BaseLocalMeters - haulerLocal).sqrMagnitude;
                c = db.CompareTo(da);
                return c != 0 ? c : a.CompareTo(b);
            });
            int left = pots;
            foreach (int i in order)
            {
                if (left <= 0) break;
                int t = Mathf.Min(Mathf.Max(0, columns[i].MaxTiers), left);
                tiers[i] = t;
                left -= t;
            }
            return tiers;
        }
    }
}
