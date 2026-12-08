#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The light keepers' house and the tower's ground room, as prefabs you can walk into</b> (seamless
    /// interiors, ADR 0036: the rooms are walked into in the same scene, the wall the camera faces drops away).
    ///
    /// <para>No new interior system: each prefab is the building's shell sprite with
    /// <see cref="BuildingInteriorStander"/> run under it, exactly as a village house is stood, with the rooms
    /// named as data on <see cref="LightStationDef"/> (<see cref="LightStationDef.ResidenceRoomKey"/>,
    /// <see cref="LightStationDef.ResidenceUpperRoomKey"/>, <see cref="LightStationDef.TowerRoomKey"/>), the
    /// keepers' upstairs and partitions in <see cref="StPetersInteriors.LightKeepersHousePlanKey"/>, and the
    /// kitchen and bathroom as <see cref="RoomFixturePlan"/> rows stood inside the prefab.</para>
    ///
    /// <para><b>The keepers' door.</b> The house is entered by its side door, on the wall facing the tower, and
    /// it is knocked at: the keepers' house opens through the keeper relationship (owner ruling). The doorway is
    /// cut where the room's door is drawn and then closed by <see cref="DoorShutName"/>, the same plug quad that
    /// closes an upstairs doorway, while <see cref="LightStationDef.ResidenceDoorShut"/> says so. Nothing opens it
    /// yet: that is the relationship's own piece of work, and its seam is that one collider.</para>
    ///
    /// <para><b>Built here, placed elsewhere.</b> The prefabs are written to <see cref="PrefabPath"/> and
    /// <see cref="TowerPrefabPath"/>; standing them in StPeters.unity is the light station layer-refresh step's
    /// job (<see cref="StPetersLayerRefresh.WriteLightStationRoomsPatchBatch"/> is its dry run).</para>
    ///
    /// <para><b>Which facing.</b> The shell is drawn at the station's one facing; the room is drawn at the
    /// facing whose doorway lands on the house's east wall, toward the tower. That facing is FOUND, by
    /// measuring each candidate's door wall, never typed.</para>
    /// </summary>
    public static class LightStationInteriors
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/LightStation";
        public const string PrefabPath = PrefabFolder + "/LightKeepersHouse.prefab";
        public const string ShellSpritePath = StPetersLayerRefresh.LightStationSprites + "/LightStation_keepersHouse.png";
        public const string OilHouseColliderName = "OilHouse";
        public const string DoorShutName = "DoorShut";
        const string LogPrefix = "[LightStationInteriors]";

        /// <summary>The house's part in the light station's contract.</summary>
        public const string ResidencePartName = "keepersHouse";

        /// <summary>The tower's part in the light station's contract.</summary>
        public const string TowerPartName = "tower";

        /// <summary>The exterior facing to stand the room under so its doorway is on the house's east wall,
        /// and that threshold in the house's own frame (world units from the house's ground centre). -1 when
        /// the room is not imported.</summary>
        public static int FacingWithTheDoorEast(string roomKey, out Vector2 threshold) =>
            FacingWithTheDoorToward(roomKey, Vector2.right, out threshold);

        /// <summary>The exterior facing that puts the room's doorway on the wall facing <paramref name="way"/>
        /// (a ground direction: east is (1, 0), south (0, -1)), and that threshold in the building's frame. -1
        /// when the room is not imported. Found by measuring every facing's door wall, never typed.</summary>
        public static int FacingWithTheDoorToward(string roomKey, Vector2 way, out Vector2 threshold)
        {
            threshold = Vector2.zero;
            InteriorCatalog.Placement room = InteriorCatalog.FindRoom(roomKey);
            if (!room.IsValid) return -1;
            way = way.normalized;
            int best = -1;
            float bestScore = float.NegativeInfinity;
            for (int ext = 0; ext < room.Entry.facings; ext++)
            {
                InteriorFootprint fp = FootprintFor(room, ext, Vector2.zero);
                // Score the door WALL, not the door: the wall's middle points along its outward normal, so a
                // wall square on to `way` scores 1. A door set off-centre on its wall would otherwise pick the
                // diagonal facing.
                var wallMiddle = new InteriorFootprint(Vector2.zero, fp.WidthMetres, fp.LengthMetres, fp.Facing,
                    fp.Facings, SpriteLightMath.GroundDepthScale, fp.DoorSign, 0f).DoorWorld;
                Vector2 ground = new Vector2(wallMiddle.x, wallMiddle.y / SpriteLightMath.GroundDepthScale);
                float score = ground.sqrMagnitude > 1e-8f ? Vector2.Dot(ground.normalized, way) : float.NegativeInfinity;
                if (score > bestScore + 1e-4f) { bestScore = score; best = ext; threshold = fp.DoorWorld; }
            }
            return best;
        }

        /// <summary>The footprint the stander measures a room by, stood at exterior facing
        /// <paramref name="exteriorFacing"/> with its floor centre at <paramref name="centre"/>.</summary>
        public static InteriorFootprint FootprintFor(InteriorCatalog.Placement room, int exteriorFacing, Vector2 centre)
        {
            int roomFacing = InteriorCatalog.InteriorFacingFor(exteriorFacing);
            InteriorFrame.Frame frame = BuildingInteriorStander.RoomFrame(room, roomFacing);
            return new InteriorFootprint(centre, frame.WidthMetres, frame.LengthMetres, frame.Facing,
                                         room.Entry.facings, SpriteLightMath.GroundDepthScale,
                                         frame.DoorSign, frame.DoorAcrossMetres);
        }

        static LightStationDef LoadDef(out string problem)
        {
            problem = null;
            var def = AssetDatabase.LoadAssetAtPath<LightStationDef>(StPetersInteriors.LightStationDefPath);
            if (def == null) problem = "no light station Def at " + StPetersInteriors.LightStationDefPath;
            return def;
        }

        /// <summary>
        /// Build the keepers' house's hierarchy in memory (the caller saves and destroys it). Null, with the
        /// reason, when the Def, the shell sprite or the room is missing.
        /// </summary>
        public static GameObject BuildResidence(out string problem)
        {
            LightStationDef def = LoadDef(out problem);
            if (def == null) return null;
            if (string.IsNullOrEmpty(def.ResidenceRoomKey)) { problem = def.Id + " names no residence room"; return null; }
            var shellSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShellSpritePath);
            if (shellSprite == null) { problem = "no keepers' house sprite at " + ShellSpritePath; return null; }
            int facing = FacingWithTheDoorEast(def.ResidenceRoomKey, out _);
            if (facing < 0) { problem = "the interior kit has no room '" + def.ResidenceRoomKey + "': import the light station interiors"; return null; }

            var root = new GameObject("LightKeepersHouse");
            var shell = root.AddComponent<SpriteRenderer>();
            shell.sprite = shellSprite;
            root.AddComponent<YSortSprite>();

            // The oil house stands in this part's contract as a second footprint; it stays solid.
            Vector2[] oil = OilHouseQuad();
            if (oil != null)
            {
                var oilGo = new GameObject(OilHouseColliderName);
                oilGo.transform.SetParent(root.transform, false);
                oilGo.AddComponent<PolygonCollider2D>().SetPath(0, oil);
            }

            StandResult result = BuildingInteriorStander.Stand(root, def.ResidenceRoomKey, InteriorFamily.VillageBuilding,
                facing, occupant: null, upperPlanKey: StPetersInteriors.LightKeepersHousePlanKey, shell: shell,
                logPrefix: LogPrefix);
            if (!result.Enterable)
            {
                Object.DestroyImmediate(root);
                problem = result.Reason;
                return null;
            }

            // Its kitchen and bathroom (every residence has both): the plan's rows for this prefab, stood once
            // here with the same footprint maths the scene step uses.
            InteriorFixturePlacement.StandInterior(root, RoomFixturePlan.Rows.Where(r => r.InPrefab == PrefabPath)
                                                                   .Select(InteriorFixturePlacement.SiteOf));

            if (def.ResidenceDoorShut)
            {
                InteriorFootprint fp = FootprintFor(InteriorCatalog.FindRoom(def.ResidenceRoomKey), facing, Vector2.zero);
                var shut = new GameObject(DoorShutName);
                shut.transform.SetParent(root.transform, false);
                shut.AddComponent<PolygonCollider2D>().SetPath(0,
                    fp.DoorwayPlugQuad(BuildingInteriorStander.WallThicknessMetres, BuildingInteriorStander.DoorwayWidthMetres));
            }
            return root;
        }

        /// <summary>The oil house's footprint in the house part's frame, from the light station contract: every
        /// footprint of the part but the first (which is the house itself).</summary>
        public static Vector2[] OilHouseQuad()
        {
            string json = File.Exists(StPetersLayerRefresh.LightStationContractPath)
                ? File.ReadAllText(StPetersLayerRefresh.LightStationContractPath) : null;
            if (json == null) return null;
            var contract = JsonUtility.FromJson<StPetersLayerRefresh.LightStationContract>(json);
            foreach (var part in contract.parts)
            {
                if (part.name != ResidencePartName || part.footprints == null || part.footprints.Length < 2) continue;
                Vector2 c = part.footprints[1].centreMetres.V, h = part.footprints[1].halfMetres.V;
                return new[]
                {
                    new Vector2(c.x - h.x, c.y - h.y), new Vector2(c.x + h.x, c.y - h.y),
                    new Vector2(c.x + h.x, c.y + h.y), new Vector2(c.x - h.x, c.y + h.y),
                };
            }
            return null;
        }

        // ---- the tower's ground room -------------------------------------------------------------------

        public const string TowerPrefabPath = PrefabFolder + "/LightTower.prefab";
        public const string TowerShellSpritePath = StPetersLayerRefresh.LightStationSprites + "/LightStation_tower.png";
        public const string RoundWallName = "RoundWall";
        public const string SpiralStairName = "SpiralStair";

        /// <summary>A round room's collision as the art draws it, in the room's model frame: the wall's inside
        /// radius and the spiral stair's treads, an annular sector from <see cref="StairFromDeg"/> turning
        /// <see cref="StairSweepDeg"/> (signed, degrees counter-clockwise from <c>+x</c>).</summary>
        public readonly struct RoundRoom
        {
            public readonly float InnerRadiusMetres, WallMetres;
            public readonly float StairFromDeg, StairSweepDeg, StairInnerRadiusMetres, StairOuterRadiusMetres;

            public RoundRoom(float innerRadius, float wall, float fromDeg, float sweepDeg, float stairIn, float stairOut)
            {
                InnerRadiusMetres = innerRadius; WallMetres = wall; StairFromDeg = fromDeg; StairSweepDeg = sweepDeg;
                StairInnerRadiusMetres = stairIn; StairOuterRadiusMetres = stairOut;
            }
        }

        // The tower room as tools/light-station-rooms/build.mjs draws it (docs/art/light-station-interiors/IMPORT.md
        // section 4; its P.towerR and P.towerT): inner radius 2.00 m, wall 0.34 m; cantilevered treads off the wall
        // from r 1.15 to 1.98 m, the foot at 228 degrees beside the door, climbing clockwise thirteen treads of a
        // 0.26 m going on the 1.6 m walk line (121 degrees) to the head under the closed hatch at about 107 degrees.
        // The room's manifest row states only the square footprint, so these are the art's own numbers, kept here
        // beside the one reader of them.
        public const float TowerInnerRadiusMetres = 2.00f, TowerWallMetres = 0.34f;
        public const float TowerStairFromDeg = 228f, TowerStairSweepDeg = -121f;
        public const float TowerStairInnerRadiusMetres = 1.15f, TowerStairOuterRadiusMetres = 1.98f;

        /// <summary>The tower room's round wall and spiral, as drawn.</summary>
        public static readonly RoundRoom TowerRound = new RoundRoom(TowerInnerRadiusMetres, TowerWallMetres,
            TowerStairFromDeg, TowerStairSweepDeg, TowerStairInnerRadiusMetres, TowerStairOuterRadiusMetres);

        // The arc is drawn in steps no coarser than this (degrees), and the wedges stop this short of each
        // axis so neighbouring wedges never share an edge.
        const float ArcStepDeg = 7.5f, WedgeMarginDeg = 5f;

        /// <summary>
        /// Build the tower's ground room in memory (the caller saves and destroys it): the tower's shell sprite
        /// with <see cref="BuildingInteriorStander"/> under it, standing the round room named on the Def at the
        /// facing that puts its door on the south, the side the tower's door is drawn on.
        ///
        /// <para><b>A round room in a square frame.</b> The stander's walls are the footprint's rectangle; inside
        /// it the art's wall is round. The four corners between the two are walled here
        /// (<see cref="RoundWallName"/>) from the art's inside radius, leaving the doorway clear, and the spiral's
        /// treads are solid (<see cref="SpiralStairName"/>): its head is a closed hatch and there is no lamp room,
        /// so the stair is not a way up. Null, with the reason, when anything is missing.</para>
        /// </summary>
        public static GameObject BuildTower(out string problem)
        {
            LightStationDef def = LoadDef(out problem);
            if (def == null) return null;
            if (string.IsNullOrEmpty(def.TowerRoomKey)) { problem = def.Id + " names no tower room"; return null; }
            var shellSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TowerShellSpritePath);
            if (shellSprite == null) { problem = "no tower sprite at " + TowerShellSpritePath; return null; }
            InteriorCatalog.Placement room = InteriorCatalog.FindRoom(def.TowerRoomKey);
            if (!room.IsValid) { problem = "the interior kit has no room '" + def.TowerRoomKey + "': import the light station interiors"; return null; }
            int facing = FacingWithTheDoorToward(def.TowerRoomKey, Vector2.down, out _);

            var root = new GameObject("LightTower");
            var shell = root.AddComponent<SpriteRenderer>();
            shell.sprite = shellSprite;
            root.AddComponent<YSortSprite>();

            StandResult result = BuildingInteriorStander.Stand(root, def.TowerRoomKey, InteriorFamily.VillageBuilding,
                facing, occupant: null, upperPlanKey: null, shell: shell, logPrefix: LogPrefix);
            if (!result.Enterable)
            {
                Object.DestroyImmediate(root);
                problem = result.Reason;
                return null;
            }

            InteriorFootprint fp = FootprintFor(room, facing, Vector2.zero);
            AddRoundWall(root.transform, fp, TowerRound);
            AddSpiral(root.transform, fp, TowerRound);
            return root;
        }

        /// <summary>The four corners between the rectangle's inside face and the round wall, as world quads of
        /// arc points: each corner's arc stops <see cref="WedgeMarginDeg"/> short of the axes and short of the
        /// doorway, so the way in stays as wide as the stander's gap.</summary>
        public static List<Vector2[]> RoundWallPaths(InteriorFootprint fp, RoundRoom round)
        {
            float half = Mathf.Min(fp.WidthMetres, fp.LengthMetres) * 0.5f - BuildingInteriorStander.WallThicknessMetres;
            float r = Mathf.Min(round.InnerRadiusMetres, half);
            var door = new Vector2(fp.DoorAcrossMetres, fp.DoorSign * fp.LengthMetres * 0.5f);
            float doorDeg = Mathf.Atan2(door.y, door.x) * Mathf.Rad2Deg;
            float doorHalfDeg = Mathf.Asin(Mathf.Clamp01(BuildingInteriorStander.DoorwayWidthMetres * 0.5f / r)) * Mathf.Rad2Deg;

            var paths = new List<Vector2[]>();
            for (int q = 0; q < 4; q++)
            {
                float a0 = q * 90f + WedgeMarginDeg, a1 = q * 90f + 90f - WedgeMarginDeg;
                foreach ((float from, float to) in Without(a0, a1, doorDeg - doorHalfDeg, doorDeg + doorHalfDeg))
                    paths.Add(Wedge(fp, from, to, r, half));
            }
            return paths;
        }

        /// <summary>The spiral's treads as one world-space annular sector.</summary>
        public static Vector2[] SpiralPath(InteriorFootprint fp, RoundRoom round)
        {
            float a0 = round.StairFromDeg, sweep = round.StairSweepDeg;
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(sweep) / ArcStepDeg));
            var pts = new List<Vector2>();
            for (int i = 0; i <= n; i++) pts.Add(fp.ModelToWorld(Polar(round.StairOuterRadiusMetres, a0 + sweep * i / n)));
            for (int i = n; i >= 0; i--) pts.Add(fp.ModelToWorld(Polar(round.StairInnerRadiusMetres, a0 + sweep * i / n)));
            return pts.ToArray();
        }

        static void AddRoundWall(Transform root, InteriorFootprint fp, RoundRoom round)
        {
            var go = new GameObject(RoundWallName);
            go.transform.SetParent(root, false);
            foreach (Vector2[] path in RoundWallPaths(fp, round))
                go.AddComponent<PolygonCollider2D>().SetPath(0, path);
        }

        static void AddSpiral(Transform root, InteriorFootprint fp, RoundRoom round)
        {
            if (Mathf.Abs(round.StairSweepDeg) < 1f) return;
            var go = new GameObject(SpiralStairName);
            go.transform.SetParent(root, false);
            go.AddComponent<PolygonCollider2D>().SetPath(0, SpiralPath(fp, round));
        }

        /// <summary>[a0, a1] with the doorway's [d0, d1] taken out (degrees, either winding of the circle).</summary>
        static IEnumerable<(float, float)> Without(float a0, float a1, float d0, float d1)
        {
            for (int k = -1; k <= 1; k++)
            {
                float lo = d0 + 360f * k, hi = d1 + 360f * k;
                if (hi <= a0 || lo >= a1) continue;
                if (lo > a0) yield return (a0, lo);
                if (hi < a1) yield return (hi, a1);
                yield break;
            }
            yield return (a0, a1);
        }

        /// <summary>One corner piece: the arc at <paramref name="r"/> from <paramref name="from"/> to
        /// <paramref name="to"/>, closed along the rectangle's inside face (half-size <paramref name="half"/>).</summary>
        static Vector2[] Wedge(InteriorFootprint fp, float from, float to, float r, float half)
        {
            var model = new List<Vector2>();
            int n = Mathf.Max(1, Mathf.CeilToInt((to - from) / ArcStepDeg));
            for (int i = 0; i <= n; i++) model.Add(Polar(r, from + (to - from) * i / n));
            model.Add(OnSquare(to, half));
            for (int c = 3; c >= 0; c--)
            {
                float corner = 45f + 90f * c;
                for (int k = -1; k <= 1; k++)
                {
                    float a = corner + 360f * k;
                    if (a > from && a < to) model.Add(new Vector2(Mathf.Sign(Mathf.Cos(a * Mathf.Deg2Rad)) * half,
                                                                  Mathf.Sign(Mathf.Sin(a * Mathf.Deg2Rad)) * half));
                }
            }
            model.Add(OnSquare(from, half));
            var world = new Vector2[model.Count];
            for (int i = 0; i < model.Count; i++) world[i] = fp.ModelToWorld(model[i]);
            return world;
        }

        static Vector2 Polar(float r, float deg) =>
            new Vector2(r * Mathf.Cos(deg * Mathf.Deg2Rad), r * Mathf.Sin(deg * Mathf.Deg2Rad));

        static Vector2 OnSquare(float deg, float half)
        {
            Vector2 d = Polar(1f, deg);
            return d * (half / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)));
        }

        // ---- saving ------------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/Light Station/Build the Keepers' House and Tower Prefabs")]
        public static void BuildPrefabsMenu() => SaveBoth(exit: false);

        /// <summary>For <c>-executeMethod</c>: build both prefabs, failing the run on a refusal.</summary>
        public static void BuildPrefabsBatch() => SaveBoth(exit: true);

        static void SaveBoth(bool exit)
        {
            bool ok = Save(BuildResidence(out string houseProblem), PrefabPath, houseProblem)
                    & Save(BuildTower(out string towerProblem), TowerPrefabPath, towerProblem);
            AssetDatabase.SaveAssets();
            if (exit) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Save(GameObject go, string path, string problem)
        {
            if (go == null)
            {
                Debug.LogError($"{LogPrefix} {path} not built: {problem}");
                return false;
            }
            try
            {
                Directory.CreateDirectory(PrefabFolder);
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Debug.Log($"{LogPrefix} wrote {path}");
                return true;
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
#endif
