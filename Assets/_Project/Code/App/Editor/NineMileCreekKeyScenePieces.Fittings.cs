#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Step 21's fittings</b>: what a placed row carries beyond its picture, each read from the bakes and the records
    /// and turned into the game's own pieces by <see cref="KeySceneFittingsDef"/>.
    /// <list type="bullet">
    /// <item><b>Lamps.</b> A sidecar variant's <c>lights[]</c> (in the picture's frame, turned to the row's facing), or,
    /// when the row's art names none, the record's own <see cref="KeySceneDef.Lights"/> for that row. Each is the shore's
    /// ordinary lamp: a <see cref="SceneLight"/> with a <see cref="PreconfiguredLight"/>, so it wears its preset's lit
    /// glass and comes on with the dark through the light's own gate. Reach, strength and the shadow word are the bake's;
    /// the colour picks the preset.</item>
    /// <item><b>Window glow.</b> Each cluster of lit glass in the bake's overlay (the creek-and-camp <c>glow</c>, the
    /// shore's <c>night</c>) is a window spill at the foot of the wall below it.</item>
    /// <item><b>Walk strips.</b> A kit deck whose anchors give its run and height is stood on at the row's height plus
    /// the deck's (<see cref="StandablePlatform"/>).</item>
    /// <item><b>Footprints.</b> A piece with no sidecar blocks on the record's footprint for it.</item>
    /// </list>
    /// </summary>
    public static partial class NineMileCreekKeyScenePieces
    {
        public const string FittingsPath = "Assets/_Project/Data/Regions/NineMileCreek/KeySceneFittings.asset";

        /// <summary>One light a piece carries, offset from the piece's ground point in world axes.</summary>
        public sealed class PieceLight
        {
            public Vector2 Offset;
            public float Height;
            public string Colour = "";
            public float ReachMetres;
            public float Intensity;
            public string When = "";
            public bool CastsShadows;
            public string From = "";

            public PieceLight Turned(int dir) => new PieceLight
            {
                Offset = SetPieceDef.ToWorld(Offset, dir), Height = Height, Colour = Colour, ReachMetres = ReachMetres,
                Intensity = Intensity, When = When, CastsShadows = CastsShadows, From = From,
            };
        }

        /// <summary>A standable deck: its outline from the piece's ground point and its height above it.</summary>
        public sealed class DeckStrip
        {
            public Vector2[] Corners = Array.Empty<Vector2>();
            public float Z;

            public DeckStrip Turned(int dir) => new DeckStrip { Corners = Corners.Select(c => SetPieceDef.ToWorld(c, dir)).ToArray(), Z = Z };

            /// <summary>The run from <paramref name="shore"/> to <paramref name="end"/>, <paramref name="width"/> across.</summary>
            public static DeckStrip Run(Vector2 shore, Vector2 end, float width, float z)
            {
                Vector2 along = (end - shore).normalized, across = new Vector2(-along.y, along.x) * (width * 0.5f);
                return new DeckStrip { Corners = new[] { shore - across, end - across, end + across, shore + across }, Z = z };
            }

            /// <summary>The world rectangle at <paramref name="at"/>, or null when the outline is not one (a diagonal run).</summary>
            public Rect? RectAt(Vector2 at, float tolerance)
            {
                Vector2[] pts = Corners.Select(c => c + at).ToArray();
                Rect r = Rect.MinMaxRect(pts.Min(p => p.x), pts.Min(p => p.y), pts.Max(p => p.x), pts.Max(p => p.y));
                bool square = pts.All(p => (Mathf.Abs(p.x - r.xMin) <= tolerance || Mathf.Abs(p.x - r.xMax) <= tolerance)
                                         && (Mathf.Abs(p.y - r.yMin) <= tolerance || Mathf.Abs(p.y - r.yMax) <= tolerance));
                return square ? r : (Rect?)null;
            }
        }

        /// <summary>The tolerance, metres, within which a turned deck still counts as square to the world.</summary>
        const float SquareTolerance = 0.001f;

        static KeySceneFittingsDef s_fittings;

        public static KeySceneFittingsDef Fittings()
        {
            if (s_fittings != null) return s_fittings;
            s_fittings = AssetDatabase.LoadAssetAtPath<KeySceneFittingsDef>(FittingsPath);
            return s_fittings ?? throw new Refusal($"{Step}: no fittings record at {FittingsPath}.");
        }

        // ---- reading -------------------------------------------------------------------------------------------------

        /// <summary>A sidecar variant's <c>lights[]</c>, in the sidecar's frame.</summary>
        static List<PieceLight> ReadLights(Json lights, string what)
        {
            var all = new List<PieceLight>();
            if (lights == null || lights.Kind != Json.Of.Array) return all;
            foreach (Json l in lights.Items)
            {
                Json at = l.Get("at") ?? throw new Refusal($"{Step}: {what}: a light with no place.");
                all.Add(new PieceLight
                {
                    Offset = new Vector2(at.Items[0].Float(what), at.Items[1].Float(what)),
                    Height = at.Items.Count > 2 ? at.Items[2].Float(what) : 0f,
                    Colour = l.Get("colour")?.Text ?? "",
                    ReachMetres = l.Get("reachM")?.Float(what) ?? 0f,
                    Intensity = l.Get("intensity")?.Float(what) ?? 0f,
                    When = l.Get("when")?.Text ?? "",
                    CastsShadows = l.Get("castsShadows")?.IsTrue ?? false,
                    From = what,
                });
            }
            return all;
        }

        /// <summary>A set-pieces kit sidecar's deck, when its walk word is a deck's and its anchors give the deck's run
        /// (shore, end, width, deck height) or box (box, z). Null otherwise.</summary>
        static DeckStrip ReadDeck(Json json, string file, KeySceneFittingsDef fittings)
        {
            string walk = json.Get("walk")?.Text ?? "";
            if (!(fittings.DeckWalkWords ?? Array.Empty<string>()).Contains(walk)) return null;
            Json anchors = json.Get("anchors");
            Json deck = anchors?.Get("deck");
            if (deck == null) return null;
            if (deck.Kind == Json.Of.Number && anchors.Get("shore") != null && anchors.Get("end") != null && anchors.Get("width") != null)
            {
                Json s = anchors.Get("shore"), e = anchors.Get("end");
                return DeckStrip.Run(new Vector2(s.Items[0].Float(file), s.Items[1].Float(file)),
                    new Vector2(e.Items[0].Float(file), e.Items[1].Float(file)), anchors.Get("width").Float(file), deck.Float(file));
            }
            if (deck.Kind == Json.Of.Object && deck.Get("box") != null && deck.Get("z") != null)
                return new DeckStrip { Corners = Box(deck.Get("box"), file), Z = deck.Get("z").Float(file) };
            return null;
        }

        // ---- planning --------------------------------------------------------------------------------------------------

        /// <summary>What the record adds to a row's art: its own lights when the art names none, and a footprint when the
        /// art blocks nowhere.</summary>
        static void Fit(KeySceneDef scene, KeyScenePiece row, Resolved art, KeySceneFittingsDef fittings)
        {
            if (art.Lights.Count == 0)
                foreach (KeySceneLight l in scene.Lights ?? Array.Empty<KeySceneLight>())
                {
                    if (l == null || l.PieceId != row.Id) continue;
                    art.Lights.Add(new PieceLight
                    {
                        Offset = new Vector2(l.At.x, l.At.y), Height = l.At.z, Colour = l.Colour, ReachMetres = l.ReachMetres,
                        Intensity = l.Intensity, When = l.When, CastsShadows = fittings.RecordLightsCastShadows, From = scene.Id,
                    });
                }
            if (art.Walls.Count == 0)
            {
                KeySceneFittingsDef.PieceFootprint f = fittings.FootprintFor(row.Piece, key =>
                    (row.Options ?? Array.Empty<KeySceneOption>()).FirstOrDefault(o => o != null && o.Key == key)?.Value);
                if (f != null) art.Walls.Add(FootprintWall(f.LengthMetres, f.WidthMetres, row.Dir - f.FrameDir));
            }
        }

        /// <summary>A footprint's rectangle about the ground point, turned to the row's facing.</summary>
        public static Vector2[] FootprintWall(float length, float width, int dir)
        {
            float l = length * 0.5f, w = width * 0.5f;
            return new[] { new Vector2(-w, -l), new Vector2(w, -l), new Vector2(w, l), new Vector2(-w, l) }
                .Select(p => SetPieceDef.ToWorld(p, dir)).ToArray();
        }

        /// <summary>Is the light placed after dark? Refuses a word the record does not know.</summary>
        static bool Lit(PieceLight light, KeySceneFittingsDef fittings, string rowId)
        {
            if ((fittings.LitWhen ?? Array.Empty<string>()).Contains(light.When)) return true;
            if ((fittings.UnlitWhen ?? Array.Empty<string>()).Contains(light.When)) return false;
            throw new Refusal($"{Step}: {rowId}: a light lit '{light.When}', which {FittingsPath} does not name.");
        }

        static LightPresets.Kind PresetNamed(string name, string what)
        {
            if (!Enum.TryParse(name, out LightPresets.Kind kind) || !Enum.IsDefined(typeof(LightPresets.Kind), kind))
                throw new Refusal($"{Step}: {what}: no light preset '{name}'.");
            return kind;
        }

        // ---- the window glow ---------------------------------------------------------------------------------------------

        /// <summary>One window spill: where its pool stands from the piece's ground point and how high the glass is.</summary>
        public struct GlowSite
        {
            public Vector2 Foot;
            public float Rise;
            public int Pixels;
        }

        /// <summary>A lit-glass cluster in picture pixels (x right, y up from the bottom row).</summary>
        public struct GlowCluster
        {
            public float X, Y;
            public int Pixels;
        }

        /// <summary>
        /// The clusters of lit pixels in a <paramref name="width"/> x <paramref name="height"/> mask (row 0 at the bottom).
        /// Pixels are binned into cells <paramref name="cellPixels"/> wide; lit cells touching (eight ways) are one cluster;
        /// clusters under <paramref name="minPixels"/> are dropped; then the two nearest are joined, weighted by size,
        /// until at most <paramref name="maxClusters"/> remain. Pure and deterministic (scan order).
        /// </summary>
        public static List<GlowCluster> Clusters(bool[] lit, int width, int height, int cellPixels, int minPixels, int maxClusters)
        {
            int cell = Math.Max(1, cellPixels);
            int cw = (width + cell - 1) / cell, ch = (height + cell - 1) / cell;
            var count = new int[cw * ch];
            var sx = new double[cw * ch];
            var sy = new double[cw * ch];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (!lit[y * width + x]) continue;
                    int c = (y / cell) * cw + x / cell;
                    count[c]++; sx[c] += x; sy[c] += y;
                }
            var seen = new bool[cw * ch];
            var clusters = new List<(double x, double y, int n)>();
            var stack = new Stack<int>();
            for (int start = 0; start < count.Length; start++)
            {
                if (count[start] == 0 || seen[start]) continue;
                double tx = 0, ty = 0; int tn = 0;
                seen[start] = true; stack.Push(start);
                while (stack.Count > 0)
                {
                    int c = stack.Pop();
                    tx += sx[c]; ty += sy[c]; tn += count[c];
                    int cx = c % cw, cy = c / cw;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
                            int n = ny * cw + nx;
                            if (count[n] == 0 || seen[n]) continue;
                            seen[n] = true; stack.Push(n);
                        }
                }
                if (tn >= minPixels) clusters.Add((tx / tn, ty / tn, tn));
            }
            while (clusters.Count > Math.Max(1, maxClusters))
            {
                int bi = 0, bj = 1; double best = double.MaxValue;
                for (int i = 0; i < clusters.Count; i++)
                    for (int j = i + 1; j < clusters.Count; j++)
                    {
                        double ddx = clusters[i].x - clusters[j].x, ddy = clusters[i].y - clusters[j].y, d = ddx * ddx + ddy * ddy;
                        if (d < best) { best = d; bi = i; bj = j; }
                    }
                var a = clusters[bi]; var b = clusters[bj]; int m = a.n + b.n;
                clusters[bi] = ((a.x * a.n + b.x * b.n) / m, (a.y * a.n + b.y * b.n) / m, m);
                clusters.RemoveAt(bj);
            }
            return clusters.Select(c => new GlowCluster { X = (float)c.x, Y = (float)c.y, Pixels = c.n }).ToList();
        }

        /// <summary>The lowest drawn pixel of column <paramref name="x"/> at or below row <paramref name="top"/>, or -1.</summary>
        public static int FootRow(bool[] drawn, int width, int x, int top)
        {
            for (int y = 0; y <= top; y++) if (drawn[y * width + x]) return y;
            return -1;
        }

        static readonly Dictionary<string, (int w, int h, Color32[] px)> s_pictures = new Dictionary<string, (int, int, Color32[])>(StringComparer.Ordinal);

        static (int w, int h, Color32[] px) Picture(string path)
        {
            if (s_pictures.TryGetValue(path, out var had)) return had;
            if (!File.Exists(path)) throw new Refusal($"{Step}: {path} is missing.");
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 8 || bytes[0] != 0x89 || bytes[1] != (byte)'P') throw new Refusal($"{Step}: {path} is not a picture (an LFS pointer?).");
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!t.LoadImage(bytes, false)) throw new Refusal($"{Step}: {path} does not decode.");
                var pic = (t.width, t.height, t.GetPixels32());
                s_pictures[path] = pic;
                return pic;
            }
            finally { UnityEngine.Object.DestroyImmediate(t); }
        }

        /// <summary>
        /// The foot of the wall below a window, metres in the piece's shown frame from its ground point: of the wall blocks
        /// whose span holds <paramref name="x"/>, each block's front face there (its lowest edge crossing), and of those at
        /// or below <paramref name="below"/> the one nearest it. Null when no block stands under the window. Pure.
        /// </summary>
        public static float? WallFootMetres(IReadOnlyList<Vector2[]> walls, float x, float below)
        {
            float? best = null;
            if (walls == null) return null;
            foreach (Vector2[] wall in walls)
            {
                if (wall == null || wall.Length < 3) continue;
                float? front = null;
                for (int i = 0; i < wall.Length; i++)
                {
                    Vector2 a = wall[i], b = wall[(i + 1) % wall.Length];
                    if (Mathf.Approximately(a.x, b.x) || x < Mathf.Min(a.x, b.x) || x > Mathf.Max(a.x, b.x)) continue;
                    float y = Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x));
                    if (front == null || y < front.Value) front = y;
                }
                if (front == null || front.Value > below) continue;
                if (best == null || front.Value > best.Value) best = front;
            }
            return best;
        }

        /// <summary>The window spills of one piece: each lit cluster of <paramref name="overlayPath"/>, standing at the foot
        /// of the wall below it (<see cref="WallFootMetres"/>, when the fittings ask and <paramref name="walls"/> has one
        /// there), else at the foot of the day picture's silhouette below it.</summary>
        public static List<GlowSite> GlowSites(string overlayPath, Sprite day, KeySceneFittingsDef fittings, string rowId,
            IReadOnlyList<Vector2[]> walls = null)
        {
            string dayPath = AssetDatabase.GetAssetPath(day);
            var glow = Picture(overlayPath);
            var pic = Picture(dayPath);
            if (glow.w != pic.w || glow.h != pic.h)
                throw new Refusal($"{Step}: {rowId}: the lit overlay {overlayPath} is not its day picture's size.");
            if (Mathf.RoundToInt(day.rect.width) != pic.w || Mathf.RoundToInt(day.rect.height) != pic.h)
                throw new Refusal($"{Step}: {rowId}: {dayPath}'s sprite is not the whole picture.");
            float ppu = day.pixelsPerUnit;
            byte threshold = (byte)Mathf.Clamp(Mathf.RoundToInt(fittings.GlowAlphaThreshold * 255f), 1, 255);
            var lit = new bool[glow.w * glow.h];
            var drawn = new bool[pic.w * pic.h];
            for (int i = 0; i < lit.Length; i++) { lit[i] = glow.px[i].a >= threshold; drawn[i] = pic.px[i].a >= threshold; }
            var sites = new List<GlowSite>();
            Vector2 pivot = day.pivot;
            foreach (GlowCluster c in Clusters(lit, glow.w, glow.h, Mathf.Max(1, Mathf.RoundToInt(fittings.GlowMergeMetres * ppu * 0.5f)),
                         fittings.MinGlowPixels, fittings.MaxGlowsPerPiece))
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(c.X), 0, pic.w - 1), top = Mathf.Clamp(Mathf.RoundToInt(c.Y), 0, pic.h - 1);
                int foot = FootRow(drawn, pic.w, x, top);
                float footY = foot < 0 ? pivot.y : foot;
                float? wallFoot = fittings.WindowGlowFootAtWalls
                    ? WallFootMetres(walls, (c.X - pivot.x) / ppu, (c.Y - pivot.y) / ppu) : null;
                if (wallFoot.HasValue) footY = pivot.y + wallFoot.Value * ppu;
                sites.Add(new GlowSite
                {
                    Foot = new Vector2((c.X - pivot.x) / ppu, (footY - pivot.y) / ppu),
                    Rise = Mathf.Max(0f, (c.Y - footY) / ppu),
                    Pixels = c.Pixels,
                });
            }
            return sites;
        }

        /// <summary>The spills whose foot is at least <paramref name="clearance"/> metres from every one of the piece's own
        /// lamps (zero keeps them all): a spill on a lamp's ground doubles its pool into a hot spot. Pure.</summary>
        public static List<GlowSite> ClearOfLamps(List<GlowSite> sites, IReadOnlyList<Vector2> lampFeet, float clearance)
        {
            if (clearance <= 0f || lampFeet == null || lampFeet.Count == 0) return sites;
            return sites.Where(s => lampFeet.All(f => (s.Foot - f).sqrMagnitude >= clearance * clearance)).ToList();
        }

        // ---- writing -------------------------------------------------------------------------------------------------------

        /// <summary>A placed row's fittings as children of its object: its lamps, its window spills and its deck.
        /// Returns the children's transforms.</summary>
        static List<long> PlaceFittings(KeyScenePiece row, Resolved art, long pieceTransform, Func<string, long> alloc,
            List<(string name, string text)> wanted, KeySceneFittingsDef fittings)
        {
            var children = new List<long>();
            ScriptRef lightScript = W.Script("Assets/_Project/Code/Art/SceneLight.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.SceneLight");
            ScriptRef presetScript = W.Script("Assets/_Project/Code/Art/PreconfiguredLight.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.PreconfiguredLight");

            void Light(string key, string name, Vector2 local, LightPresets.Kind kind, float fitting, bool drawsBloom, bool shadows,
                float height, float bloomLift, float reach, float scale)
            {
                long g = alloc(key + "/go"), t = alloc(key + "/tr"), l = alloc(key + "/light"), p = alloc(key + "/preset");
                children.Add(t);
                LightPresets.Config look = LightPresets.For(kind);
                wanted.Add((key + "/go", W.GameObjectYaml(g, name, new[] { t, l, p })));
                wanted.Add((key + "/tr", W.TransformYaml(t, g, local, Array.Empty<long>(), pieceTransform)));
                wanted.Add((key + "/light", W.MonoBehaviourYaml(l, g, lightScript, W.LightFields(look,
                    fitting > 0f ? LightPresets.BloomForFitting(fitting) : look.Range, drawsBloom, shadows, height, bloomLift, reach, scale))));
                wanted.Add((key + "/preset", W.MonoBehaviourYaml(p, g, presetScript, new[] {
                    "  _preset: " + ((int)kind).ToString(CultureInfo.InvariantCulture), "  _intensityScale: " + F(scale),
                    "  _fittingWidthMetres: " + F(fitting), "  _reachOverrideMetres: " + F(reach) })));
            }

            int lamp = 0;
            var lampFeet = new List<Vector2>();
            foreach (PieceLight pl in art.Lights)
            {
                if (!Lit(pl, fittings, row.Id)) continue;
                lampFeet.Add(pl.Offset);
                KeySceneFittingsDef.LampLook look = fittings.LookFor(pl.Colour)
                    ?? throw new Refusal($"{Step}: {row.Id}: a light coloured '{pl.Colour}' ({pl.From}), which {FittingsPath} gives no look.");
                LightPresets.Kind kind = PresetNamed(look.Preset, FittingsPath + " " + look.Colour);
                float reach = pl.ReachMetres > 0f ? pl.ReachMetres : LightPresets.ReachMetres(kind);
                float scale = pl.Intensity > 0f ? pl.Intensity / look.IntensityAtPreset : 1f;
                Light(row.Id + "/lamp" + lamp, "lamp_" + lamp, pl.Offset, kind, look.FittingWidthMetres, drawsBloom: true, pl.CastsShadows,
                    pl.Height, pl.Height * IsoGround.HeightScale, reach, scale);
                lamp++;
            }

            if (fittings.PlaceWindowGlow && art.GlowPath != null)
            {
                LightPresets.Kind kind = PresetNamed(fittings.WindowGlowPreset, FittingsPath + " window glow");
                float reach = fittings.WindowGlowReachMetres > 0f ? fittings.WindowGlowReachMetres : LightPresets.ReachMetres(kind);
                List<GlowSite> sites = ClearOfLamps(GlowSites(art.GlowPath, art.Sprite, fittings, row.Id, art.Walls), lampFeet,
                    fittings.WindowGlowLampClearanceMetres);
                for (int i = 0; i < sites.Count; i++)
                    Light(row.Id + "/glow" + i, "windowGlow_" + i, sites[i].Foot, kind, 0f, drawsBloom: false, fittings.WindowGlowCastsShadows,
                        sites[i].Rise / IsoGround.HeightScale, sites[i].Rise, reach, fittings.WindowGlowIntensityScale);
            }

            if (art.Deck != null)
            {
                Rect rect = art.Deck.RectAt(row.At, SquareTolerance)
                    ?? throw new Refusal($"{Step}: {row.Id}: its deck runs on a diagonal, which a standable rectangle cannot hold.");
                string key = row.Id + "/walk";
                long g = alloc(key + "/go"), t = alloc(key + "/tr"), s = alloc(key + "/surface");
                children.Add(t);
                // Named for its row, so each deck is one name in the scene (the underside check reads decks by name).
                string deckId = row.Id + ".walk";
                wanted.Add((key + "/go", W.GameObjectYaml(g, deckId, new[] { t, s })));
                wanted.Add((key + "/tr", W.TransformYaml(t, g, Vector2.zero, Array.Empty<long>(), pieceTransform)));
                var deckFields = new List<string> { "  _id: " + deckId, "  _footprint:", "    serializedVersion: 2",
                    "    x: " + F(rect.x), "    y: " + F(rect.y), "    width: " + F(rect.width), "    height: " + F(rect.height),
                    "  _deckElevation: " + F(row.Z + art.Deck.Z) };
                // The calm mirror's picture of the deck: where its planks are drawn, and the piles it shows below them.
                if (fittings.DeckDrawnLifted) deckFields.Add("  _drawnLiftedByDeck: 1");
                if (fittings.DeckUnderside != null)
                {
                    if (!fittings.DeckUnderside.IsUsable) throw new Refusal($"{Step}: {FittingsPath} names an unusable deck underside.");
                    if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(fittings.DeckUnderside, out string undersideGuid, out long _))
                        throw new Refusal($"{Step}: {FittingsPath}'s deck underside is not an asset.");
                    deckFields.Add("  _underside: {fileID: 11400000, guid: " + undersideGuid + ", type: 2}");
                }
                wanted.Add((key + "/surface", W.MonoBehaviourYaml(s, g,
                    W.Script("Assets/_Project/Code/World/StandablePlatform.cs", "HiddenHarbours.World", "HiddenHarbours.World.StandablePlatform"),
                    deckFields)));
            }
            return children;
        }
    }
}
#endif
