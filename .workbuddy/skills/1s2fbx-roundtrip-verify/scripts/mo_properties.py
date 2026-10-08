#!/usr/bin/env python3
"""Dump / compare the ToMovableObject_* CONTAINER PROPERTY TREE in a .1s file.

Why this matters (kartsim runtime):
  `TrackObstacleProjection.createTrackObstacleAnimator()` and the census in
  `Track1sParser.ts` only treat a ToMovableObject as a collision obstacle when its
  container property tree contains a child named `object` with attribute
  `type` == "obstacle":
        property {
          object { type="obstacle"; velFactor=".."; .. }
        }
  If that node is missing the object still renders (the nested Relement subtree is
  untouched) but is registered as "consumer 尚未閉合" -> no collision triangles at all,
  i.e. exactly "mesh + animation but no collision body".

Container layout (1S2Obj/Program.cs):
  AA 47 E0 05 61 2E | u16 id | int32 len + UTF16 name | u8 hasProp
  [ hasProp ? AA 27 + u16 id + property tree | BB 27 + u16 id ]
  9 floats ScaleBase | 3 floats Coord | 3 floats Scale | nested occurrence | u32 ordinal

Property tree node: string name, string value, u32 attrCount, (name,value)*attrCount,
                    u32 childCount, child*

Usage:
  python mo_properties.py <file.1s>                 # dump every container's tree
  python mo_properties.py <file.1s> <nameSubstr>    # only containers whose name matches
"""
import sys, struct

MARK = bytes.fromhex("AA47E005612E")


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


def read_node(r):
    node = {'name': r.s(), 'value': r.s(), 'attrs': [], 'children': []}
    for _ in range(r.i32()):
        node['attrs'].append((r.s(), r.s()))
    for _ in range(r.i32()):
        node['children'].append(read_node(r))
    return node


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


def containers(path):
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
        tree = None
        if hasp:
            mk = r.d[r.p:r.p + 2].hex().upper(); r.p += 2
            r.u16()
            if mk == "AA27":
                tree = read_node(r)
        out.append((nm, tree))
    return out


def show(tree, indent=0):
    print('    ' * indent + f"- {tree['name']} : \"{tree['value']}\"")
    for k, v in tree['attrs']:
        print('    ' * indent + f"    [{k} = {v}]")
    for c in tree['children']:
        show(c, indent + 1)


def summarize(tree):
    """Return the `object` child's type attribute, or None."""
    if tree is None:
        return "  <no property tree>"
    obj = next((c for c in tree['children'] if c['name'] == 'object'), None)
    if obj is None:
        return "  !! NO `object` child -> runtime says 'consumer 尚未閉合' -> NO collision"
    t = next((v for k, v in obj['attrs'] if k == 'type'), None)
    return f"  object.type = {t!r}" + ("" if t == 'obstacle' else "   !! not 'obstacle'")


def main():
    path = sys.argv[1]
    sub = sys.argv[2] if len(sys.argv) > 2 else ""
    cs = containers(path)
    print(f"### {path}  containers={len(cs)}")
    for nm, tree in cs:
        if sub and sub not in nm:
            continue
        print(f"\n[{nm}]{summarize(tree)}")
        if tree is not None:
            show(tree)


if __name__ == '__main__':
    main()
