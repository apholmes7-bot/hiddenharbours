using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace HiddenHarbours.Tools.Editor
{
    /// <summary>Check what Unity actually packed, including files outside the serialized asset graph.</summary>
    public static class DemoPayload
    {
        const string Project = "Assets/_Project/";

        // Player, island outboard offer, opening voyage, ambient fleet, Monique's working boat and the dinghy at the slip.
        static readonly string[] Fleet =
            { "Dory", "DoryOutboard", "CapeIslander", "Punt", "LobsterInshoreHardtopNorthumberland", "SailingDinghy" };

        // St Peters has serialized edge targets and visiting villagers. These are data, never scenes.
        static readonly HashSet<string> BoundaryData = new(StringComparer.Ordinal)
        {
            "Data/Regions/NineMileCreek.asset",
            "Data/Regions/WestWater.asset",
            "Data/Wind/Wind_NineMileCreek.asset",
            "Data/Regions/Crossings/StPetersNineMileCreekBar.asset",
            "Data/Regions/Passages/NineMileCreekStPetersEvening.asset",
            // The one for-sale sign there is, drawn for the mainland first; it stands beside the dinghy too.
            "Art/Sprites/Buildings/NineMileCreek/NmcProp_ForSaleSign.png"
        };

        static readonly string[] OtherRegions =
        {
            "NineMileCreek", "Nmc", "CoddleCove", "RicePoint", "Cumberland", "SouthWater", "WestWater",
            "Greywick", "DrowndedLands", "FundyRips", "Ironbound", "EastPoint", "Finnigan", "NewScotland"
        };

        static bool OutsideFleet(string path)
        {
            string file = Path.GetFileNameWithoutExtension(path);
            if (path.StartsWith("Art/Boats/", StringComparison.Ordinal))
                return !(file.StartsWith("Dory", StringComparison.Ordinal) || file == "Oar" ||
                         file.StartsWith("CapeIslanderIso", StringComparison.Ordinal) ||
                         file == "Punt" || file.StartsWith("PuntIso", StringComparison.Ordinal) ||
                         file == "PuntMotorLower-Basic" || file == "PuntMotorUpper-Basic");
            if (!path.StartsWith("Data/Boats/", StringComparison.Ordinal)) return false;
            switch (Path.GetDirectoryName(path).Replace('\\', '/'))
            {
                case "Data/Boats": return file != "StPetersAmbientFleet" && !Fleet.Contains(file);
                case "Data/Boats/FuelSpeed":
                    return !file.EndsWith("FuelSpeedCurve", StringComparison.Ordinal) &&
                           !Fleet.Any(h => file == h + "FuelSpeedProfile");
                case "Data/Boats/Voyages": return !Fleet.Any(h => file == "Voyage" + h);
                case "Data/Boats/DeckGear/PotStowage": return !Fleet.Any(h => file == h + "PotStowage");
                case "Data/Boats/HullMeshes": return !Fleet.Any(h => file == h + "IsoHullMesh");
                case "Data/Boats/Visuals":
                case "Data/Boats/Decks":
                case "Data/Boats/Interiors":
                    return file != "PuntIsoBasic" && !Fleet.Any(h => file == h + "Iso");
                default: return false;
            }
        }

        public static bool Excluded(string source)
        {
            if (string.IsNullOrEmpty(source)) return false;
            source = source.Replace('\\', '/');
            if (source.StartsWith("Assets/StreamingAssets/", StringComparison.Ordinal)) return true;
            if (source.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                return !DemoBuild.ScenePaths().Contains(source);
            if (!source.StartsWith(Project, StringComparison.Ordinal) || source.EndsWith(".cs", StringComparison.Ordinal))
                return false;
            string path = source.Substring(Project.Length);
            if (BoundaryData.Contains(path)) return false;
            if (path.StartsWith("Data/Resources/Catalog/Shipwright/", StringComparison.Ordinal))
                return path != "Data/Resources/Catalog/Shipwright/DamagedDoryOffer.asset" &&
                       path != "Data/Resources/Catalog/Shipwright/DoryOutboardOffer.asset";
            // One dash is seen in the demo: the outboard dory's, found through the index.
            if (path.StartsWith("Data/Resources/Boats/HelmDashes/", StringComparison.Ordinal))
                return path != "Data/Resources/Boats/HelmDashes/index.txt" &&
                       path != "Data/Resources/Boats/HelmDashes/HelmDashOutboardDory.asset";
            return OtherRegions.Any(r => path.IndexOf(r, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   path.StartsWith("Resources/BoatInteriorCells/", StringComparison.Ordinal) ||
                   path.StartsWith("Data/Resources/Catalog/Vehicles/", StringComparison.Ordinal) ||
                   path == "Resources/NpcTrawlFleet.asset" || OutsideFleet(path);
        }

        internal static void Verify(string output, string playerDirectory, string product, BuildReport report)
        {
            var files = report.packedAssets.SelectMany(p => p.contents)
                .Where(a => !string.IsNullOrEmpty(a.sourceAssetPath))
                .GroupBy(a => a.sourceAssetPath)
                .ToDictionary(g => g.Key, g => g.Aggregate(0UL, (sum, a) => sum + a.packedSize));
            string streaming = Path.Combine(playerDirectory, product + "_Data", "StreamingAssets");
            if (Directory.Exists(streaming))
                foreach (string file in Directory.EnumerateFiles(streaming, "*", SearchOption.AllDirectories))
                    files["Assets/StreamingAssets/" + file.Substring(streaming.Length + 1).Replace('\\', '/')] =
                        (ulong)new FileInfo(file).Length;
            var paths = files.Keys.OrderBy(p => p, StringComparer.Ordinal).ToArray();
            File.WriteAllLines(Path.Combine(output, "demo-payload.tsv"),
                paths.Select(p => files[p] + "\t" + p));
            if (!files.ContainsKey(Project + "Data/Boats/Dory.asset"))
                throw new BuildFailedException("Demo report lacks the dory. Check the packed asset report.");
            string[] leaks = paths.Where(Excluded).ToArray();
            if (leaks.Length > 0)
                throw new BuildFailedException("Outside demo payload:\n" + string.Join("\n", leaks));
        }
    }
}
