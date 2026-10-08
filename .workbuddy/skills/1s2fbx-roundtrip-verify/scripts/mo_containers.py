#!/usr/bin/env python3
"""Dump / compare the ToMovableObject_* CONTAINER transforms in a .1s file.

The container carries its OWN world Coord (the movable object's placement = its
collision anchor).  A round-trip that loses it makes the object appear with
"mesh + animation but no collision body", because the collision anchor collapses
to the origin.  This script prints every container and can diff two files.

Layout of a ToMovableObject container (1S2Obj/Program.cs):
  AA 47 E0 05 61 2E | u16 id | int32 len + UTF16 name | bool hasProp
  [ hasProp ? (AA27 + u16 id + property tree) | (BB27 + u16 id) ]
  9 floats ScaleBase | 3 floats Coord | 3 floats Scale
  then the nested occurrence and the u32 ordinal.

Usage:
  python mo_containers.py <file.1s>                # dump all containers
  python mo_containers.py <A.1s> <B.1s>            # dump both + diff
"""
import sys, struct

MARK = bytes.fromhex("AA47E005612E")
HASH = {"E005612E": "ToMovableObject", "3C03070E": "Relement"}


class R:
    def __init__(self, d): self.d, self.p = d, 0

    def u8(self): v = self.d[self.p]; self.p += 1; return v
    def u16(self): v = struct.unpack_from('<H', self.d, self.p)[0]; self.p += 2; return v
    def i32(self): v = struct.unpack_from('<i', self.d, self.p)[0]; self.p += 4; return v
    def f32(self): v = struct.unpack_from('<f', self.d, self.p)[0]; self.p += 4; return v

    def s(self):
        n = self.i32()
        raw = self.d[self.p:self.p + n * 2]; self.p += n * 2
        return raw.decode('utf-16-le', 'replace').replace('\0', '')

    def marker(self):
        assert self.d[self.p] == 0xAA and self.d[self.p + 1] == 0x47, hex(self.p)
        h = self.d[self.p + 2:self.p + 6].hex().upper(); self.p += 6
        return h


def read_prop(r):
    r.s(); r.s()
    for _ in range(r.i32()):
        r.s(); r.s()
    for _ in range(r.i32()):
        read_prop(r)


def valid(d, off):
    try:
        if d[off:off + 2] != b'\xaa\x47':
            return False
        p = off + 6 + 2
        n = struct.unpack_from('<i', d, p)[0]
        if n <= 0 or n > 80:
            return False
        nm = d[p + 4:p + 4 + n * 2].decode('utf-16-le')
        return not any(ord(c) < 32 or ord(c) > 0x2E80 for c in nm)
    except Exception:
        return False


def read_containers(path):
    d = open(path, 'rb').read()
    offs, i = [], 0
    while True:
        j = d.find(MARK, i)
        if j < 0:
            break
        if valid(d, j):
            offs.append(j)
        i = j + 1
    out = []
    for off in offs:
        r = R(d); r.p = off
        r.marker(); mid = r.u16(); nm = r.s(); hasp = r.u8()
        if hasp:
            mk = r.d[r.p:r.p + 2].hex().upper(); r.p += 2
            pid = r.u16()
            if mk == "AA27":
                read_prop(r)
        sbx = [r.f32() for _ in range(9)]
        coord = [r.f32() for _ in range(3)]
        scl = [r.f32() for _ in range(3)]
        nxt = r.d[r.p:r.p + 6].hex().upper()
        nxttype = HASH.get(r.d[r.p + 2:r.p + 6].hex().upper(), nxt) if nxt.startswith("AA47") else nxt
        out.append(dict(off=off, id=mid, name=nm, sbx=sbx, coord=coord, scl=scl, nxt=nxttype))
    return out


def r5(v):
    return tuple(round(x, 5) for x in v)


def show(tag, cs):
    print(f"\n######## {tag}  containers={len(cs)} ########")
    for c in cs:
        print(f"  [{c['id']:>5}] {c['name']:<16} coord={r5(c['coord'])}  scale={r5(c['scl'])}  next={c['nxt']}")


def main():
    if len(sys.argv) == 2:
        show(sys.argv[1], read_containers(sys.argv[1]))
        return
    a = read_containers(sys.argv[1]); b = read_containers(sys.argv[2])
    show(sys.argv[1], a); show(sys.argv[2], b)
    print(f"\n==== DIFF ====")
    n = max(len(a), len(b)); bad = 0
    for i in range(n):
        if i >= len(a) or i >= len(b):
            print(f"[{i}] COUNT MISMATCH"); bad += 1; continue
        ca, cb = a[i], b[i]
        same = (ca['name'] == cb['name'] and r5(ca['coord']) == r5(cb['coord'])
                and r5(ca['sbx']) == r5(cb['sbx']) and r5(ca['scl']) == r5(cb['scl']))
        if not same:
            bad += 1
            print(f"[{i}] DIFF {ca['name']}  A.coord={r5(ca['coord'])}  B.coord={r5(cb['coord'])}")
            if r5(ca['sbx']) != r5(cb['sbx']):
                print(f"       A.sbx={r5(ca['sbx'])}\n       B.sbx={r5(cb['sbx'])}")
    print(f"==> {n} containers, mismatches = {bad}")


if __name__ == '__main__':
    main()
