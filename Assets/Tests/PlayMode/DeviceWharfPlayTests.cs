#if UNITY_EDITOR
using System.Collections;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;

public class DeviceWharfPlayTests
{
    GameObject[] _before;
    SaveService _save;
    ISaveService _previous;
    string _path;
    float _delta;
    InputSettings _settings, _trialSettings;

    static GameObject[] Residents()
    {
        var probe = new GameObject("Trial probe");
        Object.DontDestroyOnLoad(probe);
        var scene = probe.scene;
        Object.DestroyImmediate(probe);
        return scene.GetRootGameObjects();
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.captureDeltaTime = _delta;
        if (_settings != null) InputSystem.settings = _settings;
        if (_trialSettings != null) Object.DestroyImmediate(_trialSettings);
        var region = SceneManager.GetSceneByName("StPeters");
        if (region.IsValid() && region.isLoaded)
        {
            SceneManager.SetActiveScene(SceneManager.CreateScene("After wharf trial"));
            yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(region);
        }
        foreach (var root in Residents())
            if (root != null && System.Array.IndexOf(_before, root) < 0) Object.DestroyImmediate(root);
        GameServices.Reset();
        if (_save != null && _path != null) _save.Open(_path);
        GameServices.Save = _previous;
        yield return null;
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator StartsAtWorkingLadder()
    {
        _before = Residents();
        _previous = GameServices.Save;
        _settings = InputSystem.settings;
        _trialSettings = Object.Instantiate(_settings);
        _trialSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        _trialSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = _trialSettings;
        _delta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 30f;
        _save = Object.FindAnyObjectByType<SaveService>();
        Assert.That(_save, Is.Not.Null);
        _path = _save.SavePath;
        Assert.AreEqual(System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable), _path);
        _save.Open(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(_path), "wharf.json"));
        GameServices.Save = _save;
        _save.PrepareDeviceRun();
        yield return SceneManager.LoadSceneAsync("StPeters", LoadSceneMode.Single);
        yield return null;
        ShellFlow.ContinueGame();
        var travel = Object.FindAnyObjectByType<RegionTravelCoordinator>();
        travel.StartDeviceRun();
        var controls = Object.FindAnyObjectByType<ControlSwitcher>();
        for (int i = 0; i < 16; ++i) yield return null;
        Debug.Log($"[Phone] {controls.Mode} board={controls.CanInteract()} reach={controls.WithinBoardReach()} player={GameServices.PlayerTransform.position} helm={controls.HelmWorldPosition}");
        Assert.That(controls.Mode, Is.EqualTo(ControlMode.OnFoot));
        if (System.Environment.GetEnvironmentVariable("DEVICE_PLATES") is string folder &&
            SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            DeviceRoute.Capture(System.IO.Path.Combine(folder, "before.png"));
            for (int i = 0; i < 6; ++i) yield return null;
        }
        var proof = travel.Trial(travel.AddThumbs());
        yield return proof.Run();
        Assert.IsTrue(proof.Boarded && proof.Steered && proof.Braked && proof.Landed && proof.Entered && proof.Talked);
    }
}
#endif
