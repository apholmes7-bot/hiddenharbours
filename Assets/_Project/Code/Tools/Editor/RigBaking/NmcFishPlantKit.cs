using System;
using System.Collections.Generic;
using HiddenHarbours.Art.Editor;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>The Nine Mile Creek fish plant's set pieces</b> on the shared set-piece route
    /// (<see cref="NmcSetPieceKit"/>'s pattern): the plant kit (<c>nmcFishPlant.js</c>, 1.1.0) and its fit-out
    /// companion (<c>nmcFishPlantFitOut.js</c>, which installs itself when loaded after the plant kit). The
    /// court and dock pieces and the interior working pieces, at the options in
    /// <see cref="TodayPath"/> (written by <c>checks/write-today.cjs</c>). The building itself is not here: it
    /// is one baked sprite with its cutaway and night picture (<c>nmc-buildings-bake</c>).
    /// </summary>
    public static class NmcFishPlantKit
    {
        public const string KitFolder = "docs/art/rigs/nmc-fish-plant-kit";
        public const string GlobalName = "NmcFishPlant";
        public const string Version = "1.1.0";
        public const string SidecarSchema = "hidden-harbours/nmc-set-piece@1";
        public const string TodaySchema = "hidden-harbours/nmc-fish-plant-today@1";
        public const string SheetFolder = "Assets/_Project/Art/Sprites/NineMileCreek/FishPlant";
        public const string TodayPath = SheetFolder + "/nmcFishPlant.today.json";
        public const string ContractPath = SheetFolder + "/nmcFishPlant.contract.json";
        public const string ContractSchema = "hidden-harbours/nmc-fish-plant-contract@1";
        public const int ImportSizeCap = 4096;
        public const int Facings = 8;

        /// <summary>Load order: the shared sky and pass, the plant kit, then the fit-out (it installs itself).</summary>
        public static readonly IReadOnlyList<string> Scripts = new[]
        {
            "../nmc-set-pieces-kit/lib/weatherSky.js", "../nmc-set-pieces-kit/lib/coastalPass.js",
            "nmcFishPlant.js", "nmcFishPlantFitOut.js",
        };

        /// <summary>The 28 key to id pairs in the today file's order.</summary>
        public static readonly IReadOnlyList<KeyValuePair<string, string>> Pieces = new[]
        {
            new KeyValuePair<string, string>("plantDock", "structure.nmc_fish_plant_dock"),
            new KeyValuePair<string, string>("plantGate", "structure.nmc_fish_plant_gate"),
            new KeyValuePair<string, string>("courtBollard", "prop.nmc_plant_bollard"),
            new KeyValuePair<string, string>("courtKerb", "prop.nmc_plant_kerb"),
            new KeyValuePair<string, string>("plantCondenser", "prop.nmc_plant_condenser"),
            new KeyValuePair<string, string>("toteStack", "prop.nmc_plant_totes"),
            new KeyValuePair<string, string>("yardLight", "prop.nmc_plant_yard_light"),
            new KeyValuePair<string, string>("plantGutTable", "prop.nmc_plant_gut_table"),
            new KeyValuePair<string, string>("plantFilletTable", "prop.nmc_plant_fillet_table"),
            new KeyValuePair<string, string>("plantCanLine", "prop.nmc_plant_can_line"),
            new KeyValuePair<string, string>("plantCanSeamer", "prop.nmc_plant_can_seamer"),
            new KeyValuePair<string, string>("plantRetort", "prop.nmc_plant_retort"),
            new KeyValuePair<string, string>("plantCases", "prop.nmc_plant_cases"),
            new KeyValuePair<string, string>("plantCanStack", "prop.nmc_plant_can_stack"),
            new KeyValuePair<string, string>("plantIceBin", "prop.nmc_plant_ice_bin"),
            new KeyValuePair<string, string>("plantScale", "prop.nmc_plant_scale"),
            new KeyValuePair<string, string>("plantTrenchDrain", "prop.nmc_plant_trench_drain"),
            new KeyValuePair<string, string>("plantFloorDrain", "prop.nmc_plant_floor_drain"),
            new KeyValuePair<string, string>("plantTimeClock", "prop.nmc_plant_time_clock"),
            new KeyValuePair<string, string>("plantLockers", "prop.nmc_plant_lockers"),
            new KeyValuePair<string, string>("plantLunchTable", "prop.nmc_plant_lunch_table"),
            new KeyValuePair<string, string>("plantRail", "structure.nmc_plant_rail"),
            new KeyValuePair<string, string>("plantOfficeCounter", "prop.nmc_plant_office_counter"),
            new KeyValuePair<string, string>("plantReceptionBench", "prop.nmc_plant_reception_bench"),
            new KeyValuePair<string, string>("plantPackingTable", "prop.nmc_plant_packing_table"),
            new KeyValuePair<string, string>("plantColdStoreDoor", "structure.nmc_plant_cold_store_door"),
            new KeyValuePair<string, string>("plantDryRack", "prop.nmc_plant_dry_rack"),
            new KeyValuePair<string, string>("plantWashStalls", "prop.nmc_plant_wash_stalls"),
        };

        public static readonly HashSet<string> ExtraGameplayMembers = new HashSet<string>(StringComparer.Ordinal)
        {
            "bake", "bays", "plate", "site", "truck", "workApron",
        };

        /// <summary>Anchor members kept as JSON. <c>lights</c> is the yard light's and the gate's lamp list
        /// (<c>{ id, at, kind }</c>); the Def keeps it verbatim for whoever lights them.</summary>
        public static readonly HashSet<string> ExtraAnchorMembers = new HashSet<string>(StringComparer.Ordinal)
        {
            "clear", "len", "lights", "note", "state", "words",
        };

        public static readonly SetPieceKit Definition = new SetPieceKit
        {
            Folder = KitFolder, GlobalName = GlobalName, Version = Version, SidecarSchema = SidecarSchema,
            TodaySchema = TodaySchema, Scripts = Scripts, Pieces = Pieces,
            ExtraGameplayMembers = ExtraGameplayMembers, ExtraAnchorMembers = ExtraAnchorMembers,
            ImportSizeCap = ImportSizeCap, Facings = Facings,
            Sheets = new SetPieceSheetSlicer.Kit(SheetFolder, TodayPath, ContractPath, ContractSchema),
        };

        public static void Install(IRigScriptHost host) => Definition.Install(host);
        public static string ReadTodayText() => Definition.ReadTodayText();
        public static void CheckToday(object today) => Definition.CheckToday(today);
    }

    /// <summary>Bake, slice and build the fish plant's set pieces: menu and headless entries.</summary>
    public static class NmcFishPlantSetPieceBaker
    {
        [MenuItem("Hidden Harbours/Art/Bake Nine Mile Creek Fish Plant Pieces (today)", priority = 75)]
        public static void BakeMenu()
        {
            foreach (string problem in BakeAndBuild()) Debug.LogError(problem);
        }

        /// <summary>The whole chain: bake the sheets, slice them, then build the Defs.</summary>
        public static List<string> BakeAndBuild() => StPetersSetPieceBaker.BakeSliceBuild(NmcFishPlantKit.Definition);

        /// <summary>Headless entry (-executeMethod): exit 1 on ANY problem.</summary>
        public static void BakeSliceBuildFromCommandLine()
        {
            int code = 1;
            try
            {
                var problems = BakeAndBuild();
                foreach (string problem in problems) Debug.LogError("[NmcFishPlantSetPieceBaker] " + problem);
                code = problems.Count == 0 ? 0 : 1;
                if (code == 0) Debug.Log($"[NmcFishPlantSetPieceBaker] baked, sliced and built {NmcFishPlantKit.Pieces.Count} pieces.");
            }
            catch (Exception ex) { Debug.LogError(ex); }
            EditorApplication.Exit(code);
        }
    }
}
