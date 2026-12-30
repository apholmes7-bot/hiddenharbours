#!/bin/bash
# Unity Build Automation macOS post-build step. Never enable shell tracing,
# print the environment, or stream altool diagnostics into shared build logs.
set +x
set -euo pipefail
umask 077
fail() { printf '%s\n' "$1" >&2; exit 1; }

[[ ${DEVICE_CLOUD_TRIAL:-} == 1 ]] || fail "Wrong target. Delivery stopped."
# Do not propagate the API material to child processes.
export -n ASC_KEY_BASE64 ASC_KEY_ID ASC_ISSUER_ID
output=${UNITY_PLAYER_PATH:-${1:-}}
[[ -n $output ]] || fail "Provide the signed IPA path or its output directory."
if [[ -d $output ]]; then
    shopt -s nullglob
    candidates=("$output"/*.ipa)
    [[ ${#candidates[@]} == 1 ]] || fail "Expected exactly one signed IPA in the output directory."
    output=${candidates[0]}
fi
[[ -f $output && $output == *.ipa ]] || fail "No signed .ipa found. Check the export settings."

# Refuse an unrelated archive even if the target points at a stale product.
python3 - "$output" <<'PY'
import os, re, sys, plistlib, zipfile
with zipfile.ZipFile(sys.argv[1]) as ipa:
    paths = [p for p in ipa.namelist() if re.fullmatch(r"Payload/[^/]+\.app/Info\.plist", p)]
    if len(paths) != 1:
        raise SystemExit("Expected one iPhone app.")
    info = plistlib.loads(ipa.read(paths[0]))
    bundle = os.environ.get("DEVICE_BUNDLE_ID", "")
    number = info.get("CFBundleVersion", "")
    if not (bundle and not bundle.lower().startswith("com.example.") and
            info.get("CFBundleIdentifier") == bundle and
            info.get("CFBundleDisplayName") == "Red Skies At Night" and
            info.get("CFBundleShortVersionString") == "0.1.0" and
            re.fullmatch(r"[1-9][0-9]{0,3}\.[0-9]{1,2}\.[0-9]{1,2}", number) and
            set(info.get("UISupportedInterfaceOrientations", [])) ==
            {"UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight"}):
        raise SystemExit("Check the archive identity, build number and landscape settings.")
    print("Checked Red Skies At Night 0.1.0 build", number)
PY
if [[ ${DEVICE_UPLOAD:-0} != 1 ]]; then
    echo "Upload disabled. Review the signed archive before enabling delivery."
    exit 0
fi
[[ ${ASC_KEY_ID:-} =~ ^[A-Za-z0-9]+$ && ${ASC_ISSUER_ID:-} =~ ^[A-Fa-f0-9-]+$ && -n ${ASC_KEY_BASE64:-} ]] ||
    fail "Missing or invalid team API credentials."
command -v xcrun >/dev/null || fail "Use a macOS builder with Xcode."
keydir=$(mktemp -d "${TMPDIR:-/tmp}/trial-upload.XXXXXXXX")
keyfile="$keydir/AuthKey_${ASC_KEY_ID}.p8"
cleanup() {
    rm -f -- "$keyfile" 2>/dev/null || :
    rmdir "$keydir" 2>/dev/null || :
}
trap cleanup EXIT
trap 'exit 1' HUP INT TERM
# macOS base64 decodes with -D. Keep the file outside checkout and artifacts.
if ! { printf '%s' "$ASC_KEY_BASE64" | /usr/bin/base64 -D >"$keyfile"; } 2>/dev/null; then
    fail "Could not decode the team API key."
fi
unset ASC_KEY_BASE64
grep -q '^-----BEGIN PRIVATE KEY-----' "$keyfile" 2>/dev/null || fail "Expected a team API private key."
export API_PRIVATE_KEYS_DIR="$keydir"
if ! xcrun altool --upload-app --type ios --file "$output" \
    --apiKey "$ASC_KEY_ID" --apiIssuer "$ASC_ISSUER_ID" >/dev/null 2>&1; then
    fail "Upload failed. Check Xcode tooling, key access, signing and App Store Connect build history."
fi
echo "Upload accepted for processing. Check the build in App Store Connect."
