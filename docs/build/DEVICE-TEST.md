# Red Skies At Night on your iPhone

## 1. Check the seller before creating anything

Open **developer.apple.com/account ? Membership details**. Check **Individual or Organization**, legal name, team and active membership. An individual?s legal name generally appears as seller. An organization generally lists its legal entity. Confirm the displayed seller in App Store Connect. If it is wrong, settle this with Apple before registering the game. A studio name typed into Unity does not change the seller.

**Never revoke or replace any existing certificate or key on this account. Another live app uses them. If Apple says the certificate limit is reached, stop and ask the account holder or Apple Developer Support. Do not revoke anything.** Keep every step separate from the live app?s identifiers and signing setup.

## 2. Use a cloud Mac first

Stay on Windows and use **Unity Build Automation** for the first internal test. Its hosted Mac can build the Unity project, compile the native code with Xcode, sign and export an iPhone installation package (.ipa). App Store Connect processes an uploaded package for TestFlight. The Windows Xcode folder alone cannot be installed on a phone.

Check current prices, failed-build charges, quotas, macOS and Xcode images, exact Unity editor availability, Unity licence eligibility, Git LFS transfer, disk space, build timeouts and secret masking before paying. Codemagic is another Unity build candidate. A hosted Mac with Xcode, such as a MacStadium machine, is an alternative for building the existing Xcode folder if the Unity version is unavailable. You would manage more of the signing and delivery there. No provider, plan or portal was checked online in this offline preparation.

## Create the game?s own Apple entries

In Apple Developer ? Certificates, Identifiers & Profiles register an explicit App ID and request a new Apple Distribution certificate with a Windows OpenSSL certificate signing request. Use the same private key to package the downloaded certificate in a password-protected .p12. In Profiles create an App Store Connect distribution profile for that ID and certificate. Create a new iOS app in App Store Connect ? Apps with the same ID. Under Users and Access ? Integrations create a new Team API key for delivery. Keep credentials in the service?s signing and secret stores only. Never commit any certificates, keys, profiles or passwords. Upload the signed IPA from the Mac builder to App Store Connect and then follow the internal installation steps.

## What the cloud Mac needs

1. Use a private reviewed copy of this branch after the project owner makes it available. This is a local branch until then. In Unity Dashboard open the project ? DevOps ? Build Automation, connect the repository read-only with access to its LFS objects and create a **manual**, trusted-branch-only iOS target. Disable pull-request builds and unrelated triggers. Only people trusted with the signing account may edit the branch or scripts run with secrets.
2. Choose repository root `.`. Include **Assets** with .meta files, **Packages** with its lockfile, **ProjectSettings**, **tools** and .gitattributes. Enable Git LFS checkout before Unity starts. The art must be real files. A tiny pointer headed ?version https://git-lfs.github.com/spec/v1? means stop and fix LFS permissions or quotas. Use a clean disposable checkout. Exclude Library, Temp, logs, local builds and all signing material.
3. Select **macOS**, Unity **6000.5.0f1** with iOS support, and Xcode with an Apple-accepted iOS SDK. Choose physical iPhone, IL2CPP, ARM64, Metal, release, both landscape orientations, development build off. Set your exact app identifier. Export a signed **App Store Connect** IPA using Apple Distribution and the matching App Store profile. Do not choose simulator, development, enterprise, ad hoc or an Xcode-project-only export.
4. Under advanced settings select the pre-build shell script **tools/build/prepare-ios-trial.sh** (before the editor starts, Python 3 required). The hosted builder runs it. Set target environment variables **DEVICE_CLOUD_TRIAL** to **1** and **DEVICE_BUNDLE_ID** to your registered ID. Keep Unity?s project scenes or list only **Assets/_Project/Scenes/StPeters.unity**. Leave the settings from the script intact. If the service replaces custom defines, set **HH_DEVICE_TEST** as the only extra define on this target. Never enable it for desktop builds.
5. The script checks for unresolved art, prepares this disposable checkout for **Red Skies At Night**, version **0.1.0**, and restricts the trial to St Peters. A normal Unity build without the hook can start the campaign. Check the pre-build success line and the actual output before delivery. The editor supplies temporary dory icons when the marketing slot is missing. Have the final icon approved before release. Archive the symbols privately.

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

## When borrowing or buying a Mac makes sense

Borrow one for native debugging, Instruments, heat and memory diagnosis if the cloud build fails or play is rough. Buy only if repeated hands-on testing justifies it. Before buying used, check the exact model against Apple?s current macOS and Xcode support, the required submission SDK, phone compatibility, free storage for Xcode plus build intermediates, RAM, cables and return terms. Prefer recent Apple silicon. Require Activation Lock removed, no remote management enrollment and a successful clean setup. On borrowed hardware use your own local user, remove your account and local signing material afterwards and never revoke a shared certificate.

## Using the Windows export on a Mac

1. In Apple Developer ? Account ? Membership details, check **Individual or Organization** and the legal name. Check that the program is active and that you can manage identifiers and app records. Decide on a permanent, unique reverse-domain identifier for this game. Never reuse the other game's ID. Under Certificates, Identifiers & Profiles ? Identifiers ? + ? App IDs ? App, register **Red Skies At Night** with that explicit ID. In App Store Connect ? Apps ? + ? New App choose iOS, the same name, language, Bundle ID and a unique private SKU. If already done, use the same record.
2. Install a current full Xcode supported by the Mac, the phone?s iOS and Apple uploads. Open Xcode once, accept agreements, install the iOS platform and add the Apple account under Settings ? Accounts. On Windows, copy the **whole** `D:\hh-boxes\builds\iphone-test-1\` folder on a private drive to a writable local folder on the Mac. Keep Data, Libraries and Il2CppOutputProject beside the project. No Unity install is needed for this copy. Keep the debug information private.
3. Open **Unity-iPhone.xcodeproj**. Select the blue project ? TARGETS ? **Unity-iPhone** ? Signing & Capabilities ? All. Select the paid team and replace **com.example.redskiesatnight.trial** with your registered ID in every configuration. Check Build Settings ? Product Bundle Identifier if one configuration still differs. Leave UnityFramework alone. For a cable run use automatic development signing with the same team. Never agree to revoke or reset any certificate.
4. Unlock the iPhone and connect with a data cable. Trust the Mac, enable Developer Mode under Settings ? Privacy & Security if requested, restart and confirm. Choose the **Unity-iPhone** scheme and the phone at the top of Xcode. Press ? and wait through the first native compile. Open in landscape. Expect a person at the wharf ladder, a dory below and **Climb aboard**. A title screen means the wrong build. Stop in Xcode, then run from the phone unplugged.
5. Look at the first red issue in the Issue navigator and the expanded failed step in the Report navigator. For a launch failure open View ? Debug Area ? Activate Console and Window ? Devices and Simulators ? device logs. For a permission error after copying Windows files, restore execute permission only on the named build tool in the local copy. For signing errors check the team, registered phone and ID before changing anything. Save the error text without credentials.
6. Before uploading check Unity-iPhone ? Images.xcassets ? AppIcon. Check for the 120, 180 and 1024 pixel entries. If the large one is absent, supply a square opaque 1024 ? 1024 PNG in the iOS marketing slot, or select a single-size iOS app icon and drop it there. Check the app target?s Info.plist **CFBundleShortVersionString** and **CFBundleVersion**. The copy starts at **0.1.0 (1)**. Set a higher unused build than any uploaded for this version, including cloud builds. Verify the values in the archive.
7. Choose **Any iOS Device (arm64)** ? Product ? Archive. Window ? Organizer ? Archives ? Validate App, then Distribute App ? App Store Connect ? Upload. Check Apple Distribution signing for the correct team and an App Store profile matching the ID. Stop for any certificate replacement prompt. Follow delivery errors in Organizer, then check the processing status and email from Apple. Keep the archive and symbols for crash reports.
