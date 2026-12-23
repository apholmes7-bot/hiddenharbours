#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The Nine Mile Creek fish plant, dressed in its own art</b>. The plant's greybox shell
    /// (<see cref="NmcBuildingShells.FishPlant"/>) keeps its footprint, its door, its walls and its fixtures; this
    /// step swaps its pictures for the baked ones and stands the plant kit's set pieces where the greybox blocks
    /// stood. It writes only the plant's prefab, its <see cref="StoreFrontDef"/> and three lamp mounts: the region
    /// scene holds one instance of the prefab, so no scene line changes.
    ///
    /// <list type="bullet">
    /// <item><b>Shell</b>: <c>NmcFishPlant_exterior</c>, sorted at the south wall's foot (the sidecar's
    /// <c>sortPivotYOffsetUnits</c>). <b>Interior</b>: <c>NmcFishPlant_cutaway</c> at the room order. The zone
    /// tints are removed and the machines' blocks give way to the kit's pieces (<see cref="Inside"/>).</item>
    /// <item><b>Outside</b>: the truck dock with its levellers on the east apron, the plant's own yard lights,
    /// totes and condenser (<see cref="Outside"/>).</item>
    /// <item><b>Lamps</b>: a shadow-casting <see cref="SceneLight"/> at each working lamp the kit anchors (the
    /// three door lamps, the three dock lamps and the gable floodlight), each mounted on its wall
    /// (<see cref="LampMounts"/>), plus one on each yard light's head.</item>
    /// <item><b>The front</b> (<see cref="StoreFrontDef"/>, the StoreFront route): the shift lighting,
    /// and the five gooseneck lamps over the south and gable boards, all hidden while the player is inside.</item>
    /// </list>
    ///
    /// <para>Re-runnable: everything is found by name and updated in place (file ids kept), so a second run
    /// writes the same prefab. A prefab rebuilt from scratch by <see cref="NmcBuildingShells.BuildPrefabs"/> comes
    /// back greybox; run this step again after it.</para>
    ///
    /// <para>Set dressing only: no piece holds stock, takes a job or saves anything.</para>
    /// </summary>
    public static class NmcFishPlantArt
    {
        public const string SpriteFolder = "Assets/_Project/Art/Sprites/Buildings/NineMileCreek";
        public const string SidecarPath = SpriteFolder + "/NmcFishPlant.json";
        public const string KitGameplayPath = "docs/art/rigs/nmc-fish-plant-kit/gameplay/fishPlant.gameplay.json";
        public const string SetPieceFolder = "Assets/_Project/Data/SetPieces";
        public const string FrontPath = "Assets/_Project/Data/Resources/" + StoreFrontDef.ResourcesFolder + "/NmcFishPlantFront.asset";
        public const string FrontId = "storefront.nmc_fish_plant";
        public const string LampMountsPath = "Assets/_Project/Resources/" + LampMounts.ResourcePath + ".asset";

        /// <summary>The child the working lamps stand under, at the plant's root.</summary>
        public const string LampsChildName = "Lamps";

        /// <summary>Placement and lamp ids: <c>nmc_buildings.&lt;object&gt;</c>, as the shell's own pieces.</summary>
        public const string PlacementPrefix = "nmc_buildings.";
        public const string LampPrefix = "light.nmc_fish_plant.";

        /// <summary>The rig facing every piece is baked to be seen at here (the plant's own: its south face to the camera).</summary>
        public const int FrontDir = 4;

        /// <summary>A floor-layer piece no taller than this lies flat (a drain, the apron) and sorts with the floor;
        /// a taller one (the scale's read-out post) stands and Y-sorts. Metres.</summary>
        public const float FlatPieceMaxHeightMetres = 0.25f;

        /// <summary>Where a lamp's wall stands behind its foot, metres: the kit anchors each lamp 0.12 to 0.15 m
        /// proud of its wall's line.</summary>
        public const float LampWallBackMetres = 0.15f;

        /// <summary>The lit fitting's width, metres (the glow's size; <see cref="LightPresets.ApplyFitting"/>): the
        /// door lamp is a small caged bulkhead, the dock lamp a 0.4 m flood head under the canopy, the gable flood
        /// the yard light's head. Placeholders sized by eye from the kit's drawing.</summary>
        public const float DoorLampFittingMetres = LampPosts.LanternPostFittingWidthMetres;
        public const float DockLampFittingMetres = LampPosts.StreetLampFittingWidthMetres;
        public const float FloodFittingMetres = LampPosts.YardLightFittingWidthMetres;

        // ---- what stands where ---------------------------------------------------------------------------

        /// <summary>One placed set piece: its object name, its kit key, where it stands and at which rig facing.
        /// Inside, <see cref="At"/> is the room's model frame (metres from the centre, x east, y north); outside,
        /// it is world units from the plant's centre, as the shell's own outside pieces.</summary>
        public readonly struct Piece
        {
            public readonly string Name, Key; public readonly Vector2 At; public readonly int Dir;
            public Piece(string name, string key, float x, float y, int dir = FrontDir, bool shellWall = false)
            { Name = name; Key = key; At = new Vector2(x, y); Dir = dir; ShellWall = shellWall; }
            public readonly bool ShellWall;
        }

        /// <summary>The working floor and the staff rooms, on the import list's table (block to piece), with the
        /// gut tables spaced for their chute and the lunch table kept off the staff rooms' through-way.</summary>
        public static readonly Piece[] Inside =
        {
            // weigh and grade
            new Piece("PlantScale", "plantScale", 13.5f, -6f),
            new Piece("PlantIceBin", "plantIceBin", 10.8f, -6f),
            new Piece("PlantGutTable1", "plantGutTable", 9.2f, -2.4f),
            new Piece("PlantGutTable2", "plantGutTable", 12.95f, -2.4f),
            new Piece("PlantFloorDrainGrading", "plantFloorDrain", 11f, -4.5f),
            // the fillet line: two runs of four tables, the trench drain between them
            new Piece("PlantFilletTableA1", "plantFilletTable", -6.8f, -6f),
            new Piece("PlantFilletTableA2", "plantFilletTable", -3.5f, -6f),
            new Piece("PlantFilletTableA3", "plantFilletTable", -0.2f, -6f),
            new Piece("PlantFilletTableA4", "plantFilletTable", 3.1f, -6f),
            new Piece("PlantFilletTableB1", "plantFilletTable", -6.8f, -2.5f),
            new Piece("PlantFilletTableB2", "plantFilletTable", -3.5f, -2.5f),
            new Piece("PlantFilletTableB3", "plantFilletTable", -0.2f, -2.5f),
            new Piece("PlantFilletTableB4", "plantFilletTable", 3.1f, -2.5f),
            new Piece("PlantTrenchDrain1", "plantTrenchDrain", -6.8f, -4.25f),
            new Piece("PlantTrenchDrain2", "plantTrenchDrain", -3.5f, -4.25f),
            new Piece("PlantTrenchDrain3", "plantTrenchDrain", -0.2f, -4.25f),
            new Piece("PlantTrenchDrain4", "plantTrenchDrain", 3.1f, -4.25f),
            // the canning line: three conveyor runs, the filler-seamer at its head, the retorts and the cooling stacks
            new Piece("PlantCanLine1", "plantCanLine", -6f, 3f),
            new Piece("PlantCanLine2", "plantCanLine", -2f, 3f),
            new Piece("PlantCanLine3", "plantCanLine", 2f, 3f),
            new Piece("PlantCanSeamer", "plantCanSeamer", -7.5f, 7.25f),
            new Piece("PlantRetort", "plantRetort", 2.5f, 7.25f),
            new Piece("PlantCanStack1", "plantCanStack", 5f, 6.6f),
            new Piece("PlantCanStack2", "plantCanStack", 5f, 7.9f),
            new Piece("PlantFloorDrainCanning", "plantFloorDrain", -2f, 5f),
            // dispatch: five pallets of cases at 1.5 m
            new Piece("PlantCases1", "plantCases", 9f, 12f),
            new Piece("PlantCases2", "plantCases", 10.5f, 12f),
            new Piece("PlantCases3", "plantCases", 12f, 12f),
            new Piece("PlantCases4", "plantCases", 13.5f, 12f),
            new Piece("PlantCases5", "plantCases", 15f, 12f),
            // Stocked racks against the dry store north wall.
            new Piece("RackWest", "plantDryRack", -5.1f, 12.25f),
            new Piece("RackEast", "plantDryRack", 1.1f, 12.25f),
            new Piece("PackingWest", "plantPackingTable", 9.5f, 5.25f),
            new Piece("PackingEast", "plantPackingTable", 14.5f, 5.25f),
            new Piece("ColdNorth", "plantColdStoreDoor", -10, 2.2f, 6),
            new Piece("ColdSouth", "plantColdStoreDoor", -10, -4.8f, 6),
            // The shell owns these continuous walk boundaries, including the joins between rail sections.
            new Piece("Delivery1", "plantRail", 16, -6.75f, 6, true),
            new Piece("Delivery2", "plantRail", 16, -4.25f, 6, true),
            new Piece("Delivery3", "plantRail", 16, -1.75f, 6, true),
            new Piece("Delivery4", "plantRail", 16, .75f, 6, true),
            new Piece("Returns1", "plantRail", 17.46f, 2, 4, true),
            new Piece("Returns2", "plantRail", 20.08f, 2, 4, true),
            new Piece("Returns3", "plantRail", 22.7f, 2, 4, true),
            new Piece("Counter", "plantOfficeCounter", 16.5f, -11.5f, 6, true),
            new Piece("WaitingBench", "plantReceptionBench", 22.5f, -13.45f, 0, true),
            // intake I1: the empties waiting by the returns rail, clear of the way from the aisle to the dock door
            new Piece("IntakeToteStack", "toteStack", 22.25f, -0.5f),
            // the cold stores (behind their closed doors, seen from the floor): iced totes of raw fish in the
            // chilled buffer, cased product in the finished store, each row stood clear of the band the cutaway draws
            // for the room's north wall (on it they read as standing in the wall)
            new Piece("ChilledTotes1", "toteStack", -21.2f, -4.6f),
            new Piece("ChilledTotes2", "toteStack", -17.9f, -4.6f),
            new Piece("ChilledTotes3", "toteStack", -14.6f, -4.6f),
            new Piece("ColdCases1", "plantCases", -22.6f, 3.6f),
            new Piece("ColdCases2", "plantCases", -21.2f, 3.6f),
            new Piece("ColdCases3", "plantCases", -19.8f, 3.6f),
            new Piece("ColdCases4", "plantCases", -18.4f, 3.6f),
            new Piece("ColdCases5", "plantCases", -22.6f, 2.2f),
            new Piece("ColdCases6", "plantCases", -21.2f, 2.2f),
            // the staff entrance and wash: lockers backed onto the row wall, a floor drain (the wall-hung time clock is
            // retired: above the cut wall top it floats over the working floor)
            new Piece("PlantLockers", "plantLockers", -9.5f, -8.4f),
            new Piece("PlantFloorDrainWash", "plantFloorDrain", -8f, -11.5f),
            // the staff room
            new Piece("PlantLunchTable", "plantLunchTable", 1f, -12.15f),
        };

        /// <summary>Outside: the truck dock on the east apron, its pivot on intake I1's threshold; the plant's own
        /// yard lights (arms toward the dock face), the intake totes and a condenser on the west service side.
        /// The north yard light stands clear of the outbound bay's truck lane, past the apron's north edge. The south one
        /// stands out in the court, past its flood's 7 m reach from the east gooseneck: at x 27 the flood added onto
        /// the lit name board and blew its east end out to white.</summary>
        public static readonly Piece[] Outside =
        {
            new Piece("CourtGate", "plantGate", 50, 0),
            new Piece("PlantDock", "plantDock", 24f, 0f),
            new Piece("YardLightSouth", "yardLight", 31f, -6f, 2),
            new Piece("YardLightNorth", "yardLight", 27f, 9.6f, 2),
            new Piece("IntakeTotesOutside", "toteStack", 25.3f, 2.6f, 6),
            new Piece("PlantCondenser", "plantCondenser", -27f, -3.5f, 2),
        };

        /// <summary>The kit's lamp kinds this step lights as working lamps; the gooseneck sign lamps go to the front.</summary>
        public enum LampRole { Door, Dock, Flood, Sign }

        public static LampRole RoleOf(string kind)
        {
            if (kind == null) throw new Refusal("a lamp with no kind.");
            if (kind.StartsWith("door lamp", StringComparison.Ordinal)) return LampRole.Door;
            if (kind.StartsWith("dock lamp", StringComparison.Ordinal)) return LampRole.Dock;
            if (kind.Contains("floodlight")) return LampRole.Flood;
            if (kind.StartsWith("gooseneck", StringComparison.Ordinal)) return LampRole.Sign;
            throw new Refusal($"a lamp of kind '{kind}' this step does not know.");
        }

        public static LightPresets.Kind PresetOf(LampRole role) => role switch
        {
            LampRole.Door => LightPresets.Kind.HungLantern,
            LampRole.Dock => LightPresets.Kind.Worklight,
            LampRole.Flood => LightPresets.Kind.Floodlight,
            _ => throw new Refusal($"{role} lamps are the front's glows, not scene lights."),
        };

        static float FittingOf(LampRole role) => role switch
        {
            LampRole.Door => DoorLampFittingMetres,
            LampRole.Dock => DockLampFittingMetres,
            _ => FloodFittingMetres,
        };

        /// <summary>The wall a lamp is fixed to, on the ground: the south face (door lamps) or the east (dock and gable).</summary>
        public static Vector2 WallFacingOf(LampRole role) => role == LampRole.Door ? new Vector2(0f, -1f) : new Vector2(1f, 0f);

        /// <summary>The lamp's object name: its mount prefix (<see cref="LampMounts"/> matches by it) and the kit id's tail.</summary>
        public static string LampName(LampRole role, string kitId)
        {
            string tail = kitId.StartsWith("light.", StringComparison.Ordinal) ? kitId.Substring("light.".Length) : kitId;
            return role switch
            {
                LampRole.Door => LampPrefix + "door." + tail,
                LampRole.Dock => LampPrefix + "dock." + tail,
                _ => LampPrefix + "gable." + tail,
            };
        }

        /// <summary>The three mount prefixes this step writes into <see cref="LampMounts"/>.</summary>
        public static IEnumerable<(string prefix, Vector2 facing)> MountPrefixes()
        {
            yield return (LampPrefix + "door.", WallFacingOf(LampRole.Door));
            yield return (LampPrefix + "dock.", WallFacingOf(LampRole.Dock));
            yield return (LampPrefix + "gable.", WallFacingOf(LampRole.Flood));
        }

        // ---- the sidecars --------------------------------------------------------------------------------

        /// <summary>One kit lamp: its id, its point in the rig's frame (metres) and its kind.</summary>
        public readonly struct KitLamp
        {
            public readonly string Id, Kind; public readonly Vector3 At;
            public KitLamp(string id, Vector3 at, string kind) { Id = id; At = at; Kind = kind; }
            public LampRole Role => RoleOf(Kind);

            /// <summary>The ground point under the lamp, units from the plant's centre: the rig frame is local x =
            /// -(east), local y = -(north), and a metre north draws <see cref="IsoGround.GroundDepthScale"/> up.</summary>
            public Vector2 Ground => new Vector2(-At.x, -At.y * IsoGround.GroundDepthScale);
        }

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        public static List<KitLamp> ReadKitLamps()
        {
            string file = Path.Combine(ProjectRoot, KitGameplayPath);
            if (!File.Exists(file)) throw new Refusal($"{KitGameplayPath} is not on disk.");
            object root = DeckSidecarJson.Parse(File.ReadAllText(file));
            var lights = DeckSidecarJson.AsArray(DeckSidecarJson.Member(DeckSidecarJson.Member(root, "anchors"), "lights"))
                         ?? throw new Refusal($"{KitGameplayPath} names no anchors.lights.");
            var lamps = new List<KitLamp>();
            foreach (object l in lights)
            {
                var at = DeckSidecarJson.AsArray(DeckSidecarJson.Member(l, "at"));
                if (at == null || at.Count != 3) throw new Refusal($"{KitGameplayPath}: a lamp without [x, y, z].");
                lamps.Add(new KitLamp(DeckSidecarJson.String(DeckSidecarJson.Member(l, "id")),
                    new Vector3(DeckSidecarJson.Float(at[0]), DeckSidecarJson.Float(at[1]), DeckSidecarJson.Float(at[2])),
                    DeckSidecarJson.String(DeckSidecarJson.Member(l, "kind"))));
            }
            return lamps;
        }

        /// <summary>The building's art sidecar: the sprites' pivots, the sort offset, each lamp's drawn point and
        /// its night colour, strength and reach.</summary>
        public sealed class Sidecar
        {
            public float SortPivotYOffset;
            public Vector2Int ExteriorPivotPx;
            public float Ppu;
            public string ExteriorSprite, CutawaySprite, NightSprite, Sign;
            public Color SignColour;
            public float SignRange, SignStrength;
            public readonly Dictionary<string, Vector2> LampPx = new Dictionary<string, Vector2>(StringComparer.Ordinal);
            public readonly Dictionary<string, (Color colour, float intensity, float radius)> LampLook =
                new Dictionary<string, (Color, float, float)>(StringComparer.Ordinal);

            /// <summary>Where a lamp's head draws, units from the plant's centre (the exterior's pivot).</summary>
            public Vector2 Drawn(string id)
            {
                if (!LampPx.TryGetValue(id, out Vector2 px)) throw new Refusal($"{SidecarPath} draws no {id}.");
                return new Vector2((px.x - ExteriorPivotPx.x) / Ppu, (ExteriorPivotPx.y - px.y) / Ppu);
            }
        }

        public static Sidecar ReadSidecar()
        {
            string file = Path.Combine(ProjectRoot, SidecarPath);
            if (!File.Exists(file)) throw new Refusal($"{SidecarPath} is not on disk.");
            object root = DeckSidecarJson.Parse(File.ReadAllText(file));
            object sprites = DeckSidecarJson.Member(root, "sprites");
            object ext = DeckSidecarJson.Member(sprites, "exterior"), cut = DeckSidecarJson.Member(sprites, "cutaway");
            if (ext == null || cut == null) throw new Refusal($"{SidecarPath} lacks a sprite block.");
            var pivot = DeckSidecarJson.AsArray(DeckSidecarJson.Member(ext, "pivotPx"));
            var s = new Sidecar
            {
                SortPivotYOffset = DeckSidecarJson.Float(DeckSidecarJson.Member(root, "sortPivotYOffsetUnits"), float.NaN),
                Ppu = DeckSidecarJson.Float(DeckSidecarJson.Member(root, "ppu"), 0f),
                ExteriorPivotPx = new Vector2Int(Mathf.RoundToInt(DeckSidecarJson.Float(pivot[0])), Mathf.RoundToInt(DeckSidecarJson.Float(pivot[1]))),
                ExteriorSprite = "fishPlant_day",
                CutawaySprite = DeckSidecarJson.String(DeckSidecarJson.Member(cut, "sprite")),
                Sign = "fishPlant_sign",
            };
            s.NightSprite = "fishPlant_night";
            if (float.IsNaN(s.SortPivotYOffset) || s.Ppu <= 0f) throw new Refusal($"{SidecarPath}: no sort offset or ppu.");
            foreach (object l in DeckSidecarJson.AsArray(DeckSidecarJson.Member(ext, "lightsPx")) ?? new List<object>())
            {
                var px = DeckSidecarJson.AsArray(DeckSidecarJson.Member(l, "atPx"));
                s.LampPx[DeckSidecarJson.String(DeckSidecarJson.Member(l, "id"))] = new Vector2(DeckSidecarJson.Float(px[0]), DeckSidecarJson.Float(px[1]));
                string id = DeckSidecarJson.String(DeckSidecarJson.Member(l, "id"));
                if (!ColorUtility.TryParseHtmlString(DeckSidecarJson.String(DeckSidecarJson.Member(l, "colour")), out Color c))
                    throw new Refusal($"{SidecarPath}: {id} has no colour.");
                var defaults = new StoreFrontPiece();
                s.LampLook[id] = (c, defaults.GlowIntensity, defaults.GlowRangeMetres);
            }
            var sign = DeckSidecarJson.AsArray(DeckSidecarJson.Member(ext, "signs")).Single();
            var pos = DeckSidecarJson.AsArray(DeckSidecarJson.Member(sign, "atPx"));
            s.LampPx["sign"] = new Vector2(DeckSidecarJson.Float(pos[0]), DeckSidecarJson.Float(pos[1]));
            var cast = DeckSidecarJson.Member(sign, "cast");
            if (!ColorUtility.TryParseHtmlString(DeckSidecarJson.String(DeckSidecarJson.Member(cast, "colour")), out s.SignColour))
                throw new Refusal("The lit sign has no cast colour.");
            s.SignRange = DeckSidecarJson.Float(DeckSidecarJson.Member(cast, "radiusM"));
            s.SignStrength = DeckSidecarJson.Float(DeckSidecarJson.Member(cast, "strength"));
            return s;
        }

        public static Sprite LoadSprite(string name)
        {
            if (name.StartsWith("fishPlant_", StringComparison.Ordinal)) return NmcOutskirtsLayer.Load(name);
            string path = SpriteFolder + "/" + name + ".png";
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(sp => sp.name == name)
                   ?? throw new Refusal($"no sprite '{name}' in {path}.");
        }

        public static SetPieceDef LoadDef(string key)
        {
            string path = SetPieceFolder + "/SetPiece_" + key + ".asset";
            return AssetDatabase.LoadAssetAtPath<SetPieceDef>(path) ?? throw new Refusal($"no set piece at {path}; bake the fish plant pieces first.");
        }

        /// <summary>Does this piece lie flat on the floor (sorted with the floor, never Y-sorted)?</summary>
        public static bool LiesFlat(SetPieceDef def) =>
            def.Layer == "floor" && def.BoundsMax.z <= FlatPieceMaxHeightMetres;

        /// <summary>A piece's walk-blocking footprints inside the room: turned for its facing, then a metre north
        /// drawn <see cref="IsoGround.GroundDepthScale"/> up, the room convention the walls and fixtures use.</summary>
        public static List<Vector2[]> RoomWallsOf(SetPieceDef def, int dir, string what) =>
            WallsOf(def.Colliders, SetPieceDef.FrameForRigDir(dir), what)
                .Select(path => path.Select(p => new Vector2(p.x, p.y * IsoGround.GroundDepthScale)).ToArray()).ToList();

        // ---- the step ------------------------------------------------------------------------------------

        public static void BakeAndDress()
        {
            var problems = NmcFishPlantSetPieceBaker.BakeAndBuild();
            if (problems.Count != 0) throw new Refusal(string.Join("\n", problems));
            Dress();
        }

        [MenuItem("Hidden Harbours/World/Nine Mile Creek Buildings/Dress the Fish Plant in Its Art")]
        public static void DressMenu() => Dress();

        /// <summary>Headless entry (-executeMethod): exit 1 on any refusal.</summary>
        public static void DressFromCommandLine()
        {
            int code = 1;
            try { Dress(); code = 0; }
            catch (Exception ex) { Debug.LogError("[NmcFishPlantArt] " + ex); }
            EditorApplication.Exit(code);
        }

        public static void Dress()
        {
            Sidecar side = ReadSidecar();
            List<KitLamp> lamps = ReadKitLamps();
            NmcBuildingShells.Shell s = NmcBuildingShells.FishPlant;
            NmcBuildingShells.SyncFixtures(s);

            GameObject root = PrefabUtility.LoadPrefabContents(s.PrefabPath);
            try
            {
                DressPictures(root, side);
                DressInside(root, s);
                DressOutside(root);
                DressLamps(root, lamps);
                PrefabUtility.SaveAsPrefabAsset(root, s.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            WriteFront(side, lamps);
            WriteMounts();
            AssetDatabase.SaveAssets();
            Debug.Log($"[NmcFishPlantArt] dressed {s.PrefabPath}: {Inside.Length} pieces inside, {Outside.Length} outside, " +
                      $"{lamps.Count(l => l.Role != LampRole.Sign)} working lamps, {lamps.Count(l => l.Role == LampRole.Sign)} sign lamps on the front.");
        }

        static void DressPictures(GameObject root, Sidecar side)
        {
            Transform shell = root.transform.Find("Shell") ?? throw new Refusal("the plant has no Shell.");
            if (!shell.TryGetComponent(out SpriteRenderer sr)) throw new Refusal("the plant's Shell draws nothing.");
            sr.sprite = LoadSprite(side.ExteriorSprite);
            sr.color = Color.white;
            shell.localPosition = Vector3.zero;
            shell.localScale = Vector3.one;
            var sort = GetOrAdd<YSortSprite>(shell);
            sort.SortPivotYOffset = side.SortPivotYOffset;
            NmcOutskirtsLayer.Dress(sr, "fishPlant");

            Transform room = root.transform.Find(BuildingInteriorStander.RoomChildName) ?? throw new Refusal("the plant has no room.");
            if (!room.TryGetComponent(out SpriteRenderer rr)) throw new Refusal("the plant's room draws nothing.");
            rr.sprite = LoadSprite(side.CutawaySprite);
            rr.color = Color.white;
            rr.sortingOrder = InteriorCatalog.RoomSortingOrder;
            room.localPosition = Vector3.zero;
            room.localScale = Vector3.one;
        }

        internal static void ClearMarkers(GameObject root, NmcBuildingShells.Shell s)
        {
            var props = root.transform.Find(BuildingInteriorStander.PropsChildName);
            var blocks = new HashSet<string>(NmcBuildingShells.Layout(s).Select(b => b.Name));
            foreach (Transform t in props)
                if (t.name.StartsWith("Zone_", StringComparison.Ordinal) || blocks.Contains(t.name))
                    Clear(t);
            Clear(root.transform.Find("DoorStep"));

            static void Clear(Transform t)
            {
                if (t && t.TryGetComponent(out SpriteRenderer sr))
                {
                    sr.enabled = false;
                    sr.sprite = null;
                }
            }
        }

        static void DressInside(GameObject root, NmcBuildingShells.Shell s)
        {
            Transform props = root.transform.Find(BuildingInteriorStander.PropsChildName)
                              ?? throw new Refusal($"the plant has no {BuildingInteriorStander.PropsChildName}.");
            ClearMarkers(root, s);
            InteriorFootprint fp = NmcBuildingShells.FootprintAt(s, Vector2.zero);
            foreach (Piece p in Inside)
            {
                SetPieceDef def = LoadDef(p.Key);
                Vector2 at = fp.ModelToWorld(p.At) - (Vector2)props.localPosition;
                Stand(props, p, def, at, InteriorCatalog.RoomSortingOrder + 1, p.ShellWall ? new List<Vector2[]>() : RoomWallsOf(def, p.Dir, p.Name));
            }
        }

        static void DressOutside(GameObject root)
        {
            Transform outside = root.transform.Find("Outside") ?? throw new Refusal("the plant has no Outside.");
            foreach (Piece p in Outside)
            {
                SetPieceDef def = LoadDef(p.Key);
                Vector2 at = p.At - (Vector2)outside.localPosition;
                GameObject go = Stand(outside, p, def, at, SortingBands.DecorFloor, WallsOf(def.Colliders, SetPieceDef.FrameForRigDir(p.Dir), p.Name));
                if (p.Key == "yardLight" || p.Key == "plantGate") LightYardLight(go, def, p);
            }
        }

        /// <summary>Find or make the piece's object and make it exactly the piece: placement, frame, sorting and
        /// walk-blocking footprint. Components are reused, so file ids hold across runs.</summary>
        static GameObject Stand(Transform parent, Piece p, SetPieceDef def, Vector2 at, int flatOrder, List<Vector2[]> walls)
        {
            Transform have = parent.Find(p.Name);
            GameObject go = have != null && !PrefabUtility.IsAnyPrefabInstanceRoot(have.gameObject) ? have.gameObject : null;
            if (go == null)
            {
                go = new GameObject(p.Name);
                go.transform.SetParent(parent, false);
            }
            go.transform.localPosition = new Vector3(at.x, at.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            GetOrAdd<SetPiecePlacement>(go).Configure(def, PlacementPrefix + p.Name, p.Dir);
            var sr = GetOrAdd<SpriteRenderer>(go);
            sr.sprite = def.SpriteFor(SetPieceDef.FrameForRigDir(p.Dir)) ?? throw new Refusal($"{def.Id} has no sprite for rig facing {p.Dir}.");
            sr.color = Color.white;
            var sort = go.GetComponent<YSortSprite>();
            if (LiesFlat(def))
            {
                if (sort != null) Object.DestroyImmediate(sort);
                sr.sortingOrder = flatOrder;
            }
            else
            {
                if (sort == null) sort = go.AddComponent<YSortSprite>();
                sort.SortPivotYOffset = 0f;
                sr.sortingOrder = 0;
            }
            var poly = go.GetComponent<PolygonCollider2D>();
            if (walls.Count == 0)
            {
                if (poly != null) Object.DestroyImmediate(poly);
            }
            else
            {
                if (poly == null) poly = go.AddComponent<PolygonCollider2D>();
                poly.pathCount = walls.Count;
                for (int i = 0; i < walls.Count; i++) poly.SetPath(i, walls[i]);
            }
            return go;
        }

        /// <summary>A yard light's lamp, at its Def's <c>light</c> anchor: a floodlight that casts shadows.</summary>
        static void LightYardLight(GameObject pole, SetPieceDef def, Piece p)
        {
            object anchors = DeckSidecarJson.Member(DeckSidecarJson.Parse(def.GameplayJson), "anchors");
            var lamp = DeckSidecarJson.AsArray(DeckSidecarJson.Member(anchors, "lights")).Single();
            var at = DeckSidecarJson.AsArray(DeckSidecarJson.Member(lamp, "at"));
            var head = new Vector3(DeckSidecarJson.Float(at[0]), DeckSidecarJson.Float(at[1]), DeckSidecarJson.Float(at[2]));
            Vector2 ground = SetPieceDef.ToWorld(new Vector2(head.x, head.y), p.Dir);
            string name = LampPrefix + "yard." + p.Name;
            Transform have = pole.transform.Find(name);
            GameObject go = have != null ? have.gameObject : new GameObject(name);
            go.transform.SetParent(pole.transform, false);
            go.transform.localPosition = new Vector3(ground.x, ground.y, 0f);
            Light(go, LightPresets.Kind.Floodlight, FloodFittingMetres, head.z, 0f);
        }

        static void DressLamps(GameObject root, List<KitLamp> lamps)
        {
            Transform t = root.transform.Find(LampsChildName);
            GameObject parent = t != null ? t.gameObject : new GameObject(LampsChildName);
            parent.transform.SetParent(root.transform, false);
            parent.transform.localPosition = Vector3.zero;
            var wanted = new HashSet<string>(StringComparer.Ordinal);
            foreach (KitLamp l in lamps.Where(l => l.Role != LampRole.Sign))
            {
                string name = LampName(l.Role, l.Id);
                wanted.Add(name);
                Transform have = parent.transform.Find(name);
                GameObject go = have != null ? have.gameObject : new GameObject(name);
                go.transform.SetParent(parent.transform, false);
                go.transform.localPosition = new Vector3(l.Ground.x, l.Ground.y, 0f);

                // The three under-canopy pools sit inside the gable flood's reach.
                // Trim their overlap locally so the apron stripes stay visible.
                float reach = l.Role == LampRole.Door ? 2.6f : l.Role == LampRole.Dock ? 3.2f : 4.5f;
                Light(go, PresetOf(l.Role), FittingOf(l.Role), l.At.z, reach);
            }
            foreach (Transform c in parent.transform.Cast<Transform>().ToList())
                if (!wanted.Contains(c.name)) Object.DestroyImmediate(c.gameObject);
        }

        /// <summary>The shared lamp recipe (<see cref="LampPosts.Light"/>'s): preset stamped now and carried on
        /// the component, the head's height for its shadows and its glow, shadows on.</summary>
        static void Light(GameObject go, LightPresets.Kind preset, float fitting, float headMetres, float reachMetres)
        {
            var light = GetOrAdd<SceneLight>(go);
            LightPresets.ApplyFitting(light, preset, fitting);
            light.LampHeightMeters = headMetres;
            light.BloomLiftMetres = headMetres;
            light.CastsShadows = true;
            var carried = GetOrAdd<PreconfiguredLight>(go);
            carried.Preset = preset;
            carried.LampType = preset == LightPresets.Kind.Worklight ? LampType.Fluorescent : LampType.HighPressureSodium;
            carried.FittingWidthMetres = fitting;
            carried.ReachOverrideMetres = reachMetres;
            using var settings = new SerializedObject(carried);
            settings.FindProperty("_intensityScale").floatValue = preset == LightPresets.Kind.HungLantern ? 1f : .24f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- the front -----------------------------------------------------------------------------------

        /// <summary>The share of a sign lamp's baked intensity its in-game glow carries. The night picture already holds
        /// the lit board, and the glow adds on top of it: at the full share the board's face blew out to white, which
        /// would swallow lettering. Half keeps the face under white with the lamp still reading as on.</summary>
        public const float SignGlowShare = 0.5f;

        /// <summary>The plant's front: the shift lighting on the exterior's own rect, and a glow at each
        /// gooseneck lamp's drawn head. All of it is on the wall, so it hides while the player is inside.</summary>
        public static List<StoreFrontPiece> FrontPieces(Sidecar side, IEnumerable<KitLamp> lamps, int glassOrder)
        {
            var pieces = new List<StoreFrontPiece>
            {
                // The opening shift starts at sunrise. A night-only overlay would never turn on.
                new StoreFrontPiece { Id = "front.glass", HideWhileInside = true, Sprite = LoadSprite(side.NightSprite),
                    OnlyWhileOpen = true, SortingOrder = glassOrder, Opacity = 100f / 255f },
                new StoreFrontPiece { Id = "front.porch", HideWhileInside = true, NightSprite = LoadSprite(side.Sign),
                    Glows = true, GlowOffset = side.Drawn("sign"), GlowColor = side.SignColour,
                    GlowRangeMetres = side.SignRange, GlowIntensity = side.SignStrength },
            };
            foreach (KitLamp l in lamps.Where(l => l.Role == LampRole.Sign))
            {
                if (!side.LampLook.TryGetValue(l.Id, out var look)) throw new Refusal($"{SidecarPath} gives {l.Id} no night look.");
                pieces.Add(new StoreFrontPiece
                {
                    Id = "front." + l.Id.Substring("light.".Length), Offset = side.Drawn(l.Id), HideWhileInside = true,
                    Glows = true, GlowOffset = Vector2.zero, GlowColor = look.colour, GlowRangeMetres = look.radius,
                    GlowIntensity = look.intensity * SignGlowShare,
                });
            }
            return pieces;
        }

        static void WriteFront(Sidecar side, List<KitLamp> lamps)
        {
            var def = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(FrontPath);
            bool make = def == null;
            if (make) def = ScriptableObject.CreateInstance<StoreFrontDef>();
            // Opening crew through closing shift (fish plant key scene brief, daily schedule).
            def.OpensHour = 5.5f;
            def.ClosesHour = 18f;
            def.Id = FrontId;
            def.ShopId = "";
            def.Material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(NmcBuildingArt.VillagePropsMaterialGuid));
            def.BuildingName = NmcBuildingShells.FishPlant.Name;
            def.Pieces = FrontPieces(side, lamps, def.NightSortingOrder);
            if (make)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FrontPath));
                AssetDatabase.CreateAsset(def, FrontPath);
            }
            else EditorUtility.SetDirty(def);
        }

        /// <summary>The plant's wall lamps in <see cref="LampMounts"/>: each prefix once, so a second run adds nothing.</summary>
        static void WriteMounts()
        {
            var mounts = AssetDatabase.LoadAssetAtPath<LampMounts>(LampMountsPath) ?? throw new Refusal($"no lamp mounts at {LampMountsPath}.");
            using var so = new SerializedObject(mounts);
            SerializedProperty list = so.FindProperty("_byId") ?? throw new Refusal("LampMounts serializes no _byId.");
            bool changed = false;
            foreach ((string prefix, Vector2 facing) in MountPrefixes())
            {
                int at = -1;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("IdPrefix").stringValue == prefix) at = i;
                if (at < 0) { at = list.arraySize; list.InsertArrayElementAtIndex(at); changed = true; }
                SerializedProperty m = list.GetArrayElementAtIndex(at);
                changed |= Set(m.FindPropertyRelative("IdPrefix"), prefix);
                changed |= Set(m.FindPropertyRelative("Facing"), facing);
                changed |= Set(m.FindPropertyRelative("WallBackMetres"), LampWallBackMetres);
                changed |= Set(m.FindPropertyRelative("HangsUnderCanopy"), false);
                changed |= Set(m.FindPropertyRelative("BloomLiftMetres"), 0f);
            }
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }

        static T GetOrAdd<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();
        static T GetOrAdd<T>(Transform t) where T : Component => GetOrAdd<T>(t.gameObject);

        static bool Set(SerializedProperty p, string v) { if (p.stringValue == v) return false; p.stringValue = v; return true; }
        static bool Set(SerializedProperty p, Vector2 v) { if (p.vector2Value == v) return false; p.vector2Value = v; return true; }
        static bool Set(SerializedProperty p, float v) { if (Mathf.Approximately(p.floatValue, v)) return false; p.floatValue = v; return true; }
        static bool Set(SerializedProperty p, bool v) { if (p.boolValue == v) return false; p.boolValue = v; return true; }
    }
}
#endif
