# Red Skies At Night on your iPhone

## Using the Windows export on a Mac

1. In Apple Developer ? Account ? Membership details, check **Individual or Organization** and the legal name. Check that the program is active and that you can manage identifiers and app records. Decide on a permanent, unique reverse-domain identifier for this game. Never reuse the other game's ID. Under Certificates, Identifiers & Profiles ? Identifiers ? + ? App IDs ? App, register **Red Skies At Night** with that explicit ID. In App Store Connect ? Apps ? + ? New App choose iOS, the same name, language, Bundle ID and a unique private SKU. If already done, use the same record.
2. Install a current full Xcode supported by the Mac, the phone?s iOS and Apple uploads. Open Xcode once, accept agreements, install the iOS platform and add the Apple account under Settings ? Accounts. On Windows, copy the **whole** `D:\hh-boxes\builds\iphone-test-1\` folder on a private drive to a writable local folder on the Mac. Keep Data, Libraries and Il2CppOutputProject beside the project. No Unity install is needed for this copy. Keep the debug information private.
3. Open **Unity-iPhone.xcodeproj**. Select the blue project ? TARGETS ? **Unity-iPhone** ? Signing & Capabilities ? All. Select the paid team and replace **com.example.redskiesatnight.trial** with your registered ID in every configuration. Check Build Settings ? Product Bundle Identifier if one configuration still differs. Leave UnityFramework alone. For a cable run use automatic development signing with the same team. Never agree to revoke or reset any certificate.
4. Unlock the iPhone and connect with a data cable. Trust the Mac, enable Developer Mode under Settings ? Privacy & Security if requested, restart and confirm. Choose the **Unity-iPhone** scheme and the phone at the top of Xcode. Press ? and wait through the first native compile. Open in landscape. Expect a person at the wharf ladder, a dory below and **Climb aboard**. A title screen means the wrong build. Stop in Xcode, then run from the phone unplugged.
5. Look at the first red issue in the Issue navigator and the expanded failed step in the Report navigator. For a launch failure open View ? Debug Area ? Activate Console and Window ? Devices and Simulators ? device logs. For a permission error after copying Windows files, restore execute permission only on the named build tool in the local copy. For signing errors check the team, registered phone and ID before changing anything. Save the error text without credentials.
6. Before uploading check Unity-iPhone ? Images.xcassets ? AppIcon. The Windows export has 120 and 180 pixel slots only. Supply a square opaque 1024 ? 1024 PNG in the iOS marketing slot, or select a single-size iOS app icon and drop it there. Check the app target?s Info.plist **CFBundleShortVersionString** and **CFBundleVersion**. The copy starts at **0.1.0 (1)**. Set a higher unused build than any uploaded for this version, including cloud builds. Verify the values in the archive.
7. Choose **Any iOS Device (arm64)** ? Product ? Archive. Window ? Organizer ? Archives ? Validate App, then Distribute App ? App Store Connect ? Upload. Check Apple Distribution signing for the correct team and an App Store profile matching the ID. Stop for any certificate replacement prompt. Follow delivery errors in Organizer, then check the processing status and email from Apple. Keep the archive and symbols for crash reports.

## Install from TestFlight

1. Sign into App Store Connect ? Apps ? Red Skies At Night ? TestFlight ? iOS. Match the version and build. Wait for processing. If processing fails, read Apple?s email. For Missing Compliance, answer the encryption questions for this actual binary with the person responsible for it. Supply any required beta information.
2. Under Internal Testing, add a group, add your own eligible App Store Connect user with access to this app, then add the processed build to the group. Stay internal. No public link or store submission is needed.
3. On the phone, install Apple?s TestFlight, accept the invitation with the invited account, then tap Install and Open. If missing, check the account, group, build assignment and iOS compatibility. If it exits, record the exact time, model and version, send TestFlight feedback and check the build?s Crashes tab. Never attach signing material.

## Thirty minutes on battery

Write down phone model ___, iOS ___, build ___, brightness ___, battery % ___, room temperature ___ and whether Low Power Mode is on ___. Start on a recent 8 GB iPhone. Take it off charge. Have a new player try **before reading the hints**. Mark any coaching as assisted.

- [ ] **0?5 min** Open twice. Each fresh launch starts at the wharf with a repaired dory. Rotate to both landscape directions. Check the notch and home bar, read wind direction and knots aloud at arm?s length and check that fingers leave the boat visible.
- [ ] **5?15 min** Board, find the oars, row a short way, steer both ways, brake while still pushing, return alongside, leave the oars and land without help. Note the first confusing label, drift, missed tap or stuck control. Look for missing water, flashing reflections and unreadable warning text. Record ?unseen? if the wind never rises. This scene may stay calm.
- [ ] **15?20 min** Take a call while moving. Return to the game. Check position, sound and controls, including that releasing both thumbs stops the old input. Lock and unlock once. A return to the starting wharf after an interruption is a failed resume. A deliberate force quit always starts this trial over.
- [ ] **20?25 min** Once ashore, take **Tavern walk**, enter the lit room and speak to someone. Check the doorway, small text and speech against scenery. Record whether you can still see the person you are addressing.
- [ ] **25?30 min** Repeat the busiest water view on the warm phone. Check responsiveness against minute one. Stop for a thermal alert or uncomfortable heat and record when. Save the battery reading, a screenshot of any fault and the time.

| Minute | Battery % | Cool / warm / hot | Smooth, stutters or dimming | FPS / 95th percentile ms if measured |
| --- | --- | --- | --- | --- |
| 0 | | | | |
| 10 | | | | |
| 20 | | | | |
| 30 | | | | |

**Hints after scoring.** Drag the left pad. Tap the named amber action on the right. Wait for the climb. If you see the ice box, step a little right on deck until the helm action appears. Push up and sideways to steer. Hold Brake, release, leave the oars, then push toward the ladder until Climb ashore appears. Keep close to the berth. Tavern walk is a once-only jump to the street at 8 pm. Walk up through the real door and approach the people inside. This trial has one region and no onward journey.

**Proceed** when a new player can board, steer, brake and land unaided, read the weather at arm?s length and resume after a call. Aim for sustained 30 fps with at least 95% of frames near 33 ms or faster, no prolonged slowdown, missing water or memory warnings. TestFlight alone has no frame counter here. Write ?unknown? for missing data. To certify speed and memory, have a tester record frame intervals, memory pressure and physical footprint on the phone with Instruments on a development-signed build. Check day, rough water and darkness with both reflection settings in a separate instrumented comparison. The phone trial has no weather or quality selector.

**Hold** if any check fails. For slow water try lighter mirrors and foam first. For an unmeasured check keep the decision open. Target peak footprint under 2.4 GB on an 8 GB phone and 1.8 GB on 6 GB. Before committing to release, add Nine Mile Creek and show that memory levels off over ten crossings.

**Decisions to keep** ? seller name and account, permanent bundle ID, and the oldest phone you will support. Test a 6 GB iPhone 14 class device before promising that floor. The export?s iOS 15 deployment setting alone does not establish a minimum phone.
