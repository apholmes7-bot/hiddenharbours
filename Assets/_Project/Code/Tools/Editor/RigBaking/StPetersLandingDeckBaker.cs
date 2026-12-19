using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>One fixed, weathered pier from the existing pass-two rig. No shared wharf asset is rewritten.</summary>
    public static class StPetersLandingDeckBaker
    {
        public const string Folder = "Assets/_Project/Art/Sprites/StPeters/SetPieces";
        public const string RecipePath = Folder + "/stpLandingDeck.bake.json";
        public const string SheetPath = Folder + "/stpLandingDeck.png";
        public const string HeightPath = Folder + "/stpLandingDeck_height.png";
        public const string ContractPath = Folder + "/stpLandingDeck.contract.json";
        public const string SpriteName = "stpLandingDeck";
        public const string RigFolder = "docs/art/rigs/wharf-rig-kit-v2/";

        /// <summary>One bake of the landing pier: its recipe and the four files it writes. The landing and its east
        /// extension are two bakes of the same rig and recipe schema.</summary>
        public sealed class Target
        {
            public string Key, RecipePath, SheetPath, HeightPath, ContractPath;
        }

        public static readonly Target Landing = new Target
        {
            Key = SpriteName, RecipePath = RecipePath, SheetPath = SheetPath, HeightPath = HeightPath, ContractPath = ContractPath,
        };

        /// <summary>The pier carried on east of the landing's head: the player's berth lies along its south face.</summary>
        public static readonly Target Extension = new Target
        {
            Key = "stpLandingDeckExtension",
            RecipePath = Folder + "/stpLandingDeckExtension.bake.json",
            SheetPath = Folder + "/stpLandingDeckExtension.png",
            HeightPath = Folder + "/stpLandingDeckExtension_height.png",
            ContractPath = Folder + "/stpLandingDeckExtension.contract.json",
        };
        public static readonly string[] Scripts =
        {
            "wharfRig2.geo.js", "wharfRig2.fam.js", "wharfRig2.verbs.js", "wharfRig2.js", "wharfRig2.kit.js",
        };

        [Serializable]
        public sealed class Recipe
        {
            public string schema, source, sourceSha256, family, season, stage;
            public float originX, originY, x0, length, bayLen, width, deckElevation, datumShift;
            public float tideRange, tide, wind, gust, time, cloud;
            public int bays, dir, frame, windDir, importSizeCap;
            public bool fittings, fixtures;
        }

        [Serializable] public sealed class BedPoint { public float x, y, z; }
        [Serializable] public sealed class BedTable { public BedPoint[] points; }
        [Serializable] public sealed class ScriptHash { public string path, sha256; }

        [Serializable]
        public sealed class MeasuredSurface
        {
            public float x, y, width, depth, datumX, datumY, datumElevation;
            public int northLipRow, southLipRow, westEndColumn, eastEndColumn;
            public float entryInset, standingInset, ladderInset, cleatInset, lampRootInset;
            public float basilEndInset, basilNorthInset, southPocketFromX, southPocketToX, southPocketY;
            public Vector2[] westConnector;
        }

        [Serializable]
        public sealed class Contract
        {
            public string schema = "hidden-harbours/stp-landing-deck@1";
            public string recipeSha256, albedoSha256, heightSha256;
            public string tideFinding = "The retained height channel clips the pier at the existing published sea level.";
            public int width, height, importSizeCap;
            public float pivotX, pivotY, pixelsPerUnit, originX, originY;
            public float heightMinRigZ, heightRange, datumShift;
            public MeasuredSurface surface;
            public ScriptHash[] scripts;
            public BedPoint[] bed;
        }

        public sealed class Pixels
        {
            public int Width, Height;
            public float PivotX, PivotY, PixelsPerUnit, HeightMinRigZ, HeightRange;
            public byte[] Albedo, HeightMap;
        }

        static string Abs(string path) => Path.Combine(RigCatalog.RepoRoot, path);
        public static Recipe ReadRecipe() => ReadRecipe(Landing);
        public static Contract ReadContract() => ReadContract(Landing);
        public static Recipe ReadRecipe(Target t) => JsonUtility.FromJson<Recipe>(File.ReadAllText(Abs(t.RecipePath)));
        public static Contract ReadContract(Target t) => JsonUtility.FromJson<Contract>(File.ReadAllText(Abs(t.ContractPath)));

        public static string Sha(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        static string N(float n) => n.ToString("R", CultureInfo.InvariantCulture);

        // These are the board's context options. Bed samples are measured from the game's terrain;
        // both script hosts receive the same immutable table, so the Node oracle can reproduce the bake.
        public static string DefineScript(Recipe r, string bedFunction) => DefineScript(Landing, r, bedFunction);

        public static string DefineScript(Target t, Recipe r, string bedFunction) =>
            "WharfRig2Kit.define('" + t.Key + "',{label:'Landing context',tideRange:" + N(r.tideRange) +
            ",bed:" + bedFunction + ",road:()=>false,mods:[{id:'pier',key:'" + r.family + "',at:[" +
            N(r.x0 + r.length / 2 - r.originX) + "," + N(r.originY) + "],rot:0,o:{bays:" + r.bays +
            ",bayLen:" + N(r.bayLen) + ",width:" + N(r.width) + ",deckZ:" + N(r.deckElevation + r.datumShift) +
            ",berths:[],fixtures:[],fittings:{ladders:false,tyres:false,cleats:false,bollards:false,rings:false,foam:false,panels:false},stage:'" +
            r.stage + "'}}]});";

        public static string FrameScript(Recipe r) => FrameScript(Landing, r);

        public static string FrameScript(Target t, Recipe r) =>
            "globalThis.__stpDeckFrame=WharfRig2.frame('harbour:" + t.Key + "',{dir:" + r.dir +
            ",tide:" + N(r.tide + r.datumShift) + ",frame:" + r.frame + ",wind:{w:" + N(r.wind) +
            ",gust:" + N(r.gust) + ",dir:" + r.windDir + "},season:'" + r.season + "',stage:'" + r.stage + "'});";

        public static void CheckRecipe(Recipe r)
        {
            if (r == null || r.schema != "hidden-harbours/stp-landing-deck-recipe@1" || r.family != "pier" ||
                r.fittings || r.fixtures || r.importSizeCap > StPetersSetPieceKit.ImportSizeCap ||
                r.importSizeCap < 1 || r.bays < 1 || r.length <= 0 || r.width <= 0 ||
                Math.Abs(r.bays * r.bayLen - r.length) > 0.001f)
                throw new InvalidOperationException("Landing recipe is not a fixed pier without fittings inside the set-piece import cap.");
        }

        public static void Install(IRigScriptHost host)
        {
            RigCatalog.InstallModule(host, RigCatalog.Get("wharfRig2Kit"));
            host.Execute(File.ReadAllText(Abs(StPetersSetPieceKit.KitFolder + "/lib/weatherSky.js")));
        }

        static BedPoint[] MeasureBed(IRigScriptHost host, Target t, Recipe recipe, ITidalTerrain terrain)
        {
            var distinct = new List<BedPoint>();
            var seen = new HashSet<(float, float)>();
            // Bed-dependent berth/structure checks may ask new points after the first model.
            // Discovery frames are discarded; only a frame with a complete measured table is baked.
            for (int pass = 0; pass < 8; pass++)
            {
                host.Execute("globalThis.__stpBedQueries=[];globalThis.__stpBed=" +
                    JsonUtility.ToJson(new BedTable { points = distinct.ToArray() }) + ";");
                host.Execute(DefineScript(t, recipe,
                    "(x,y)=>{__stpBedQueries.push({x:x,y:y});let best=null,d=Infinity;" +
                    "for(const p of __stpBed.points){const q=(x-p.x)**2+(y-p.y)**2;if(q<d){best=p;d=q;}}return best?best.z:0;}"));
                host.Execute(FrameScript(t, recipe));
                var table = JsonUtility.FromJson<BedTable>("{\"points\":" + host.EvaluateString("JSON.stringify(__stpBedQueries)") + "}");
                bool added = false;
                foreach (BedPoint point in table.points)
                {
                    if (!seen.Add((point.x, point.y))) continue;
                    point.z = terrain.ElevationAt(new Vector2(point.x + recipe.originX, point.y)) + recipe.datumShift;
                    distinct.Add(point); added = true;
                }
                if (!added) return distinct.ToArray();
            }
            throw new InvalidOperationException("Landing terrain queries did not stabilize within eight discovery frames.");
        }

        public static Pixels Render(IRigScriptHost host, Recipe recipe, BedPoint[] bed) => Render(host, Landing, recipe, bed);

        public static Pixels Render(IRigScriptHost host, Target t, Recipe recipe, BedPoint[] bed)
        {
            CheckRecipe(recipe);
            host.Execute("globalThis.__stpBed=" + JsonUtility.ToJson(new BedTable { points = bed }) + ";");
            host.Execute(DefineScript(t, recipe,
                "(x,y)=>{let best=null,d=Infinity;for(const p of __stpBed.points){const q=(x-p.x)**2+(y-p.y)**2;if(q<d){best=p;d=q;}}" +
                "if(!best||d>1e-8)throw Error('Landing bed query is not in the measured input table: '+x+','+y);return best.z;}"));
            host.Execute(FrameScript(t, recipe));
            host.Execute("globalThis.__stpDeckSky=WeatherSky.at({time:" + N(recipe.time) + ",cloud:" + N(recipe.cloud) + ",wind:" + N(recipe.wind) + "});");
            return new Pixels
            {
                Width = (int)host.EvaluateNumber("__stpDeckFrame.w"),
                Height = (int)host.EvaluateNumber("__stpDeckFrame.h"),
                PivotX = (float)host.EvaluateNumber("__stpDeckFrame.px"),
                PivotY = (float)host.EvaluateNumber("__stpDeckFrame.py"),
                PixelsPerUnit = (float)host.EvaluateNumber("__stpDeckFrame.ppu"),
                HeightMinRigZ = -3,
                HeightRange = recipe.tideRange + 3.5f,
                Albedo = host.EvaluateBytes("WharfRig2.relight(__stpDeckFrame,__stpDeckSky)"),
                HeightMap = host.EvaluateBytes("WharfRig2.view(__stpDeckFrame,'height')"),
            };
        }

        public static Contract Bake(ITidalTerrain terrain) => Bake(Landing, terrain);

        public static Contract Bake(Target t, ITidalTerrain terrain)
        {
            var recipe = ReadRecipe(t);
            CheckRecipe(recipe);
            using IRigScriptHost host = RigScriptHostFactory.Create();
            Install(host);
            BedPoint[] bed = MeasureBed(host, t, recipe, terrain);
            Pixels pixels = Render(host, t, recipe, bed);
            if (pixels.Width <= 0 || pixels.Height <= 0 || pixels.Width > recipe.importSizeCap || pixels.Height > recipe.importSizeCap ||
                pixels.Albedo.Length != pixels.Width * pixels.Height * 4 || pixels.HeightMap.Length != pixels.Albedo.Length)
                throw new InvalidOperationException("Landing pier frame exceeds its import cap or returned an incomplete channel.");
            WritePng(t.SheetPath, pixels.Albedo, pixels.Width, pixels.Height);
            WritePng(t.HeightPath, pixels.HeightMap, pixels.Width, pixels.Height);
            var hashes = new List<ScriptHash>();
            foreach (string script in Scripts)
                hashes.Add(new ScriptHash { path = RigFolder + script, sha256 = RigRecipe.Sha256OfSource(RigFolder + script) });
            string weather = StPetersSetPieceKit.KitFolder + "/lib/weatherSky.js";
            hashes.Add(new ScriptHash { path = weather, sha256 = RigRecipe.Sha256OfSource(weather) });
            var contract = new Contract
            {
                recipeSha256 = Sha(File.ReadAllBytes(Abs(t.RecipePath))), width = pixels.Width, height = pixels.Height,
                pivotX = pixels.PivotX, pivotY = pixels.PivotY, pixelsPerUnit = pixels.PixelsPerUnit,
                originX = recipe.originX,
                originY = recipe.originY - recipe.datumShift * (float)host.EvaluateNumber("WharfRig2.CE"),
                heightMinRigZ = pixels.HeightMinRigZ, heightRange = pixels.HeightRange, datumShift = recipe.datumShift,
                importSizeCap = recipe.importSizeCap, bed = bed, scripts = hashes.ToArray(),
                surface = File.Exists(Abs(t.ContractPath)) ? ReadContract(t).surface : CarriedSurface(t, recipe),
                albedoSha256 = Sha(pixels.Albedo), heightSha256 = Sha(pixels.HeightMap),
            };
            File.WriteAllText(Abs(t.ContractPath), JsonUtility.ToJson(contract, true) + "\n", new UTF8Encoding(false));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Import(t, contract);
            return contract;
        }

        /// <summary>
        /// A continuation's walking top: the landing's own measured surface (same width, same lips, same datum),
        /// carried along to the continuation's own x and length. Its pixel rows and columns are not re-measured;
        /// nothing reads them for a continuation.
        /// </summary>
        static MeasuredSurface CarriedSurface(Target t, Recipe recipe)
        {
            if (t == Landing) return null;
            MeasuredSurface s = JsonUtility.FromJson<MeasuredSurface>(JsonUtility.ToJson(ReadContract(Landing).surface));
            s.x = recipe.x0;
            s.width = recipe.length;
            s.westConnector = new Vector2[0];
            return s;
        }

        /// <summary>
        /// Picture-only rebake after a rig change that moves no geometry: renders with the contract's measured
        /// bed (no terrain needed), refuses if the frame, pivot or height channel moved, then rewrites only the
        /// albedo sheet, its hash and the script hashes. The .meta and importer settings stay as they are.
        /// </summary>
        public static Contract RebakeAlbedoFromContract()
        {
            var recipe = ReadRecipe();
            CheckRecipe(recipe);
            var contract = ReadContract();
            using IRigScriptHost host = RigScriptHostFactory.Create();
            Install(host);
            Pixels pixels = Render(host, recipe, contract.bed);
            if (pixels.Width != contract.width || pixels.Height != contract.height || pixels.PivotX != contract.pivotX ||
                pixels.PivotY != contract.pivotY || Sha(pixels.HeightMap) != contract.heightSha256)
                throw new InvalidOperationException("A picture-only rebake keeps the frame, pivot and height channel; they moved.");
            WritePng(SheetPath, pixels.Albedo, pixels.Width, pixels.Height);
            var hashes = new List<ScriptHash>();
            foreach (string script in Scripts)
                hashes.Add(new ScriptHash { path = RigFolder + script, sha256 = RigRecipe.Sha256OfSource(RigFolder + script) });
            string weather = StPetersSetPieceKit.KitFolder + "/lib/weatherSky.js";
            hashes.Add(new ScriptHash { path = weather, sha256 = RigRecipe.Sha256OfSource(weather) });
            contract.scripts = hashes.ToArray();
            contract.albedoSha256 = Sha(pixels.Albedo);
            File.WriteAllText(Abs(ContractPath), JsonUtility.ToJson(contract, true) + "\n", new UTF8Encoding(false));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return contract;
        }

        /// <summary>Batchmode entry: <c>-executeMethod ...StPetersLandingDeckBaker.RebakeAlbedoFromCommandLine</c>.</summary>
        public static void RebakeAlbedoFromCommandLine()
        {
            var c = RebakeAlbedoFromContract();
            Debug.Log("[StPetersLandingDeck] ALBEDO_REBAKED " + c.albedoSha256);
        }

        static void WritePng(string path, byte[] topDown, int width, int height)
        {
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int at = (y * width + x) * 4;
                pixels[(height - 1 - y) * width + x] = new Color32(topDown[at], topDown[at + 1], topDown[at + 2], topDown[at + 3]);
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            try
            {
                texture.SetPixels32(pixels); texture.Apply(false, false);
                File.WriteAllBytes(Abs(path), texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        public static void Import(Contract contract) => Import(Landing, contract);

        public static void Import(Target t, Contract contract)
        {
            foreach (string path in new[] { t.SheetPath, t.HeightPath })
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("No landing importer: " + path);
                bool height = path == t.HeightPath;
                importer.textureType = height ? TextureImporterType.Default : TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = contract.pixelsPerUnit;
                importer.spritePivot = new Vector2(contract.pivotX / contract.width, 1 - contract.pivotY / contract.height);
                importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.sRGBTexture = !height; importer.alphaIsTransparency = !height;
                importer.isReadable = true; importer.maxTextureSize = contract.importSizeCap;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
                var platform = importer.GetDefaultPlatformTextureSettings();
                platform.format = height ? TextureImporterFormat.R8 : TextureImporterFormat.RGBA32;
                platform.maxTextureSize = contract.importSizeCap; importer.SetPlatformTextureSettings(platform);
                importer.SaveAndReimport();
            }
        }
    }
}
