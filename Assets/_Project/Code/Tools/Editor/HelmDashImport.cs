using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.Editor
{
    /// <summary>
    /// Makes the game's helm dash assets from the art's own records
    /// (<c>docs/art/rigs/ui/helm-dashes-1/data</c>), so no place or size is typed by hand. Run it
    /// again after a record changes: assets are updated in place and keep their guids.
    /// </summary>
    public static class HelmDashImport
    {
        public const string Source = "docs/art/rigs/ui/helm-dashes-1/";
        public const string DashFolder = "Assets/_Project/Data/Resources/Boats/HelmDashes";
        public const string PieceFolder = "Assets/_Project/Data/Boats/HelmPieces";
        /// <summary>The pieces a dash draws in her own cut: only the parts the strip or the card shows.</summary>
        public const string OwnPieceFolder = "Assets/_Project/Data/Boats/HelmDashPieces";
        /// <summary>The dashes' own pictures, a folder each, and their pieces' beside them.</summary>
        public const string ArtFolder = "Assets/_Project/Art/UI/Helm/Dashes/";
        const string SharedArt = "Assets/_Project/Art/UI/Helm/Instruments";
        const string Ledger = "Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/";
        public const string BoatFolder = "Assets/_Project/Data/Boats";
        const string PiecePrefix = "helm_piece.", GearPiece = "helm_piece.gear", TankPiece = "helm_piece.portable_tank";
        const string TankKind = "new:PortableTank", TillerCard = "stern";
        const int DrawnStates = 4;      // day, night, off, broken: the wet rows are not read

        static readonly string[] CardParts = { HelmDashDef.ArmPart, HelmDashDef.ThrottlePart, HelmDashDef.RunLampsPart };

        // What the strip never draws, so none of it is loaded: the lever finish no helm with this lever has,
        // the compass card with no power, and the contact sheets' stand-ins for the two live screens.
        static readonly HashSet<string> NotDrawn = new HashSet<string> { "lever_graphite", "card_unlit", "sample_chart", "screen" };

        [MenuItem("Hidden Harbours/Art/Import Helm Dashes")]
        public static void Run()
        {
            Directory.CreateDirectory(DashFolder);
            Directory.CreateDirectory(OwnPieceFolder);
            Directory.CreateDirectory(ArtFolder);
            AssetDatabase.Refresh();
            var shared = Load<HelmPieceDef>(PieceFolder).ToDictionary(p => p.Id);
            var inGame = Load<BoatHullDef>(BoatFolder).ToDictionary(h => h.Id);

            // One hull, one dash: a record of her own beats one she shares with others.
            // Sisters whose panels differ have a dash each, so a boat loads her own version's pictures alone.
            var wears = new SortedDictionary<string, (string id, JObject record, JToken version)>(StringComparer.Ordinal);
            foreach (string file in Directory.GetFiles(Source + "data/dashes", "*.json").OrderBy(p => p, StringComparer.Ordinal))
            {
                JObject r = JObject.Parse(File.ReadAllText(file));
                if (!Makes(r, file)) continue;
                foreach (JToken v in r["variants"] is JArray listed ? listed : new JArray(r))
                {
                    string id = (string)r["id"] + (r["variants"] is JArray ? "_" + (string)v["id"] : "");
                    foreach (string hull in Strings(v["hulls"]))
                        if (inGame.ContainsKey(hull) && (!wears.TryGetValue(hull, out var other) || r["hulls"].Count() < other.record["hulls"].Count()))
                            wears[hull] = (id, r, v);
                }
            }

            var index = new List<string>();
            foreach (var group in wears.GroupBy(w => w.Value.id))
            {
                JObject r = group.First().Value.record;
                string id = group.Key, name = AssetName("HelmDash", id);
                string path = DashFolder + "/" + name + ".asset";
                var dash = AssetDatabase.LoadAssetAtPath<HelmDashDef>(path);
                bool made = dash == null;
                if (made) dash = ScriptableObject.CreateInstance<HelmDashDef>();
                dash.Id = id;
                dash.HullIds = group.Select(w => w.Key).ToArray();
                string art = ArtFolder + AssetName("", (string)r["id"]) + "/";
                if ((string)r["kind"] == TillerCard) FillCard(dash, r, art, shared);
                else FillStrip(dash, r, group.First().Value.version, art, inGame);
                if (made) AssetDatabase.CreateAsset(dash, path);
                EditorUtility.SetDirty(dash);
                WriteIdentity(dash, id);
                index.AddRange(group.Select(w => w.Key + " " + name));
            }
            index.Sort(StringComparer.Ordinal);
            File.WriteAllText(DashFolder + "/index.txt", string.Join("\n", index) + "\n");
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(DashFolder + "/index.txt");
            HelmDashLibrary.ResetIndex();
            Debug.Log("[helm dashes] " + index.Count + " hulls, " + wears.Values.Select(w => w.id).Distinct().Count() + " dashes");
        }

        // The strips made into dashes; the other records wait for their boats' turn.
        static readonly string[] Strips = 
        {
            "mussel_boat", "cape", "console_skiff", "sport_skiff", "sport_skiff_2", "inflatable", "lobster_first_boat",
        };
        // The lobster boats have a record each.
        static readonly string[] StripsNamed = { "lobster_inshore_", "lobster_standard_", "lobster_offshore_" };

        static bool Makes(JObject r, string file)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            return (string)r["kind"] == TillerCard || Strips.Contains(name) || StripsNamed.Any(s => name.StartsWith(s, StringComparison.Ordinal));
        }

        // ---- the tiller card ------------------------------------------------------------------------------

        static void FillCard(HelmDashDef dash, JObject r, string art, IReadOnlyDictionary<string, HelmPieceDef> shared)
        {
            JToken stern = r["stern"];
            dash.CardSize = Point(stern["canvas"]);
            dash.Clamp = Point(stern["pivot"]);
            dash.Tiller = CardPiece(shared[PiecePrefix + (string)r["tiller"]]);
            dash.Stern = Picture(stern, art, default);
            dash.SternTrim = Picture(stern["trim"], art, dash.Stern.At);
            dash.Gear = shared[GearPiece];
            // The gear lamps stand in the corner across from the fuel tank, as far in from the edge as it is.
            JToken tank = r["lists"]["full"]["pieces"].First(p => (string)p["kind"] == TankKind);
            Vector2Int tankAt = Point(tank["at"]), tankSize = shared[TankPiece].Size;
            int left = tankAt.x, right = dash.CardSize.x - tankAt.x - tankSize.x;
            dash.FuelTank = shared[TankPiece];
            dash.FuelTankAt = tankAt;
            dash.GearAt = new Vector2Int(left < right ? dash.CardSize.x - left - dash.Gear.Size.x : right,
                                         dash.CardSize.y - dash.Gear.Size.y);
            if (!dash.HasTillerCard) throw new InvalidDataException(dash.Id + ": her record makes no tiller card");
        }

        // The tiller without what the card never draws (its body, its overlay, the broken arm), so none of
        // them is loaded with it. It carries the art's own sheets and frame tables.
        static HelmPieceDef CardPiece(HelmPieceDef art)
            => Piece(OwnPieceFolder + "/" + art.name + "Card.asset", art.Id + "_card", piece =>
            {
                piece.Size = art.Size;
                piece.Body = piece.Overlay = null;
                piece.Parts = art.Parts.Where(p => CardParts.Contains(p.Name)).ToArray();
            });

        // ---- the strip ------------------------------------------------------------------------------------

        static void FillStrip(HelmDashDef dash, JObject r, JToken v, string art, IReadOnlyDictionary<string, BoatHullDef> inGame)
        {
            bool open = (bool)r["open"];
            dash.Wheel = OwnPiece((string)r["wheel"]);
            dash.Tile = Picture(r["tile"], art, default);
            dash.Caps = Picture(r["caps"], art, default);
            JToken plates = r["plates"];
            dash.PlateSheet = Sheet((string)plates["sheet"], art, false);
            dash.Plates = ((JObject)plates["cells"]).Properties().Where(c => c.Name.StartsWith("blank_", StringComparison.Ordinal))
                .Select(c => c.Name.Substring("blank_".Length))
                .Select(w => new HelmDashPlate
                {
                    Width = int.Parse(w), BlankX = (int)plates["cells"]["blank_" + w][0], SeatX = (int)plates["cells"]["seat_" + w][0],
                }).ToArray();

            JToken panel = v["panel"] ?? r["panel"], list = (v["lists"] ?? r["lists"])["now"];
            var left = list["left"].Select(s => Slot(s, dash)).ToList();
            var right = list["right"].Select(s => Slot(s, dash)).ToList();
            AddMissing(dash, left, right, dash.HullIds.Select(h => inGame[h]).ToArray(), open);
            dash.Strips = new[]
            {
                new HelmDashStrip
                {
                    HullIds = dash.HullIds,
                    Panel = Picture(panel, art, default),
                    Trim = Picture(panel["trim"], art, default),
                    Sill = Picture(v["sill"] ?? r["sill"], art, default),
                    HullLine = Picture(r["line"], art, default),
                    HullLineRamp = (int?)r["line"]?["ramp"] ?? 0,
                    Ledges = Ledges(r, art),
                    LeftOfWheel = left.ToArray(), RightOfWheel = right.ToArray(),
                },
            };
            foreach (string hull in dash.HullIds)
            {
                HelmDashStrip strip = dash.StripFor(hull);
                if (strip == null) throw new InvalidDataException(dash.Id + ": no strip for " + hull);
                HelmBandLayoutDef layout = HelmOwnStrip.LayoutOf(dash, strip);
                bool drawn = HelmBandGeometry.CanDraw(inGame[hull].Helm.Rig, layout);
                UnityEngine.Object.DestroyImmediate(layout);
                if (!drawn) throw new InvalidDataException(dash.Id + ": her strip does not fit for " + hull);
            }
        }

        static HelmDashLedge[] Ledges(JObject r, string art)
        {
            var ledges = new List<HelmDashLedge>();
            if (r["ledge"] is JObject plain) ledges.Add(new HelmDashLedge { OwnerId = "", Things = Picture(plain, art, default) });
            if (r["owned"] is JObject hers) ledges.Add(new HelmDashLedge { OwnerId = (string)hers["owner"], Things = Picture(hers, art, default) });
            return ledges.ToArray();
        }

        static readonly HelmBandPieceKind[] Bought =
        {
            HelmBandPieceKind.GpsPlate, HelmBandPieceKind.RadarPlate, HelmBandPieceKind.SounderPlate,
            HelmBandPieceKind.Compass, HelmBandPieceKind.Fuel,
        };
        static readonly string[] Everything =
        {
            BoatEquipment.DepthSounderId, BoatEquipment.FishFinderId, BoatEquipment.RadarId, BoatEquipment.GpsId,
            BoatEquipment.CompassDomeId, BoatEquipment.CompassFlushId,
        };

        static bool Carries(BoatHullDef hull, HelmBandPieceKind kind)
        {
            if (kind == HelmBandPieceKind.Fuel) return hull.HasFuelEngine;
            HelmFit fit = BoatEquipment.EffectiveFit(hull, Everything);
            return !HelmBandController.IsEmptyMount(kind, in fit);
        }

        // A bought instrument is always there to see and to press: every place her helm can carry and her
        // record leaves out goes at the outer end, beside the end cap, to port while there is room.
        static void AddMissing(HelmDashDef dash, List<HelmDashSlot> left, List<HelmDashSlot> right, BoatHullDef[] hulls, bool open)
        {
            foreach (HelmBandPieceKind kind in Bought)
            {
                if (left.Concat(right).Any(s => s.Kind == kind) || !hulls.Any(h => Carries(h, kind))) continue;
                HelmPieceDef piece = Usual(kind, open);
                var slot = new HelmDashSlot { Kind = kind, Width = piece.Size.x, Piece = piece, Plate = piece.Size.x };
                if (left.Sum(s => s.Width) + slot.Width <= HelmBandGeometry.SideMaxW) left.Insert(1, slot);
                else right.Insert(right.Count - 1, slot);
            }
        }

        static HelmPieceDef Usual(HelmBandPieceKind kind, bool open)
        {
            switch (kind)
            {
                case HelmBandPieceKind.SounderPlate: return OwnPiece("sounder_bare");
                case HelmBandPieceKind.RadarPlate: return OwnPiece("radar_bare");
                case HelmBandPieceKind.GpsPlate: return OwnPiece("plotter_bare");
                case HelmBandPieceKind.Fuel: return OwnPiece("fuel_bare");
                case HelmBandPieceKind.Compass: return OwnPiece(open ? "compass_white_bare" : "compass_bare");
                default: throw new InvalidDataException("no usual piece for " + kind);
            }
        }

        static HelmDashSlot Slot(JToken s, HelmDashDef dash)
        {
            var kind = (HelmBandPieceKind)Enum.Parse(typeof(HelmBandPieceKind), (string)s["kind"]);
            var slot = new HelmDashSlot
            {
                Kind = kind, Width = (int)s["w"], Plate = (int?)s["plate"] ?? 0, Seat = ((int?)s["seat"] ?? 0) != 0,
            };
            string piece = (string)s["piece"], gear = (string)s["gear"];
            if (piece != null) slot.Piece = OwnPiece(piece);
            else if (kind != HelmBandPieceKind.Cap) slot.Piece = Usual(kind, false);     // her mount stands empty until she buys
            if (gear != null) slot.Gear = OwnPiece(gear);
            if (s["switches"] != null)
            {
                int sockets = slot.Piece.Parts[slot.Piece.PartIndex(HelmBandController.RockerPart)].Sockets.Length;
                List<string> bank = Strings(s["switches"]).ToList();
                while (bank.Count < sockets) bank.Add(HelmBandController.CapFrame);
                slot.Switches = bank.ToArray();
            }
            return slot;
        }

        // ---- pieces ---------------------------------------------------------------------------------------

        static HelmPieceDef OwnPiece(string name)
        {
            string asset = AssetName("HelmPiece", "." + name), path = OwnPieceFolder + "/" + asset + ".asset";
            JObject r = JObject.Parse(File.ReadAllText(Source + "data/pieces/" + name + ".json"));
            string art = ArtFolder + "Pieces/" + asset.Substring("HelmPiece".Length) + "/";
            return Piece(path, (string)r["id"], piece =>
            {
                piece.Size = Point(r["size"]);
                piece.Body = Sheet((string)r["body"]["sheet"], art, true);
                piece.Overlay = Sheet((string)r["overlay"]["sheet"], art, true);
                JToken glass = (string)r["class"] == "housing" ? r["hits"]?["card"] : null;
                piece.Screen = glass == null ? default : new RectInt((int)glass["x"], (int)glass["y"], (int)glass["w"], (int)glass["h"]);
                piece.Parts = r["parts"].Where(p => !NotDrawn.Contains((string)p["name"])).Select(p => Part(p, r, art)).ToArray();
            });
        }

        static HelmPiecePart Part(JToken p, JObject piece, string art)
        {
            string name = (string)p["name"];
            var part = new HelmPiecePart
            {
                Name = name, Sheet = Sheet((string)p["sheet"], art, true), At = Point(p["at"]), Cell = Point(p["cell"]),
                Frames = (int)p["frames"], Columns = (int)p["columns"], LinesPerState = (int)p["lines_per_state"],
                StateRows = p["rows"].Count(),
                Tones = Array.Empty<Color32>(), AtEach = Array.Empty<Vector2Int>(), PivotEach = Array.Empty<Vector2Int>(),
                FrameNames = Array.Empty<string>(), Sockets = Array.Empty<Vector2Int>(),
            };
            if (p["at_each"] != null) part.AtEach = p["at_each"].Select(Point).ToArray();
            else if (p["frame_y"] != null)
            {
                // A lamp column: a row per frame, once at each x the record names.
                int x = p["frame_x"] != null ? 0 : part.At.x;
                part.AtEach = p["frame_y"].Select(y => new Vector2Int(x, (int)y)).ToArray();
                if (p["frame_x"] != null) part.Sockets = p["frame_x"].Select(fx => new Vector2Int((int)fx, 0)).ToArray();
            }
            if (p["index"] is JObject index)
            {
                part.FrameNames = new string[part.Frames];
                foreach (JProperty frame in index.Properties()) part.FrameNames[(int)frame.Value] = frame.Name;
            }
            if (name == "echo") part.Tones = Tones(p["land_tones"], p["land_tones_night"]);
            // The chart itself is never drawn from its stand-in; its four tones ride with the boat's mark.
            if (name == "own_boat")
            {
                JToken chart = piece["parts"].Single(c => (string)c["name"] == "sample_chart");
                part.Tones = Tones(((JObject)chart["tones"]).PropertyValues(), ((JObject)chart["tones_night"]).PropertyValues());
            }
            // A rocker lies one px inside its socket's rim (the record's drive).
            if (p["sockets"] != null) part.Sockets = p["sockets"].Select(s => Point(s) + Vector2Int.one).ToArray();
            // A lever's frames each carry where its grip is: the record's list, else read off the picture.
            if (HelmBandController.IsLever(name))
                part.PivotEach = piece["grip_at_frame"] != null ? piece["grip_at_frame"].Select(Point).ToArray() : Grips(part);
            return part;
        }

        static Color32[] Tones(IEnumerable<JToken> day, IEnumerable<JToken> night)
            => day.Concat(night).Select(t => ColorUtility.TryParseHtmlString((string)t, out Color c)
                ? (Color32)c : throw new InvalidDataException("not a colour: " + t)).ToArray();

        // The grip is the lever's widest run of rows, at its top: its middle, at each frame.
        static Vector2Int[] Grips(HelmPiecePart part)
        {
            var grips = new Vector2Int[part.Frames];
            Color32[] px = part.Sheet.GetPixels32();
            int w = part.Sheet.width, h = part.Sheet.height;
            for (int f = 0; f < part.Frames; f++)
            {
                part.CellOrigin(f, 0, out int sx, out int sy);
                var width = new int[part.Cell.y];
                for (int y = 0; y < part.Cell.y; y++)
                    for (int x = 0; x < part.Cell.x; x++)
                        if (px[(h - 1 - sy - y) * w + sx + x].a != 0) width[y]++;
                int top = Array.FindIndex(width, n => n > 0), most = width.Max(), last = top;
                while (last + 1 < width.Length && width[last + 1] * 2 > most) last++;
                grips[f] = new Vector2Int(part.Cell.x / 2, (top + last) / 2);
            }
            return grips;
        }

        static HelmPieceDef Piece(string path, string id, Action<HelmPieceDef> fill)
        {
            var piece = AssetDatabase.LoadAssetAtPath<HelmPieceDef>(path);
            bool made = piece == null;
            if (made) piece = ScriptableObject.CreateInstance<HelmPieceDef>();
            piece.Id = id;
            fill(piece);
            if (made) AssetDatabase.CreateAsset(piece, path);
            EditorUtility.SetDirty(piece);
            WriteIdentity(piece, id);
            return piece;
        }

        static void WriteIdentity(UnityEngine.Object asset, string id)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
            string file = Ledger + guid + ".json", text = "{\n  \"Type\": \"" + asset.GetType().FullName + "\",\n  \"Guid\": \"" + guid +
                                                          "\",\n  \"Id\": \"" + id + "\"\n}\n";
            if (!File.Exists(file)) File.WriteAllText(file, text);
        }

        // ---- pictures -------------------------------------------------------------------------------------

        static HelmDashPicture Picture(JToken r, string art, Vector2Int within)
        {
            if (r == null || r.Type == JTokenType.Null) return default;
            return new HelmDashPicture
            {
                Sheet = Sheet((string)r["sheet"], art, false),
                At = within + (r["at"] != null ? Point(r["at"]) : Vector2Int.zero),
                Cell = Point(r["cell"]),
            };
        }

        // A sheet the shared pieces hold already is used where it lies; any other is copied in and locked
        // to the shared sheets' import settings. Read/Write is on only where the strip copies cells.
        static Texture2D Sheet(string named, string folder, bool copied)
        {
            string file = Path.GetFileName(named), path = folder + file;
            if (named.IndexOf("helm-instruments/", StringComparison.Ordinal) >= 0)
            {
                path = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(file) + " t:Texture2D", new[] { SharedArt })
                    .Select(AssetDatabase.GUIDToAssetPath).Single(p => Path.GetFileName(p) == file);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            // One picture, one import: two pieces that name the same sheet share it.
            string already = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(file) + " t:Texture2D", new[] { ArtFolder.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath).SingleOrDefault(p => Path.GetFileName(p) == file);
            path = already ?? path;
            byte[] from = File.ReadAllBytes(Source + named);
            if (File.Exists(path) && from.SequenceEqual(File.ReadAllBytes(path))) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, from);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.spritePixelsPerUnit = 32;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.alphaIsTransparency = true;
            settings.readable = copied;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Point;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            // The first import can cut the strip into sprites by itself; those cuts are not wanted.
            using (var cuts = new SerializedObject(importer))
            {
                cuts.FindProperty("m_SpriteSheet.m_Sprites").ClearArray();
                cuts.FindProperty("m_SpriteSheet.m_NameFileIdTable").ClearArray();
                cuts.FindProperty("m_InternalIDToNameTable").ClearArray();
                cuts.ApplyModifiedPropertiesWithoutUndo();
            }
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Vector2Int Point(JToken xy) => new Vector2Int((int)xy[0], (int)xy[1]);

        static string[] Strings(JToken list) => list == null ? Array.Empty<string>() : list.Select(s => (string)s).ToArray();

        static string AssetName(string prefix, string id)
            => prefix + string.Concat(id.Substring(id.IndexOf('.') + 1).Split('_')
                .Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));

        static T[] Load<T>(string folder) where T : UnityEngine.Object
            => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null).ToArray();
    }
}
