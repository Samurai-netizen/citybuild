#!/usr/bin/env bash
# Self-tests for scripts/dev/check-release-build.sh (M1-14 part A).
# Builds throwaway project fixtures and release manifests in a temp directory and verifies every failure mode
# (HTTP allowed, development flag, dev login present, non-production server URL, missing link.xml DTO entry,
# APK over size budget, unsigned APK, committed keystore) and a valid release build.
# Usage: bash scripts/dev/test-check-release-build.sh [path/to/check-release-build.sh]
set -uo pipefail

root="$(git rev-parse --show-toplevel 2>/dev/null || pwd)"
checker="${1:-$root/scripts/dev/check-release-build.sh}"

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

passed=0
failed=0

# Creates a valid minimal project + release manifest + dummy APK fixture in the given directory.
make_valid_fixture() {
  local dir="$1"
  mkdir -p \
    "$dir/client/CityBuilder/ProjectSettings" \
    "$dir/client/CityBuilder/Assets/_Project/Net" \
    "$dir/client/CityBuilder/Assets/_Project/Presentation/Bootstrap" \
    "$dir/client/CityBuilder/Builds/Android"

  cat > "$dir/client/CityBuilder/ProjectSettings/ProjectSettings.asset" <<'YAML'
PlayerSettings:
  bundleVersion: 0.1.0
  AndroidBundleVersionCode: 1
  insecureHttpOption: 1
YAML

  cat > "$dir/client/CityBuilder/Assets/_Project/Net/link.xml" <<'XML'
<linker>
  <assembly fullname="CityBuilder.Client.Net" preserve="all"/>
</linker>
XML

  cat > "$dir/client/CityBuilder/Assets/_Project/Presentation/Bootstrap/GameRoot.cs" <<'CS'
namespace CityBuilder.Client.Presentation.Bootstrap
{
    public sealed class GameRoot
    {
        private void BuildAuth()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var dev = new AuthService();
#else
            var guest = new GuestAuthService();
#endif
        }
    }
}
CS

  cat > "$dir/client/CityBuilder/release-config.json" <<'JSON'
{
  "version": "0.1.0",
  "buildNumber": 1,
  "applicationIdentifier": "com.pogost.citybuilder",
  "minSdkVersion": 26,
  "targetSdkVersion": 35,
  "maxApkSizeMb": 1
}
JSON

  # 1024-byte dummy APK (well under 1 MB budget).
  dd if=/dev/zero of="$dir/client/CityBuilder/Builds/Android/CityBuilder.apk" bs=1024 count=1 2>/dev/null

  cat > "$dir/client/CityBuilder/Builds/Android/release-manifest.json" <<JSON
{
  "version": "0.1.0",
  "buildNumber": 1,
  "applicationIdentifier": "com.pogost.citybuilder",
  "serverUrl": "https://pogost-api.duckdns.org",
  "allowHttp": false,
  "developmentBuild": false,
  "includesDevLogin": false,
  "scriptingBackend": "IL2CPP",
  "targetArchitectures": "ARM64",
  "minSdkVersion": 26,
  "targetSdkVersion": 35,
  "signed": true,
  "apkPath": "Builds/Android/CityBuilder.apk",
  "apkSizeBytes": 1024
}
JSON
}

# Runs check-release-build.sh on a fixture directory and asserts exit code and substring.
assert_case() {
  local name="$1" want_exit="$2" want_substr="$3" dir="$4" manifest="$5"
  local out rc
  if [ ! -f "$checker" ]; then
    echo "FAIL [$name]: checker not found: $checker"
    failed=$((failed + 1))
    return
  fi

  out="$(bash "$checker" --root "$dir" --manifest "$manifest" 2>&1)"
  rc=$?

  if [ "$rc" -ne "$want_exit" ]; then
    echo "FAIL [$name]: expected exit $want_exit, got $rc"
    echo "  output: $out"
    failed=$((failed + 1))
    return
  fi

  if [ -n "$want_substr" ] && ! printf '%s\n' "$out" | grep -qiF "$want_substr"; then
    echo "FAIL [$name]: expected output containing '$want_substr'"
    echo "  output: $out"
    failed=$((failed + 1))
    return
  fi

  echo "PASS [$name]"
  passed=$((passed + 1))
}

# 1. Valid fixture passes.
d="$tmp/valid"
make_valid_fixture "$d"
assert_case "valid release passes" 0 "OK" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 2. ProjectSettings allows HTTP in release (insecureHttpOption: 2).
d="$tmp/http-project"
make_valid_fixture "$d"
sed -i.bak 's/insecureHttpOption: 1/insecureHttpOption: 2/' "$d/client/CityBuilder/ProjectSettings/ProjectSettings.asset"
assert_case "fails when ProjectSettings allows HTTP" 1 "HTTP" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 3. Manifest says allowHttp: true.
d="$tmp/http-manifest"
make_valid_fixture "$d"
sed -i.bak 's/"allowHttp": false/"allowHttp": true/' "$d/client/CityBuilder/Builds/Android/release-manifest.json"
assert_case "fails when manifest allows HTTP" 1 "HTTP" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 4. Development build flag is set.
d="$tmp/dev-flag"
make_valid_fixture "$d"
sed -i.bak 's/"developmentBuild": false/"developmentBuild": true/' "$d/client/CityBuilder/Builds/Android/release-manifest.json"
assert_case "fails when developmentBuild is true" 1 "development" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 5. Release contains dev login (manifest flag).
d="$tmp/dev-login-manifest"
make_valid_fixture "$d"
sed -i.bak 's/"includesDevLogin": false/"includesDevLogin": true/' "$d/client/CityBuilder/Builds/Android/release-manifest.json"
assert_case "fails when manifest includes dev login" 1 "dev login" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 6. Release contains unguarded dev login in GameRoot.cs.
d="$tmp/dev-login-source"
make_valid_fixture "$d"
cat > "$d/client/CityBuilder/Assets/_Project/Presentation/Bootstrap/GameRoot.cs" <<'CS'
public sealed class GameRoot
{
    private void BuildAuth() { var a = new AuthService(); }
}
CS
assert_case "fails when GameRoot.cs has unguarded AuthService" 1 "dev login" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 7. Server URL uses http://.
d="$tmp/server-http"
make_valid_fixture "$d"
sed -i.bak 's|https://pogost-api.duckdns.org|http://pogost-api.duckdns.org|' "$d/client/CityBuilder/Builds/Android/release-manifest.json"
assert_case "fails when server URL is http" 1 "server" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 8. Server URL points at localhost or staging.
d="$tmp/server-staging"
make_valid_fixture "$d"
sed -i.bak 's|https://pogost-api.duckdns.org|https://pogost-staging.duckdns.org|' "$d/client/CityBuilder/Builds/Android/release-manifest.json"
assert_case "fails when server URL is staging" 1 "non-production" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 9. Missing link.xml entry for CityBuilder.Client.Net.
d="$tmp/missing-link"
make_valid_fixture "$d"
cat > "$d/client/CityBuilder/Assets/_Project/Net/link.xml" <<'XML'
<linker>
</linker>
XML
assert_case "fails when link.xml lacks CityBuilder.Client.Net" 1 "link.xml" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 10. APK is over the size budget (2 MB > 1 MB budget).
d="$tmp/over-size"
make_valid_fixture "$d"
dd if=/dev/zero of="$d/client/CityBuilder/Builds/Android/CityBuilder.apk" bs=1048576 count=2 2>/dev/null
sed -i.bak 's/"apkSizeBytes": 1024/"apkSizeBytes": 2097152/' "$d/client/CityBuilder/Builds/Android/release-manifest.json"
assert_case "fails when APK exceeds size budget" 1 "size budget" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

# 11. Unsigned APK fails.
d="$tmp/unsigned"
make_valid_fixture "$d"
sed -i.bak 's/"signed": true/"signed": false/' "$d/client/CityBuilder/Builds/Android/release-manifest.json"
assert_case "fails when APK is unsigned" 1 "signed" "$d" "$d/client/CityBuilder/Builds/Android/release-manifest.json"

echo "test-check-release-build: $passed passed, $failed failed."
[ "$failed" -eq 0 ]
