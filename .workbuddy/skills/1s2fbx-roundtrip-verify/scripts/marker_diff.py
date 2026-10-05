#!/usr/bin/env python3
"""Compare two KartRider .1s files by tallying their AA47 type-adler markers.

Usage: python marker_diff.py <orig.1s> <roundtrip.1s>

Every 1S object begins with `AA 47` + Adler32(typeName) (a=0,b=0,MOD=65521, LE 4 bytes).
Identical per-type tallies == structurally lossless (byte values may still differ).
Note: a raw `AA 47` can appear inside float/vertex data -> a hit whose 4 "hash" bytes are not a
known type name is likely a false positive; treat isolated UNKNOWN diffs with suspicion.
"""
import sys
import collections

KNOWN = [
    "ToMovableObject", "Relement", "FloatTontroller", "PRSTontroller", "TexProperty",
    "BackFaceProperty", "AlphaProperty", "ToDummy", "ToBlackPlane", "ReTriList", "ReTriStrip",
    "TrackContainer", "ToRoad", "TrackObject", "ToMinimap", "ToItemCube", "ToItemCubeEx",
    "VisTontroller", "IntTontroller", "ColorTontroller", "MorphTontroller", "TontrollerGroup",
    "PathTontroller", "ReKart", "ReCharacter", "ReToonRigid", "ReToonSkinned", "ReBillboard",
    "ReBoss", "RePet2", "ReCamera", "ReAura", "ReEnchant", "ToLucci", "ToMesh", "ToEventMesh",
    "ToonProperty", "MtlProperty", "NtTexProperty", "FogProperty", "ZBufProperty", "TextureChannel",
    "PointLight", "DirectionalLight", "CharSequence", "KartSequence", "PetSequence",
]


def adler32(s: str) -> int:
    a = b = 0
    for c in s.encode("ascii"):
        a = (a + c) % 65521
        b = (b + a) % 65521
    return ((b << 16) | a) & 0xFFFFFFFF


H2N = {bytes((adler32(n) >> (8 * i)) & 0xFF for i in range(4)): n for n in KNOWN}


def scan(path):
    data = open(path, "rb").read()
    counter = collections.Counter()
    i = 0
    while True:
        j = data.find(b"\xAA\x47", i)
        if j < 0:
            break
        key = data[j + 2:j + 6]
        counter[H2N.get(key, "UNKNOWN:" + key.hex().upper())] += 1
        i = j + 2
    return counter


def main():
    if len(sys.argv) != 3:
        print(__doc__)
        return 1
    ca, cb = scan(sys.argv[1]), scan(sys.argv[2])
    print(f"orig markers: {sum(ca.values())}   roundtrip markers: {sum(cb.values())}")
    keys = sorted(set(ca) | set(cb), key=lambda k: -max(ca[k], cb[k]))
    diffs = [k for k in keys if ca[k] != cb[k]]
    print(f"{'marker':28s} {'orig':>7s} {'rt':>7s}")
    for k in diffs:
        print(f"{k:28s} {ca[k]:7d} {cb[k]:7d}   <-- DIFF")
    if not diffs:
        print("no per-type count differences (structurally lossless)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
