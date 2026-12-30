#!/bin/bash
# Unity Build Automation pre-build script. Run BEFORE the editor starts in a clean,
# disposable macOS checkout. Never feed the resulting settings back into Git.
set +x
set -euo pipefail
if [[ ${DEVICE_CLOUD_TRIAL:-} != 1 ]]; then
    echo "This pre-build step requires an isolated iOS trial target." >&2
    exit 1
fi
root=$(cd "$(dirname "$0")/../.." && pwd)
cd "${PROJECT_DIRECTORY:-$root}"
python3 - <<'PY'
from pathlib import Path
from datetime import datetime, timezone, date
import os
import re

settings = Path("ProjectSettings/ProjectSettings.asset")
scenes = Path("ProjectSettings/EditorBuildSettings.asset")
version = Path("ProjectSettings/ProjectVersion.txt").read_text()
if not version.startswith("m_EditorVersion: 6000.5.0f1\n"):
    raise SystemExit("Review the player settings for the new editor before building.")
bundle = os.environ.get("DEVICE_BUNDLE_ID", "")
if not re.fullmatch(r"[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+){2,}", bundle) or bundle.lower().startswith("com.example."):
    raise SystemExit("Supply the game's registered explicit bundle ID.")
# Check all the imported roots for tiny, unresolved LFS pointers before invoking Unity.
for root in ["Assets", "Packages", "ProjectSettings"]:
    for path in Path(root).rglob("*"):
        if path.is_file() and path.stat().st_size < 1024:
            with path.open("rb") as f:
                if f.read(42).startswith(b"version https://git-lfs.github.com/spec/"):
                    raise SystemExit("Missing Git LFS content. Check the service account and checkout.")

def change(text, original, updated):
    if text.count(original) != 1:
        raise SystemExit("Expected a clean checkout and the reviewed Unity settings layout.")
    return text.replace(original, updated)

player = settings.read_text()
for key, value in {
    "companyName": "One More Minute Games",
    "productName": "Red Skies At Night",
    "bundleVersion": "0.1.0",
    "targetDevice": "0",
    "defaultScreenOrientation": "4",
    "allowedAutorotateToPortrait": "0",
    "allowedAutorotateToPortraitUpsideDown": "0",
    "allowedAutorotateToLandscapeLeft": "1",
    "allowedAutorotateToLandscapeRight": "1",
}.items():
    player, n = re.subn(r"^  " + key + r": .*?$", "  " + key + ": " + value, player, flags=re.M)
    if n != 1:
        raise SystemExit("Missing or ambiguous Unity field " + key)
player = change(player, "  applicationIdentifier:\n", "  applicationIdentifier:\n    iPhone: " + bundle + "\n")
player = change(player, "  scriptingDefineSymbols: {}", "  scriptingDefineSymbols:\n    iPhone: HH_DEVICE_TEST")
# One serial target, one start per UTC minute. All components fit Apple's 4.2.2 fields.
now = datetime.now(timezone.utc)
day = (now.date() - date(2020, 1, 1)).days + 1
if not 1 <= day <= 9999:
    raise SystemExit("Review the trial build number epoch.")
number = f"{day}.{now.hour}.{now.minute}"
player = change(player, "    iPhone: 0\n", f"    iPhone: {number}\n")

build = scenes.read_text()
start = build.index("  m_Scenes:\n")
end = build.index("  m_configObjects:", start)
scene = "Assets/_Project/Scenes/StPeters.unity"
entry = re.search(r"  - enabled: 1\n    path: " + re.escape(scene) + r"\n    guid: [0-9a-f]{32}\n", build[start:end])
if not entry or not Path(scene).is_file():
    raise SystemExit("The trial start scene is missing.")
build = build[:start] + "  m_Scenes:\n" + entry.group() + build[end:]
settings.write_text(player)
scenes.write_text(build)
print("Prepared Red Skies At Night for the single-scene iPhone trial.", "Build", number)
PY
