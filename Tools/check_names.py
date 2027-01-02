"""Check Flyboyz cross-team names with Python 3, without Unity or Blender."""
import argparse
import json
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
INPUT = "Unity/Assets/Flyboyz/Runtime/Input/FlyboyzControls.inputactions"
RIG = "Art/Characters/export/Kid.json"


def unique(names, category):
    seen = set()
    for name in names:
        if not isinstance(name, str) or not name.strip():
            raise ValueError(f"{category}: empty or invalid name")
        if name.casefold() in seen:
            raise ValueError(f"{category}: duplicate {name}")
        seen.add(name.casefold())


def as_object(pairs):
    unique((k for k, _ in pairs), "JSON keys")
    return dict(pairs)


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=as_object)


def compare(category, expected, actual):
    unique(actual, category)
    missing = sorted(set(expected) - set(actual))
    extra = sorted(set(actual) - set(expected))
    if missing or extra:
        raise ValueError(f"{category}: missing {missing}, unregistered {extra}")


def validate(registry, actions=None, rig=None):
    id_groups = ("actor", "species", "room", "anchor", "event", "chapter")
    compare("registry groups", (*id_groups, "Gameplay", "clips", "sockets"), registry)
    if "actor.player" in registry["actor"]:
        raise ValueError("actor.player is reserved: player is a role, not an actor")
    for group in id_groups:
        unique(registry[group], group)
        for name in registry[group]:
            if not re.fullmatch(group + r"(?:\.[a-z][a-z0-9_]*)+", name):
                raise ValueError(f"{group}: invalid ID {name}")
    for group in ("clips", "sockets", "Gameplay"):
        unique(registry[group], group)
    if actions is not None:
        maps = actions["maps"]
        unique((m["name"] for m in maps), "input maps")
        gameplay = {m["name"]: m for m in maps}["Gameplay"]["actions"]
        compare("Gameplay", registry["Gameplay"], [a["name"] for a in gameplay])
        for action in gameplay:
            name = action["name"]
            control = registry["Gameplay"][name]
            kind = "Button" if control == "Button" else "Value"
            if (action["expectedControlType"], action["type"]) != (control, kind):
                raise ValueError(f"Gameplay/{name}: expected {kind} {control}")
    if rig is not None:
        compare("clips", registry["clips"], rig["clips"])
        compare("sockets", registry["sockets"],
                [b for b in rig["bones"] if b.casefold().startswith("socket_")])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--require-exports", action="store_true")
    args = parser.parse_args()
    exports = []
    for path in (INPUT, RIG):
        if not (ROOT / path).is_file() and not args.require_exports:
            print(f"Skipped absent export: {path}")
            exports.append(None)
        else:
            exports.append(read(ROOT / path))
    validate(read(ROOT / "docs/Names.json"), *exports)
    print(f"Names OK. Checked {sum(e is not None for e in exports)}/2 exports.")


if __name__ == "__main__":
    try:
        main()
    except (OSError, TypeError, KeyError, ValueError) as error:
        sys.exit(f"Name check failed: {error}")
