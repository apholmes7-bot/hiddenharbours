#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Aunt Ginny's cafe, The Big Pot</b> (owner 2026-12-30), in the maples by the main road. This brings the drawn
    /// pieces it uses from <see cref="KitFolder"/>, writes its <see cref="CafeDef"/> floor plan from the art's manifest,
    /// builds the one prefab (front, sign, stone walk, bracket lamp, stove smoke and the room) and its
    /// <see cref="IslandYardSiteDef"/>. The scene step <see cref="StPetersLayerRefresh.BigPotStep"/> lays the prefab in
    /// once; <see cref="Clear"/> keeps the plant field off it. Every place comes from the manifest: metres east and
    /// north of the middle of the footprint, on the ground.
    /// </summary>
    public static partial class StPetersBigPot
    {
        public const string KitFolder = "docs/art/rigs/shops-you-fit-out-1";
        public const string ArtFolder = "Assets/_Project/Art/Sprites/Buildings/BigPot";
        public const string DefPath = "Assets/_Project/Data/Cafes/TheBigPot.asset";
        public const string PrefabPath = "Assets/_Project/Prefabs/Buildings/StPeters/BigPot.prefab";
        public const string SitePath = StPetersLayerRefresh.BigPotFolder + "/IslandYardSite_big_pot.asset";
        public const string SiteId = "yardsite.st_peters_big_pot";
        public const string ObjectName = "big_pot";

        /// <summary>The middle of the footprint. The front wall's foot stands on y = 2, the shop's middle on x = 68, on
        /// a whole pixel.</summary>
        public static readonly Vector2 Site = new Vector2(68f, 4.40625f);

        public const string Piece = "bigPotKitchen", SignStem = "bigPotSignPost_h0";
        public const string StreetName = "Street", RoofName = "Roof", SignName = "Sign", WalkName = "Walk",
                            SmokeName = "stove smoke", WindowGlowName = "WindowGlow", LampGlowName = "LampGlow",
                            DoorLampName = "light.st_peters.doorstep_lantern_big_pot";

        /// <summary>The sign post's foot, metres from the building's middle: just east of the bracket lamp, on the front
        /// line, as the art's review sheet 02 stands it. Its board reaches two metres further east.</summary>
        public static readonly Vector2 SignMetres = new Vector2(4.35f, -3.75f);
        const float SignPostThickMetres = 0.24f;

        /// <summary>The front pictures' light, cut in two by this column (pixels from the left): the window and the door
        /// glass, which shine only while the shop is open, and the bracket lamp, which burns every night.</summary>
        public const int LampGlowFromPx = 205;

        /// <summary>The street wall is ranked this far in front of its own foot, and the roof that much again, m.</summary>
        const float RevealLeadMetres = 0.5f;

        /// <summary>The stone walk: from under the step down to the main road's north edge.</summary>
        public static readonly StPetersTavernStreetKit.Walk Walk = new StPetersTavernStreetKit.Walk
        {
            Name = "big_pot", Tile = "StonePath", WidthMetres = 1.4f,
            Line = new[] { new Vector2(70.156f, 1.85f), new Vector2(70.156f, -1.1f) },
            RoadEdge = new[] { new Vector2(69.2f, -0.9f), new Vector2(71.1f, -0.9f) },
            Why = "From under The Big Pot's step straight down to the main road's near edge.",
        };
        public const string WalkPath = ArtFolder + "/BigPot_walk.png";

        const float Px = StPetersTavern.PixelsPerUnit;
        static float North => SpriteLightMath.GroundDepthScale;

        public static string SpritePath(string stem) => $"{ArtFolder}/{stem}.png";

        /// <summary>A manifest point on the screen, from the building's own point.</summary>
        public static Vector2 At(float east, float north, float up = 0f) =>
            new Vector2(east, north * North + up * IsoGround.HeightScale);

        // ---- the art's own numbers --------------------------------------------------------------------------

        public static Json ReadManifest() => Json.Parse(File.ReadAllText(KitFolder + "/manifest.json"), "the shop's manifest");

        public static Json PieceOf(Json manifest) =>
            manifest.Get("pieces").Items.First(p => p.Get("key").Text == Piece);

        public static Vector3 Point(Json manifest, string name)
        {
            List<Json> m = PieceOf(manifest).Get("points").Get(name).Get("metres").Items;
            return new Vector3(m[0].Float(name), m[1].Float(name), m[2].Float(name));
        }

        static Vector2 Pair(Json j, string what) => new Vector2(j.Items[0].Float(what), j.Items[1].Float(what));

        // ---- the pictures ----------------------------------------------------------------------------------

        static readonly string[] FrontStems =
        {
            Piece + "_open_h0", Piece + "_shut_h0", "bigPotRoom_h0", "bigPotStreet_open_h0", "bigPotStreet_shut_h0", "bigPotRoof_h0",
        };
        /// <summary>The room picture's rows from here down are the footing and the plank step, which are out of doors: a
        /// part of their own, so the room's light and its walls end where the floor does.</summary>
        public const int StepFromPx = 245;
        public const string StepName = "Step";
        const string RoomStem = "bigPotRoom_h0";
        const string NightStem = Piece + "_open_h0_night";

        static void Bring(string stem) => Bring($"{KitFolder}/pictures/{stem}.png", stem);

        static void Bring(string from, string stem)
        {
            string to = SpritePath(stem);
            byte[] png = File.ReadAllBytes(from);
            if (png.Length < 8 || png[0] != 0x89) throw new InvalidOperationException(from + " is not a picture (an LFS pointer?).");
            if (File.Exists(to) && File.ReadAllBytes(to).SequenceEqual(png)) return;
            File.WriteAllBytes(to, png);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceUpdate);
        }

        static Sprite Load(string path, string name = null)
        {
            Sprite s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(x => name == null || x.name == name);
            return s != null ? s : throw new InvalidOperationException($"no sprite {name} in {path}");
        }

        static void Ensure(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        static void SliceOne(string stem, int w, int h, Vector2 pivotPx)
        {
            if (!ApplianceSheetSlicer.Slice(SpritePath(stem), 1, 1, w, h, pivotPx, StPetersTavern.PixelsPerUnit, (r, c) => stem))
                throw new InvalidOperationException("slicing " + stem + " failed; see above.");
        }

        static void BringFront(Json manifest)
        {
            Json size = PieceOf(manifest).Get("size"), pivot = PieceOf(manifest).Get("pivot");
            int w = size.Items[0].Int("size"), h = size.Items[1].Int("size");
            Vector2 at = Pair(pivot, "pivot");
            foreach (string stem in FrontStems) { Bring(stem); if (stem != RoomStem) SliceOne(stem, w, h, at); }
            if (!ApplianceSheetSlicer.SliceRects(SpritePath(RoomStem), StPetersTavern.PixelsPerUnit, new[]
                {
                    (RoomStem, new RectInt(0, 0, w, StepFromPx), at),
                    (StepName, new RectInt(0, StepFromPx, w, h - StepFromPx), at),
                }))
                throw new InvalidOperationException("slicing the room picture failed; see above.");
            Bring(NightStem);
            if (!ApplianceSheetSlicer.SliceRects(SpritePath(NightStem), StPetersTavern.PixelsPerUnit, new[]
                {
                    (WindowGlowName, new RectInt(0, 0, LampGlowFromPx, h), at),
                    (LampGlowName, new RectInt(LampGlowFromPx, 0, w - LampGlowFromPx, h), at),
                }))
                throw new InvalidOperationException("slicing the night picture failed; see above.");
            Json sign = manifest.Get("pieces").Items.First(p => p.Get("pictures").Fields.Any(f => f.Key == SignStem + ".png"));
            Bring(SignStem);
            SliceOne(SignStem, sign.Get("size").Items[0].Int("size"), sign.Get("size").Items[1].Int("size"), Pair(sign.Get("pivot"), "pivot"));
            StPetersTavernStreetKit.CutWalk(Walk, new List<string>(), WalkPath);
        }

        // ---- the data --------------------------------------------------------------------------------------

        /// <summary>The compass heading of one of the manifest's eighths (0 south, 2 east, 4 north, 6 west).</summary>
        public static float Compass(int eighth) => Mathf.Repeat(180f - 45f * eighth, 360f);

        static CafeDef WriteDef(Json manifest)
        {
            var def = AssetDatabase.LoadAssetAtPath<CafeDef>(DefPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<CafeDef>();
                Ensure(Path.GetDirectoryName(DefPath).Replace('\\', '/'));
                AssetDatabase.CreateAsset(def, DefPath);
            }
            Json room = manifest.Get("room"), grid = room.Get("grid");
            def.GridCorner = new Vector2(grid.Get("e0").Float("e0"), grid.Get("n0").Float("n0"));
            def.SquareMetres = grid.Get("size").Float("size");
            def.Columns = grid.Get("cols").Int("cols");
            def.Squares = room.Get("squares").Items.SelectMany(r => r.Items)
                .Select(s => (CafeSquare)Enum.Parse(typeof(CafeSquare), s.Text, true)).ToArray();
            def.Squares[KeepersWay.y * def.Columns + KeepersWay.x] = CafeSquare.Free;
            def.Tables = room.Get("tables").Items.Select(Table).ToArray();
            def.TableInTheWay = Table(room.Get("tableInTheWay"));
            WriteServing(def);
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
            return def;
        }

        static CafeTable Table(Json t) => new CafeTable
        {
            Id = t.Get("id").Text,
            Position = Pair(t.Get("metres"), "a table's place"),
            Seats = t.Get("seats").Items.Select(s => new CafeSeat
                { FromTable = Pair(s, "a seat"), HeadingDegrees = Compass(s.Items[2].Int("a seat's heading")) }).ToArray(),
        };

        // ---- the prefab -------------------------------------------------------------------------------------

        static GameObject Child(Transform parent, string name, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(at.x, at.y, 0f);
            return go;
        }

        static SpriteRenderer Picture(GameObject go, Sprite sprite)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            return sr;
        }

        static GameObject Glow(Transform parent, string name, Vector2 at, Sprite sprite)
        {
            GameObject go = Child(parent, name, at);
            SpriteRenderer sr = Picture(go, sprite);
            sr.sortingOrder = SceneLight.MaxSortingOrder;
            go.AddComponent<NightGlass>().Bind(sr);
            sr.enabled = false;
            return go;
        }

        /// <summary>Slice 2's half: the furniture, the room's lamps and their light.</summary>
        static partial void Furnish(GameObject building, CafeHouse house, CafeDef def, Json manifest);

        static partial void BringRoom(Json manifest);

        [MenuItem("Hidden Harbours/World/St Peters Big Pot/Build the Prefab and its Site")]
        public static void Build() => Build(true);

        public static void Build(bool furnished)
        {
            Ensure(ArtFolder);
            Json manifest = ReadManifest();
            BringFront(manifest);
            if (furnished) BringRoom(manifest);
            CafeDef def = WriteDef(manifest);
            Vector2 foot = Pair(PieceOf(manifest).Get("footMetres"), "the footprint");
            Vector3 door = Point(manifest, "door"), lampAt = Point(manifest, "lamp"), flue = Point(manifest, "smoke");
            Sprite F(int i) => Load(SpritePath(FrontStems[i]), FrontStems[i]);

            var go = new GameObject("BigPot");
            try
            {
                SpriteRenderer shell = Picture(go, F(0));
                go.AddComponent<YSortSprite>();
                // The picture stands on the middle of its floor, so a road lamp straight in front would throw the front wall
                // back over the road as a dark box. It casts in the sun only.
                var cast = go.AddComponent<SpriteShadow>();
                cast.CastsLampShadow = false;
                cast.CastsGroundContact = false;

                SpriteRenderer room = Picture(Child(go.transform, BuildingInteriorStander.RoomChildName, Vector2.zero), F(2));
                room.sortingOrder = InteriorCatalog.RoomSortingOrder;
                RoomAmbient.Attach(room).WallsStopLamps = true;   // the road's lamp stands two metres before the window
                Transform props = Child(go.transform, BuildingInteriorStander.PropsChildName, Vector2.zero).transform;

                Picture(Child(props, StepName, Vector2.zero), Load(SpritePath(RoomStem), StepName)).sortingOrder = InteriorCatalog.RoomSortingOrder;

                SpriteRenderer Lifted(string name, Sprite sprite, int lead)
                {
                    SpriteRenderer sr = Picture(Child(go.transform, name, Vector2.zero), sprite);
                    sr.gameObject.AddComponent<YSortSprite>().SortPivotYOffset = -(foot.y * 0.5f + lead * RevealLeadMetres) * North;
                    sr.enabled = false;
                    return sr;
                }
                SpriteRenderer street = Lifted(StreetName, F(3), 1), roof = Lifted(RoofName, F(5), 2);

                var footprint = new InteriorFootprint(Vector2.zero, foot.x, foot.y, 0, 1, North, -1f, door.x);
                BuildingInteriorStander.BuildWalls(go.transform, footprint);
                var house = go.AddComponent<CafeHouse>();   // brings its BuildingInterior
                house.FloorLift = manifest.Get("room").Get("floorHeight").Float("floorHeight") * IsoGround.HeightScale;

                GameObject smoke = Child(go.transform, SmokeName, At(flue.x, flue.y, flue.z) - StPetersTavernLight.FlueOffset());
                smoke.AddComponent<ChimneySmoke>();
                GameObject window = Glow(go.transform, WindowGlowName, Vector2.zero, Load(SpritePath(NightStem), WindowGlowName));
                GameObject lamp = Glow(go.transform, LampGlowName, Vector2.zero, Load(SpritePath(NightStem), LampGlowName));
                DoorLamp(go.transform, def, lampAt);

                house.ConfigureFront(def, shell, F(0), F(1), street, F(3), F(4), roof, smoke, window, lamp);
                go.GetComponent<BuildingInterior>().Configure(shell, room, props, foot.x, foot.y, 0, 1, North,
                    BuildingInteriorStander.WallThicknessMetres, BuildingInteriorStander.DoorwayWidthMetres, false, door.x);

                GameObject sign = Child(go.transform, SignName, At(SignMetres.x, SignMetres.y));
                Picture(sign, Load(SpritePath(SignStem)));
                sign.AddComponent<YSortSprite>();
                Block(sign, new Vector2(SignPostThickMetres, SignPostThickMetres * North));

                GameObject walk = Child(go.transform, WalkName, StPetersTavernStreetKit.WalkOrigin(Walk) - Site);
                Picture(walk, Load(WalkPath)).sortingOrder = SortingBands.DecorFloor;

                if (furnished) Furnish(go, house, def, manifest);

                Ensure(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
                PrefabUtility.SaveAsPrefabAsset(go, PrefabPath, out bool saved);
                if (!saved) throw new InvalidOperationException("could not save " + PrefabPath);
            }
            finally { Object.DestroyImmediate(go); }
            WriteSite();
        }

        /// <summary>What a body walks into: <paramref name="size"/> round the object's own point. A box added beside a
        /// picture centres itself on the picture, up the screen from where the thing stands.</summary>
        static BoxCollider2D Block(GameObject go, Vector2 size)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.offset = Vector2.zero;
            box.size = size;
            return box;
        }

        /// <summary>The bracket lamp by the door: the village's doorstep lantern, burning every night. Its name
        /// is what hangs it on a wall (<see cref="LampMounts"/>): it lights the ground before the front, never the room behind.</summary>
        static void DoorLamp(Transform building, CafeDef def, Vector3 lampAt)
        {
            GameObject go = Child(building, DoorLampName, At(lampAt.x, lampAt.y));
            const LightPresets.Kind kind = LightPresets.Kind.HungLantern;
            var light = go.AddComponent<SceneLight>();
            LightPresets.ApplyFitting(light, kind, 0f);
            light.Intensity *= def.DoorLampIntensityScale;
            light.ReachMetres = def.DoorLampReachMetres;
            light.CastsShadows = true;
            light.LampHeightMeters = lampAt.z;
            light.BloomLiftMetres = lampAt.z * IsoGround.HeightScale;
            var preset = go.AddComponent<PreconfiguredLight>();
            preset.Preset = kind;
            preset.FittingColour = LampPalette.Current.VillageGlass;
            light.Color = preset.FittingColour;
            preset.IntensityScale = def.DoorLampIntensityScale;
            preset.ReachOverrideMetres = def.DoorLampReachMetres;
        }

        static void WriteSite()
        {
            Ensure(StPetersLayerRefresh.BigPotFolder);
            var site = AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(SitePath);
            if (site == null)
            {
                site = ScriptableObject.CreateInstance<IslandYardSiteDef>();
                AssetDatabase.CreateAsset(site, SitePath);
            }
            site.Id = SiteId;
            site.RegionId = "region.st_peters";
            site.SceneName = ObjectName;
            site.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            site.Position = Site;
            site.Why = "Aunt Ginny's cafe in the maples by the main road, its front to the south and its walk down to the road.";
            EditorUtility.SetDirty(site);
            AssetDatabase.SaveAssets();
        }

        // ---- the ground kept clear ---------------------------------------------------------------------------

        /// <summary>The ground kept free of plants: the building, the strip its back wall and roof are drawn over (a bush
        /// there would hang into the open room, or over the roof), the sign post and the stone walk.</summary>
        public static List<StPetersTavernStreetClearance.Zone> Zones()
        {
            Json manifest = ReadManifest();
            Vector2 foot = Pair(PieceOf(manifest).Get("footMetres"), "the footprint");
            var plan = new InteriorFootprint(Site, foot.x, foot.y, 0, 1, North, -1f, 0f);
            float side = foot.x * 0.5f, back = foot.y * 0.5f * North, top = Mathf.Max(Load(SpritePath(RoomStem), RoomStem).bounds.max.y,
                                  Load(SpritePath(Piece + "_open_h0"), Piece + "_open_h0").bounds.max.y);
            return new List<StPetersTavernStreetClearance.Zone>
            {
                new StPetersTavernStreetClearance.Zone { Name = ObjectName, Corners = plan.Corners(),
                    Margin = Mathf.Max(StPetersTavernStreetClearance.BuildingMarginMetres, StPetersBuildingClearance.ClearanceMetres) },
                new StPetersTavernStreetClearance.Zone { Name = "back wall", Margin = BuildingInteriorStander.WallThicknessMetres,
                    Corners = new[] { Site + new Vector2(-side, back), Site + new Vector2(side, back), Site + new Vector2(side, top), Site + new Vector2(-side, top) } },
                new StPetersTavernStreetClearance.Zone { Name = "sign", Corners = new[] { Site + At(SignMetres.x, SignMetres.y) }, Margin = StPetersTavernStreetClearance.PropMarginMetres },
                new StPetersTavernStreetClearance.Zone { Name = "walk", Margin = StPetersTavernStreetClearance.PropMarginMetres,
                    Corners = StPetersTavernStreetClearance.WalkStrip(Walk.Line[0], Walk.Line[1], Walk.WidthMetres + StPetersTavernStreetKit.WalkFeatherMetres) },
            };
        }

        /// <summary>Close the plant field's ground under the shop and take off any hand-set plant standing there.</summary>
        public static string Clear()
        {
            var definition = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath);
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            List<StPetersTavernStreetClearance.Zone> zones = Zones();
            StPetersTavernStreetClearance.Plan plan = StPetersTavernStreetClearance.Work(definition, ground, zones);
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
            return $"big pot: {plan.CellsInZones} ground cells kept clear, {plan.CellsToClose.Count} closed now, hand-set plants removed: " +
                   (plan.AuthoredToRemove.Count == 0 ? "none" : string.Join(", ", plan.AuthoredToRemove));
        }

        // ---- everything, in one closed-editor run --------------------------------------------------------------

        /// <summary>Batch: build, write the days of the people who work or eat there, lay it into the scene with their places, clear its ground. <c>-tsResult file</c> takes the report;
        /// <c>-bigPotBare</c> leaves the furniture out.</summary>
        public static void ApplyBatch()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            var report = new StringBuilder();
            bool ok = true;
            try
            {
                Build(Array.IndexOf(args, "-bigPotBare") < 0);
                RoutineDefsBuilder.Rewrite("AuntGinny", "AngusGillis", "TheresaGillis", "PaulLandry", "DougieMacNeil", "ReneChiasson");
                HallSquarePaint.Refresh();
                WalkedPathBake.Bake();
                report.AppendLine(StPetersLayerRefresh.RunBigPotFront());
                report.AppendLine(StPetersLayerRefresh.RunBigPot(true));
                report.AppendLine(Clear());
                DirtTrackPaint.Refresh();   // the ground maps, the plants' clearing and the worn loop, over whatever else was laid
                report.AppendLine(Clear());
                LocalMapBaker.Draw("region.st_peters");
            }
            catch (Exception e) { ok = false; report.AppendLine("FAILED " + e); Debug.LogError(e); }
            int at = Array.IndexOf(args, "-tsResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "DONE\n" : "FAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
#endif
