#!/usr/bin/env python3
"""Check Unity .meta files under Unity/Assets.

python Unity/BuildTools/check_meta.py         report problems, exit 1 if any
python Unity/BuildTools/check_meta.py --fix   also create missing .meta files

--fix never changes or deletes an existing .meta file, so GUIDs are preserved.
Unity fills in importer settings the next time it opens the project.
"""
import argparse
import re
import sys
import uuid
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[1] / "Assets"
GUID = re.compile(r"^guid: ([0-9a-f]{32})\s*$", re.MULTILINE)


def ignored(name):
    """Names that Unity itself does not import."""
    lower = name.lower()
    return name.startswith(".") or name.endswith("~") or lower == "cvs" or lower.endswith(".tmp")


def walk(folder):
    for path in sorted(folder.iterdir()):
        if ignored(path.name):
            continue
        yield path
        if path.is_dir():
            yield from walk(path)


def main():
    parser = argparse.ArgumentParser(description="Check Unity .meta files.")
    parser.add_argument("--fix", action="store_true", help="create missing .meta files")
    parser.add_argument("--assets", type=Path, default=ASSETS, help="Assets folder to check")
    args = parser.parse_args()

    if not args.assets.is_dir():
        print(f"Assets folder not found: {args.assets}")
        return 1

    problems, guids = [], {}
    for path in list(walk(args.assets)):
        rel = path.relative_to(args.assets)
        if path.suffix == ".meta":
            if not path.with_suffix("").exists():
                problems.append(f"orphan: {rel}")
            match = GUID.search(path.read_text(encoding="utf-8"))
            if not match:
                problems.append(f"no valid guid: {rel}")
            elif match.group(1) in guids:
                problems.append(f"duplicate guid: {rel} and {guids[match.group(1)]}")
            else:
                guids[match.group(1)] = rel
            continue

        meta = path.with_name(path.name + ".meta")
        if meta.exists():
            continue
        if not args.fix:
            problems.append(f"missing: {rel}.meta")
            continue
        text = f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n"
        if path.is_dir():
            text += "folderAsset: yes\n"
        meta.write_bytes(text.encode("utf-8"))
        print(f"created: {rel}.meta")

    for problem in problems:
        print(problem)
    print(f"{len(problems)} problem(s)")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
