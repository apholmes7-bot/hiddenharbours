# Red Skies At Night on your iPhone

## 1. Check the seller before creating anything

Open **developer.apple.com/account ? Membership details**. Check **Individual or Organization**, legal name, team and active membership. An individual?s legal name generally appears as seller. An organization generally lists its legal entity. Confirm the displayed seller in App Store Connect. If it is wrong, settle this with Apple before registering the game. A studio name typed into Unity does not change the seller.

**Never revoke or replace any existing certificate or key on this account. Another live app uses them. If Apple says the certificate limit is reached, stop and ask the account holder or Apple Developer Support. Do not revoke anything.** Keep every step separate from the live app?s identifiers and signing setup.

## 2. Use a cloud Mac first

Stay on Windows and use **Unity Build Automation** for the first internal test. Its hosted Mac can build the Unity project, compile the native code with Xcode, sign and export an iPhone installation package (.ipa). App Store Connect processes an uploaded package for TestFlight. The Windows Xcode folder alone cannot be installed on a phone.

Check current prices, failed-build charges, quotas, macOS and Xcode images, exact Unity editor availability, Unity licence eligibility, Git LFS transfer, disk space, build timeouts and secret masking before paying. Codemagic is another Unity build candidate. A hosted Mac with Xcode, such as a MacStadium machine, is an alternative for building the existing Xcode folder if the Unity version is unavailable. You would manage more of the signing and delivery there. No provider, plan or portal was checked online in this offline preparation.

The following terms came through the director?s research. I could not verify them offline.

- Unity Personal was said to include 100 standard Mac minutes ? as the director was told on 12-22, check before paying.
- Additional standard Mac time was quoted at about US$0.07 per minute ? as the director was told on 12-22, check before paying.
- Failed builds may consume minutes ? as the director was told on 12-22, check before paying.
- Codemagic?s Unity guide reportedly asks for a paid Plus or Pro licence ? as the director was told on 12-22, check before paying.

Use [Unity?s TestFlight upload article supplied by the director](https://support.unity.com/hc/en-us/articles/27576236407956) alongside this guide. I could not open it offline. The script names, output location, key staging, variable names, upload switch and timestamp here are specific to this project and may differ from the article. Confirm the current field names, supported Xcode image and availability of altool before paying. Unity Build Automation produces the signed package. This target needs a separate post-build step for TestFlight.

**Before spending minutes**, check that the exact revision exports locally with Unity 6000.5.0f1 and iOS support, without missing LFS files, compiler errors or import failures. The Windows export proves the Unity stage only. A clean checkout on a Mac still needs to import, compile native code, sign and pass Apple validation. Do not assume the simulator or Windows run proves those steps.

## 3. Register this game on the existing team

1. In **developer.apple.com/account** open **Certificates, Identifiers & Profiles ? Identifiers ? + ? App IDs ? App**. Choose **Explicit**. Use description **Red Skies At Night** and an unused permanent reverse-domain ID under a domain you control, for example `com.yourstudio.redskiesatnight` with your own prefix. Register it. Leave unrelated capabilities off. Copy the ID exactly. Never use the example or the live app?s ID.
2. In **appstoreconnect.apple.com ? Apps ? + ? New App**, select **iOS**, name **Red Skies At Night**, primary language, that Bundle ID and a unique private SKU, for example `RSAN-IOS-01` if unused. Choose access for the people who need it and Create. Use the same app for subsequent builds. Stop if the legal name, team or app does not match.
3. Keep all credentials in an encrypted location outside every repository, cloud-sync folder and build output. Store passwords in a password manager. Back up the signing files privately. **Never commit keys, certificates, passwords, API values, provisioning profiles, .p8, .key, .cer or .p12 files.** Never paste them in chat, scripts or logs. Only you enter them in the service?s protected signing or secret fields.

## 4. Make the certificate request on Windows

Use **Windows PowerShell 5.1** on a private Windows account. The commands below use the OpenSSL bundled with Git for Windows in its default location. If the check fails, locate the trusted OpenSSL installation and its configuration before continuing. Do not use a web converter. Run the blocks in the same session. Stop at any error. Type passwords only when OpenSSL prompts.

```powershell
$ErrorActionPreference = 'Stop'
$ssl = 'C:\Program Files\Git\mingw64\bin\openssl.exe'
$cnf = 'C:\Program Files\Git\mingw64\etc\ssl\openssl.cnf'
if (!(Test-Path -LiteralPath $ssl) -or !(Test-Path -LiteralPath $cnf)) { throw 'Check the OpenSSL installation' }
& $ssl version
if ($LASTEXITCODE) { throw 'OpenSSL did not start' }
$vault = Join-Path $env:LOCALAPPDATA 'RedSkiesSigning-01'
if (Test-Path -LiteralPath $vault) { throw 'Keep existing keys. Use a new empty folder name.' }
New-Item -ItemType Directory -Path $vault | Out-Null
Set-Location -LiteralPath $vault
& $ssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -aes-256-cbc -out distribution.key
if ($LASTEXITCODE) { throw 'Key creation failed' }
& $ssl req -new -sha256 -config $cnf -key distribution.key -out RedSkies.certSigningRequest
if ($LASTEXITCODE) { throw 'Request failed' }
& $ssl req -in RedSkies.certSigningRequest -verify -noout
if ($LASTEXITCODE) { throw 'Request did not verify' }
Invoke-Item -LiteralPath $vault
```

Choose a new strong private-key passphrase, confirm it and use it again for the request. Give your real country code, location, legal name or organization, a recognizable common name and account contact email. Leave optional challenge password and extra company fields blank. File Explorer opens the private folder.

## 5. Get Apple Distribution signing

1. In Apple Developer ? Certificates, Identifiers & Profiles ? **Certificates ? +**, choose **Apple Distribution** for App Store distribution. Upload only **RedSkies.certSigningRequest**. Download the new certificate. Put that new download in the open folder as **distribution.cer**. Turn on file extensions in Explorer first. Keep the private key on Windows.
2. Back in the same PowerShell window, convert the downloaded certificate and export the password-protected signing package. Confirm the printed team and dates before proceeding. Enter the original key passphrase, then set a separate nonempty export password twice. Verify with that export password. A key mismatch means this certificate and request do not belong together. Keep both intact and locate the correct download.

```powershell
if ((Test-Path .\distribution.pem) -or (Test-Path .\RedSkies.p12)) { throw 'Keep existing files. Check the signing folder.' }
& $ssl x509 -inform DER -in distribution.cer -out distribution.pem
if ($LASTEXITCODE) { throw 'Check the downloaded Apple certificate' }
& $ssl x509 -in distribution.pem -noout -subject -dates
if ($LASTEXITCODE) { throw 'Certificate inspection failed' }
& $ssl pkcs12 -export -inkey distribution.key -in distribution.pem -out RedSkies.p12 -name 'Red Skies At Night Distribution'
if ($LASTEXITCODE) { throw 'Signing export failed' }
& $ssl pkcs12 -in RedSkies.p12 -noout
if ($LASTEXITCODE) { throw 'Check the export password' }
```

3. Apple Developer ? Certificates, Identifiers & Profiles ? **Profiles ? + ? Distribution ? App Store Connect** (may be labeled App Store). Select the registered explicit ID and your new Apple Distribution certificate. Give it a unique name, generate and download the .mobileprovision into the private folder. Internal TestFlight uses this distribution profile. No device list is needed.
4. In Unity Build Automation ? Signing credentials add **new** iOS credentials dedicated to this target. Upload **RedSkies.p12**, its export password and the matching **.mobileprovision** to the protected signing fields. Keep the original .key and its passphrase out of the service. Stop if only plain-text fields are available.

## 6. Set up a manual Unity Build Automation target

1. Use a private reviewed copy of this branch after the project owner makes it available. This is a local branch until then. In Unity Dashboard open the project ? DevOps ? Build Automation, connect the repository read-only with access to its LFS objects and create a **manual**, trusted-branch-only iOS target. Disable pull-request builds and unrelated triggers. Only people trusted with the signing account may edit the branch or scripts run with secrets.
2. Choose repository root `.`. Include **Assets** with .meta files, **Packages** with its lockfile, **ProjectSettings**, **tools** and .gitattributes. Enable Git LFS checkout before Unity starts. The art must be real files. A tiny pointer headed ?version https://git-lfs.github.com/spec/v1? means stop and fix LFS permissions or quotas. Use a clean disposable checkout. Exclude Library, Temp, logs, local builds and all signing material.
3. Select **macOS**, Unity **6000.5.0f1** with iOS support, and Xcode with an Apple-accepted iOS SDK. Choose physical iPhone, IL2CPP, ARM64, Metal, release, both landscape orientations, development build off. Set your exact app identifier. Export a signed **App Store Connect** IPA using Apple Distribution and the matching App Store profile. Do not choose simulator, development, enterprise, ad hoc or an Xcode-project-only export.
4. Under advanced settings select the pre-build shell script **tools/build/prepare-ios-trial.sh** (before the editor starts, Python 3 required). The hosted builder runs it. Set target environment variables **DEVICE_CLOUD_TRIAL** to **1** and **DEVICE_BUNDLE_ID** to your registered ID. Keep Unity?s project scenes or list only **Assets/_Project/Scenes/StPeters.unity**. Leave the settings from the script intact. If the service replaces custom defines, set **HH_DEVICE_TEST** as the only extra define on this target. Never enable it for desktop builds.
5. The script checks for unresolved art, prepares this disposable checkout for **Red Skies At Night**, version **0.1.0**, and restricts the trial to St Peters. A normal Unity build without the hook can start the campaign. Check the pre-build success line and the actual output before delivery. The editor supplies temporary dory icons when the marketing slot is missing. Have the final icon approved before release. Archive the symbols privately.

6. Choose **tools/build/upload-testflight.sh** as the macOS **post-build** script, after IPA export. The two .sh files run on the hosted Mac. Use PowerShell only on Windows. The post-build step reads **UNITY_PLAYER_PATH** or accepts the absolute path to the .ipa or a directory containing exactly one .ipa as its first argument. Confirm the builder provides that path. Point it at the signed file if the service uses another layout. Do not enable shell tracing or environment dumps.
7. Use **one serial target** for this bundle and version. Disable service overrides of version and build number. The pre-build step numbers each build automatically as UTC day count since 1 January 2020 inclusive, hour and minute. Start at most once per UTC minute, including retries. Never resubmit an old archive. Check the logged three-part number against App Store Connect, including any manual uploads. If it is already used or lower, wait for a higher number and run a fresh build. No commit is needed.
8. First run with **DEVICE_UPLOAD** set to **0**, without API credentials. Trigger a clean manual build. Check the first failing stage in the dashboard. Missing assets point to LFS, compiler errors to the editor or plugins, signing errors to the team, ID, profile or certificate. If the script reports a wrong name, number or orientation, check for settings overrides. Require a signed IPA and the ?Checked Red Skies At Night? line before enabling delivery.

## 7. Add a new Team API key and upload

1. In **App Store Connect ? Users and Access ? Integrations ? App Store Connect API ? Team Keys**, request access through the account holder if needed. Create a **new** Team key named for this upload with **Developer** access if sufficient, or **App Manager** if required. Check the role?s access to other apps before granting it. Use the Team key, not a personal key or the Apple Developer team ID. Download the .p8 **once**, move it to the private folder and back it up encrypted immediately. Keep the **Key ID** and **Issuer ID** private.
2. In the target?s protected, masked environment variables add **ASC_KEY_ID** from Key ID and **ASC_ISSUER_ID** from Issuer ID. Never put their values into the repository or build arguments. To prepare **ASC_KEY_BASE64** turn off clipboard history, clipboard sync and clipboard managers first. In the same PowerShell window use the following. This copies the file?s bytes in Base64 without printing them. Base64 is as sensitive as the key itself.

```powershell
$keys = @(Get-ChildItem -LiteralPath $vault -Filter 'AuthKey_*.p8' -File)
if ($keys.Count -ne 1) { throw 'Use the one new Team key in this folder' }
Set-Clipboard -Value ([Convert]::ToBase64String([IO.File]::ReadAllBytes($keys[0].FullName)))
```

3. Paste once into **ASC_KEY_BASE64**, mark secret, save, then immediately clear the clipboard in PowerShell.

```powershell
Set-Clipboard -Value ' '
```

4. Confirm all three values are masked and unavailable to untrusted builds. If the service cannot guarantee this, leave delivery disabled. Set **DEVICE_UPLOAD** to **1** and start a new clean manual build. The script decodes the key in a temporary private directory, invokes **xcrun altool** on the builder, suppresses tool output and removes the key on exit. The service still needs to protect the environment and dispose of the machine.
5. Look for ?Upload accepted for processing?. If delivery fails, check the selected Xcode image, tool availability, role, key type, bundle ID and build history in App Store Connect before retrying. Never print the variables to troubleshoot. An accepted upload still needs Apple processing. Set **DEVICE_UPLOAD** back to **0** when finished.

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
