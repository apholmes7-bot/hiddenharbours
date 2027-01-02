#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.OwnLot;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// Brings the kit <c>a-place-of-your-own-1</c> in, and from <c>carried-things-1</c> the fish tub and what hands
    /// carry. It copies the sheets the lot shows, slices them by the
    /// kits' own manifests, and fills in each thing's pictures and the squares people need round it from the
    /// kit's facts. It writes no number of play and makes no definition: those are data, set by hand. Run twice
    /// it changes nothing.
    /// </summary>
    public static class OwnLotArtImport
    {
        public const string Kit = "docs/art/rigs/a-place-of-your-own-1", Carried = "docs/art/rigs/carried-things-1", Into = "Assets/_Project/Art/Sprites/OwnLot",
            Data = "Assets/_Project/Data/OwnLot", ArtAsset = Data + "/OwnLotArt.asset";
        private const string Hens = "Assets/_Project/Art/Sprites/Creatures";
        private const int PixelsPerMetre = 32, Ways = 8;
        /// <summary>Measured on rig 13's carryCrateIdle and carryCrateWalk, the player's body, in metres.</summary>
        private const float PalmsHigh = 0.97f, LoadAhead = 0.37f;

        /// <summary>One thing's pictures: which piece of the kit it is, and which of its states the lot shows.</summary>
        public readonly struct Row
        {
            public readonly string Asset, Piece;
            /// <summary>The kit it is drawn in.</summary>
            public readonly string From;
            public readonly string[] States;
            public Row(string asset, string piece, params string[] states) : this(Kit, asset, piece, states) { }
            private Row(string from, string asset, string piece, string[] states) { From = from; Asset = asset; Piece = piece; States = states; }
            public static Row In(string kit, string asset, string piece, params string[] states) => new Row(kit, asset, piece, states);
        }

        private static readonly string[] Clearing = { "whole", "half", "loose", "gone" };

        public static readonly Row[] Rows =
        {
            new Row("SmallCamper", "camper", "rundown", "clean", "home_sea"), new Row("LampPost", "lampPost", "only"),
            new Row("Workbench", "workBench", "only"), new Row("SaltBarrel", "crateBarrel", "only"),
            new Row("DryingRack", "fishRack", "empty", "fresh", "half", "dry"),
            new Row("RaisedBed", "bed", "bare", "sown", "potato_s1", "potato_s2", "potato_s3", "potato_ripe", "carrot_s1", "carrot_s2",
                "carrot_s3", "carrot_ripe", "cabbage_s1", "cabbage_s2", "cabbage_s3", "cabbage_ripe"),
            new Row("HenHouse", "henHouse", "only", "eggs"), new Row("SellingTable", "stall", "bare", "set"),
            Row.In(Carried, "FishTub", "fishTub", "empty", "low", "half", "full"), new Row("StoreBox", "storeChest", "shut", "low", "half", "full"),
            new Row("Stump", "stump", Clearing), new Row("StoneLarge", "stoneBig", Clearing), new Row("StonesSmall", "stoneSmall", Clearing),
            new Row("OldNet", "oldNet", Clearing), new Row("RustedBarrel", "rustBarrel", Clearing), new Row("RottenFence", "rottenFence", Clearing),
            new Row("Alder", "alder", Clearing), new Row("Bramble", "bramble", Clearing), new Row("HeapCorner", "brush", "loose"),
            new Row("StoneHeap", "stoneHeap", "only"), new Row("WoodPile", "woodPile", "fill0", "fill1", "fill2", "fill3"),
            new Row("ChopBlock", "chopBlock", "only", "billet", "split"), new Row("RainBarrel", "rainBarrel", "only"),
            new Row("Fence", "fence", "white"), new Row("Gate", "gate", "white_shut", "white_open"),
        };

        [MenuItem("Hidden Harbours/Art/Bring in the own lot's pictures")]
        public static void Run()
        {
            var yard = new Drawn(Kit);
            var carried = new Drawn(Carried);
            Directory.CreateDirectory(Into);
            foreach (Row row in Rows)
            {
                var def = Load<LotPieceDef>(Data + "/" + row.Asset + ".asset");
                Drawn kit = row.From == Carried ? carried : yard;
                def.Picture.States = row.States.Select(state => State(kit, row.Piece, state, state)).ToList();
                if (row.States == Clearing) def.Picture.States.Add(InArms(row.Piece, def.Picture));
                if (row.Asset == "Fence")
                {
                    def.Picture.States.Add(State(kit, "fenceCorner", "white", "corner"));
                    def.Picture.States.Add(State(kit, "fenceEnd", "white", "end"));
                }
                ReadFacts(def, (JObject)kit.Facts[row.Piece]);
                EditorUtility.SetDirty(def);
            }
            FillTheRest(Load<OwnLotArtDef>(ArtAsset), yard, carried);
            AssetDatabase.SaveAssets();
            Debug.Log("[own lot] " + Rows.Length + " things have their pictures.");
        }

        /// <summary>Only the mown ground, and the laid branches: nothing else is touched.</summary>
        [MenuItem("Hidden Harbours/Art/Bring in the lot's mown ground")]
        public static void RunMownGround()
        {
            var yard = new Drawn(Kit);
            FillMownGround(Load<OwnLotArtDef>(ArtAsset), yard);
            foreach (Row row in Rows.Where(it => it.Asset == "Alder" || it.Asset == "HeapCorner"))
            {
                var def = Load<LotPieceDef>(Data + "/" + row.Asset + ".asset");
                foreach (string state in row.States) def.Picture.Find(state).Cells = State(yard, row.Piece, state, state).Cells;
                EditorUtility.SetDirty(def);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[own lot] the mown ground is in.");
        }

        private static void FillMownGround(OwnLotArtDef art, Drawn yard)
        {
            Sprite[] Looks(params string[] states) => states.Select(it => State(yard, "grassLawn", it, it).Cells[0]).ToArray();
            art.Lawn = Looks("a", "b", "c", "d", "e", "f");
            art.Spots = Looks("spot_a", "spot_b", "spot_c", "spot_d");
            EditorUtility.SetDirty(art);
        }

        /// <summary>One kit on disk: its folder, its manifest and its facts.</summary>
        private sealed class Drawn
        {
            public readonly string Folder;
            public readonly JObject Pieces, Facts;

            public Drawn(string folder)
            {
                Folder = folder;
                Pieces = (JObject)Read(folder + "/sheets/manifest.json")["pieces"];
                Facts = (JObject)Read(folder + "/pieces.json")["pieces"];
            }
        }

        private static JObject Read(string path) => JObject.Parse(File.ReadAllText(path));

        private static T Load<T>(string path) where T : UnityEngine.Object
            => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("[own lot] nothing at " + path);

        // ---- the kit's sheets ----

        private static LotPicture.State State(Drawn kit, string piece, string state, string name)
        {
            JObject it = (JObject)kit.Pieces[piece], files = (JObject)it["states"][state];
            string shines = (string)files["emit"];
            return new LotPicture.State { Name = name, Cells = Sheet(kit, it, (string)files["colour"]), Shines = shines == null ? null : Light(kit, shines) };
        }

        private static Sprite[] Sheet(Drawn kit, JObject piece, string file)
        {
            int cols = (int)piece["columns"], count = (int)piece["headings"] == Ways && cols > 1 ? Ways : 1, wide = (int)piece["cell"][0], high = (int)piece["cell"][1];
            string path = Copy(kit, file), name = Path.GetFileNameWithoutExtension(file);
            if (!ApplianceSheetSlicer.Slice(path, count / cols, cols, wide, high, new Vector2((float)piece["pivot"][0], (float)piece["pivot"][1]), PixelsPerMetre,
                    (row, col) => name + "_" + (row * cols + col)))
                throw new InvalidOperationException("[own lot] could not slice " + path);
            return Cells(path, name, count);
        }

        private static string Copy(Drawn kit, string file)
        {
            string from = kit.Folder + "/sheets/" + file, to = Into + "/" + file;
            byte[] bytes = File.ReadAllBytes(from);
            if (bytes.Length < 100 || bytes[1] != 'P') throw new InvalidOperationException("[own lot] not a real picture: " + from);
            Write(to, bytes);
            return to;
        }

        private static void Write(string to, byte[] bytes)
        {
            if (File.Exists(to) && File.ReadAllBytes(to).SequenceEqual(bytes)) return;
            File.WriteAllBytes(to, bytes);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Sprite[] Cells(string path, string name, int count)
        {
            Dictionary<string, Sprite> all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(it => it.name);
            return Enumerable.Range(0, count).Select(i => all[name + "_" + i]).ToArray();
        }

        private static Texture2D Light(Drawn kit, string file)
        {
            string path = Copy(kit, file);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = ApplianceSheetSlicer.ImportSizeCap;
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return Load<Texture2D>(path);
        }

        // ---- a loose thing in the arms ----

        /// <summary>
        /// The loose thing without the earth it lay in: the colours of the bare patch are left out and only what
        /// hangs together is kept. The first two headings show earth in a shade of their own, so those ways are
        /// carried as one of the others. Every way hangs by the middle of its lower edge.
        /// </summary>
        private static LotPicture.State InArms(string piece, LotPicture from)
        {
            Sprite[] loose = from.Find("loose").Cells, gone = from.Find("gone").Cells;
            int[] shownAs = loose.Length == 1 ? new int[Ways] : new[] { 4, 3, 2, 5, 4, 3, 2, 5 };
            int wide = (int)loose[0].rect.width, high = (int)loose[0].rect.height;
            var sheet = new Texture2D(wide * 4, high * 2, TextureFormat.RGBA32, false);
            sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
            for (int way = 0; way < Ways; way++)
            {
                Color32[] cell = Pixels(loose[shownAs[way]]);
                var earth = new HashSet<Color32>(Pixels(gone[shownAs[way]]).Where(it => it.a > 0));
                KeepTheThing(cell, wide, high, earth);
                int left = wide, right = -1, bottom = high;
                for (int i = 0; i < cell.Length; i++)
                    if (cell[i].a > 0) { left = Math.Min(left, i % wide); right = Math.Max(right, i % wide); bottom = Math.Min(bottom, i / wide); }
                int aside = wide / 2 - (left + right + 1) / 2;
                var set = new Color32[cell.Length];
                for (int i = 0; i < cell.Length; i++) if (cell[i].a > 0) set[(i / wide - bottom) * wide + i % wide + aside] = cell[i];
                sheet.SetPixels32(way % 4 * wide, (1 - way / 4) * high, wide, high, set);
            }
            string name = char.ToUpperInvariant(piece[0]) + piece.Substring(1) + "_carried", path = Into + "/" + name + ".png";
            Write(path, sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
            if (!ApplianceSheetSlicer.Slice(path, 2, 4, wide, high, new Vector2(wide / 2, high), PixelsPerMetre, (row, col) => name + "_" + (row * 4 + col)))
                throw new InvalidOperationException("[own lot] could not slice " + path);
            return new LotPicture.State { Name = "carried", Cells = Cells(path, name, Ways) };
        }

        private static Color32[] Pixels(Sprite cell)
        {
            var whole = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            whole.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(cell)));
            Color[] part = whole.GetPixels((int)cell.rect.x, (int)cell.rect.y, (int)cell.rect.width, (int)cell.rect.height);
            UnityEngine.Object.DestroyImmediate(whole);
            return part.Select(it => (Color32)it).ToArray();
        }

        private static void KeepTheThing(Color32[] cell, int wide, int high, HashSet<Color32> earth)
        {
            const float WorthKeeping = 0.12f;   // of the largest part: the net's coil of rope, not a crumb
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < cell.Length; i++) if (cell[i].a == 0 || earth.Contains(cell[i])) cell[i] = clear;
            var parts = new List<List<int>>();
            var seen = new bool[cell.Length];
            for (int start = 0; start < cell.Length; start++)
            {
                if (seen[start] || cell[start].a == 0) continue;
                var part = new List<int> { start };
                seen[start] = true;
                for (int at = 0; at < part.Count; at++)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int x = part[at] % wide + dx, y = part[at] / wide + dy, next = y * wide + x;
                            if (x < 0 || y < 0 || x >= wide || y >= high || seen[next] || cell[next].a == 0) continue;
                            seen[next] = true;
                            part.Add(next);
                        }
                parts.Add(part);
            }
            int most = parts.Max(it => it.Count);
            foreach (List<int> part in parts) if (part.Count < most * WorthKeeping) foreach (int i in part) cell[i] = clear;
        }

        // ---- the kit's facts ----

        /// <summary>The standing places, in squares counted on the thing pointing right, and the lamp.</summary>
        private static void ReadFacts(LotPieceDef def, JObject fact)
        {
            const float Edge = 0.0001f;
            int length = (int)fact["squares"][0], depth = (int)fact["squares"][1];
            if (length != def.Length || depth != def.Depth) throw new InvalidOperationException("[own lot] " + def.Id + " is not " + length + " x " + depth);
            def.Needs = new PlaceNeeds { Pass = def.Kind == LotKind.Gate ? PassRule.Gate : PassRule.Blocks };
            // The later kit names one free square to a side, any of which will do.
            JObject stands = fact["stand"] as JObject ?? fact["free"] as JObject;
            foreach (JProperty stand in stands == null ? Enumerable.Empty<JProperty>() : stands.Properties())
            {
                float right = (float)stand.Value["at"][0] + length * 0.5f, front = depth * 0.5f - (float)stand.Value["at"][1];
                int along = Mathf.FloorToInt(right + Edge), side = Mathf.FloorToInt(front + Edge);
                // Feet half on the edge of the thing stand on the square before it.
                if (along >= 0 && along < length && side >= 0 && side < depth) side = depth;
                Facing looks = (string)stand.Value["face"] == "n" ? Facing.Up : (string)stand.Value["face"] == "e" ? Facing.Right : (string)stand.Value["face"] == "s" ? Facing.Down : Facing.Left;
                FreeUse use = stand.Name == "buyer" ? FreeUse.Customer : stand.Name == "seller" ? FreeUse.Keeper : FreeUse.Work;
                bool either = stands.Count > 1 && use == FreeUse.Work;
                def.Needs.Free.Add(new FreeSquare(use, along, side, either ? 1 : 0, looks, new Vector2(Neat(right - along - 0.5f), Neat(front - side - 0.5f))));
            }
            JToken lamp = fact["lamp"];
            if (lamp is JArray at && at[0].Type != JTokenType.Array) def.Picture.Lamp = new Vector3((float)at[0], (float)at[1], (float)at[2]);
        }

        private static float Neat(float metres) => Mathf.Round(metres * 1000f) / 1000f;

        // ---- everything that is no single thing ----

        private static void FillTheRest(OwnLotArtDef art, Drawn yard, Drawn carried)
        {
            Sprite One(string piece, string state) => State(yard, piece, state, state).Cells[0];
            Sprite[] All(string piece, string state) => State(yard, piece, state, state).Cells;
            art.Bare = One("grassBack", "bare"); art.Sprout = One("grassBack", "sprout"); art.Thin = One("grassBack", "thin");
            art.Low = One("grassLow", "whole"); art.Middle = One("grassMid", "whole"); art.Tall = One("grassTall", "whole");
            art.Hay = One("grassCut", "loose");
            art.Stubble = new[] { One("grassCut", "gone"), One("grassCut", "gone_b"), One("grassCut", "gone_c") };
            FillMownGround(art, yard);
            art.String = All("string", "only"); art.Stake = All("stringStake", "only"); art.Corner = All("stringCorner", "only"); art.End = All("stringEnd", "only");
            art.Free = All("square", "free"); art.Fits = All("square", "fits"); art.No = All("square", "no"); art.Stand = All("square", "stand");
            art.Room.States = new[] { "musty", "swept", "warm", "warm_lit" }.Select(it => State(yard, "camperRoom", it, it)).ToList();
            JObject room = (JObject)yard.Facts["camperRoom"]["stand"];
            art.InsideDoor = new Vector2((float)room["door"]["at"][0], (float)room["door"]["at"][1]);
            art.BesideBed = new Vector2((float)room["bed"]["at"][0], (float)room["bed"]["at"][1]);

            JObject figures = Read(Kit + "/work.json");
            foreach (OwnLotArtDef.Person person in art.Neighbours.Prepend(art.Me))
                foreach (OwnLotArtDef.Clip clip in person.Clips) clip.Cells = Figure(figures, person.Name + "_" + clip.Name);
            foreach (OwnLotArtDef.Person hen in art.Hens)
                foreach (OwnLotArtDef.Clip clip in hen.Clips)
                    clip.Cells = Hen(Hens + "/Hen_" + hen.Name + ".png", clip.Name);

            LotPicture Of(string asset) => Load<LotPieceDef>(Data + "/" + asset + ".asset").Picture;
            // Its grips lie in the palms of somebody carrying a crate, and its middle as far ahead as theirs.
            void Hold(OwnLotArtDef.Load load, string piece, string state)
            {
                load.Cells = State(carried, piece, state, state).Cells;
                load.High = Neat(PalmsHigh - (float)carried.Facts[piece]["grips"]["left"][2]);
                load.Out = LoadAhead;
            }
            foreach (OwnLotArtDef.Load load in art.Loads)
                switch (load.Goods)
                {
                    case LotGoods.RawFish: load.Cells = Trays("Full"); break;
                    case LotGoods.SaltedFish: Hold(load, "saltedFish", "only"); break;
                    case LotGoods.DriedFish: Hold(load, "driedFish", "only"); break;
                    case LotGoods.Egg: Hold(load, "eggs", "few"); break;
                    case LotGoods.Potatoes: Hold(load, "cropCrate", "potatoes"); break;
                    case LotGoods.Carrots: Hold(load, "cropCrate", "carrots"); break;
                    case LotGoods.Cabbage: Hold(load, "cropCrate", "cabbage"); break;
                    case LotGoods.Radishes: Hold(load, "cropCrate", "radishes"); break;
                    case LotGoods.Firewood: Hold(load, "firewoodArm", "only"); break;
                    case LotGoods.Brushwood: load.Cells = Of("Alder").Find("carried").Cells; break;
                    case LotGoods.Stump: load.Cells = Of("Stump").Find("carried").Cells; break;
                    case LotGoods.Stone: load.Cells = Of("StonesSmall").Find("carried").Cells; load.Rolled = Figure(figures, "StoneLarge_rolled"); break;
                    case LotGoods.Planks: load.Cells = Of("RottenFence").Find("carried").Cells; break;
                    case LotGoods.Net: case LotGoods.MendedNet: load.Cells = Of("OldNet").Find("carried").Cells; break;
                    case LotGoods.Barrel: load.Cells = Of("RustedBarrel").Find("carried").Cells; break;
                    case LotGoods.Hay: load.Cells = new[] { art.Hay }; break;
                    default: throw new InvalidOperationException("[own lot] nobody has drawn how " + load.Goods + " is carried");
                }
            foreach (int i in Enumerable.Range(0, art.Around.Count))
            {
                OwnLotArtDef.Scenery it = art.Around[i];
                it.Picture = Of(i % 2 == 0 ? "Alder" : "Bramble").Find("whole").Cells[0];
                art.Around[i] = it;
            }
            EditorUtility.SetDirty(art);
        }

        private static readonly string[] Winds = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        private static Sprite[] Trays(string how)
            => Winds.Select(it => "CarryFishTray_" + how + "_" + it)
                .Select(it => AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Sprites/DeckGear/Carry/" + it + ".png").OfType<Sprite>().First()).ToArray();

        /// <summary>A sheet of the kit's bake-work.cjs, written straight into the lot's folder: eight ways down, the first from behind, frames across.</summary>
        private static Sprite[] Figure(JObject figures, string name)
        {
            JToken it = figures[name];
            string path = Into + "/" + name + ".png";
            int cols = (int)it["columns"];
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (!ApplianceSheetSlicer.Slice(path, Ways, cols, (int)it["cell"][0], (int)it["cell"][1], new Vector2((float)it["pivot"][0], (float)it["pivot"][1]), PixelsPerMetre,
                    (row, col) => name + "_" + (row * cols + col)))
                throw new InvalidOperationException("[own lot] could not slice " + path);
            return Cells(path, name, Ways * cols);
        }

        private static Sprite[] Hen(string path, string clip)
        {
            Dictionary<string, Sprite> all = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(it => it.name);
            int frames = Enumerable.Range(0, 32).First(it => !all.ContainsKey("hen_" + clip + "_" + it + "_d0"));
            return (from way in Enumerable.Range(0, Ways) from frame in Enumerable.Range(0, frames) select all["hen_" + clip + "_" + frame + "_d" + way]).ToArray();
        }
    }
}
#endif
