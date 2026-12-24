using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HiddenHarbours.Tools.Editor
{
    // Pass -buildTarget Win64 or iOS before Unity opens. This entry point must never
    // switch targets (domain reload) while temporarily overriding the product identity.
    public static class DeviceTrialBuild
    {
        public const string Placeholder = "com.example.redskiesatnight.trial";
        const string Scene = "Assets/_Project/Scenes/StPeters.unity";

        // Unity's unconfigured catalog has no marketing slot. Use the project's
        // dory on the trial ink colour until there is an approved store icon.
        [UnityEditor.Callbacks.PostProcessBuild(500)]
        public static void TrialIcons(BuildTarget target, string output)
        {
            if (target != BuildTarget.iOS ||
                (System.Environment.GetEnvironmentVariable("DEVICE_CLOUD_TRIAL") != "1" &&
                 output.Replace('\\', '/') != System.Environment.GetEnvironmentVariable("DEVICE_OUTPUT")?.Replace('\\', '/')))
                return;
            var catalog = Path.Combine(output, "Unity-iPhone/Images.xcassets/AppIcon.appiconset");
            var manifest = Path.Combine(catalog, "Contents.json");
            string json = File.ReadAllText(manifest);
            if (json.Contains("ios-marketing")) return;
            var source = new Texture2D(2, 2);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes("Assets/_Project/Art/Boats/Dory.png")))
                    throw new BuildFailedException("Check the dory image and Git LFS.");
                foreach (int size in new[] { 120, 180, 1024 })
                {
                    var icon = new Texture2D(size, size, TextureFormat.RGB24, false);
                    try
                    {
                        var pixels = new Color[size * size];
                        var sprite = source.GetPixels32();
                        var ink = new Color32(16, 38, 47, 255);
                        float scale = 1.25f * source.height / size;
                        for (int y = 0; y < size; ++y)
                        for (int x = 0; x < size; ++x)
                        {
                            int u = Mathf.FloorToInt((x + 0.5f - size / 2f) * scale + source.width / 2f);
                            int v = Mathf.FloorToInt((y + 0.5f - size / 2f) * scale + source.height / 2f);
                            Color32 p = u >= 0 && v >= 0 && u < source.width && v < source.height
                                ? sprite[v * source.width + u] : ink;
                            pixels[y * size + x] = Color32.Lerp(ink, p, p.a / 255f);
                        }
                        icon.SetPixels(pixels);
                        icon.Apply();
                        File.WriteAllBytes(Path.Combine(catalog, $"Icon-iPhone-{size}.png"), icon.EncodeToPNG());
                    }
                    finally { UnityEngine.Object.DestroyImmediate(icon); }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(source); }
            int start = json.IndexOf('[', json.IndexOf("\"images\"", StringComparison.Ordinal));
            if (start < 0) throw new BuildFailedException("Check the iOS app icon catalog.");
            File.WriteAllText(manifest, json.Insert(start + 1,
                @"{""filename"":""Icon-iPhone-1024.png"",""idiom"":""ios-marketing"",""size"":""1024x1024"",""scale"":""1x""},"));
        }

        public static void Export()
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            bool phone = target == BuildTarget.iOS;
            if (!phone && target != BuildTarget.StandaloneWindows64)
                throw new BuildFailedException("Select iOS or Win64.");
            string output = System.Environment.GetEnvironmentVariable("DEVICE_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output) ||
                (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any()))
                throw new BuildFailedException("Set DEVICE_OUTPUT to an empty absolute directory.");
            Directory.CreateDirectory(output);

            var ios = NamedBuildTarget.iOS;
            string company = PlayerSettings.companyName, product = PlayerSettings.productName;
            string version = PlayerSettings.bundleVersion, build = PlayerSettings.iOS.buildNumber;
            string identifier = PlayerSettings.GetApplicationIdentifier(ios);
            var family = PlayerSettings.iOS.targetDevice;
            var rotation = PlayerSettings.defaultInterfaceOrientation;
            bool portrait = PlayerSettings.allowedAutorotateToPortrait;
            bool inverted = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            bool left = PlayerSettings.allowedAutorotateToLandscapeLeft;
            bool right = PlayerSettings.allowedAutorotateToLandscapeRight;
            try
            {
                PlayerSettings.companyName = PlayerBuild.Company;
                PlayerSettings.productName = PlayerBuild.DefaultProduct;
                PlayerSettings.bundleVersion = "0.1.0";
                if (phone)
                {
                    PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
                    PlayerSettings.iOS.buildNumber = System.Environment.GetEnvironmentVariable("DEVICE_BUILD") ?? "1";
                    PlayerSettings.SetApplicationIdentifier(ios,
                        System.Environment.GetEnvironmentVariable("DEVICE_BUNDLE_ID") ?? Placeholder);
                    PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                    PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                    PlayerSettings.allowedAutorotateToLandscapeRight = true;
                    PlayerSettings.allowedAutorotateToPortrait = false;
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                }
                if (phone)
                {
                    const string page = "Assets/_Project/Art/Boats/Interiors/TankerIsoInterior0.png";
                    var sample = AssetDatabase.LoadAssetAtPath<Texture2D>(page);
                    if (sample != null)
                        Debug.Log($"[Phone] sample {page} {sample.width}x{sample.height} {sample.format}");
                }
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    extraScriptingDefines = new[] { "HH_DEVICE_TEST" },
                    locationPathName = phone ? output : Path.Combine(output, PlayerBuild.DefaultProduct + ".exe"),
                    target = target,
                    options = BuildOptions.DetailedBuildReport
                });
                if (report == null || report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Device trial failed. See the first compiler or import error.");
                ulong textures = 0;
                foreach (var entry in report.packedAssets.SelectMany(group => group.contents))
                    if (entry.type == typeof(Texture2D)) textures += entry.packedSize;
                Debug.Log($"[Phone] target={target} total={report.summary.totalSize} packedTextureBytes={textures}");
            }
            finally
            {
                PlayerSettings.companyName = company;
                PlayerSettings.productName = product;
                PlayerSettings.bundleVersion = version;
                if (phone)
                {
                    PlayerSettings.SetApplicationIdentifier(ios, identifier);
                    PlayerSettings.iOS.buildNumber = build;
                    PlayerSettings.iOS.targetDevice = family;
                    PlayerSettings.defaultInterfaceOrientation = rotation;
                    PlayerSettings.allowedAutorotateToPortrait = portrait;
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown = inverted;
                    PlayerSettings.allowedAutorotateToLandscapeLeft = left;
                    PlayerSettings.allowedAutorotateToLandscapeRight = right;
                }
            }
        }
    }
}
