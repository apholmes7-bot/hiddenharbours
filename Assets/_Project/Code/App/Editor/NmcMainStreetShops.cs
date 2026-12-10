#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.NmcBuildingShells;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>NINE MILE CREEK'S MAIN STREET: THE CHANDLERY AND THE POST OFFICE, WALK-IN.</b> Two seamless rooms (ADR 0036)
    /// on the lots <c>keyscene.nmc_main_street</c> gives them, each one <see cref="Shell"/> placed by the town's one
    /// buildings patch (<see cref="NmcBuildingShells"/>: a named, re-plannable text patch on the committed scene with a
    /// dry run), then dressed here in the baked pictures of <c>docs/art/rigs/nmc-main-street-shops-kit</c>.
    ///
    /// <para><b>The chandlery</b> (<c>structure.nmc_chandlery</c>): the shared set piece's building as its own picture
    /// (<c>NmcMainStreet_chandlery.png</c>) on the shell, its shop floor (<c>NmcMainStreet_chandlery_room.png</c>) as the
    /// room. <b>The post office</b> (<c>structure.nmc_main_street_post_office</c>): the main street block the town bake
    /// drew for it (<c>Town/msBlock_1471e2.png</c>) on the shell, its lobby, counter and sorting room
    /// (<c>NmcMainStreet_post_office_room.png</c>) as the room.</para>
    ///
    /// <para><b>Where each stands.</b> The record stands a footprint at its ground point in plain metres; a shell is
    /// drawn the room convention's way, one metre north <see cref="IsoGround.GroundDepthScale"/> up the screen. Each shell
    /// keeps the record's FRONT WALL LINE (the street face, where the door meets the walk) and its x, and runs back
    /// from it by its depth drawn that way: the chandlery's front 0.3 m behind the frontage walk, like the boat gear
    /// wholesaler's beside it.</para>
    ///
    /// <para><b>The room's layout</b> is the rig's own boxes (<c>nmcMainStreetRooms.js</c>) turned into the shell's
    /// model frame. The rig draws each room at dir 4, its +x on the picture's left and +y the street side, so a rig
    /// point (x, y) is the model point (-x, -y). The solid blocks are what stands on the floor to the shin or higher;
    /// the wall shelves above the counter and the doormat are not. The back store and the sorting room are behind
    /// closed doors in the pictures, so their walls are solid all the way across.</para>
    ///
    /// <para><b>No trade moves.</b> The chandlery's counter, its rod and its seller stay where they stand today; the shell
    /// names no seller. Nothing here touches a save.</para>
    /// </summary>
    public static class NmcMainStreetShops
    {
        public const string ArtFolder = "Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops";
        public const string TownArtFolder = "Assets/_Project/Art/Sprites/NineMileCreek/Town";
        public const string RecordPath = "Assets/_Project/Data/KeyScenes/KeyScene_nmc_main_street.asset";
        public const string ChandleryId = "structure.nmc_chandlery";
        public const string PostOfficeId = "structure.nmc_main_street_post_office";

        // ---- the record's lots -------------------------------------------------------------------------

        /// <summary>The chandlery's ground point in the record (the middle of its 9 x 7 m footprint) and its half depth.</summary>
        public static readonly Vector2 ChandleryRecordAt = new Vector2(-160f, 237.26f);
        public const float ChandleryHalfDepthMetres = 3.5f;

        /// <summary>The post office's ground point in the record: the middle of its front wall's foot (its block runs
        /// 9.6 m back from it).</summary>
        public static readonly Vector2 PostOfficeRecordAt = new Vector2(-196.37f, 270.2f);
        public const float PostOfficeDepthMetres = 9.6f;

        /// <summary>The record's front wall line, kept; the centre is the depth drawn back from it.</summary>
        static Vector2 BackFromFront(float x, float frontY, float depthMetres) =>
            new Vector2(x, frontY + depthMetres * 0.5f * IsoGround.GroundDepthScale);

        // ---- the greybox (switched off once dressed; legible until then) ---------------------------------

        static readonly Color CedarShake = new Color(0.55f, 0.47f, 0.40f);
        static readonly Color PostBrick = new Color(0.62f, 0.42f, 0.36f);
        static readonly Color ShopBoards = new Color(0.62f, 0.50f, 0.36f);
        static readonly Color LinoGrey = new Color(0.58f, 0.63f, 0.61f);
        static readonly Color StaffBoards = new Color(0.56f, 0.52f, 0.46f);
        static readonly Color Oak = new Color(0.50f, 0.37f, 0.24f);
        static readonly Color Plaster = new Color(0.72f, 0.72f, 0.66f);
        static readonly Color Kraft = new Color(0.62f, 0.52f, 0.36f);

        /// <summary>
        /// The chandlery's shop floor: the street door in the middle of the front, the counter with the till to the
        /// left of the way in (model x -2.5 to 0.5), the rod rack on the back wall to the right, low shelves out on the
        /// floor either side, bins of floats along the east wall and crates along the west, and the back store behind
        /// the wall with the closed door.
        /// </summary>
        public static readonly Shell Chandlery = new Shell
        {
            Name = "NmcChandlery", Step = "27-main-street-chandlery",
            Why = "the chandlery on Water Street (structure.nmc_chandlery, keyscene.nmc_main_street), walk-in",
            Centre = BackFromFront(ChandleryRecordAt.x, ChandleryRecordAt.y - ChandleryHalfDepthMetres, 2f * ChandleryHalfDepthMetres),
            WidthMetres = 9f, LengthMetres = 7f, EavesMetres = 4f,
            DoorOnPlusY = false, DoorAcrossMetres = 0f,
            ShellTint = CedarShake, FloorTint = ShopBoards,
            Zones = new[]
            {
                new Zone("ShopFloor", -4.5f, 4.5f, -3.5f, 1.35f, ShopBoards, true),
                new Zone("BackStore", -4.5f, 4.5f, 1.35f, 3.5f, StaffBoards),
            },
            Blocks = new[]
            {
                // the wall to the back store and everything behind it: its door is drawn shut
                new Block("BackStoreWall", -4.5f, 4.5f, 1.35f, 3.5f, 2.7f, Plaster, true),
                new Block("RodRack", 1.3f, 3.9f, 1.13f, 1.35f, 2.4f, Oak, true),
                new Block("Counter", -2.56f, 0.56f, -0.13f, 0.59f, 1.01f, Oak, true),
                new Block("FloorShelfEast", 1.4f, 3.7f, -1.35f, -0.9f, 1.25f, Oak, true),
                new Block("FloorShelfWest", -3.6f, -1.3f, -1.75f, -1.3f, 1.25f, Oak, true),
                new Block("FloatBins", 3.75f, 4.3f, -1.65f, 0.6f, 0.62f, Oak, true),
                new Block("Crates", -4.3f, -3.7f, -0.4f, 0.9f, 0.68f, Kraft, true),
            },
            BuildingKey = "chandlery",
        };

        /// <summary>
        /// The post office: the lobby by the door with the writing desk (west) and the bench (east), the counter line
        /// across the middle (the counter and its screen to the west of the way in, the box wall to the east, the wall
        /// with the closed staff door in the west corner), and the sorting room behind it.
        /// </summary>
        public static readonly Shell PostOffice = new Shell
        {
            Name = "NmcPostOffice", Step = "28-main-street-post-office",
            Why = "the post office on the main street (structure.nmc_main_street_post_office, keyscene.nmc_main_street), walk-in",
            Centre = BackFromFront(PostOfficeRecordAt.x, PostOfficeRecordAt.y, PostOfficeDepthMetres),
            WidthMetres = 8.75f, LengthMetres = 9.6f, EavesMetres = 6f,
            DoorOnPlusY = false, DoorAcrossMetres = 0f,
            ShellTint = PostBrick, FloorTint = LinoGrey,
            Zones = new[]
            {
                new Zone("Lobby", -4.375f, 4.375f, -4.8f, -0.6f, LinoGrey, true),
                new Zone("SortingRoom", -4.375f, 4.375f, -0.6f, 4.8f, StaffBoards),
            },
            Blocks = new[]
            {
                // the counter line: the staff wall with its closed door, the counter, the box wall
                new Block("StaffWall", -4.375f, -2.5f, -0.85f, -0.6f, 2.7f, Plaster, true),
                new Block("Counter", -2.55f, 0.9f, -1.3f, -0.55f, 1.11f, Oak, true),
                new Block("BoxWall", 0.9f, 4.35f, -0.97f, -0.6f, 2.3f, Oak, true),
                // the lobby
                new Block("WritingDesk", -4.15f, -2.9f, -2.95f, -2.3f, 1.16f, Oak, true),
                new Block("Bench", 2.5f, 4.15f, -3.7f, -3.2f, 0.48f, Oak, true),
                // the sorting room
                new Block("SortingDesk", -2.9f, -1.6f, 1.4f, 2.2f, 0.84f, Oak, true),
                new Block("MailSacks", 0.68f, 3.22f, 2.1f, 3.0f, 0.82f, Kraft, true),
                new Block("SortingCase", -0.3f, 3.9f, 3.9f, 4.65f, 2.3f, Oak, true),
                new Block("ParcelShelves", -4.1f, -1.0f, 4.15f, 4.65f, 2.2f, Oak, true),
            },
            BuildingKey = "post_office",
        };

        public static readonly Shell[] Shells = { Chandlery, PostOffice };

        // ---- the dressing --------------------------------------------------------------------------------

        /// <summary>One shell's pictures: the outside on the shell, the room as the floor.</summary>
        public sealed class Dressing
        {
            public Shell Shell;
            public string RecordId;
            public string Exterior, Room, RoomSidecar;
            /// <summary>Where the exterior picture's import pivot stands from the plan centre, plan metres, and where
            /// its front wall's foot is (both read from the art; see <see cref="ExteriorPlacement"/>).</summary>
            public Func<(Vector2 pivotFromCentreMetres, float frontFootFromCentreMetres)> Placement;
            /// <summary>The front (<see cref="StoreFrontDef"/>): its id, its asset's name, the lit overlay drawn over the
            /// exterior from dusk to dawn (same size and pivot), and the exterior's lamps, each its id and where its bulb
            /// is in the picture (pixels from the top-left).</summary>
            public string FrontId, FrontAsset, Night;
            public Func<List<(string id, Vector2 px)>> LampsPx;
        }

        /// <summary>The post office block's two pendant lamps over POST OFFICE, where the town bake painted their
        /// shades in <c>Town/msBlock_1471e2.png</c> (pixels from the top-left; the bake wrote no lamp anchors for its
        /// blocks, so these are read off the picture, and a test holds them to the shades' dark iron).</summary>
        public static readonly Vector2[] PostOfficePendantsPx = { new Vector2(54f, 254.5f), new Vector2(245f, 254.5f) };

        public static readonly Dressing ChandleryArt = new Dressing
        {
            Shell = Chandlery, RecordId = ChandleryId,
            Exterior = ArtFolder + "/NmcMainStreet_chandlery.png",
            Room = ArtFolder + "/NmcMainStreet_chandlery_room.png",
            RoomSidecar = ArtFolder + "/NmcMainStreet_chandlery_room.json",
            // the building's picture is pivoted at its ground point, the middle of its footprint
            Placement = () => (Vector2.zero, SidecarFootprint(ArtFolder + "/NmcMainStreet_chandlery.json").yMin),
            FrontId = "storefront.nmc_chandlery", FrontAsset = "NmcChandleryStoreFront",
            Night = ArtFolder + "/NmcMainStreet_chandlery_night.png",
            LampsPx = () => SidecarLamps(ArtFolder + "/NmcMainStreet_chandlery.json"),
        };

        public static readonly Dressing PostOfficeArt = new Dressing
        {
            Shell = PostOffice, RecordId = PostOfficeId,
            Exterior = TownArtFolder + "/msBlock_1471e2.png",
            Room = ArtFolder + "/NmcMainStreet_post_office_room.png",
            RoomSidecar = ArtFolder + "/NmcMainStreet_post_office_room.json",
            // the town bake's block is pivoted at its front wall's foot and runs north from it (its wall polygon)
            Placement = () =>
            {
                Rect wall = TownRowWall(PostOfficeId);
                Vector2 centre = new Vector2(wall.center.x, wall.center.y);
                return (-centre, wall.yMin - centre.y);
            },
            FrontId = "storefront.nmc_main_street_post_office", FrontAsset = "NmcPostOfficeStoreFront",
            Night = TownArtFolder + "/msBlock_1471e2_night.png",
            LampsPx = () => PostOfficePendantsPx.Select((p, i) => ("lamp.pendant" + i, p)).ToList(),
        };

        public static readonly Dressing[] All = { ChandleryArt, PostOfficeArt };

        /// <summary>The exterior's transform offset and its sort foot from that transform, world units: the picture's
        /// pivot lands where the art says it stands from the plan centre, and it Y-sorts at its front wall's foot.</summary>
        public static (Vector2 at, float sortFoot) ExteriorPlacement(Dressing d)
        {
            (Vector2 pivot, float front) = d.Placement();
            Vector2 at = new Vector2(pivot.x, pivot.y * IsoGround.GroundDepthScale);
            return (at, front * IsoGround.GroundDepthScale - at.y);
        }

        // ---- reading the art -----------------------------------------------------------------------------

        /// <summary>A sidecar's footprint as a rectangle in the building's own frame (metres; +y the street side).
        /// The rig writes the footprint as four [x, y] corners, which JsonUtility cannot read, so it is parsed here.</summary>
        public static Rect SidecarFootprint(string path)
        {
            if (!File.Exists(path)) throw new Refusal($"{path} is missing; the main street shops' art is not in this checkout.");
            string text = File.ReadAllText(path);
            int at = text.IndexOf("\"footprint\"", StringComparison.Ordinal);
            if (at < 0) throw new Refusal($"{path} names no footprint.");
            int open = text.IndexOf('[', at), depth = 0, close = open;
            for (; close < text.Length; close++)
            {
                if (text[close] == '[') depth++;
                else if (text[close] == ']' && --depth == 0) break;
            }
            float[] n = System.Text.RegularExpressions.Regex.Matches(text.Substring(open, close - open), @"-?[0-9]+(\.[0-9]+)?")
                .Cast<System.Text.RegularExpressions.Match>()
                .Select(m => float.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            if (n.Length < 6 || n.Length % 2 != 0) throw new Refusal($"{path}: the footprint is not a list of corners.");
            var xs = Enumerable.Range(0, n.Length / 2).Select(i => n[2 * i]).ToArray();
            var ys = Enumerable.Range(0, n.Length / 2).Select(i => n[2 * i + 1]).ToArray();
            return Rect.MinMaxRect(xs.Min(), ys.Min(), xs.Max(), ys.Max());
        }

        /// <summary>The town bake's walk-blocking polygon for a row (<c>Town/nmcMainStreet.today.json</c>), as the box
        /// it spans from the row's ground point, metres, in world axes (the bake turns it to the row's facing).</summary>
        public static Rect TownRowWall(string rowId)
        {
            string path = TownArtFolder + "/nmcMainStreet.today.json";
            KeySceneImport.Json json = KeySceneImport.Json.Parse(File.ReadAllText(path), path);
            KeySceneImport.Json row = json.Get("rows").Items.SingleOrDefault(r => r.Get("id")?.Text == rowId)
                                      ?? throw new Refusal($"{path} has no row {rowId}.");
            var pts = row.Get("colliders").Items.SelectMany(c => c.Get("pts").Items)
                .Select(p => new Vector2(p.Items[0].Float(rowId), p.Items[1].Float(rowId))).ToList();
            if (pts.Count < 3) throw new Refusal($"{path}: {rowId} has no wall.");
            return Rect.MinMaxRect(pts.Min(p => p.x), pts.Min(p => p.y), pts.Max(p => p.x), pts.Max(p => p.y));
        }

        /// <summary>A building sidecar's lamps (<c>"lights"</c>: each an id, its model point and its pixel).</summary>
        public static List<(string id, Vector2 px)> SidecarLamps(string path)
        {
            if (!File.Exists(path)) throw new Refusal($"{path} is missing; the main street shops' art is not in this checkout.");
            var lamps = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(path),
                    "\"id\"\\s*:\\s*\"(lamp\\.[a-z0-9_]+)\"\\s*,\\s*\"m\"\\s*:\\s*\\[[^\\]]*\\]\\s*,\\s*\"atPx\"\\s*:\\s*\\[\\s*(-?[0-9.]+)\\s*,\\s*(-?[0-9.]+)\\s*\\]")
                .Cast<System.Text.RegularExpressions.Match>()
                .Select(m => (m.Groups[1].Value, new Vector2(
                    float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture))))
                .ToList();
            if (lamps.Count == 0) throw new Refusal($"{path} names no lamp; re-bake the main street shops kit.");
            return lamps;
        }

        /// <summary>A room sidecar's anchor (metres, the building's frame) as a point in the shell's model frame.</summary>
        public static Vector2 RoomAnchorModel(Dressing d, string anchor)
        {
            string text = File.ReadAllText(d.RoomSidecar);
            var m = System.Text.RegularExpressions.Regex.Match(text,
                "\"" + anchor + "\"\\s*:\\s*\\{\\s*\"m\"\\s*:\\s*\\[\\s*(-?[0-9.]+)\\s*,\\s*(-?[0-9.]+)");
            if (!m.Success) throw new Refusal($"{d.RoomSidecar} has no anchor {anchor}.");
            float x = float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            float y = float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            return new Vector2(-x, -y);
        }

        static Sprite LoadSprite(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault()
            ?? throw new Refusal($"no sprite at {path}; the art is not imported.");

        // ---- running it ----------------------------------------------------------------------------------

        public const string Step = "main-street-shops-dressing";

        [MenuItem("Hidden Harbours/World/Nine Mile Creek Buildings/Main Street Shops (dry run)")]
        public static void DryRunMenu() => Debug.Log(string.Join("\n", Plan(apply: false)));

        [MenuItem("Hidden Harbours/World/Nine Mile Creek Buildings/Main Street Shops (apply)")]
        public static void ApplyMenu() => BuildDressAndPlace();

        /// <summary>The batch dry run: what the dressing and the buildings patch would change. The scene is not written
        /// (the buildings step writes its planned patches under its artifacts folder, as its own dry run does); the
        /// patch needs the prefabs on disk, so until they are built only the dressing is planned.</summary>
        public static void DryRunCli() => Cli(() =>
        {
            var lines = Plan(apply: false);
            if (Shells.All(s => AssetDatabase.LoadAssetAtPath<GameObject>(s.PrefabPath) != null))
            {
                var patches = NmcBuildingShells.Run(false).Where(p => !p.IsEmpty).ToList();
                lines.Add(patches.Count == 0 ? "the buildings patch: nothing to change" : "the buildings patch WOULD write:");
                lines.AddRange(patches.Select(p => p.Summary()));
            }
            else lines.Add("the buildings patch: not planned until the shell prefabs are built (PrepareCli)");
            Debug.Log($"[{Step}] DRY RUN:\n" + string.Join("\n", lines));
        });

        /// <summary>The batch prepare: build the missing shell prefabs and dress them; the scene is not touched.</summary>
        public static void PrepareCli() => Cli(() =>
        {
            NmcBuildingShells.BuildPrefabs();
            Debug.Log($"[{Step}] PREPARED:\n" + string.Join("\n", Plan(apply: true)));
        });

        /// <summary>The batch apply: then the dressing and the patch planned again on what they wrote, both empty.</summary>
        public static void ApplyCli() => Cli(() =>
        {
            BuildDressAndPlace();
            var again = Plan(apply: false).Where(l => !l.StartsWith("same", StringComparison.Ordinal)).ToList();
            var patches = NmcBuildingShells.Run(false).Where(p => !p.IsEmpty).ToList();
            if (again.Count > 0 || patches.Count > 0)
                throw new Refusal($"{Step}: a second plan is not empty:\n" + string.Join("\n", again.Concat(patches.Select(p => p.Summary()))));
            Debug.Log($"[{Step}] APPLIED; a second plan is empty.");
        });

        static void Cli(Action run)
        {
            try { run(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// <summary>Build the two shells' prefabs if missing, dress them, and apply the town's buildings patch.</summary>
        public static void BuildDressAndPlace()
        {
            NmcBuildingShells.BuildPrefabs();
            Debug.Log($"[{Step}] Applied:\n" + string.Join("\n", Plan(apply: true)));
            NmcBuildingShells.Run(true);
        }

        /// <summary>Each shell's dressing: one line per change it would make (or made), "same ..." when it has none.</summary>
        public static List<string> Plan(bool apply)
        {
            var lines = new List<string>();
            foreach (Dressing d in All)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(d.Shell.PrefabPath) == null)
                {
                    lines.Add($"{d.Shell.Name}: no prefab yet; it is built, then dressed in {Path.GetFileName(d.Exterior)} and {Path.GetFileName(d.Room)}.");
                    continue;
                }
                GameObject root = PrefabUtility.LoadPrefabContents(d.Shell.PrefabPath);
                try
                {
                    var changes = Dress(root, d);
                    if (changes.Count == 0) { lines.Add($"same  {d.Shell.Name}: dressed as its art says."); continue; }
                    lines.AddRange(changes.Select(c => $"{(apply ? "DID " : "WOULD")} {d.Shell.Name}: {c}"));
                    if (apply) PrefabUtility.SaveAsPrefabAsset(root, d.Shell.PrefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            foreach (Dressing d in All) lines.Add(PlanFront(d, apply));
            if (apply) AssetDatabase.SaveAssets();
            return lines;
        }

        public static string FrontPath(Dressing d) => $"{NmcBuildingArt.FrontFolder}/{d.FrontAsset}.asset";

        /// <summary>
        /// The front a building's night hangs on, as its art says: the lit overlay over the exterior (windows, and the
        /// chandlery's door lamp on its lettered fascia), shown from dusk to dawn by the shared sky as every lit pane in
        /// the village is, and a light at each lamp's bulb through the village's one lamp look, as the wholesalers'
        /// goosenecks have. Both are on the wall, so they go with it while the player is inside. Nothing here is open or
        /// shut: neither building has a keeper's hours yet, so no piece waits on them (the hours stay the Def's own).
        /// </summary>
        public static StoreFrontDef WantedFront(Dressing d)
        {
            Sprite ext = LoadSprite(d.Exterior), night = LoadSprite(d.Night);
            if (night.rect.size != ext.rect.size || (night.pivot - ext.pivot).sqrMagnitude > 1e-4f)
                throw new Refusal($"{d.Night} is not the size and pivot of {d.Exterior}.");
            (Vector2 at, _) = ExteriorPlacement(d);
            var def = ScriptableObject.CreateInstance<StoreFrontDef>();
            def.name = d.FrontAsset;
            def.Id = d.FrontId;
            def.ShopId = "";
            def.BuildingName = d.Shell.Name;
            def.Material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(NmcBuildingArt.VillagePropsMaterialGuid));
            def.Pieces = new List<StoreFrontPiece> { new StoreFrontPiece { Id = "front.night", Offset = at, HideWhileInside = true, NightSprite = night } };
            foreach ((string id, Vector2 px) in d.LampsPx())
                def.Pieces.Add(new StoreFrontPiece
                {
                    Id = "front." + id.Replace("lamp.", "lamp_"), Offset = at + NmcBuildingArt.PixelOffset(ext, px.x, px.y),
                    HideWhileInside = true, Glows = true,
                });
            return def;
        }

        static string PlanFront(Dressing d, bool apply)
        {
            string path = FrontPath(d);
            StoreFrontDef want = WantedFront(d), have = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(path);
            if (have != null && EditorJsonUtility.ToJson(have) == EditorJsonUtility.ToJson(want))
            {
                Object.DestroyImmediate(want);
                return $"same  {d.Shell.Name}: its front ({d.FrontId}) is as its art says.";
            }
            string line = $"{(apply ? "DID " : "WOULD")} {d.Shell.Name}: {(have == null ? "write" : "rewrite")} {path} (the lit overlay, {want.Pieces.Count - 1} lamp(s))";
            if (!apply) { Object.DestroyImmediate(want); return line; }
            if (have == null)
            {
                Directory.CreateDirectory(NmcBuildingArt.FrontFolder);
                AssetDatabase.CreateAsset(want, path);
            }
            else
            {
                EditorUtility.CopySerialized(want, have);
                EditorUtility.SetDirty(have);
                Object.DestroyImmediate(want);
            }
            return line;
        }

        /// <summary>Dress a loaded prefab in place; returns what changed (empty: it was already dressed).</summary>
        static List<string> Dress(GameObject root, Dressing d)
        {
            var changes = new List<string>();
            (Vector2 at, float sortFoot) = ExteriorPlacement(d);

            Transform shell = root.transform.Find("Shell") ?? throw new Refusal($"{d.Shell.PrefabPath} has no Shell.");
            Picture(shell, LoadSprite(d.Exterior), at, changes);
            YSortSprite sort = shell.GetComponent<YSortSprite>() ?? throw new Refusal($"{d.Shell.PrefabPath}'s Shell has no Y-sort.");
            if (Mathf.Abs(sort.SortPivotYOffset - sortFoot) > 1e-4f) { sort.SortPivotYOffset = sortFoot; changes.Add($"Shell sorts at its front wall's foot ({sortFoot:0.###})"); }
            SpriteShadow cast = shell.GetComponent<SpriteShadow>();
            if (cast != null) { Object.DestroyImmediate(cast, true); changes.Add("Shell drops its baked sprite shadow"); }

            Transform room = root.transform.Find(BuildingInteriorStander.RoomChildName) ?? throw new Refusal($"{d.Shell.PrefabPath} has no room.");
            Picture(room, LoadSprite(d.Room), Vector2.zero, changes);

            Transform props = root.transform.Find(BuildingInteriorStander.PropsChildName) ?? throw new Refusal($"{d.Shell.PrefabPath} has no props.");
            var blocks = new HashSet<string>(Layout(d.Shell).Select(b => b.Name));
            foreach (Transform c in props)
                if (c.name.StartsWith("Zone_", StringComparison.Ordinal) || blocks.Contains(c.name))
                    foreach (SpriteRenderer r in c.GetComponents<SpriteRenderer>()) Off(r, c.name, changes);
            Transform step = root.transform.Find("DoorStep");
            if (step != null) foreach (SpriteRenderer r in step.GetComponents<SpriteRenderer>()) Off(r, step.name, changes);
            return changes;
        }

        /// <summary>A greybox quad stops drawing and lets go of the placeholder square (its collider, elsewhere, stays).</summary>
        static void Off(SpriteRenderer r, string name, List<string> changes)
        {
            if (!r.enabled && r.sprite == null) return;
            r.enabled = false;
            r.sprite = null;
            changes.Add($"greybox {name} off");
        }

        static void Picture(Transform t, Sprite sprite, Vector2 at, List<string> changes)
        {
            var want = new Vector3(at.x, at.y, 0f);
            if ((t.localPosition - want).sqrMagnitude > 1e-8f || t.localScale != Vector3.one || t.localRotation != Quaternion.identity)
            {
                t.localPosition = want; t.localScale = Vector3.one; t.localRotation = Quaternion.identity;
                changes.Add($"{t.name} stands at ({at.x:0.###}, {at.y:0.###})");
            }
            SpriteRenderer r = t.GetComponent<SpriteRenderer>() ?? throw new Refusal($"{t.name} draws nothing.");
            if (r.sprite != sprite || r.color != Color.white || !r.enabled)
            {
                r.sprite = sprite; r.color = Color.white; r.enabled = true;
                changes.Add($"{t.name} wears {sprite.name}");
            }
        }
    }
}
#endif
