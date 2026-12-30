using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HiddenHarbours.Tools.Editor
{
    /// <summary>Local Win64 player entry point. The shell script owns the slot and packaging.</summary>
    public static class PlayerBuild
    {
        public const string DefaultProduct = "Red Skies At Night";
        public const string Company = "One More Minute Games";
        const string Version = "0.1";

        // Runtime region scenes in main's order. Greywick is a legacy town scene;
        // Greybox and SampleScene are prototypes. WestWater has no committed scene.
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/StPeters.unity",
            "Assets/_Project/Scenes/NineMileCreek.unity",
            "Assets/_Project/Scenes/RicePoint.unity",
            "Assets/_Project/Scenes/Cumberland.unity",
            "Assets/_Project/Scenes/EastWater.unity",
            "Assets/_Project/Scenes/SouthWater.unity",
            "Assets/_Project/Scenes/FinnigansLanding.unity"
        };

        [MenuItem("Hidden Harbours/Build/Windows Player (slot required)")]
        public static void BuildFromMenu()
        {
            string output = EditorUtility.OpenFolderPanel("Player output (outside the project)", "", "");
            if (string.IsNullOrEmpty(output)) return;
            Build(output, DefaultProduct, GitRevision("HEAD"), GitRevision("origin/main"), false, false, false);
        }

        /// <summary>Use with -executeMethod HiddenHarbours.Tools.Editor.PlayerBuild.BuildWindows.</summary>
        public static void BuildWindows()
        {
            var request = ParseArguments(System.Environment.GetCommandLineArgs());
            Build(request.Output, request.Product, request.Commit, request.MainCommit,
                request.Development, request.Lz4HC, request.Demo);
        }

        public sealed class BuildRequest
        {
            public string Output, Product, Commit, MainCommit;
            public bool Development, Lz4HC, Demo;
        }

        public static BuildRequest ParseArguments(string[] args)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));
            string compression = Argument(args, "-buildCompression", "None");
            if (compression != "None" && compression != "Lz4HC")
                throw new ArgumentException("-buildCompression must be None or Lz4HC.");
            return new BuildRequest
            {
                Output = Argument(args, "-buildOutput"),
                Product = Argument(args, "-buildProduct", DefaultProduct),
                Commit = Argument(args, "-buildCommit"),
                MainCommit = Argument(args, "-buildMainCommit"),
                Development = args.Contains("-buildDevelopment"),
                Lz4HC = compression == "Lz4HC",
                Demo = args.Contains("-buildDemo")
            };
        }

        public static string[] ScenePaths(bool demo) => demo ? DemoBuild.ScenePaths() : (string[])Scenes.Clone();

        static void Build(string output, string product, string commit, string mainCommit,
            bool development, bool lz4hc, bool demo)
        {
            string[] scenes = ScenePaths(demo);
            output = Path.GetFullPath(output);
            string buildRoot = Path.GetFullPath("C:/hh-builds").TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string demoRoot = Path.GetFullPath("D:/hh-boxes/builds") + Path.DirectorySeparatorChar;
            if (!output.StartsWith(buildRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                !(demo && output.StartsWith(demoRoot, StringComparison.OrdinalIgnoreCase)))
                throw new BuildFailedException("Player output must be under the private build root.");
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (output.Equals(project, StringComparison.OrdinalIgnoreCase) ||
                output.StartsWith(project + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Player output must be outside the project.");
            if (string.IsNullOrWhiteSpace(product) || product.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                product.EndsWith(".", StringComparison.Ordinal) || product.EndsWith(" ", StringComparison.Ordinal))
                throw new ArgumentException("The product must be a valid Windows file name.");
            if (!IsCommit(commit) || !IsCommit(mainCommit))
                throw new ArgumentException("Source and main commits must be full commit hashes.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Install Windows Mono build support for the pinned editor.");
            foreach (string scene in scenes)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                    throw new BuildFailedException("Missing player scene: " + scene);
            if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                throw new BuildFailedException("Use an empty output folder so stale player files cannot ship.");

            DemoBuildStage.CheckClean();
            if (!demo) EnsureRoadBake();
            EnsureCliffBake();
            Directory.CreateDirectory(output);
            string oldProduct = PlayerSettings.productName;
            string oldCompany = PlayerSettings.companyName;
            string oldVersion = PlayerSettings.bundleVersion;
            var target = NamedBuildTarget.Standalone;
            ScriptingImplementation oldBackend = PlayerSettings.GetScriptingBackend(target);
            try
            {
                PlayerSettings.productName = product;
                PlayerSettings.companyName = Company;
                PlayerSettings.bundleVersion = Version;
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.Mono2x);
                BuildOptions options = BuildOptions.DetailedBuildReport;
                if (development) options |= BuildOptions.Development;
                if (lz4hc) options |= BuildOptions.CompressWithLz4HC;
                string playerDirectory = demo ? Path.Combine(output, "Player") : output;
                Directory.CreateDirectory(playerDirectory);
                using var stage = demo ? new DemoBuildStage() : null;
                stage?.Prepare();
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    extraScriptingDefines = demo ? new[] { DemoBuild.ScriptingDefine } : Array.Empty<string>(),
                    locationPathName = Path.Combine(playerDirectory, product + ".exe"),
                    target = BuildTarget.StandaloneWindows64,
                    options = options
                });
                if (report == null) throw new BuildFailedException("No player build report was returned.");
                WriteReport(output, report, scenes);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Player build failed: " + report.summary.result);
                if (demo)
                {
                    DemoPayload.Verify(output, playerDirectory, product, report);
                    BuildLoadingCard(output, product);
                }
                File.WriteAllLines(Path.Combine(output, "build-info.txt"), new[]
                {
                    "main-commit: " + mainCommit,
                    "source-commit: " + commit,
                    "built-utc: " + DateTime.UtcNow.ToString("O"),
                    "editor: " + Application.unityVersion,
                    "configuration: " + (development ? "development" : "release"),
                    "demo: " + (demo ? "true" : "false"),
                    "target: Windows x64 / Mono",
                    "compression: " + (lz4hc ? "Lz4HC" : "None"),
                    "product: " + product,
                    "company: " + Company,
                    "version: " + Version
                }, new UTF8Encoding(false));
            }
            finally
            {
                PlayerSettings.productName = oldProduct;
                PlayerSettings.companyName = oldCompany;
                PlayerSettings.bundleVersion = oldVersion;
                PlayerSettings.SetScriptingBackend(target, oldBackend);
                // A rejected payload exits batch mode by exception, without the usual quit-time save.
                if (demo && Application.isBatchMode) AssetDatabase.SaveAssets();
            }
            Debug.Log("[player-build] Completed; product, company, version and backend restored.");
        }

        // The Windows demo must show feedback before Unity even loads Mono. Compile
        // the small desktop entry point with the Windows inbox .NET Framework tools.
        static void BuildLoadingCard(string output, string product)
        {
            string compiler = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Windows),
                "Microsoft.NET", "Framework64", "v4.0.30319", "csc.exe");
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "tools", "build", "DemoLoadingCard.cs"));
            if (!File.Exists(compiler) || !File.Exists(source))
                throw new BuildFailedException("Windows demo needs .NET Framework 4 csc and " + source);
            string exe = Path.Combine(output, product + ".exe");
            var start = new ProcessStartInfo(compiler,
                $"/nologo /target:winexe /platform:x64 /optimize+ /out:\"{exe}\" \"{source}\"")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
            };
            using var process = Process.Start(start);
            string diagnostics = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new BuildFailedException(diagnostics);
        }

        static void EnsureCliffBake()
        {
            // RigBaking has its own Editor assembly; do not couple Tools.Editor to its JS dependencies.
            Type baker = Type.GetType("HiddenHarbours.Tools.RigBaking.CliffBakeMenu, " +
                "HiddenHarbours.Tools.RigBaking.Editor", true);
            if (!System.Environment.GetCommandLineArgs().Contains("-buildReuseBakedAssets"))
                baker.GetMethod("EnsureBaked").Invoke(null, new object[] { null });
            if (!(bool)baker.GetProperty("IsBaked").GetValue(null))
                throw new BuildFailedException("The cliff face bake is incomplete.");
        }

        /// <summary>The baked street floors. Their pictures are never committed, so a build bakes them first.</summary>
        internal static readonly string[] RoadFloors =
        {
            "Assets/StreamingAssets/RoadFloor/NineMileCreek",
            "Assets/StreamingAssets/RoadFloor/FinnigansLanding",
        };

        static void EnsureRoadBake()
        {
            foreach (string root in RoadFloors)
                if (!File.Exists(Path.Combine(root, "RoadFloor.json")) ||
                    Directory.GetFiles(root, "*.png").Length == 0)
                    throw new BuildFailedException("Run tools/build/build-windows.ps1 to bake the road floor first: " + root);
                else
                {
                    string[] wrong = WrongRoadPictures(root);
                    if (wrong.Length > 0)
                        throw new BuildFailedException(wrong.Length + " road pictures are missing or from an older bake (" +
                            string.Join(", ", wrong.Take(5)) + "): bake the road floor again, " + root);
                }
        }

        /// <summary>The pictures the bake's record names that are not there, or do not hold the pixels it was written with.</summary>
        public static string[] WrongRoadPictures(string root)
        {
            var record = RoadFloorManifest.Parse(File.ReadAllText(Path.Combine(root, "RoadFloor.json")));
            return record.chunks.SelectMany(c => new[]
                {
                    (file: c.name + "_normal.png", want: c.sha256.normal), (file: c.name + "_light.png", want: c.sha256.light),
                    (file: c.name + "_detail.png", want: c.sha256.detail)
                })
                .AsParallel().AsOrdered().Where(p => PixelHash(Path.Combine(root, p.file)) != p.want).Select(p => p.file).ToArray();
        }

        /// <summary>The sha256 of a baked picture's pixels, rows top down, as the baker hashes them: it writes one IDAT with no row filter.</summary>
        static string PixelHash(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                byte[] file = File.ReadAllBytes(path);
                int Int(int at) => file[at] << 24 | file[at + 1] << 16 | file[at + 2] << 8 | file[at + 3];
                int width = Int(16), height = Int(20), at = 8;
                while (Encoding.ASCII.GetString(file, at + 4, 4) != "IDAT") at += Int(at) + 12;
                // Two bytes of zlib header, then the deflated rows, each behind its filter byte.
                using var rows = new BufferedStream(new DeflateStream(new MemoryStream(file, at + 10, Int(at) - 2), CompressionMode.Decompress), 1 << 16);
                var pixels = new byte[width * height * 4];
                for (int y = 0; y < height; y++)
                {
                    if (rows.ReadByte() != 0) return null;
                    for (int got = 0, n; got < width * 4; got += n)
                        if ((n = rows.Read(pixels, y * width * 4 + got, width * 4 - got)) <= 0) return null;
                }
                using var sha = SHA256.Create();
                return BitConverter.ToString(sha.ComputeHash(pixels)).Replace("-", "").ToLowerInvariant();
            }
            catch (Exception e) when (e is InvalidDataException || e is IndexOutOfRangeException || e is ArgumentException) { return null; }
        }

        static void WriteReport(string output, BuildReport report, string[] scenes)
        {
            var text = new StringBuilder();
            text.AppendLine("result: " + report.summary.result);
            text.AppendLine("bytes: " + report.summary.totalSize);
            text.AppendLine("seconds: " + report.summary.totalTime.TotalSeconds.ToString(
                "F3", System.Globalization.CultureInfo.InvariantCulture));
            text.AppendLine("errors: " + report.summary.totalErrors);
            text.AppendLine("warnings: " + report.summary.totalWarnings);
            text.AppendLine("scenes:");
            foreach (string scene in scenes) text.AppendLine(scene);
            text.AppendLine("largest packed assets (bytes, asset):");
            foreach (var asset in report.packedAssets.SelectMany(p => p.contents)
                .GroupBy(a => a.sourceAssetPath)
                .Select(g => new { Path = g.Key, Bytes = g.Aggregate(0UL, (sum, a) => sum + a.packedSize) })
                .OrderByDescending(a => a.Bytes).Take(20))
                text.AppendLine(asset.Bytes + "\t" + asset.Path);
            File.WriteAllText(Path.Combine(output, "build-report.txt"), text.ToString(), new UTF8Encoding(false));
        }

        static string Argument(string[] args, string key, string fallback = null)
        {
            int index = Array.IndexOf(args, key);
            if (index >= 0 && index + 1 < args.Length && !args[index + 1].StartsWith("-", StringComparison.Ordinal))
                return args[index + 1];
            if (index >= 0 || fallback == null) throw new ArgumentException("Missing value for " + key);
            return fallback;
        }

        static bool IsCommit(string value) => value != null && value.Length == 40 && value.All(Uri.IsHexDigit);

        static string GitRevision(string revision)
        {
            var start = new ProcessStartInfo("git", "rev-parse " + revision)
            {
                WorkingDirectory = Path.Combine(Application.dataPath, ".."),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            start.EnvironmentVariables["GIT_NO_LAZY_FETCH"] = "1";
            start.EnvironmentVariables["GIT_OPTIONAL_LOCKS"] = "0";
            using (Process process = Process.Start(start))
            {
                string value = process.StandardOutput.ReadToEnd().Trim();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0 || !IsCommit(value)) throw new BuildFailedException("git rev-parse: " + error);
                return value;
            }
        }
    }
}
