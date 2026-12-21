#!/usr/bin/env bash
# Validates the Android release build configuration and optional built release manifest (M1-14 part A, docs/BUILD.md).
# Fails when HTTP is allowed in release, Development flag is set, dev login is present, server URL is non-production,
# link.xml lacks DTO assembly preservation, APK exceeds size budget, APK is unsigned, or a keystore is tracked in git.
# Usage: bash scripts/dev/check-release-build.sh [--root <repo-root>] [--manifest <release-manifest.json>]
# Exit code: 0 all checks pass · 1 one or more checks failed · 2 bad arguments.
set -uo pipefail

repo_root="$(git rev-parse --show-toplevel 2>/dev/null || pwd)"
manifest_path=""

while [ $# -gt 0 ]; do
  case "$1" in
    --root)
      repo_root="${2:-}"
      shift 2
      ;;
    --manifest)
      manifest_path="${2:-}"
      shift 2
      ;;
    *)
      echo "Usage: bash scripts/dev/check-release-build.sh [--root <repo-root>] [--manifest <release-manifest.json>]" >&2
      exit 2
      ;;
  esac
done

if [ -z "$repo_root" ] || [ ! -d "$repo_root" ]; then
  echo "check-release-build: root directory not found: $repo_root" >&2
  exit 2
fi

# Runs all static and manifest release checks in Python and prints one line per error.
run_checks() {
  python3 - "$repo_root" "$manifest_path" <<'PY'
import json
import os
import re
import subprocess
import sys
from urllib.parse import urlparse

root = sys.argv[1]
manifest_arg = sys.argv[2]
unity_dir = os.path.join(root, "client", "CityBuilder")
errors = []

def fail(msg):
    errors.append(msg)

# 1. Static check: ProjectSettings.asset must not allow HTTP in release builds (insecureHttpOption: 2 = AlwaysAllowed).
ps_path = os.path.join(unity_dir, "ProjectSettings", "ProjectSettings.asset")
if not os.path.isfile(ps_path):
    fail(f"missing ProjectSettings.asset at {ps_path}")
else:
    with open(ps_path, "r", encoding="utf-8") as f:
        ps_text = f.read()
    m = re.search(r"^\s*insecureHttpOption:\s*(\d+)\s*$", ps_text, re.MULTILINE)
    if not m:
        fail("ProjectSettings.asset does not declare insecureHttpOption (cannot verify HTTP guard)")
    elif int(m.group(1)) not in (0, 1):
        fail(f"release configuration allows HTTP: ProjectSettings insecureHttpOption={m.group(1)} (must be 0 or 1)")

# 2. Static check: link.xml must preserve CityBuilder.Client.Net (DTOs read by Newtonsoft via reflection).
link_path = os.path.join(unity_dir, "Assets", "_Project", "Net", "link.xml")
if not os.path.isfile(link_path):
    fail(f"missing link.xml at {link_path}")
else:
    with open(link_path, "r", encoding="utf-8") as f:
        link_text = f.read()
    if '<assembly fullname="CityBuilder.Client.Net" preserve="all"/>' not in link_text:
        fail("link.xml lacks required DTO preservation entry for CityBuilder.Client.Net")

# 3. Static check: GameRoot.cs must guard dev login (AuthService) behind UNITY_EDITOR || DEVELOPMENT_BUILD.
gameroot_path = os.path.join(unity_dir, "Assets", "_Project", "Presentation", "Bootstrap", "GameRoot.cs")
if not os.path.isfile(gameroot_path):
    fail(f"missing GameRoot.cs at {gameroot_path}")
else:
    with open(gameroot_path, "r", encoding="utf-8") as f:
        lines = f.readlines()
    depth = 0
    dev_guard_depths = []
    for idx, line in enumerate(lines, start=1):
        stripped = line.strip()
        if stripped.startswith("#if "):
            depth += 1
            if "DEVELOPMENT_BUILD" in stripped or "UNITY_EDITOR" in stripped:
                dev_guard_depths.append(depth)
        elif stripped.startswith("#elif "):
            if dev_guard_depths and dev_guard_depths[-1] == depth:
                dev_guard_depths.pop()
            if "DEVELOPMENT_BUILD" in stripped or "UNITY_EDITOR" in stripped:
                dev_guard_depths.append(depth)
        elif stripped.startswith("#else"):
            if dev_guard_depths and dev_guard_depths[-1] == depth:
                dev_guard_depths.pop()
        elif stripped.startswith("#endif"):
            if dev_guard_depths and dev_guard_depths[-1] == depth:
                dev_guard_depths.pop()
            depth = max(0, depth - 1)
        elif "new AuthService(" in stripped and not dev_guard_depths:
            fail(f"GameRoot.cs:{idx} constructs AuthService (dev login) outside #if UNITY_EDITOR || DEVELOPMENT_BUILD")

# 4. Static check: release-config.json single source of truth.
cfg_path = os.path.join(unity_dir, "release-config.json")
cfg = None
if not os.path.isfile(cfg_path):
    fail(f"missing release-config.json at {cfg_path}")
else:
    try:
        with open(cfg_path, "r", encoding="utf-8") as f:
            cfg = json.load(f)
    except Exception as exc:
        fail(f"invalid release-config.json: {exc}")

if isinstance(cfg, dict):
    ver = str(cfg.get("version", "")).strip()
    if not re.match(r"^\d+\.\d+\.\d+$", ver):
        fail(f"release-config.json version '{ver}' must be semver MAJOR.MINOR.PATCH")
    build_num = cfg.get("buildNumber")
    if not isinstance(build_num, int) or build_num < 1:
        fail(f"release-config.json buildNumber '{build_num}' must be an integer >= 1")
    app_id = str(cfg.get("applicationIdentifier", "")).strip()
    if not app_id or "UnityTechnologies" in app_id or not re.match(r"^[a-zA-Z][a-zA-Z0-9_]*(\.[a-zA-Z][a-zA-Z0-9_]*)+$", app_id):
        fail(f"release-config.json applicationIdentifier '{app_id}' must be a non-template reverse-DNS id")
    min_sdk = cfg.get("minSdkVersion", 0)
    if not isinstance(min_sdk, int) or min_sdk < 26:
        fail(f"release-config.json minSdkVersion '{min_sdk}' must be >= 26 (Android 8.0, decision G32)")
    target_sdk = cfg.get("targetSdkVersion", 0)
    if not isinstance(target_sdk, int) or target_sdk < 34:
        fail(f"release-config.json targetSdkVersion '{target_sdk}' must be >= 34")
    max_mb = cfg.get("maxApkSizeMb", 0)
    if not isinstance(max_mb, (int, float)) or max_mb <= 0:
        fail(f"release-config.json maxApkSizeMb '{max_mb}' must be > 0")

# 5. Static check: no keystore files tracked in git (when root is a git repo).
if os.path.isdir(os.path.join(root, ".git")):
    proc = subprocess.run(
        ["git", "-C", root, "ls-files", "*.keystore", "*.jks", "*.p12"],
        capture_output=True, text=True, check=False
    )
    tracked = [line.strip() for line in proc.stdout.splitlines() if line.strip()]
    if tracked:
        fail(f"signing keystore tracked in git: {', '.join(tracked)}")

# 6. Manifest + APK checks (when --manifest is provided or default manifest exists).
manifest_file = manifest_arg
if not manifest_file:
    default_manifest = os.path.join(unity_dir, "Builds", "Android", "release-manifest.json")
    if os.path.isfile(default_manifest):
        manifest_file = default_manifest

if manifest_file:
    if not os.path.isfile(manifest_file):
        fail(f"release manifest not found: {manifest_file}")
    else:
        try:
            with open(manifest_file, "r", encoding="utf-8") as f:
                mf = json.load(f)
        except Exception as exc:
            fail(f"invalid release manifest JSON: {exc}")
            mf = None

        if isinstance(mf, dict):
            if mf.get("allowHttp") is not False:
                fail("release manifest allows HTTP (allowHttp must be false)")
            if mf.get("developmentBuild") is not False:
                fail("release manifest has development build flag set (developmentBuild must be false)")
            if mf.get("includesDevLogin") is not False:
                fail("release manifest includes dev login (includesDevLogin must be false)")
            if mf.get("scriptingBackend") != "IL2CPP":
                fail(f"release manifest scriptingBackend is '{mf.get('scriptingBackend')}' (must be IL2CPP)")
            if mf.get("targetArchitectures") != "ARM64":
                fail(f"release manifest targetArchitectures is '{mf.get('targetArchitectures')}' (must be ARM64)")
            if mf.get("signed") is not True:
                fail("release APK is not signed with a release keystore (signed must be true)")

            server_url = str(mf.get("serverUrl", "")).strip()
            parsed = urlparse(server_url)
            host = (parsed.hostname or "").lower()
            if parsed.scheme != "https" or not host:
                fail(f"release server URL '{server_url}' must use https:// with a valid host")
            else:
                non_prod_patterns = (
                    host == "localhost",
                    host == "127.0.0.1",
                    host == "::1",
                    host.startswith("10."),
                    host.startswith("192.168."),
                    re.match(r"^172\.(1[6-9]|2\d|3[01])\.", host) is not None,
                    "staging" in host,
                    host.startswith("dev.") or ".dev." in host or "-dev." in host,
                    host.endswith(".local") or host.endswith(".internal"),
                    host == "example.com" or host.endswith(".example.com"),
                )
                if any(non_prod_patterns):
                    fail(f"release server URL '{server_url}' points at a non-production host '{host}'")

            if isinstance(cfg, dict):
                if mf.get("version") != cfg.get("version") or mf.get("buildNumber") != cfg.get("buildNumber"):
                    fail("release manifest version/buildNumber does not match release-config.json")
                if mf.get("applicationIdentifier") != cfg.get("applicationIdentifier"):
                    fail("release manifest applicationIdentifier does not match release-config.json")

            apk_rel = str(mf.get("apkPath", "")).strip()
            apk_full = apk_rel if os.path.isabs(apk_rel) else os.path.join(unity_dir, apk_rel)
            if not apk_rel or not os.path.isfile(apk_full):
                fail(f"release APK file not found: {apk_full}")
            else:
                actual_bytes = os.path.getsize(apk_full)
                if actual_bytes <= 0:
                    fail(f"release APK is empty: {apk_full}")
                if isinstance(cfg, dict) and isinstance(cfg.get("maxApkSizeMb"), (int, float)):
                    max_bytes = int(cfg["maxApkSizeMb"] * 1024 * 1024)
                    if actual_bytes > max_bytes:
                        fail(f"release APK exceeds size budget: {actual_bytes} bytes > {max_bytes} bytes ({cfg['maxApkSizeMb']} MB)")

if errors:
    for err in errors:
        print(f"check-release-build: FAIL: {err}", file=sys.stderr)
    sys.exit(1)

print("check-release-build: OK")
PY
}

run_checks
