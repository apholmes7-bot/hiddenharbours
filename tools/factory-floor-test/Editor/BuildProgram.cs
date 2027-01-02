using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the one scene of the copied project. Lives only in that project.</summary>
public static class BuildProgram
{
    private const string Scene = "Assets/Tests/Scenes/FactoryGreyFloor.unity";

    public static void Build()
    {
        string[] args = Environment.GetCommandLineArgs();
        string output = args[Array.IndexOf(args, "-programOutput") + 1];
        PlayerSettings.SetPreloadedAssets(Array.Empty<UnityEngine.Object>());
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Standalone, "");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        QualitySettings.vSyncCount = 1;
        // Version 12 takes 7 to 26 seconds to open its window here, version 11 about one.
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Path.Combine(output, PlayerSettings.productName + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4HC
        });
        Debug.Log("[program] " + report.summary.result + ", " + report.summary.totalErrors + " errors, " + report.summary.totalSize + " bytes");
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("The program was not built.");
    }
}
