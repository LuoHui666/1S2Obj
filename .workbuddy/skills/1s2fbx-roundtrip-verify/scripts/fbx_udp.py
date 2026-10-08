#!/usr/bin/env python3
"""Dump the `UDP3DSMAX` blob of every Model in a binary FBX whose name matches.

Why this script exists: every `.1s` property the importer needs back must survive
export into FBX `UDP3DSMAX`. The exporter only copies keys of `PartObj.Properties`
whose NAME CONTAINS the substring `Property` (FBXExporter.cs, the `propertyValue`
LINQ). So a property stored under a key without `Property` in it (e.g. the
collision flag tree `_additionalProp`) is silently dropped on EX>FBX and can never
come back on IMPORT->1s. This dump is the fastest way to see that.

Usage:
  python fbx_udp.py <file.fbx> [nameSubstring ...]

No substrings -> dumps the UDP of every model that has one.
"""
import sys, os, importlib.util

_here = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("fh", os.path.join(_here, "fbx_hierarchy.py"))
fh = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(fh)


def main():
    path = sys.argv[1]
    subs = sys.argv[2:]
    models, _parent = fh.load_scene(path)
    shown = 0
    for _uid, (nm, p) in models.items():
        if nm is None:
            continue
        if subs and not any(s in nm for s in subs):
            continue
        udp = p.get("UDP3DSMAX")
        if udp is None:
            continue
        val = udp[0] if isinstance(udp, list) else udp
        print(f"--- {nm}")
        print(val)
        print()
        shown += 1
    print(f"[fbx_udp] {shown} model(s) with UDP3DSMAX", file=sys.stderr)


if __name__ == "__main__":
    main()
