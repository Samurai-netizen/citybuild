#!/usr/bin/env bash
# Validates delivered assets against one or more asset request (AR) markdown files (core-instructions/27-asset-pipeline.md).
# Checks file presence, naming, folder placement, binary format magic bytes, PNG pixel dimensions, file-size budgets,
# docs/assets/LICENSES.md coverage, and reports rows still requested or rejected.
# Usage: bash scripts/dev/check-assets.sh [--root <repo-root>] <AR-file> [<AR-file> ...]
set -euo pipefail

root=""
args=()

# Parses optional --root flag and collects AR file paths.
while [ "$#" -gt 0 ]; do
  case "$1" in
    --root)
      shift
      if [ "$#" -eq 0 ]; then
        echo "check-assets: --root requires a directory" >&2
        exit 2
      fi
      root="$1"
      shift
      ;;
    -h|--help)
      echo "Usage: bash scripts/dev/check-assets.sh [--root <repo-root>] <AR-file> [<AR-file> ...]"
      exit 0
      ;;
    *)
      args+=("$1")
      shift
      ;;
  esac
done

if [ "${#args[@]}" -eq 0 ]; then
  echo "check-assets: pass at least one AR file (e.g. docs/assets/requests/AR-M1-09.md)" >&2
  exit 2
fi

if [ -z "$root" ]; then
  root="$(git rev-parse --show-toplevel 2>/dev/null || pwd)"
fi

python3 - "$root" "${args[@]}" <<'PY'
import os
import re
import struct
import sys

PROJECT_PREFIX = "client/CityBuilder/Assets/_Project/"

DEFAULT_MAX_BYTES = {
    ".png": 4 * 1024 * 1024,
    ".jpg": 4 * 1024 * 1024,
    ".jpeg": 4 * 1024 * 1024,
    ".fbx": 2 * 1024 * 1024,
    ".wav": 4 * 1024 * 1024,
    ".ogg": 8 * 1024 * 1024,
    ".ttf": 2 * 1024 * 1024,
    ".otf": 2 * 1024 * 1024,
}
TOTAL_AUDIO_MAX_BYTES = 30 * 1024 * 1024


def load_licenses(root_dir):
    """Reads docs/assets/LICENSES.md and returns a set of normalized licensed paths."""
    lic_path = os.path.join(root_dir, "docs", "assets", "LICENSES.md")
    licensed = set()
    if not os.path.isfile(lic_path):
        return licensed
    with open(lic_path, "r", encoding="utf-8") as f:
        for line in f:
            m = re.match(r"^\|\s*`([^`]+)`\s*\|", line.strip())
            if m:
                entry = m.group(1).strip().replace("\\", "/")
                licensed.add(entry)
                if entry.startswith(PROJECT_PREFIX):
                    licensed.add(entry[len(PROJECT_PREFIX):])
                else:
                    licensed.add(PROJECT_PREFIX + entry)
    return licensed


def parse_ar(ar_path):
    """Parses an AR markdown file into rows with section title and common spec."""
    rows = []
    section = ""
    common_spec = ""
    with open(ar_path, "r", encoding="utf-8") as f:
        for line_no, raw in enumerate(f, 1):
            line = raw.strip()
            if line.startswith("## "):
                section = line[3:].strip()
                common_spec = ""
                continue
            if line.lower().startswith("common spec:"):
                common_spec = line.split(":", 1)[1].strip()
                continue
            if not line.startswith("| `"):
                continue
            parts = [p.strip() for p in line.strip("|").split("|")]
            if len(parts) < 8:
                continue
            asset_id = parts[0].strip("`").strip()
            deliver_to = parts[1].strip("`").strip().replace("\\", "/")
            spec = parts[2]
            status = parts[7].strip().lower()
            rows.append({
                "line": line_no,
                "section": section,
                "common_spec": common_spec,
                "id": asset_id,
                "deliver_to": deliver_to,
                "spec": spec,
                "status": status,
            })
    return rows


def parse_expected_pixels(spec, common_spec):
    """Extracts an explicit (width, height) pair from row spec or section common spec."""
    # Ignore dimension ranges/sheets or non-pixel descriptions like "1080 px wide screen".
    for text in (spec, common_spec):
        if not text:
            continue
        m = re.search(r"(?<!\d)(\d{2,4})\s*[×xX]\s*(\d{2,4})(?!\d)", text)
        if m:
            w, h = int(m.group(1)), int(m.group(2))
            return (w, h)
    return None


def parse_size_budget_bytes(spec, common_spec, ext):
    """Extracts an explicit file-size budget in bytes or returns the default for ext."""
    for text in (spec, common_spec):
        if not text:
            continue
        m = re.search(r"(?:<=|≤)\s*(\d+(?:\.\d+)?)\s*(KB|MB|B)\b", text, re.IGNORECASE)
        if m:
            val = float(m.group(1))
            unit = m.group(2).upper()
            if unit == "MB":
                return int(val * 1024 * 1024)
            if unit == "KB":
                return int(val * 1024)
            return int(val)
    return DEFAULT_MAX_BYTES.get(ext, 8 * 1024 * 1024)


def check_magic(path, ext):
    """Verifies the file's magic bytes match its extension. Returns (ok, detail, png_dims)."""
    try:
        with open(path, "rb") as f:
            head = f.read(64)
    except OSError as exc:
        return False, f"unreadable ({exc})", None

    if len(head) == 0:
        return False, "empty file", None

    if ext == ".png":
        if not head.startswith(b"\x89PNG\r\n\x1a\n") or len(head) < 24 or head[12:16] != b"IHDR":
            return False, "invalid PNG header", None
        w, h = struct.unpack(">II", head[16:24])
        return True, "PNG", (w, h)
    if ext in (".jpg", ".jpeg"):
        if not head.startswith(b"\xff\xd8\xff"):
            return False, "invalid JPEG header", None
        return True, "JPEG", None
    if ext == ".fbx":
        if head.startswith(b"Kaydara FBX Binary  \x00"):
            return True, "FBX binary", None
        if b"; FBX " in head or b"FBXHeaderExtension" in head:
            return True, "FBX ASCII", None
        return False, "invalid FBX header", None
    if ext == ".wav":
        if len(head) >= 12 and head[0:4] == b"RIFF" and head[8:12] == b"WAVE":
            return True, "WAV", None
        return False, "invalid WAV header", None
    if ext == ".ogg":
        if head.startswith(b"OggS"):
            return True, "OGG", None
        return False, "invalid OGG header", None
    if ext == ".ttf":
        if head[:4] in (b"\x00\x01\x00\x00", b"true", b"ttcf"):
            return True, "TTF", None
        return False, "invalid TTF header", None
    if ext == ".otf":
        if head[:4] in (b"OTTO", b"\x00\x01\x00\x00"):
            return True, "OTF", None
        return False, "invalid OTF header", None
    return True, ext, None


def find_wrong_folder_matches(root_dir, asset_id, expected_rel):
    """Searches _Project for files whose stem matches asset_id at a different relative path."""
    project_dir = os.path.join(root_dir, "client", "CityBuilder", "Assets", "_Project")
    if not os.path.isdir(project_dir):
        return []
    hits = []
    for dirpath, _, filenames in os.walk(project_dir):
        for fn in filenames:
            if fn.endswith(".meta"):
                continue
            stem, _ = os.path.splitext(fn)
            if stem == asset_id:
                rel = os.path.relpath(os.path.join(dirpath, fn), root_dir).replace("\\", "/")
                if rel != expected_rel:
                    hits.append(rel)
    return hits


def check_ar_file(root_dir, ar_path, licensed):
    """Validates every row in one AR file and returns (checked, requested, errors)."""
    rows = parse_ar(ar_path)
    errors = []
    requested = 0
    checked = 0
    total_audio_bytes = 0

    for row in rows:
        asset_id = row["id"]
        deliver_to = row["deliver_to"]
        status = row["status"]
        rel_short = deliver_to[len(PROJECT_PREFIX):] if deliver_to.startswith(PROJECT_PREFIX) else deliver_to

        if status.startswith("dropped"):
            continue
        if status == "requested":
            requested += 1
            errors.append(f"REQUESTED [{asset_id}]: row is still 'requested' ({deliver_to})")
            continue
        if status.startswith("rejected"):
            errors.append(f"REJECTED [{asset_id}]: row is '{status}' ({deliver_to})")
            continue

        checked += 1
        base = os.path.basename(deliver_to)
        stem, ext = os.path.splitext(base)
        ext_l = ext.lower()

        # 1. Naming check: filename stem must equal id.
        if stem != asset_id:
            errors.append(f"MISNAMED [{asset_id}]: filename '{base}' does not match id '{asset_id}'")

        # 2. Existence & wrong-folder check.
        full_path = os.path.join(root_dir, deliver_to)
        if not os.path.isfile(full_path):
            other = find_wrong_folder_matches(root_dir, asset_id, deliver_to)
            if other:
                errors.append(f"WRONG FOLDER [{asset_id}]: missing at '{deliver_to}', found at '{other[0]}'")
            else:
                errors.append(f"MISSING [{asset_id}]: file not found at '{deliver_to}'")
            continue

        # 3. Binary format check.
        ok_fmt, fmt_detail, png_dims = check_magic(full_path, ext_l)
        if not ok_fmt:
            errors.append(f"WRONG FORMAT [{asset_id}]: {fmt_detail} at '{deliver_to}'")

        # 4. PNG pixel size check (when explicit dimensions are in Spec or Common spec).
        if ext_l == ".png" and png_dims is not None:
            expected_dims = parse_expected_pixels(row["spec"], row["common_spec"])
            if expected_dims is not None and png_dims != expected_dims:
                ew, eh = expected_dims
                gw, gh = png_dims
                errors.append(
                    f"WRONG PIXEL SIZE [{asset_id}]: got {gw}x{gh}, expected {ew}x{eh} ({deliver_to})"
                )

        # 5. File-size budget check.
        fsize = os.path.getsize(full_path)
        if ext_l in (".wav", ".ogg"):
            total_audio_bytes += fsize
        budget = parse_size_budget_bytes(row["spec"], row["common_spec"], ext_l)
        if fsize > budget:
            errors.append(
                f"OVER SIZE BUDGET [{asset_id}]: {fsize} bytes exceeds budget {budget} bytes ({deliver_to})"
            )

        # 6. License check.
        if deliver_to not in licensed and rel_short not in licensed:
            errors.append(
                f"MISSING LICENSE [{asset_id}]: '{rel_short}' is not listed in docs/assets/LICENSES.md"
            )

    if total_audio_bytes > TOTAL_AUDIO_MAX_BYTES:
        errors.append(
            f"OVER AUDIO BUDGET: total audio {total_audio_bytes} bytes exceeds {TOTAL_AUDIO_MAX_BYTES} bytes"
        )

    return checked, requested, errors


# Entry point: validates all given AR files against the repo root and prints a summary.
def main():
    root_dir = sys.argv[1]
    ar_files = sys.argv[2:]
    licensed = load_licenses(root_dir)
    total_checked = 0
    total_requested = 0
    all_errors = []

    for ar in ar_files:
        ar_path = ar if os.path.isabs(ar) else os.path.join(root_dir, ar)
        if not os.path.isfile(ar_path):
            all_errors.append(f"AR file not found: {ar}")
            continue
        checked, requested, errs = check_ar_file(root_dir, ar_path, licensed)
        total_checked += checked
        total_requested += requested
        for e in errs:
            all_errors.append(f"{os.path.basename(ar_path)}: {e}")

    if all_errors:
        for e in all_errors:
            print(e)
        print(
            f"check-assets: FAIL ({len(all_errors)} issue(s), {total_checked} checked, {total_requested} requested)"
        )
        sys.exit(1)

    print(f"check-assets: OK ({total_checked} assets verified across {len(ar_files)} AR file(s))")


if __name__ == "__main__":
    # Run the asset checker CLI.
    main()
PY
