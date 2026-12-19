#!/usr/bin/env bash
# Tests for scripts/dev/check-assets.sh (M1-09 part A, core-instructions/27-asset-pipeline.md).
# Builds throwaway sample deliveries in a temp directory and verifies every failure mode and a valid delivery.
# Usage: bash scripts/dev/test-check-assets.sh [path/to/check-assets.sh]
set -uo pipefail

root="$(git rev-parse --show-toplevel 2>/dev/null || pwd)"
checker="${1:-$root/scripts/dev/check-assets.sh}"

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

passed=0
failed=0

# Writes a minimal valid PNG of the given width and height to the target path.
make_png() {
  local path="$1" w="$2" h="$3"
  mkdir -p "$(dirname "$path")"
  python3 - "$path" "$w" "$h" <<'PY'
import struct, sys, zlib
path, w, h = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
def chunk(tag, data):
    return struct.pack('>I', len(data)) + tag + data + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)
ihdr = struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)
# Minimal 1x1-style or small raw scanline data: just enough for a valid PNG header + IDAT + IEND.
raw = b'\x00' + b'\x00' * (w * 4)
idat = zlib.compress(raw)
with open(path, 'wb') as f:
    f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', ihdr) + chunk(b'IDAT', idat) + chunk(b'IEND', b''))
PY
}

# Writes a minimal valid binary FBX header to the target path.
make_fbx() {
  local path="$1"
  mkdir -p "$(dirname "$path")"
  python3 - "$path" <<'PY'
import sys
with open(sys.argv[1], 'wb') as f:
    f.write(b'Kaydara FBX Binary  \x00\x1a\x00' + b'\x00' * 32)
PY
}

# Writes a minimal valid WAV header to the target path.
make_wav() {
  local path="$1"
  mkdir -p "$(dirname "$path")"
  python3 - "$path" <<'PY'
import struct, sys
with open(sys.argv[1], 'wb') as f:
    f.write(b'RIFF' + struct.pack('<I', 36) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 1, 44100, 88200, 2, 16) + b'data' + struct.pack('<I', 0))
PY
}

# Writes a throwaway docs/assets/LICENSES.md with the given relative paths.
make_licenses() {
  local dir="$1"
  shift
  mkdir -p "$dir/docs/assets"
  {
    echo "# Asset licences"
    echo ""
    echo "| File | Request | Made by (tool, model) | Date | Terms |"
    echo "|---|---|---|---|---|"
    for p in "$@"; do
      echo "| \`$p\` | AR-TEST | Test Tool | 2026-12-19 | Test terms |"
    done
  } > "$dir/docs/assets/LICENSES.md"
}

# Runs check-assets.sh against a fixture and asserts the expected exit code and output substring.
assert_case() {
  local name="$1" want_exit="$2" want_substr="$3" dir="$4" ar="$5"
  local out rc
  if [ ! -f "$checker" ]; then
    echo "FAIL [$name]: checker not found: $checker"
    failed=$((failed + 1))
    return
  fi
  out="$(bash "$checker" --root "$dir" "$ar" 2>&1)"
  rc=$?
  if [ "$want_exit" = "0" ] && [ "$rc" -ne 0 ]; then
    echo "FAIL [$name]: expected exit 0, got $rc"
    echo "  output: $out"
    failed=$((failed + 1))
    return
  fi
  if [ "$want_exit" != "0" ] && [ "$rc" -eq 0 ]; then
    echo "FAIL [$name]: expected non-zero exit, got 0"
    echo "  output: $out"
    failed=$((failed + 1))
    return
  fi
  if [ -n "$want_substr" ] && ! printf '%s' "$out" | grep -qiE "$want_substr"; then
    echo "FAIL [$name]: expected output matching /$want_substr/"
    echo "  output: $out"
    failed=$((failed + 1))
    return
  fi
  passed=$((passed + 1))
}

# --- Case 1: complete valid delivery passes ---
c1="$tmp/c1"
make_png "$c1/client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png" 256 256
make_fbx "$c1/client/CityBuilder/Assets/_Project/Art/Resources/Models/era1/mine_l1.fbx"
make_wav "$c1/client/CityBuilder/Assets/_Project/Resources/Audio/sfx_pick.wav"
make_licenses "$c1" \
  "Resources/UI/Icons/item_ore.png" \
  "Art/Resources/Models/era1/mine_l1.fbx" \
  "Resources/Audio/sfx_pick.wav"
cat > "$c1/AR-TEST.md" <<'EOF'
# AR-TEST — Sample valid delivery

## 2D pictures (icons)
Common spec: 256 × 256 PNG, transparent.

| Id | Deliver to | Spec (only what differs) | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | — | Ore icon. | HUD | must | tile | accepted |
| `item_old` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_old.png` | — | Dropped icon. | HUD | nice | tile | dropped: unused |

## 3D models
Common spec: FBX, ≤ 6,000 triangles.

| Id | Deliver to | Spec (only what differs) | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `mine_l1` | `client/CityBuilder/Assets/_Project/Art/Resources/Models/era1/mine_l1.fbx` | — | Mine. | city | must | box | delivered |

## Audio: sound effects
Common spec: WAV 16-bit 44.1 kHz.

| Id | Deliver to | Spec (only what differs) | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `sfx_pick` | `client/CityBuilder/Assets/_Project/Resources/Audio/sfx_pick.wav` | ≤ 500 KB | Pickaxe. | sfx | must | silence | accepted |
EOF
assert_case "valid delivery passes" 0 "OK|PASS" "$c1" "$c1/AR-TEST.md"

# --- Case 2: missing file fails ---
c2="$tmp/c2"
make_licenses "$c2" "Resources/UI/Icons/item_ore.png"
cat > "$c2/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | — | Ore. | HUD | must | tile | accepted |
EOF
assert_case "missing file fails" 1 "missing" "$c2" "$c2/AR-TEST.md"

# --- Case 3: misnamed file (filename stem != id) fails ---
c3="$tmp/c3"
make_png "$c3/client/CityBuilder/Assets/_Project/Resources/UI/Icons/wrong_name.png" 256 256
make_licenses "$c3" "Resources/UI/Icons/wrong_name.png"
cat > "$c3/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/wrong_name.png` | — | Ore. | HUD | must | tile | accepted |
EOF
assert_case "misnamed file fails" 1 "misnamed|name" "$c3" "$c3/AR-TEST.md"

# --- Case 4: file in wrong folder fails ---
c4="$tmp/c4"
make_png "$c4/client/CityBuilder/Assets/_Project/Resources/UI/Other/item_ore.png" 256 256
make_licenses "$c4" "Resources/UI/Icons/item_ore.png"
cat > "$c4/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | — | Ore. | HUD | must | tile | accepted |
EOF
assert_case "wrong folder fails" 1 "wrong folder|found at" "$c4" "$c4/AR-TEST.md"

# --- Case 5: wrong format (non-PNG bytes inside .png) fails ---
c5="$tmp/c5"
mkdir -p "$c5/client/CityBuilder/Assets/_Project/Resources/UI/Icons"
printf 'not a png file' > "$c5/client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png"
make_licenses "$c5" "Resources/UI/Icons/item_ore.png"
cat > "$c5/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | — | Ore. | HUD | must | tile | accepted |
EOF
assert_case "wrong format fails" 1 "format" "$c5" "$c5/AR-TEST.md"

# --- Case 6: wrong pixel size fails ---
c6="$tmp/c6"
make_png "$c6/client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png" 128 128
make_licenses "$c6" "Resources/UI/Icons/item_ore.png"
cat > "$c6/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | — | Ore. | HUD | must | tile | accepted |
EOF
assert_case "wrong pixel size fails" 1 "size|128x128|256x256" "$c6" "$c6/AR-TEST.md"

# --- Case 7: over file-size budget fails ---
c7="$tmp/c7"
make_png "$c7/client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png" 256 256
# Pad past 10 KB budget declared in Spec.
python3 - "$c7/client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png" <<'PY'
import sys
with open(sys.argv[1], 'ab') as f:
    f.write(b'\x00' * 15000)
PY
make_licenses "$c7" "Resources/UI/Icons/item_ore.png"
cat > "$c7/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | ≤ 10 KB | Ore. | HUD | must | tile | accepted |
EOF
assert_case "over file-size budget fails" 1 "budget|size" "$c7" "$c7/AR-TEST.md"

# --- Case 8: missing LICENSES.md entry fails ---
c8="$tmp/c8"
make_png "$c8/client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png" 256 256
make_licenses "$c8"
cat > "$c8/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | — | Ore. | HUD | must | tile | accepted |
EOF
assert_case "missing license entry fails" 1 "license|LICENSES" "$c8" "$c8/AR-TEST.md"

# --- Case 9: row still requested is reported and fails ---
c9="$tmp/c9"
make_licenses "$c9"
cat > "$c9/AR-TEST.md" <<'EOF'
# AR-TEST
## 2D pictures (icons)
Common spec: 256 × 256 PNG.

| Id | Deliver to | Spec | Description | Used in | Priority | Placeholder | Status |
|---|---|---|---|---|---|---|---|
| `item_ore` | `client/CityBuilder/Assets/_Project/Resources/UI/Icons/item_ore.png` | — | Ore. | HUD | must | tile | requested |
EOF
assert_case "requested row reported and fails" 1 "requested" "$c9" "$c9/AR-TEST.md"

echo "test-check-assets: $passed passed, $failed failed"
[ "$failed" -eq 0 ]
