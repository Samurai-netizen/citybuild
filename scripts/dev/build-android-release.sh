#!/usr/bin/env bash
# Builds a signed Android release APK headless and verifies it with check-release-build.sh (M1-14 part A, docs/BUILD.md).
# Signing credentials and PROD_SERVER_URL come from environment variables and never enter the repository.
# Usage:
#   UNITY_EDITOR=<Unity program> \
#   PROD_SERVER_URL=https://<prod-domain> \
#   ANDROID_KEYSTORE_PATH=/path/to/release.keystore \
#   ANDROID_KEYSTORE_PASS=... \
#   ANDROID_KEY_ALIAS=... \
#   ANDROID_KEY_PASS=... \
#   bash scripts/dev/build-android-release.sh
# Exit code: 0 built and verified · 1 build or check failed · 2 missing setup or environment variable.
set -uo pipefail

root="$(git rev-parse --show-toplevel 2>/dev/null)" || { echo "build-android-release: run this inside the repository." >&2; exit 2; }
project="$root/client/CityBuilder"

# Checks that a required environment variable is non-empty.
require_env() {
  local name="$1"
  if [ -z "${!name:-}" ]; then
    echo "build-android-release: required environment variable $name is not set." >&2
    exit 2
  fi
}

require_env UNITY_EDITOR
require_env PROD_SERVER_URL
require_env ANDROID_KEYSTORE_PATH
require_env ANDROID_KEYSTORE_PASS
require_env ANDROID_KEY_ALIAS
require_env ANDROID_KEY_PASS

unity="$UNITY_EDITOR"
if [ -d "$unity" ] && [ -x "$unity/Contents/MacOS/Unity" ]; then
  unity="$unity/Contents/MacOS/Unity"
fi
if [ ! -f "$unity" ] || [ ! -x "$unity" ]; then
  echo "build-android-release: UNITY_EDITOR is not an executable file: $UNITY_EDITOR" >&2
  exit 2
fi

if [ ! -f "$ANDROID_KEYSTORE_PATH" ]; then
  echo "build-android-release: ANDROID_KEYSTORE_PATH file not found: $ANDROID_KEYSTORE_PATH" >&2
  exit 2
fi

mkdir -p "$project/Logs"
log="$project/Logs/build-android-release.log"
echo "build-android-release: building signed Android release APK (log: $log)"
"$unity" -batchmode -nographics -quit -projectPath "$project" -buildTarget Android \
  -executeMethod CityBuilder.Client.Editor.ReleaseBuild.BuildFromCommandLine -logFile "$log"
code=$?

grep -E "^ReleaseBuild:|error CS[0-9]+" "$log" | head -20
if [ "$code" -ne 0 ]; then
  echo "build-android-release: Unity build failed (exit $code); read $log." >&2
  exit 1
fi

manifest="$project/Builds/Android/release-manifest.json"
bash "$root/scripts/dev/check-release-build.sh" --manifest "$manifest"
check_rc=$?
if [ "$check_rc" -ne 0 ]; then
  echo "build-android-release: release check failed." >&2
  exit 1
fi

echo "build-android-release: done and verified ($project/Builds/Android/CityBuilder-release.apk)."
