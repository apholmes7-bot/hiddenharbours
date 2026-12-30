using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Bakes the bodies a boat's lights are bolted into</b> — the searchlight, the two sidelight boxes
    /// and the all-round lantern — from <c>docs/art/rigs/boat-lamp-kit/boatLampRig.js</c>, and writes
    /// <see cref="BoatLampFittingSet"/> (<c>Resources/BoatLampFittings.asset</c>), the one table every hull's
    /// lamps take their fittings from.
    ///
    /// <para>Extraction, mesh building and the refresh-in-place guard are <see cref="RigPropMeshBaker.Bake"/>'s,
    /// unchanged. What this adds: the flat-tones flag every boat fitting carries (the 2026-12-04 ruling) and
    /// each fitting's post depth, read off the rig's own <c>foot(kind)</c> so no size is typed twice. The
    /// set's two tolerances are the owner's to tune and are only written when the asset is first made.</para>
    /// </summary>
    public static class BoatLampFittingBaker
    {
        public const string RigPath = "docs/art/rigs/boat-lamp-kit/boatLampRig.js";
        public const string GlobalName = "BoatLamp";
        public const string Folder = "Assets/_Project/Data/Boats/LampFittings";
        public const string SetPath = "Assets/_Project/Resources/BoatLampFittings.asset";

        /// <summary>The rig's fittings: its own name, the asset, and the id.</summary>
        public static readonly (string Kind, string Asset, string Id, string Label)[] Fittings =
        {
            ("searchlight",   "LampSearchlightPropMesh",        "hullprop.lamp_searchlight",        "Searchlight on its pedestal"),
            ("sidelightPort", "LampSidelightPortPropMesh",      "hullprop.lamp_sidelight_port",      "Port sidelight (red) with screen"),
            ("sidelightStar", "LampSidelightStarboardPropMesh", "hullprop.lamp_sidelight_starboard", "Starboard sidelight (green) with screen"),
            ("lantern",       "LampLanternPropMesh",            "hullprop.lamp_lantern",             "All-round lantern (masthead, stern, anchor, range)"),
            ("postUnit",      "LampPostUnitPropMesh",           "hullprop.lamp_post_unit",           "Unit post a lamp's post is carried down to the hull with"),
            ("flushPort",     "LampSidelightFlushPortPropMesh", "hullprop.lamp_sidelight_flush_port", "Port sidelight (red) bolted flush, no post"),
            ("flushStar",     "LampSidelightFlushStarboardPropMesh", "hullprop.lamp_sidelight_flush_starboard", "Starboard sidelight (green) bolted flush, no post"),
            ("deckLight",     "LampDeckLightPropMesh",          "hullprop.lamp_deck_light",          "Deck flood under the roof's after edge, lens down"),
            ("poleFlood",     "LampPoleFloodPropMesh",          "hullprop.lamp_pole_flood",          "Flood head on a pole over an open working deck, lens aft"),
        };

        /// <summary>How far along her the first table looks for the dory's lantern (0 = her transom, 1 = her stem):
        /// her middle thwart. Right forward it lit nobody; here it is behind the rower's back.</summary>
        public const float DoryLanternShare = 0.6f;
        /// <summary>The sailing dinghy's: on the thwart over her centreboard trunk, in the cockpit with her crew. Her
        /// forward-most run is the foredeck, ahead of the mast.</summary>
        public const float DinghyLanternShare = 0.6f;

        public static float FirstShare(string hullId) => hullId == "hullmesh.dory_iso" ? DoryLanternShare
            : hullId == "hullmesh.sailing_dinghy_iso" ? DinghyLanternShare : 0f;

        /// <summary>
        /// The first table of work lights, written into the set only when its own table is EMPTY (then the
        /// owner's). Deck lights go on the boats that are WORKED from an open after deck under a wheelhouse
        /// roof; a hull whose roof the bake finds no overhang on gets none and the bake says so. (The side
        /// dragger and both stern trawlers have no overhang: their after house wall runs up to the roof edge. The
        /// Cape Islander's roof now runs out aft of her door track, so her flood bolts to its flat underside.)
        /// </summary>
        public static readonly (string HullId, BoatLampFittingSet.WorkLightKind Kind, string Reason)[] FirstWorkTable =
        {
            ("hullmesh.lobster_carrier_iso", BoatLampFittingSet.WorkLightKind.RigFlood, "Two aft roof floods illuminate the tank aisle."),
            ("hullmesh.mussel_boat_iso", BoatLampFittingSet.WorkLightKind.RigFlood, "Two flood heads stand on the aft roof edge over the grader."),
            ("hullmesh.lobster_boat_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "A working lobster boat: traps come over the rail aft of the house."),
            ("hullmesh.cape_islander_iso", BoatLampFittingSet.WorkLightKind.RigFlood, "Her flood is drawn under the roof's after edge, over the open deck where she hauls and bands."),
            ("hullmesh.lobster_inshore_hardtop_fundy_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.lobster_inshore_hardtop_newfoundland_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.lobster_inshore_hardtop_northumberland_iso", BoatLampFittingSet.WorkLightKind.RigFlood, "Her flood is drawn under the hard top's after edge, over the trap deck."),
            ("hullmesh.lobster_offshore_hardtop_fundy_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.lobster_offshore_hardtop_newfoundland_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.lobster_offshore_hardtop_northumberland_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.lobster_standard_hardtop_fundy_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.lobster_standard_hardtop_newfoundland_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.lobster_standard_hardtop_northumberland_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Hardtop lobster boat: the flood hangs under the roof's after edge over the trap deck."),
            ("hullmesh.canoe_iso", BoatLampFittingSet.WorkLightKind.Lantern, "A canoe carries no wiring: a lantern on a short post on her forward seat."),
            ("hullmesh.sailing_dinghy_iso", BoatLampFittingSet.WorkLightKind.Lantern, "A dinghy carries no wiring: a lantern on a short post on the thwart over her centreboard trunk."),
            ("hullmesh.dory_iso", BoatLampFittingSet.WorkLightKind.Lantern, "A dory carries no wiring: a lantern on a short post on her middle thwart, behind the rower's back, near enough to light him."),
            ("hullmesh.purse_seiner_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Sets and pumps her net over the after deck at night."),
            ("hullmesh.scallop_dragger_iso", BoatLampFittingSet.WorkLightKind.DeckLight, "Shucks on deck through the night."),
            ("hullmesh.lobster_inshore_open_fundy_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
            ("hullmesh.lobster_inshore_open_newfoundland_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
            ("hullmesh.lobster_inshore_open_northumberland_iso", BoatLampFittingSet.WorkLightKind.RigFlood, "Her flood is drawn under the house roof's after edge, over the trap deck."),
            ("hullmesh.lobster_offshore_open_fundy_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
            ("hullmesh.lobster_offshore_open_newfoundland_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
            ("hullmesh.lobster_offshore_open_northumberland_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
            ("hullmesh.lobster_standard_open_fundy_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
            ("hullmesh.lobster_standard_open_newfoundland_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
            ("hullmesh.lobster_standard_open_northumberland_iso", BoatLampFittingSet.WorkLightKind.PoleFlood, "Open lobster boat: no roof to hang a deck light under, so the flood stands on a pole aft of her helm over the trap deck."),
        };

        /// <summary>
        /// The first table of sidelight mounts, written into the set only when its own table is EMPTY (the
        /// asset's table is the owner's to change after that; a re-bake keeps it). Chosen by what each model
        /// draws and what that type of boat carries, for believable variety across the fleet.
        /// </summary>
        public static readonly (string HullId, BoatLampFittingSet.SidelightMount Mount, bool LiftWithRoof, string Reason)[] FirstMountTable =
        {
            ("hullmesh.cape_islander_iso", BoatLampFittingSet.SidelightMount.Rig, true, "Hooded sidelights are drawn on chocks at the bow, bolted to the covering boards."),
            ("hullmesh.coast_guard_lifeboat_iso", BoatLampFittingSet.SidelightMount.House, false, "A lifeboat's lights are on her wheelhouse sides, high and clear of the sea."),
            ("hullmesh.coastal_packet_iso", BoatLampFittingSet.SidelightMount.House, false, "A small ship: sidelights on the bridge sides."),
            ("hullmesh.console_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Her red and green sit on the bow topsides just under the sheer, forward of the console, so they bolt flush there."),
            ("hullmesh.deck_barge_iso", BoatLampFittingSet.SidelightMount.Rig, false, "The barge has screened lenses on her coamings."),
            ("hullmesh.harbour_tug_iso", BoatLampFittingSet.SidelightMount.House, false, "A tug carries them on her wheelhouse sides, above her fendering."),
            ("hullmesh.lobster_boat_iso", BoatLampFittingSet.SidelightMount.Hull, false, "An open working lobster boat: flush on the bow topsides."),
            ("hullmesh.lobster_inshore_hardtop_fundy_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Fundy boats: high freeboard and a centreline mast, so on the bow topsides."),
            ("hullmesh.lobster_inshore_hardtop_newfoundland_iso", BoatLampFittingSet.SidelightMount.House, false, "On her wheelhouse sides, forward: on the rack they read as lights on a pole at the game lens."),
            ("hullmesh.lobster_inshore_hardtop_northumberland_iso", BoatLampFittingSet.SidelightMount.Rig, true, "Hooded sidelights are drawn on chocks at the bow, bolted to the covering boards."),
            ("hullmesh.lobster_inshore_open_fundy_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Fundy boats: high freeboard and a centreline mast, so on the bow topsides."),
            ("hullmesh.lobster_inshore_open_newfoundland_iso", BoatLampFittingSet.SidelightMount.Hull, false, "An open boat with no arch: on the bow topsides."),
            ("hullmesh.lobster_inshore_open_northumberland_iso", BoatLampFittingSet.SidelightMount.Rig, true, "Hooded sidelights are drawn on chocks at the bow, bolted to the covering boards."),
            ("hullmesh.lobster_offshore_hardtop_fundy_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Fundy boats: high freeboard and a centreline mast, so on the bow topsides."),
            ("hullmesh.lobster_offshore_hardtop_newfoundland_iso", BoatLampFittingSet.SidelightMount.Hull, false, "On the bow topsides: on the rack they read as lights on a pole at the game lens, and her house has no side wide enough for the fitting."),
            ("hullmesh.lobster_offshore_hardtop_northumberland_iso", BoatLampFittingSet.SidelightMount.Hull, false, "On the bow topsides: on the rack they read as lights on a pole at the game lens, and her house has no side wide enough for the fitting."),
            ("hullmesh.lobster_offshore_open_fundy_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Fundy boats: high freeboard and a centreline mast, so on the bow topsides."),
            ("hullmesh.lobster_offshore_open_newfoundland_iso", BoatLampFittingSet.SidelightMount.Hull, false, "An open boat with no arch: on the bow topsides."),
            ("hullmesh.lobster_offshore_open_northumberland_iso", BoatLampFittingSet.SidelightMount.Hull, false, "On the bow topsides: on the rack they read as lights on a pole at the game lens, and her house has no side wide enough for the fitting."),
            ("hullmesh.lobster_standard_hardtop_fundy_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Fundy boats: high freeboard and a centreline mast, so on the bow topsides."),
            ("hullmesh.lobster_standard_hardtop_newfoundland_iso", BoatLampFittingSet.SidelightMount.Hull, false, "On the bow topsides: on the rack they read as lights on a pole at the game lens, and her house has no side wide enough for the fitting."),
            ("hullmesh.lobster_standard_hardtop_northumberland_iso", BoatLampFittingSet.SidelightMount.House, false, "On her wheelhouse sides, forward: on the rack they read as lights on a pole at the game lens."),
            ("hullmesh.lobster_standard_open_fundy_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Fundy boats: high freeboard and a centreline mast, so on the bow topsides."),
            ("hullmesh.lobster_standard_open_newfoundland_iso", BoatLampFittingSet.SidelightMount.Hull, false, "An open boat with no arch: on the bow topsides."),
            ("hullmesh.lobster_standard_open_northumberland_iso", BoatLampFittingSet.SidelightMount.House, false, "On her wheelhouse sides, forward: on the rack they read as lights on a pole at the game lens."),
            ("hullmesh.lobster_carrier_iso", BoatLampFittingSet.SidelightMount.Rig, true, "Screened sidelights stand at the wheelhouse roof edges."),
            ("hullmesh.mussel_boat_iso", BoatLampFittingSet.SidelightMount.Rig, true, "Both light housings are drawn on the wheelhouse sides."),
            ("hullmesh.punt_iso", BoatLampFittingSet.SidelightMount.Hull, false, "Her red and green sit on the bow topsides just under the sheer, so they bolt flush there."),
            ("hullmesh.purse_seiner_iso", BoatLampFittingSet.SidelightMount.House, false, "A seiner carries them on her wheelhouse sides."),
            ("hullmesh.scallop_dragger_iso", BoatLampFittingSet.SidelightMount.House, false, "A dragger carries them on her wheelhouse sides."),
            ("hullmesh.side_dragger_iso", BoatLampFittingSet.SidelightMount.House, false, "A side dragger carries them on her wheelhouse sides."),
            ("hullmesh.sport_fisher_convertible_iso", BoatLampFittingSet.SidelightMount.Hull, false, "A sport fisher: flush on her bow topsides."),
            ("hullmesh.sport_fisher_skybridge_iso", BoatLampFittingSet.SidelightMount.Hull, false, "A sport fisher: flush on her bow topsides."),
            ("hullmesh.sport_skiff_iso", BoatLampFittingSet.SidelightMount.Hull, false, "A sport skiff: flush on her bow topsides, forward of the pulpit's stanchions."),
            ("hullmesh.sport_skiff_mk2_iso", BoatLampFittingSet.SidelightMount.Hull, false, "A sport skiff: flush on her bow topsides under the sheer."),
            ("hullmesh.stern_trawler_iso", BoatLampFittingSet.SidelightMount.House, false, "A trawler carries them on her bridge sides."),
            ("hullmesh.stern_trawler_mk2_iso", BoatLampFittingSet.SidelightMount.House, false, "A trawler carries them on her bridge sides."),
            ("hullmesh.tanker_iso", BoatLampFittingSet.SidelightMount.Rig, false, "Her rig already draws the sidelight boxes on her bridge-wing ends: only that one set remains."),
            ("hullmesh.yacht_tender_iso", BoatLampFittingSet.SidelightMount.House, false, "A tender's lights are on her console's sides, forward: her tubes take no fitting."),
            ("hullmesh.zodiac_frc_iso", BoatLampFittingSet.SidelightMount.Rig, false, "Her rig draws a small light board on each console side with its lens: a tube takes no fitting."),
            ("hullmesh.zodiac_hurricane_iso", BoatLampFittingSet.SidelightMount.Rig, false, "Her rig draws a small light board on each console side with its lens: a tube takes no fitting."),
        };

        /// <summary>The hulls whose mast lights lift with the roof while their sidelights and stern light stand on the hull and stay.</summary>
        public static readonly string[] HullLightsStayOn =
            new[] { "hullmesh.cape_islander_iso" }
                .Concat(LobsterVariantFleet.All.Where(v => v.Redrawn).Select(v => v.MeshId)).ToArray();

        public static BoatLampFittingSet.MountChoice[] FirstMountChoices() =>
            Array.ConvertAll(FirstMountTable, c => new BoatLampFittingSet.MountChoice
                { HullId = c.HullId, Mount = c.Mount, LiftWithRoof = c.LiftWithRoof, HullLightsStay = Array.IndexOf(HullLightsStayOn, c.HullId) >= 0, Reason = c.Reason });

        /// <summary>Where the hulls whose lamps are fitted live.</summary>
        public const string BoatsFolder = "Assets/_Project/Data/Boats";

        public static FleetProp PropFor(int i) => new FleetProp(
            key: "boatLamp_" + Fittings[i].Kind,
            scriptPath: RigPath,
            globalName: GlobalName,
            assetPath: $"{Folder}/{Fittings[i].Asset}.asset",
            propId: Fittings[i].Id,
            extraction: new RigPropExtraction
            {
                FaceBuilderCall = $"faces('{Fittings[i].Kind}')",
                PivotCall = "origin()",
                PrerequisiteRigKeys = new[] { DeckGearMeshFleet.TurntableKey },
            },
            wornBy: Array.Empty<(string, string)>(),
            label: Fittings[i].Label);

        [MenuItem("Hidden Harbours/Art/Bake Boat Lamp Fittings", priority = 71)]
        public static void BakeMenu() => Bake();

        /// <summary>Batch entry: <c>-executeMethod HiddenHarbours.Tools.RigBaking.BoatLampFittingBaker.BakeFromCommandLine</c>.</summary>
        public static void BakeFromCommandLine()
        {
            try
            {
                Bake();
                Debug.Log("[boat-lamp-fittings] CLI bake OK.");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[boat-lamp-fittings] CLI bake FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        public static BoatLampFittingSet Bake()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder).Replace('\\', '/'), Path.GetFileName(Folder));

            var baked = new Dictionary<string, BoatLampFittingSet.Fitting>(StringComparer.Ordinal);
            for (int i = 0; i < Fittings.Length; i++)
            {
                HullPropMeshDef def = RigPropMeshBaker.Bake(PropFor(i));
                def.FlatTones = true;
                def.StandsOnDeck = false;
                EditorUtility.SetDirty(def);
                baked[Fittings[i].Kind] = new BoatLampFittingSet.Fitting
                {
                    Mesh = def,
                    FootDepthMetres = ReadNumber($"foot('{Fittings[i].Kind}')"),
                    PostHalfWidthMetres = ReadNumber($"postHalf('{Fittings[i].Kind}')"),
                };
            }

            var set = AssetDatabase.LoadAssetAtPath<BoatLampFittingSet>(SetPath);
            bool made = set == null;
            if (made)
            {
                set = ScriptableObject.CreateInstance<BoatLampFittingSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            Undo.RecordObject(set, "Boat lamp fittings");
            set.Searchlight = baked["searchlight"];
            set.SidelightPort = baked["sidelightPort"];
            set.SidelightStarboard = baked["sidelightStar"];
            set.Lantern = baked["lantern"];
            set.PostUnit = baked["postUnit"].Mesh;
            set.FlushPort = Flush(baked["flushPort"].Mesh, "flushPort");
            set.FlushStarboard = Flush(baked["flushStar"].Mesh, "flushStar");
            if (set.MountChoices == null || set.MountChoices.Length == 0)
                set.MountChoices = FirstMountChoices();
            set.DeckLight = Flush(baked["deckLight"].Mesh, "deckLight");
            set.PoleFlood = baked["poleFlood"];
            if (set.WorkLightChoices == null || set.WorkLightChoices.Length == 0)
                set.WorkLightChoices = Array.ConvertAll(FirstWorkTable, c => new BoatLampFittingSet.WorkLightChoice
                    { HullId = c.HullId, Kind = c.Kind, Reason = c.Reason,
                      StationShare = FirstShare(c.HullId) });
            set.Mounts = MeasureMounts(set);
            set.WorkLights = MeasureWorkLights(set);
            set.Drops = MeasureDrops(set);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[boat-lamp-fittings] {SetPath}{(made ? " (made)" : "")}: " +
                      $"searchlight foot {set.Searchlight.FootDepthMetres} m, sidelights {set.SidelightPort.FootDepthMetres} m, " +
                      $"lantern {set.Lantern.FootDepthMetres} m; {set.Drops.Length} fitting(s) bracketed to the hull");
            return set;
        }

        static BoatLampFittingSet.FlushFitting Flush(HullPropMeshDef mesh, string kind) => new BoatLampFittingSet.FlushFitting
        {
            Mesh = mesh,
            BackMetres = ReadNumber($"back('{kind}')"),
            BackHalfSizeMetres = new Vector2(ReadNumber($"backHalfLength('{kind}')"), ReadNumber($"backHalfHeight('{kind}')")),
        };

        /// <summary>The way a sidelight shines when her own rig draws its box: the middle of its arc, which runs from
        /// dead ahead to 22.5 degrees abaft the beam (112.5 degrees). The far side's light is hidden by it.</summary>
        public static Vector3 SectorMiddle(HullLampKind kind)
        {
            const float arc = 112.5f;
            float a = arc * .5f * Mathf.Deg2Rad;
            return new Vector3((kind == HullLampKind.PortSidelight ? -1f : 1f) * Mathf.Sin(a), Mathf.Cos(a), 0f);
        }

        /// <summary>
        /// For every lamped hull, every sidelight: where its flush housing is bolted on the structure her
        /// choice names (<see cref="SidelightMountProbe"/>), measured against her own mesh. A Rig choice adds
        /// no fitting (her own rig draws the box); a structure the probe cannot find leaves the light
        /// unmounted and the fitting test names it.
        /// </summary>
        public static BoatLampFittingSet.FlushMount[] MeasureMounts(BoatLampFittingSet set)
        {
            var mounts = new List<BoatLampFittingSet.FlushMount>();
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder }))
            {
                var hull = AssetDatabase.LoadAssetAtPath<HullMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (hull == null || hull.Mesh == null || hull.Lamps == null || hull.Lamps.Length == 0) continue;
                bool rigLamp = System.Linq.Enumerable.Any(HullMeshFleet.Hulls, h => h.MeshId == hull.Id && h.HasRigLamps);
                BoatLampFittingSet.SidelightMount choice = set.MountFor(hull.Id);
                SidelightMountProbe.HullShape shape = null;
                for (int i = 0; i < hull.Lamps.Length; i++)
                {
                    HullLamp lamp = hull.Lamps[i];
                    bool drawnBeam = rigLamp && lamp.Kind == HullLampKind.Spotlight;
                    if (!drawnBeam && !BoatLampFittingSet.IsSidelight(lamp.Kind)) continue;
                    if (drawnBeam || choice == BoatLampFittingSet.SidelightMount.Rig)
                    {
                        mounts.Add(new BoatLampFittingSet.FlushMount { HullId = hull.Id, Row = i, Mount = BoatLampFittingSet.SidelightMount.Rig,
                            SurfaceMetres = lamp.RigLocalMetres, LensMetres = lamp.RigLocalMetres,
                            NormalMetres = drawnBeam ? Vector3.zero : SectorMiddle(lamp.Kind) });
                        Debug.Log($"[boat-lamp-fittings] {hull.Id} row {i} {lamp.Kind}: Rig (her own box), lens at {lamp.RigLocalMetres:F3}");
                        continue;
                    }
                    if (!set.TryFlushFor(lamp.Kind, out var flush)) continue;
                    shape ??= SidelightMountProbe.HullShape.Of(hull.Mesh);
                    var r = SidelightMountProbe.Measure(shape, lamp.Kind, lamp.RigLocalMetres, flush.BackHalfSizeMetres, choice);
                    if (!r.Found)
                    {
                        Debug.LogWarning($"[boat-lamp-fittings] {hull.Id} row {i} {lamp.Kind}: {choice} mount not found ({r.Note}); left unmounted");
                        continue;
                    }
                    Vector3 n = r.Normal.normalized;
                    mounts.Add(new BoatLampFittingSet.FlushMount { HullId = hull.Id, Row = i, Mount = choice,
                        SurfaceMetres = r.Surface, NormalMetres = n, LensMetres = r.Surface + n * flush.BackMetres });
                    Debug.Log($"[boat-lamp-fittings] {hull.Id} row {i} {lamp.Kind}: {choice} at {r.Surface:F3} normal {n:F2} ({r.Note}); " +
                              $"lens {Vector3.Distance(r.Surface + n * flush.BackMetres, lamp.RigLocalMetres):F2} m from the nav point" +
                              (shape.Levels == null ? " [no level tags: any face counted]" : ""));
                }
            }
            mounts.Sort((a, b) => a.HullId != b.HullId ? string.CompareOrdinal(a.HullId, b.HullId) : a.Row.CompareTo(b.Row));
            return mounts.ToArray();
        }

        /// <summary>For every work light the table names: where it is bolted on, measured from her mesh
        /// (<see cref="WorkLightProbe"/>). One the probe cannot place is left off and named here.</summary>
        public static BoatLampFittingSet.WorkLight[] MeasureWorkLights(BoatLampFittingSet set)
        {
            var lights = new List<BoatLampFittingSet.WorkLight>();
            if (set.WorkLightChoices == null) return lights.ToArray();
            var hulls = new Dictionary<string, HullMeshDef>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder }))
            {
                var h = AssetDatabase.LoadAssetAtPath<HullMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (h != null && !string.IsNullOrEmpty(h.Id)) hulls[h.Id] = h;
            }
            foreach (BoatLampFittingSet.WorkLightChoice c in set.WorkLightChoices)
            {
                if (!hulls.TryGetValue(c.HullId ?? "", out HullMeshDef hull) || hull.Mesh == null)
                {
                    Debug.LogWarning($"[boat-lamp-fittings] work light {c.Kind} for '{c.HullId}': no such hull");
                    continue;
                }
                if (c.Kind == BoatLampFittingSet.WorkLightKind.RigFlood)
                {
                    // The walk and the visible heads come from the same rig. Adding the generic
                    // under-roof fitting here would put a third lamp over the door.
                    FleetHull fleet = System.Linq.Enumerable.Single(HullMeshFleet.Hulls, h => h.MeshId == hull.Id);
                    using var host = RigScriptHostFactory.Create();
                    var rig = RigMeshExtractor.ExtractFrom(host, fleet.ScriptPath, fleet.GlobalName, hull: fleet.Extraction);
                    var floods = fleet.HasRigLamps
                        ? HullLayoutJson.Array(HullLayoutJson.Child(rig.Walk.Anchors, "lamps"), "deckFloods")
                        : HullLayoutJson.Array(rig.Walk.Anchors, "floods");
                    if (floods.Count == 0) throw new FormatException(hull.Id + ": no flood heads in the walk");
                    foreach (object head in floods)
                    {
                        Vector3 lens = HullLayoutJson.Point(head, "anchors.floods");
                        lights.Add(new BoatLampFittingSet.WorkLight
                            { HullId = hull.Id, Kind = c.Kind, MountMetres = lens, LensMetres = lens });
                    }
                    continue;
                }
                if (!set.TryWorkFitting(c.Kind, out var fit)) continue;
                var shape = SidelightMountProbe.HullShape.Of(hull.Mesh);
                WorkLightProbe.Result r = default;
                switch (c.Kind)
                {
                    case BoatLampFittingSet.WorkLightKind.DeckLight:
                        int room = Array.FindIndex(hull.Lamps ?? Array.Empty<HullLamp>(), l => l.Kind == HullLampKind.CabinGlow);
                        r = room < 0 ? new WorkLightProbe.Result { Note = "she has no room row" }
                                     : WorkLightProbe.DeckLight(shape, hull.Lamps[room].RigLocalMetres, fit.BackMetres, fit.BackHalfSizeMetres);
                        break;
                    case BoatLampFittingSet.WorkLightKind.Lantern:
                        r = WorkLightProbe.Lantern(shape, fit.BackMetres, fit.BackHalfSizeMetres.x, c.StationShare);
                        break;
                    case BoatLampFittingSet.WorkLightKind.PoleFlood:
                    {
                        Bounds head = fit.Mesh.Mesh.bounds;
                        float station = Mathf.Lerp(shape.Bounds.min.y, shape.Bounds.max.y, set.PoleStationFor(hull.Id));
                        r = WorkLightProbe.PoleFlood(shape, station, set.PoleFloodHeadMetres,
                                                     new Vector2(head.extents.x, head.extents.y), head.max.z,
                                                     set.PoleFloodSide, set.PoleFloodCornerInsetMetres);
                        break;
                    }
                }
                if (!r.Found)
                {
                    Debug.LogWarning($"[boat-lamp-fittings] {hull.Id} {c.Kind}: not placed ({r.Note})");
                    continue;
                }
                lights.Add(new BoatLampFittingSet.WorkLight { HullId = hull.Id, Kind = c.Kind, MountMetres = r.Mount, LensMetres = r.Lens });
                Debug.Log($"[boat-lamp-fittings] {hull.Id} {c.Kind}: lens {r.Lens:F3} ({r.Note})");
            }
            lights.Sort((a, b) => a.HullId != b.HullId ? string.CompareOrdinal(a.HullId, b.HullId) : a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.LensMetres.x.CompareTo(b.LensMetres.x));
            return lights.ToArray();
        }

        static float ReadNumber(string call)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get(DeckGearMeshFleet.TurntableKey));
            host.Execute(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, RigPath)));
            return (float)host.EvaluateNumber($"{GlobalName}.{call}");
        }

        /// <summary>
        /// For every lamped hull, every fitting whose post does not reach her hull: how much further down
        /// her hull is, straight below the post's foot. Measured against her own mesh, so the post lands
        /// on whatever is really there (an arch's bar, a flybridge deck, a bridge wing). A foot with no
        /// hull under it at all is left alone and the fitting test names it.
        /// </summary>
        public static BoatLampFittingSet.PostDrop[] MeasureDrops(BoatLampFittingSet set)
        {
            var drops = new List<BoatLampFittingSet.PostDrop>();
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder }))
            {
                var hull = AssetDatabase.LoadAssetAtPath<HullMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (hull == null || hull.Mesh == null || hull.Lamps == null || hull.Lamps.Length == 0) continue;
                Vector3[] v = hull.Mesh.vertices;
                int[] t = hull.Mesh.triangles;
                foreach (HiddenHarbours.Art.HullLampFittings.Placement p in
                         HiddenHarbours.Art.HullLampFittings.Placements(set, hull.Lamps, hull.Id))
                {
                    if (p.Flush) continue;   // bolted flush on its structure: no post to carry down
                    Vector3 foot = p.PostFootRigMetres;
                    if (LampMountGeometry.SegmentToMesh(p.LensRigMetres, foot, v, t) <= set.MountToleranceMetres) continue;
                    // The nearest of her to the post's foot; failing that (nothing near), straight below it.
                    Vector3 near = LampMountGeometry.ClosestOnMesh(foot, v, t);
                    Vector3 bracket = near - foot;
                    if (bracket.magnitude > set.MaxBracketMetres)
                    {
                        if (!LampMountGeometry.HullBelow(foot, v, t, out float hullZ) || foot.z - hullZ > set.MaxBracketMetres)
                        {
                            Debug.LogWarning($"[boat-lamp-fittings] {hull.Id} row {p.Row} {p.Kind}: nothing of her within " +
                                             $"{set.MaxBracketMetres} m of the fitting; left unmounted (an art ask)");
                            continue;
                        }
                        bracket = new Vector3(0f, 0f, hullZ - foot.z);
                    }
                    drops.Add(new BoatLampFittingSet.PostDrop { HullId = hull.Id, Row = p.Row, BracketMetres = bracket });
                    Debug.Log($"[boat-lamp-fittings] {hull.Id} row {p.Row} {p.Kind}: bracket {bracket.magnitude:F3} m to her hull {bracket:F3}");
                }
            }
            drops.Sort((a, b) => a.HullId != b.HullId ? string.CompareOrdinal(a.HullId, b.HullId) : a.Row.CompareTo(b.Row));
            return drops.ToArray();
        }
    }
}
