using System;
using System.IO;
using HiddenHarbours.Vehicles;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the program out of the game's own St Peters. Lives in the project only while make.ps1 runs.</summary>
public static class BuildDirtLoopTest
{
    private const string Scene = "Assets/_Project/Scenes/StPeters.unity", Racing = "Assets/_Project/Data/Racing/", Sliding = "Assets/_Project/Data/Vehicles/Sliding/";
    private const string Here = "Assets/DirtLoopTestProgram/Resources";

    public static void Build()
    {
        string[] args = Environment.GetCommandLineArgs();
        string output = args[Array.IndexOf(args, "-programOutput") + 1];
        Directory.CreateDirectory(Here);
        AssetDatabase.Refresh();
        var choices = ScriptableObject.CreateInstance<DirtLoopChoices>();
        choices.Loop = Load<DirtLoopDef>("StPetersHeath");
        choices.Slides = System.Array.ConvertAll(new[] { "UtilityQuadSlide", "Trike200Slide", "Enduro250Slide" }, one => Load<VehicleSlideDef>(one, Sliding));
        choices.Jumps = System.Array.ConvertAll(new[] { "UtilityQuadJump", "Trike200Jump", "Enduro250Jump" }, one => Load<VehicleJumpDef>(one, "Assets/_Project/Data/Vehicles/Jumping/"));
        AssetDatabase.CreateAsset(choices, Here + "/" + DirtLoopChoices.Name + ".asset");
        AssetDatabase.SaveAssetIfDirty(choices);

        // make.ps1 keeps the settings file and puts it back, whatever happens here.
        PlayerSettings.companyName = "One More Minute Games";
        PlayerSettings.productName = DirtLoopTest.Product;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Path.Combine(output, DirtLoopTest.Product + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4HC
        });
        Debug.Log("[program] " + report.summary.result + ", " + report.summary.totalErrors + " errors, " + report.summary.totalSize + " bytes");
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("The program was not built.");
    }

    private static T Load<T>(string name, string folder = Racing) where T : UnityEngine.Object
    {
        var one = AssetDatabase.LoadAssetAtPath<T>(folder + name + ".asset");
        if (one == null) throw new BuildFailedException("Missing " + name);
        return one;
    }
}
