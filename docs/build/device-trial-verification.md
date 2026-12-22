# Repeating the St Peters device trial

## Keep the desktop build separate

Use Unity 6000.5.0f1 in a disposable working copy with LFS objects present. The ordinary build must have **no HH_DEVICE_TEST**. There is no persistent change to the scene list, input maps, quality configuration, campaign save schema, demo budget or desktop texture import settings. The device exporter temporarily sets player identity and iOS orientation, builds one scene with an extra scripting define and restores settings in finally. Check the working tree afterwards in case Unity upgraded unrelated serialized assets.

The trial starts on the south-facing extension ladder at 13 h. It uses an isolated device-test directory under the app?s persistent data path. It makes a new prepared session at each launch. The trial does not stream neighboring scenes. A virtual input device bridges the existing action maps and direct key consumers. The first helm selection releases the temporary berth restraint. A real phone still needs a focus-loss, rotation, notch and simultaneous-contact test.

## Export from Windows

Run in Windows PowerShell at the repository root, with Unity closed for this copy. Give each invocation a new absolute output directory. Keep the editor log outside the build folder. Replace the example identifier with the registered game ID before signing. Repeat with Win64 for the probe, changing the output folder and log. Inspect the first compiler or import error on failure.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.0f1\Editor\Unity.exe'
$env:DEVICE_OUTPUT = 'D:\Builds\StPeters-iOS-2'
$env:DEVICE_BUNDLE_ID = 'com.example.redskiesatnight.trial'
$env:DEVICE_BUILD = '2'
$log = Join-Path $env:TEMP 'stp-ios-export.log'
$argsList = '-batchmode -quit -projectPath "{0}" -buildTarget iOS -executeMethod HiddenHarbours.Tools.Editor.DeviceTrialBuild.Export -logFile "{1}"' -f $PWD.Path,$log
$process = Start-Process -FilePath $unity -ArgumentList $argsList -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode) { throw "Inspect $log" }
Select-String -Path $log -SimpleMatch '[Phone]'
```

Use a separate test shell for the Win64 probe. Set HH_TEST_RUN_SAVE to a scratch file path in a writable scratch directory for the test runner and diagnostic captures. The flagged player itself always opens its own trial sandbox. Set DEVICE_AUTORUN to journey and DEVICE_LEG to one value per launch. Use `-screen-width 1280 -screen-height 590 -screen-fullscreen 0 -popupwindow -force-d3d11` and a separate `-logFile` per run. Each invocation exits with 0 only if board, steer, brake, land, enter and talk succeeded. Search for the [Phone] leg, board and journey records. Measure cold startup separately.

| DEVICE_LEG | Full | Reduced |
| --- | --- | --- |
| Day | 0 | 1 |
| Controlled high wind | 2 | 3 |
| Night | 4 | 5 |

The first column of numbers uses hull reflection divisor 1 and the second uses 2. High wind uses the normal sea-state inverse at 0.83 in the Windows probe. The scene?s serialized wind profile otherwise capped the test near 11 knots. For ten minutes at the ladder, remove DEVICE_LEG and set DEVICE_AUTORUN to measure. This compares day, the windiest sampled daytime and night in pairs, reversing order on the second pass. Verify the rendered count against the sample count. A hidden player can skip presentation, so the probe renders its camera to a texture if required. A manual render excludes presentation and screen-space overlay draws. The intervals include the 30 fps limiter and CPU scheduling. They are unsuitable for estimating phone GPU time.

## Check desktop behavior

Switch this copy back with `-buildTarget Win64`. In batch test mode omit -quit and -executeMethod. Run DeviceWharfPlayTests both with D3D11 and with -nographics. Set DEVICE_PLATES to an empty directory only for the graphics run if captures are wanted. The test briefly changes the input system?s focus policy, loads St Peters and replays TouchState contacts at 30 simulation ticks per second. It must pass all six checks, with a nonzero test count. A camera readback converts overlay canvases for capture. Judge final text occlusion on the actual screen.

Run the input, HUD, shell boot and scene-load suites alongside the project guards. Check each class in the results. Compare Assets/Tests/EditMode/Fixtures/DemoContentBudget.json and ProjectSettings with the baseline. The closure guard measures the source graph. Its bytes do not represent an IPA, the Xcode directory or a loaded scene.
