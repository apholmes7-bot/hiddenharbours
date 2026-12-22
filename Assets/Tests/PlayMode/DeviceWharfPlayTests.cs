#if UNITY_EDITOR
using System.Collections;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class DeviceWharfPlayTests
{
    [UnityTest, Timeout(300000)]
    public IEnumerator StartsAtWorkingLadder()
    {
        var save = (SaveService)GameServices.Save;
        Assert.That(save, Is.Not.Null);
        save.PrepareDeviceRun();
        yield return SceneManager.LoadSceneAsync("StPeters", LoadSceneMode.Single);
        yield return null;
        ShellFlow.ContinueGame();
        var travel = Object.FindAnyObjectByType<RegionTravelCoordinator>();
        travel.StartDeviceRun();
        var controls = Object.FindAnyObjectByType<ControlSwitcher>();
        for (int i = 0; i < 16; ++i) yield return null;
        Debug.Log($"[Phone] {controls.Mode} board={controls.CanInteract()} reach={controls.WithinBoardReach()} player={GameServices.PlayerTransform.position} helm={controls.HelmWorldPosition}");
        Assert.That(controls.Mode, Is.EqualTo(ControlMode.OnFoot));
        Assert.That(controls.CanInteract(), Is.True);
    }
}
#endif
