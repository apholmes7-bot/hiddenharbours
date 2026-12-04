#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>THE ST PETERS TAVERN</b> (owner, 2026-12-03: "a place for villagers to congregate at night and some
    /// through the day, it's open 12-12"). ONE movable prefab and two named text patches on the scene: the
    /// instance under IslandShops, and its seats and door-yard junction appended to the island's routine tables.
    ///
    /// <para><b>The building is the tavern art drop's</b> (<c>docs/art/st-peters-tavern</c>): the grey shingle
    /// shell with its brown roof, red door and porch hood (<see cref="StPetersTavernShell"/>), the TAVERN board
    /// under two gooseneck lamps and the lit windows on its store front, and the bar counter, back shelf,
    /// stools, round tables and wall lamps inside (<see cref="Furniture"/>), in a barroom baked to the shell's
    /// own footprint (the room kit's <c>stPetersTavern</c>).</para>
    ///
    /// <para><b>Moving it.</b> Change <see cref="Site"/> and re-run <see cref="ApplyBatch"/>: the instance, the
    /// seats and the junction all follow, because every one of them is derived from the site. Seats and
    /// furniture are offsets from the building's ground centre, in world metres at the shell's facing.</para>
    ///
    /// <para><b>Unstaffed, and nothing for sale.</b> The bar has no keeper until the owner names and dresses one
    /// (<see cref="TavernDef.KeeperStaffed"/>); no goods, no economy. The hours live in the
    /// <see cref="TavernDef"/> asset: <see cref="TavernDoor"/> shuts the door outside them and
    /// <see cref="TavernLamps"/> lights the barroom inside them from dusk.</para>
    /// </summary>
    public static class StPetersTavern
    {
        /// <summary>The room kit's key for the barroom, and the shell's sheet key.</summary>
        public const string RoomKey = StPetersTavernShell.Key;

        /// <summary>The room kit's key for the keeper's flat over the barroom (the same shell, one storey up).</summary>
        public const string UpperRoomKey = StPetersTavernShell.UpperKey;

        /// <summary>The building's GameObject name: what <see cref="TavernDef.BuildingName"/> and the store
        /// front's <c>BuildingName</c> find it by.</summary>
        public const string BuildingName = "tavern";

        public const string PrefabFolder = "Assets/_Project/Prefabs/Buildings/StPeters";
        public const string PrefabPath = PrefabFolder + "/Tavern.prefab";
        public const string DefPath = "Assets/_Project/Data/Regions/StPetersVillage/tavern.st_peters.asset";
        public const string FrontPath = "Assets/_Project/Data/Resources/StoreFronts/StPetersTavernFront.asset";
        public const string PatchFolder = "artifacts/st-peters-tavern";

        /// <summary>The art drop's pieces, beside the shell's sheets.</summary>
        public const string ArtFolder = StPetersTavernShell.Folder;
        public const string InteriorArtFolder = ArtFolder + "/Interior";

        /// <summary>The two gooseneck lamps LeBlanc's board hangs under, unchanged.</summary>
        public const string LampLeftPath = "Assets/_Project/Art/Sprites/Buildings/Shops/StoreFront/StoreFront_LampLeft.png";
        public const string LampRightPath = "Assets/_Project/Art/Sprites/Buildings/Shops/StoreFront/StoreFront_LampRight.png";

        /// <summary>The cell of the shell drawn with its door to the camera and the road: the art drop's
        /// sidecar puts cell 2's door anchor on the cell's centre line, below the ground pivot.</summary>
        public const int ExteriorFacing = 2;

        /// <summary>The ground centre: on the road west of the green, door turned to the road. Clear of every
        /// path, building and the hearth ring (see the site overview in the hand-back).</summary>
        public static readonly Vector2 Site = new Vector2(-7.25f, 8.6875f);

        /// <summary>The junction the villagers walk to, from the ground centre: a stride out in front of the street
        /// door (the door in the middle of the 9.52 m eave front, the front wall 2.39 m south of centre at the
        /// ground's 0.64 depth scale).</summary>
        public static readonly Vector2 DooryardOffset = new Vector2(0f, -3.6f);

        /// <summary>How far the junction may sit from a stride in front of the door the room actually has.</summary>
        public const float DooryardToleranceMetres = 0.35f;

        /// <summary>The stride in front of the door the junction stands at.</summary>
        public const float DooryardStrideMetres = 1.2f;

        /// <summary>How far inside the walls every seat must stand, so a person never stands in one.</summary>
        public const float SeatInsetMetres = 0.4f;

        /// <summary>How far off the floor's edge a wall lamp's foot may stand (it hangs ON the back wall).</summary>
        public const float LampInsetMetres = 0f;

        /// <summary>The flame's row in the lit wall lamp's cell, pixels from the cell's top, measured off
        /// InteriorProp_wallLamp_lit.png (its bright rows run 1 to 6). The glow is hung there, so its bloom sits
        /// in the lamp's glass and not in the air in front of the wall.</summary>
        public const float LampFlameRowFromTopPx = 4f;

        /// <summary>The interior art drop's pixels per metre (its sheets are sliced at this).</summary>
        public const int ArtPixelsPerMetre = 32;

        /// <summary>Which village light the wall lamps carry. Not the window glow: its 2700 K amber, laid over the
        /// barroom's brown boards under the evening grade, read as a red wash in the 21:00 plate. Not the 4300 K
        /// work lamp either: the evening grade is already orange, and a lamp that multiplies the room by its own
        /// warm colour on top of it washed floor, tables and people into one orange in the round-3 21:00 plate.
        /// The 5600 K flood is nearly neutral, so it lifts the room's own colours and leaves the warmth to the
        /// grade. Its brightness and reach are the tavern's data (<see cref="TavernDef.LampGlowIntensityScale"/>,
        /// <see cref="TavernDef.LampGlowReachMetres"/> and the door-end pair's own two).</summary>
        public const LightPresets.Kind LampGlowPreset = LightPresets.Kind.Floodlight;

        /// <summary>The wall lamps' glows are named from this, the prefix their mount is listed under in
        /// Resources/LampMounts (a lamp on a wall facing the camera).</summary>
        public const string LampGlowIdPrefix = "light.st_peters.tavern_wall_lamp_";

        /// <summary>The door-end lamps on the west and east walls, each listed in Resources/LampMounts as a lamp on
        /// a wall facing across the room.</summary>
        public const string WestWallLampGlowIdPrefix = "light.st_peters.tavern_west_wall_lamp_",
                            EastWallLampGlowIdPrefix = "light.st_peters.tavern_east_wall_lamp_";

        public static Vector2 Dooryard => Site + DooryardOffset;

        /// <summary>One seat: an offset from the ground centre and the way the sitter faces (0 = north,
        /// clockwise).</summary>
        public readonly struct Seat
        {
            public readonly string Id;
            public readonly Vector2 Offset;
            public readonly float Heading;
            public readonly string Why;

            public Seat(string id, Vector2 offset, float heading, string why)
            {
                Id = id; Offset = offset; Heading = heading; Why = why;
            }
        }

        /// <summary>The six seats, each on a stool in <see cref="Furniture"/>. The bar runs along the back wall
        /// east of the door; the round table by the stove stands at the west end, where the chimney is.</summary>
        public static readonly Seat[] Seats =
        {
            new Seat(StPetersRoutines.StationTavernBarA, new Vector2(1.55f, 0.62f), 0f, "a stool at the bar, the west end"),
            new Seat(StPetersRoutines.StationTavernBarB, new Vector2(2.3f, 0.62f), 0f, "a stool at the bar, the middle"),
            new Seat(StPetersRoutines.StationTavernBarC, new Vector2(3.05f, 0.62f), 0f, "a stool at the bar, the east end"),
            new Seat(StPetersRoutines.StationTavernTableA, new Vector2(-3.75f, 0.5f), 90f, "the round table by the stove, its west stool"),
            new Seat(StPetersRoutines.StationTavernTableB, new Vector2(-2.05f, 0.5f), 270f, "the round table by the stove, its east stool"),
            new Seat(StPetersRoutines.StationTavernTableC, new Vector2(-3.05f, -1.35f), 90f, "the round table by the door, its west stool"),
        };

        /// <summary>One of the art drop's interior sheets: eight facings in a row, its cell, its pivot from the
        /// cell's top-left and its floor footprint (InteriorProps_tavern.json).</summary>
        public readonly struct PropSheet
        {
            public readonly string Stem;
            public readonly int CellW, CellH;
            public readonly Vector2 PivotPx;
            public readonly float FootW, FootD;

            /// <summary>The folder the sheet is in: the tavern drop's interior folder, or the room kit's props
            /// folder for a kit piece the flat borrows (its bed).</summary>
            public readonly string Folder;

            public PropSheet(string stem, int cellW, int cellH, Vector2 pivotPx, float footW, float footD,
                             string folder = null)
            {
                Stem = stem; CellW = cellW; CellH = cellH; PivotPx = pivotPx; FootW = footW; FootD = footD;
                Folder = folder;
            }

            public string Path => $"{Folder ?? InteriorArtFolder}/{Stem}.png";

            /// <summary>True for a sheet of the tavern's own drop, which <see cref="SliceArt"/> slices; a kit
            /// sheet is the room kit's, already sliced by it.</summary>
            public bool OwnDrop => Folder == null;
        }

        public static readonly PropSheet BarCounter = new PropSheet("InteriorProp_barCounter", 76, 72, new Vector2(38, 47), 2.2f, 0.62f);
        public static readonly PropSheet BackShelf = new PropSheet("InteriorProp_backShelf", 50, 77, new Vector2(25, 59), 1.46f, 0.3f);
        public static readonly PropSheet Stool = new PropSheet("InteriorProp_stool", 16, 24, new Vector2(8, 18), 0.4f, 0.4f);
        public static readonly PropSheet RoundTable = new PropSheet("InteriorProp_roundTable", 44, 42, new Vector2(22, 33), 1.24f, 1.24f);
        public static readonly PropSheet WallLamp = new PropSheet("InteriorProp_wallLamp", 21, 53, new Vector2(10.5f, 53), 0.24f, 0.1f);
        public static readonly PropSheet WallLampLit = new PropSheet("InteriorProp_wallLamp_lit", 21, 53, new Vector2(10.5f, 53), 0.24f, 0.1f);

        // Round 5 (owner 2026-12-03: "the tavern should be larger with a backroom for stores/kegs/maintenance" and
        // "an apartment above it"): the backroom's kegs, crates, bench and tool shelf and the flat's armchair and
        // rug, baked by bake_tavern.mjs from the same prop rig (InteriorProps_tavern.json).
        public static readonly PropSheet Keg = new PropSheet("InteriorProp_keg", 24, 39, new Vector2(12, 31), 0.64f, 0.64f);
        public static readonly PropSheet Crate = new PropSheet("InteriorProp_crate", 32, 35, new Vector2(16, 25), 0.6f, 0.6f);
        public static readonly PropSheet Workbench = new PropSheet("InteriorProp_workbench", 52, 51, new Vector2(26, 35), 1.325f, 0.78f);
        public static readonly PropSheet ToolShelf = new PropSheet("InteriorProp_toolShelf", 40, 69, new Vector2(20, 55), 1.14f, 0.3f);
        public static readonly PropSheet Armchair = new PropSheet("InteriorProp_armchair", 36, 45, new Vector2(18, 33), 0.72f, 0.72f);
        public static readonly PropSheet Rug = new PropSheet("InteriorProp_rug", 64, 43, new Vector2(32, 22), 1.66f, 1.05f);

        /// <summary>The room kit's own pieces the flat borrows (Interiors.json): its bed, a dresser, a table and
        /// its chairs. Already sliced by the kit, by the same <c>_d{facing}</c> names.</summary>
        public const string KitPropFolder = "Assets/_Project/Art/Sprites/Interiors/Props";
        public static readonly PropSheet KitBed = new PropSheet("InteriorProp_bed", 84, 79, new Vector2(42, 51), 1.5f, 2.05f, KitPropFolder);
        public static readonly PropSheet KitDresser = new PropSheet("InteriorProp_dresser", 40, 49, new Vector2(20, 36), 1.0f, 0.5f, KitPropFolder);
        public static readonly PropSheet KitTable = new PropSheet("InteriorProp_table", 54, 53, new Vector2(27, 36), 2.315f, 0.78f, KitPropFolder);
        public static readonly PropSheet KitChair = new PropSheet("InteriorProp_chair", 24, 41, new Vector2(12, 33), 0.44f, 0.42f, KitPropFolder);

        public static readonly PropSheet[] PropSheets =
        {
            BarCounter, BackShelf, Stool, RoundTable, WallLamp, WallLampLit, Keg, Crate, Workbench, ToolShelf, Armchair, Rug,
        };

        /// <summary>One piece of furniture: which sheet, which facing, where, whether it blocks, and whether it
        /// is a wall lamp (which also carries its lit picture and glow).</summary>
        public readonly struct Piece
        {
            public readonly string Name;
            public readonly PropSheet Sheet;
            public readonly int Facing;
            public readonly Vector2 Offset;
            public readonly bool Solid;
            public readonly bool Lamp;
            public readonly LampWall Wall;

            public Piece(string name, PropSheet sheet, int facing, Vector2 offset, bool solid, bool lamp = false,
                         LampWall wall = LampWall.Back)
            {
                Name = name; Sheet = sheet; Facing = facing; Offset = offset; Solid = solid; Lamp = lamp; Wall = wall;
            }
        }

        /// <summary>Which wall a lamp hangs on: the back wall (facing the camera), or a side wall at the door end
        /// (facing across the room).</summary>
        public enum LampWall { Back, West, East }

        /// <summary>The cell of the wall lamp hung on the WEST wall (its bracket on the left, the lamp out to the
        /// right, into the room) and the one on the EAST wall (bracket on the right).</summary>
        public const int WestWallLampFacing = 6, EastWallLampFacing = 2;

        /// <summary>The flame's column in the lit wall lamp's cells, pixels from the cell's left, measured off
        /// InteriorProp_wallLamp_lit.png (the mean of its bright pixels): centred on the back-wall cell, out
        /// from the bracket on the two side cells.</summary>
        public const float WestWallLampFlameColumnPx = 16.17f, EastWallLampFlameColumnPx = 2.67f;

        /// <summary>How far up the drawn art the flame is, screen metres: the cell's pivot to the flame row, at
        /// the art's 32 pixels a metre. The glow's BLOOM is drawn there, in the lamp's glass; its foot stays on
        /// the floor at the wall, where the lamp is fixed, so its pool lights the room in front of the wall
        /// and never the wall and windows above it.</summary>
        public static float LampFlameLiftMetres => (WallLampLit.PivotPx.y - LampFlameRowFromTopPx) / ArtPixelsPerMetre;

        /// <summary>The flame's true height off the floor, metres (the screen lift undone by the camera's
        /// tilt): what the pool's shape, the cast shadows and the faces of the people in the room are lit from.</summary>
        public static float LampFlameHeightMetres => LampFlameLiftMetres / SpriteLightMath.HeightScale;

        /// <summary>Where a wall lamp's glow stands from the lamp's foot: on the floor under its flame.</summary>
        public static Vector2 GlowFootOffset(Piece p) => p.Wall switch
        {
            LampWall.West => new Vector2((WestWallLampFlameColumnPx - WallLampLit.PivotPx.x) / ArtPixelsPerMetre, 0f),
            LampWall.East => new Vector2((EastWallLampFlameColumnPx - WallLampLit.PivotPx.x) / ArtPixelsPerMetre, 0f),
            _ => Vector2.zero,
        };

        /// <summary>The placement id a wall lamp's glow is named with: the prefix its wall's mount is listed under
        /// in Resources/LampMounts, then the lamp.</summary>
        public static string GlowId(Piece p)
        {
            string prefix = p.Wall switch
            {
                LampWall.West => WestWallLampGlowIdPrefix,
                LampWall.East => EastWallLampGlowIdPrefix,
                _ => LampGlowIdPrefix,
            };
            return prefix + p.Name.Replace("wall lamp ", "").Replace(' ', '_');
        }

        /// <summary>The barroom, as the art drop's contact sheet lays it: the counter (its plain front to the
        /// room) and the open shelf behind it, three stools at the bar, two round tables with a stool each side
        /// and a third by the east window, four wall lamps along the back wall and one on each side wall at the
        /// door end. Stools do not block: they
        /// are what the villagers sit on.</summary>
        public static readonly Piece[] Furniture =
        {
            new Piece("bar counter", BarCounter, 4, new Vector2(2.3f, 1.15f), true),
            new Piece("back shelf", BackShelf, 0, new Vector2(2.3f, 2.12f), true),
            new Piece("bar stool west", Stool, 0, new Vector2(1.55f, 0.62f), false),
            new Piece("bar stool middle", Stool, 0, new Vector2(2.3f, 0.62f), false),
            new Piece("bar stool east", Stool, 0, new Vector2(3.05f, 0.62f), false),
            new Piece("round table by the stove", RoundTable, 0, new Vector2(-2.9f, 0.5f), true),
            new Piece("stove table stool west", Stool, 0, new Vector2(-3.75f, 0.5f), false),
            new Piece("stove table stool east", Stool, 0, new Vector2(-2.05f, 0.5f), false),
            new Piece("round table by the door", RoundTable, 0, new Vector2(-2.2f, -1.35f), true),
            new Piece("door table stool west", Stool, 0, new Vector2(-3.05f, -1.35f), false),
            new Piece("door table stool east", Stool, 0, new Vector2(-1.35f, -1.35f), false),
            new Piece("round table by the east window", RoundTable, 0, new Vector2(2.4f, -1.35f), true),
            new Piece("east table stool west", Stool, 0, new Vector2(1.55f, -1.35f), false),
            new Piece("east table stool east", Stool, 0, new Vector2(3.25f, -1.35f), false),
            new Piece("wall lamp far west", WallLamp, 0, new Vector2(-3.6f, 2.25f), false, lamp: true),
            new Piece("wall lamp west", WallLamp, 0, new Vector2(-1.2f, 2.25f), false, lamp: true),
            new Piece("wall lamp east", WallLamp, 0, new Vector2(1.2f, 2.25f), false, lamp: true),
            new Piece("wall lamp far east", WallLamp, 0, new Vector2(3.6f, 2.25f), false, lamp: true),
            // The door end: one lamp on each side wall, in front of the two front tables, so the people at them
            // are lit on the faces the camera sees (the back-wall lamps are behind them).
            new Piece("wall lamp door west", WallLamp, WestWallLampFacing, new Vector2(-4.65f, -1.9f), false,
                      lamp: true, wall: LampWall.West),
            new Piece("wall lamp door east", WallLamp, EastWallLampFacing, new Vector2(4.65f, -1.9f), false,
                      lamp: true, wall: LampWall.East),
        };

        /// <summary>The seats' rows at <paramref name="site"/>.</summary>
        public static List<TavernStationRow> Rows(Vector2 site) => Seats.Select(s => new TavernStationRow
        {
            Id = s.Id, Position = site + s.Offset, Heading = s.Heading, Why = s.Why,
        }).ToList();

        /// <summary>The seats as a built world's station entries, for the routine builder.</summary>
        public static IEnumerable<RoutineStationEntry> Stations(BuildingInterior tavern) =>
            Seats.Select(s => new RoutineStationEntry
            {
                Id = s.Id, Position = (Vector2)tavern.transform.position + s.Offset, StandHeadingDegrees = s.Heading,
                Interior = tavern, LaneNodeName = StPetersRoutines.LaneTavern, Why = s.Why,
            });

        static string SpriteName(string stem, int facing) => $"{stem}_d{facing}";

        // ---- the art ---------------------------------------------------------------------------------

        /// <summary>Slice the art drop's sheets: the shell and its light channels with the village kit's slicer,
        /// the interior pieces and the bench as eight-facing rows, the board and the lit windows as single
        /// pictures. Re-uses sprite ids by name, so re-running on unchanged art leaves the metas alone.</summary>
        public static void SliceArt()
        {
            StPetersTavernShell.Slice();
            foreach (PropSheet p in PropSheets)
                if (p.OwnDrop && !ApplianceSheetSlicer.Slice(p.Path, 1, 8, p.CellW, p.CellH, p.PivotPx, PixelsPerUnit,
                                                (r, c) => SpriteName(p.Stem, c)))
                    throw new Refusal($"slicing {p.Path} failed; see the errors above.");
            if (!ApplianceSheetSlicer.Slice(BenchPath, 1, 8, 60, 60, new Vector2(30, 42), PixelsPerUnit,
                                            (r, c) => SpriteName("TavernFront_Bench", c)))
                throw new Refusal($"slicing {BenchPath} failed; see the errors above.");
            SliceSingle(SignPath, new Vector2(0.5f, 0f));
            SliceSingle(SignNightPath, new Vector2(0.5f, 0f));
            VillageBuildingKit.Entry shell = StPetersTavernShell.Entry();
            SliceSingle(WindowsLitPath, VillageBuildingKit.NormalizedPivot(shell));
            SliceSingle(UpperWindowsLitPath, VillageBuildingKit.NormalizedPivot(shell));
            AssetDatabase.SaveAssets();
        }

        public const int PixelsPerUnit = 32;
        public const string SignPath = ArtFolder + "/TavernFront_Sign.png";
        public const string SignNightPath = ArtFolder + "/TavernFront_SignNight.png";
        public const string BenchPath = ArtFolder + "/TavernFront_Bench.png";
        public const string WindowsLitPath = ArtFolder + "/TavernFront_WindowsLit.png";
        /// <summary>The upper storey's panes lit (make_tavern_lit_windows.py): the keeper's flat after dusk.</summary>
        public const string UpperWindowsLitPath = ArtFolder + "/TavernFront_UpperWindowsLit.png";

        static void SliceSingle(string path, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter
                           ?? throw new Refusal($"{path} has no TextureImporter.");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        static Sprite LoadSprite(string path, string name = null)
        {
            Sprite s = name == null
                ? AssetDatabase.LoadAssetAtPath<Sprite>(path)
                : AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(x => x.name == name);
            return s != null ? s : throw new Refusal($"no sprite {(name ?? "")} in {path}; run SliceArt.");
        }

        /// <summary>Batch: slice the art and bake the barroom into the room kit.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavern.PrepareArtBatch</c></summary>
        public static void PrepareArtBatch()
        {
            try
            {
                SliceArt();
                Debug.Log("[StPetersTavern] " + InteriorBakeMenu.BakeOneRoom(RoomKey));
                Debug.Log("[StPetersTavern] " + InteriorBakeMenu.BakeOneRoom(UpperRoomKey));
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[StPetersTavern] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        // ---- the prefab ------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Build the Prefab")]
        public static void BuildPrefab()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(DefPath)
                      ?? throw new Refusal($"no TavernDef at {DefPath}.");
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath)
                        ?? throw new Refusal($"no store front at {FrontPath}.");
            string stem = VillageBuildingKit.StemFor(RoomKey);
            Sprite sprite = LoadSprite($"{ArtFolder}/{stem}.png", SpriteName(stem, ExteriorFacing));
            Material lit = VillageBuildingCatalog.LoadLitMaterial()
                           ?? throw new Refusal($"no {VillageBuildingCatalog.LitMaterialPath}.");
            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/{VillageBuildingKit.StemFor(RoomKey, VillageBuildingKit.Channel.Mask)}.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/{VillageBuildingKit.StemFor(RoomKey, VillageBuildingKit.Channel.Normal)}.png");
            if (mask == null || normal == null) throw new Refusal("the tavern shell's light channels are not on disk.");

            var go = new GameObject(BuildingName);
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = VillageBuildingCatalog.SortingOrder;
                sr.sharedMaterial = lit;
                go.AddComponent<YSortSprite>();
                // The house's light response (the mask and the normal), but NOT its emitter: the windows of a
                // tavern are lit by its own hours (the store front's lit windows), not the village's sunset.
                go.AddComponent<SpriteLightBinder>().SetSheets(mask, normal);

                var stood = BuildingInteriorStander.Stand(go, RoomKey, InteriorFamily.VillageBuilding, ExteriorFacing,
                                                          occupant: null, upperPlanKey: null, shell: sr,
                                                          logPrefix: "[StPetersTavern]");
                if (!stood.Enterable) throw new Refusal("the tavern's barroom did not stand; run PrepareArtBatch.");

                Transform furniture = go.transform.Find(BuildingInteriorStander.PropsChildName)
                                      ?? throw new Refusal("the stood barroom has no furniture root.");
                List<GameObject> litObjects = Furnish(furniture, front.NightSortingOrder, def);
                litObjects.Add(StandNightGlass(go.transform, furniture, def));
                go.AddComponent<TavernDoor>().Configure(def);
                go.AddComponent<TavernLamps>().Configure(def, litObjects.ToArray());

                Directory.CreateDirectory(PrefabFolder);
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out bool saved);
                if (!saved) throw new Refusal($"could not save {PrefabPath}.");
                Debug.Log($"[StPetersTavern] Built {PrefabPath}: shell d{ExteriorFacing}, barroom stood, " +
                          $"{Furniture.Length} piece(s) of furniture, {Furniture.Count(p => p.Lamp)} lamp(s), " +
                          $"night glass on the panes, TavernDoor on {def.Id}.");
            }
            finally { Object.DestroyImmediate(go); }

            ConfigureFront(front, def);
        }

        /// <summary>Stand the furniture under the room's furniture root (shown only while someone is inside).
        /// Returns the lamps' lit pictures and glows, which <see cref="TavernLamps"/> switches.</summary>
        static List<GameObject> Furnish(Transform root, int nightSortingOrder, TavernDef def)
        {
            var lit = new List<GameObject>();
            foreach (Piece p in Furniture)
            {
                var go = new GameObject(p.Name);
                go.transform.SetParent(root, false);
                go.transform.localPosition = p.Offset;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite(p.Sheet.Path, SpriteName(p.Sheet.Stem, p.Facing));
                sr.sortingOrder = InteriorCatalog.PropSortingOrder;
                go.AddComponent<YSortSprite>();
                if (p.Solid)
                {
                    // The footprint as the facing shows it: facings 0 and 4 are square to the room.
                    bool across = p.Facing % 4 == 0;
                    float w = across ? p.Sheet.FootW : p.Sheet.FootD;
                    float d = (across ? p.Sheet.FootD : p.Sheet.FootW) * SpriteLightMath.GroundDepthScale;
                    var col = go.AddComponent<PolygonCollider2D>();
                    col.pathCount = 1;
                    col.SetPath(0, new[]
                    {
                        new Vector2(-w / 2f, -d / 2f), new Vector2(w / 2f, -d / 2f),
                        new Vector2(w / 2f, d / 2f), new Vector2(-w / 2f, d / 2f),
                    });
                }
                if (!p.Lamp) continue;

                var on = new GameObject(p.Name + " (lit)");
                on.transform.SetParent(go.transform, false);
                var onSr = on.AddComponent<SpriteRenderer>();
                onSr.sprite = LoadSprite(WallLampLit.Path, SpriteName(WallLampLit.Stem, p.Facing));
                onSr.sortingOrder = nightSortingOrder;
                on.SetActive(false);
                lit.Add(on);

                // Named as a placement id: the lamp mounts (Resources/LampMounts) know this prefix as a lamp on
                // its wall, so its pool lights the room in front and stops at the wall, never the wall and its
                // windows above nor the ground behind the building.
                var glow = new GameObject(GlowId(p));
                glow.transform.SetParent(go.transform, false);
                // The glow stands on the floor under the flame, and draws its bloom up in the glass. Stood at
                // the flame itself it was taken for a lamp standing behind the back wall: its pool washed the
                // wall and the panes white, and the people in the room, lit by their faces' turn toward the
                // lamp, were lit only on their edges.
                glow.transform.localPosition = GlowFootOffset(p);
                var scene = glow.AddComponent<SceneLight>();
                scene.BloomLiftMetres = LampFlameLiftMetres;
                scene.LampHeightMeters = LampFlameHeightMetres;
                // One of the village's own light presets, brighter or dimmer and wider by the tavern's data.
                var light = glow.AddComponent<PreconfiguredLight>();
                light.Preset = LampGlowPreset;
                // The bloom is the lamp's own glass (the art's 0.24 m), not the preset's bulkhead fitting.
                light.FittingWidthMetres = WallLampLit.FootW;
                bool doorEnd = p.Wall != LampWall.Back;
                light.ReachOverrideMetres = doorEnd ? def.FrontLampGlowReachMetres : def.LampGlowReachMetres;
                var so = new SerializedObject(light);
                so.FindProperty("_intensityScale").floatValue =
                    doorEnd ? def.FrontLampGlowIntensityScale : def.LampGlowIntensityScale;
                so.ApplyModifiedPropertiesWithoutUndo();
                glow.SetActive(false);
                lit.Add(glow);
            }
            return lit;
        }

        // ---- the night glass -------------------------------------------------------------------------

        /// <summary>The barroom's window glass at night, drawn over the room's own panes.</summary>
        public const string NightGlassName = "night glass";

        /// <summary>Written by <see cref="StandNightGlass"/> from the baked barroom, never painted by hand.</summary>
        public const string NightGlassPath = InteriorArtFolder + "/InteriorNightGlass_stPetersTavern.png";

        /// <summary>The room kit paints window glass as the pale sky of the day: (207, 230, 232) with a lighter
        /// sheen of (223, 240, 241) in Interior_stPetersTavern.png. The frames, the trim and the cream skirting
        /// beside them are as light, but grey or cream: never bluer than they are red. These two keys tell them
        /// apart.</summary>
        public const int GlassMinGreenAndBlue = 180, GlassMinBlueOverRed = 10;

        /// <summary>True for a pixel of the room's window glass.</summary>
        public static bool IsGlass(Color32 c) =>
            c.a > 0 && c.g >= GlassMinGreenAndBlue && c.b >= GlassMinGreenAndBlue && c.b - c.r >= GlassMinBlueOverRed;

        /// <summary>
        /// <b>From inside at night a window is dark glass.</b> The barroom's art paints its panes the pale day sky,
        /// so under the night grade they read pale grey from inside while the lit-window picture glows outside.
        /// This writes a picture of the room's glass alone, recoloured to <see cref="TavernDef.NightGlassColour"/>
        /// with each pixel's own sheen kept, at the room picture's own pivot and scale, and stands it just over the
        /// room in the furniture (so it shows only while someone is inside). It is switched with the lamps.
        /// </summary>
        static GameObject StandNightGlass(Transform building, Transform furniture, TavernDef def)
        {
            Transform roomTransform = building.Find(BuildingInteriorStander.RoomChildName)
                                      ?? throw new Refusal("the stood barroom has no room picture.");
            var room = roomTransform.GetComponent<SpriteRenderer>();
            if (room == null || room.sprite == null) throw new Refusal("the barroom's room picture has no sprite.");
            Sprite roomSprite = room.sprite;
            if (!Mathf.Approximately(roomSprite.pixelsPerUnit, PixelsPerUnit))
                throw new Refusal($"the barroom is drawn at {roomSprite.pixelsPerUnit} px/m, not {PixelsPerUnit}.");

            int panes = WriteNightGlass(roomSprite, def.NightGlassColour);
            SliceSingle(NightGlassPath, new Vector2(roomSprite.pivot.x / roomSprite.rect.width,
                                                    roomSprite.pivot.y / roomSprite.rect.height));

            var glass = new GameObject(NightGlassName);
            glass.transform.SetParent(furniture, false);
            glass.transform.localPosition = roomTransform.localPosition - furniture.localPosition;
            glass.transform.localScale = roomTransform.localScale;
            var sr = glass.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(NightGlassPath);
            sr.sharedMaterial = room.sharedMaterial;
            sr.sortingLayerID = room.sortingLayerID;
            sr.sortingOrder = room.sortingOrder + 1;
            glass.SetActive(false);
            Debug.Log($"[StPetersTavern] Night glass over {panes} pixel(s) of the barroom's panes.");
            return glass;
        }

        /// <summary>Writes <see cref="NightGlassPath"/> from the room picture's cell: the glass pixels in
        /// <paramref name="night"/>, scaled by each one's shade over the glass's mean shade, the rest clear.
        /// Returns how many glass pixels it found.</summary>
        static int WriteNightGlass(Sprite roomSprite, Color night)
        {
            string sheet = AssetDatabase.GetAssetPath(roomSprite.texture);
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(sheet)))
                    throw new Refusal($"could not read {sheet}.");
                Rect r = roomSprite.rect;
                int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
                int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
                Color32[] px = source.GetPixels32();

                float shadeSum = 0f;
                int found = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = px[(y0 + y) * source.width + x0 + x];
                        if (!IsGlass(c)) continue;
                        shadeSum += c.r + c.g + c.b;
                        found++;
                    }
                if (found == 0) throw new Refusal($"no window glass found in the barroom's picture in {sheet}.");
                float meanShade = shadeSum / found;

                var output = new Texture2D(w, h, TextureFormat.RGBA32, false);
                try
                {
                    var outPx = new Color32[w * h];
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = px[(y0 + y) * source.width + x0 + x];
                            if (!IsGlass(c)) continue;
                            float sheen = (c.r + c.g + c.b) / meanShade;
                            outPx[y * w + x] = (Color32)new Color(Mathf.Clamp01(night.r * sheen),
                                                                  Mathf.Clamp01(night.g * sheen),
                                                                  Mathf.Clamp01(night.b * sheen), 1f);
                        }
                    output.SetPixels32(outPx);
                    output.Apply(false);
                    File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), NightGlassPath),
                                       output.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(output); }
                AssetDatabase.ImportAsset(NightGlassPath, ImportAssetOptions.ForceUpdate);
                return found;
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>The front: the board and its two lamps on the wall above the porch hood, the lit windows
        /// over the shell, and the bench by the door. Written onto the front's Def so its pieces are the art
        /// drop's and its dusk hour is the tavern's.</summary>
        static void ConfigureFront(StoreFrontDef front, TavernDef def)
        {
            int shellOrder = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), PrefabPath).OrderAt(Site.y);
            int benchOrder = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), PrefabPath).OrderAt(Site.y + BenchOffset.y);
            var lampLeft = LoadSprite(LampLeftPath);
            var lampRight = LoadSprite(LampRightPath);
            front.LitFromHour = def.LampsLitFromHour;
            front.Pieces = new List<StoreFrontPiece>
            {
                new StoreFrontPiece
                {
                    Id = "front.windows_lit", Sprite = null, Offset = Vector2.zero, SortingOrder = shellOrder + 1,
                    OnlyWhileOpen = true, HideWhileInside = true, NightSprite = LoadSprite(WindowsLitPath),
                },
                new StoreFrontPiece
                {
                    Id = "front.sign", Sprite = LoadSprite(SignPath), Offset = SignOffset, SortingOrder = shellOrder + 1,
                    HideWhileInside = true, NightSprite = LoadSprite(SignNightPath),
                    // Its lamps go out at closing, so the board they light goes dark with them.
                    NightOnlyWhileOpen = true,
                },
                new StoreFrontPiece
                {
                    Id = "front.sign_lamp_left", Sprite = lampLeft, Offset = new Vector2(-LampAcross, LampUp),
                    SortingOrder = shellOrder + 2, HideWhileInside = true, Glows = true,
                    GlowOffset = new Vector2(LampGlowAcross, LampGlowUp), GlowsOnlyWhileOpen = true,
                },
                new StoreFrontPiece
                {
                    Id = "front.sign_lamp_right", Sprite = lampRight, Offset = new Vector2(LampAcross, LampUp),
                    SortingOrder = shellOrder + 2, HideWhileInside = true, Glows = true,
                    GlowOffset = new Vector2(-LampGlowAcross, LampGlowUp), GlowsOnlyWhileOpen = true,
                },
                new StoreFrontPiece
                {
                    Id = "front.bench", Sprite = LoadSprite(BenchPath, SpriteName("TavernFront_Bench", 0)),
                    Offset = BenchOffset, SortingOrder = benchOrder,
                },
            };
            EditorUtility.SetDirty(front);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The board's foot over the door hood, in the clear shingle band (the art drop's README).</summary>
        public static readonly Vector2 SignOffset = new Vector2(0f, 0.5625f);
        /// <summary>The gooseneck lamps over the board's ends, and where each bulb's light hangs. Each stands two
        /// texels in from its end of the board, as over LeBlanc's: the board is THE DORY &amp; LANTERN, 116 texels
        /// wide (make_tavern_pieces.py), so 56 texels out from the middle at 32 a metre. Same height as before.</summary>
        public const float LampAcross = 1.75f, LampUp = 0.9375f, LampGlowAcross = 0.109f, LampGlowUp = 0.016f;
        /// <summary>How far in from each end of the board its lamp stands, metres (two texels).</summary>
        public const float LampInsetFromBoardEnd = 0.0625f;
        /// <summary>The bench against the front wall east of the door.</summary>
        public static readonly Vector2 BenchOffset = new Vector2(2.3125f, -2.59f);

        /// <summary>Stand the prefab at <see cref="Site"/> for a moment and check the seats, the furniture and the
        /// junction against the room it really has. Refuses a seat or a piece outside the floor, or a junction
        /// off the door.</summary>
        public static string CheckAgainstTheRoom()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)
                         ?? throw new Refusal($"no prefab at {PrefabPath}.");
            var go = (GameObject)Object.Instantiate(prefab);
            try
            {
                go.transform.position = new Vector3(Site.x, Site.y, 0f);
                var bi = go.GetComponent<BuildingInterior>();
                InteriorFootprint floor = bi.Footprint;
                var log = new StringBuilder();
                foreach (TavernStationRow row in Rows(Site))
                {
                    if (!floor.Contains(row.Position, SeatInsetMetres))
                        throw new Refusal($"{row.Id} at {row.Position} is not {SeatInsetMetres} m inside the tavern's floor.");
                    log.Append($"{row.Id} {row.Position} ok; ");
                }
                foreach (Piece p in Furniture)
                    if (!floor.Contains(Site + p.Offset, p.Lamp ? LampInsetMetres : 0.1f))
                        throw new Refusal($"the {p.Name} at {Site + p.Offset} is not on the tavern's floor.");
                Vector2 door = bi.DoorWorld;
                Vector2 yard = door + Vector2.down * DooryardStrideMetres;
                float off = Vector2.Distance(yard, Dooryard);
                if (off > DooryardToleranceMetres)
                    throw new Refusal($"the junction {Dooryard} is {off:0.00} m from a stride in front of the door ({yard}).");
                log.Append($"door {door}, junction {Dooryard} ({off:0.00} m off the stride)");
                return log.ToString();
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the scene -------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Write the Patches (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Apply the Patches")]
        public static void Apply() => Run(true);

        public static List<LayerPatch> Run(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == ScenePath)
                        throw new Refusal($"{ScenePath} is open. Close it before applying text patches.");
            string check = CheckAgainstTheRoom();
            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), PrefabPath);
            string before = File.ReadAllText(ScenePath);
            SceneYaml scene = SceneYaml.Parse(before);

            LayerPatch instance = PlanTavernInstance(scene, facts, BuildingName, Site);
            scene = instance.Apply(scene);
            long interior = TavernInteriorId(scene, facts, BuildingName);
            LayerPatch routines = PlanTavernRoutines(scene, interior, Rows(Site), StPetersRoutines.LaneTavern, Dooryard,
                                                     StPetersRoutines.LaneGreen);
            scene = routines.Apply(scene);
            var patches = new List<LayerPatch> { instance, routines };

            string after = scene.Render();
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            for (int i = 0; i < patches.Count; i++)
                File.WriteAllText(Path.Combine(PatchFolder, $"{i:00}.{patches[i].Step}.{patches[i].Root}.yaml"), patches[i].ToYaml(), utf8);
            if (apply && after != before) File.WriteAllText(ScenePath, after, utf8);
            if (apply) AssetDatabase.Refresh();
            Debug.Log($"[StPetersTavern] {(apply ? "Applied" : "Dry run")} ({check}):\n" +
                      string.Join("\n", patches.Select(p => p.Summary())));
            return patches;
        }

        /// <summary>Batch: build the prefab, patch the scene, keep the plant field off the new floor.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavern.ApplyBatch</c></summary>
        public static void ApplyBatch()
        {
            try
            {
                BuildPrefab();
                AssetDatabase.Refresh();
                Run(true);
                StPetersBuildingClearance.ApplyToGround();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[StPetersTavern] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
