#!/usr/bin/env python3
"""Dump every ToBlackPlane (marker `AA 47 90 04 F8 1C`) block from a KartRider .1s.

Layout (from 1S2Obj/Program.cs AA47Select ToBlackPlane branch):
  AA 47 90 04 F8 1C
  u16 id
  i32 charCount + charCount*2 bytes  (UTF-16LE name)
  u8  hasProperty  -> if 1: AA 27/BB 27 + u16 id + <binary xml tree>   (we only
                      handle the common "no property" case; the tree skip is minimal)
  4 x vec3  (12 floats)  vertices
  1 x vec3  (3 floats)   normal
  4 x u8                 (cull/blend params)

Usage: python bp_dump.py <file.1s>
"""
import sys, struct

MARK = bytes([0xAA, 0x47, 0x90, 0x04, 0xF8, 0x1C])


def read_u16(d, p):
    return struct.unpack_from('<H', d, p)[0], p + 2


def read_i32(d, p):
    return struct.unpack_from('<i', d, p)[0], p + 4


def read_name(d, p):
    n, p = read_i32(d, p)
    s = d[p:p + n * 2].decode('utf-16-le', 'replace').replace('\0', '')
    return s, p + n * 2


def read_tree(d, p):
    """Minimal binary-XML tree skip: <u32 typeTag>... too risky; return None to bail."""
    return None


def f3(d, p):
    a, b, c = struct.unpack_from('<fff', d, p)
    return (round(a, 4), round(b, 4), round(c, 4)), p + 12


def main():
    path = sys.argv[1]
    d = open(path, 'rb').read()
    idxs = []
    start = 0
    while True:
        i = d.find(MARK, start)
        if i < 0:
            break
        idxs.append(i)
        start = i + 1
    print(f"{path}\n  marker hits = {len(idxs)}")
    p = 0
    for i in idxs:
        p = i + 6
        oid, p = read_u16(d, p)
        name, p = read_name(d, p)
        has_prop = d[p]; p += 1
        if has_prop:
            tag = d[p:p + 2]; p += 2
            tid, p = read_u16(d, p)
            print(f"  [{i}] id={oid} name={name!r} hasProp=1 tag={tag.hex()} (tree not skipped -> stop)")
            continue
        verts = []
        for _ in range(4):
            v, p = f3(d, p)
            verts.append(v)
        nrm, p = f3(d, p)
        tail = list(d[p:p + 4]); p += 4
        print(f"  [{i}] id={oid} name={name!r}")
        for k, v in enumerate(verts):
            print(f"        v{k+1} = {v}")
        print(f"        normal = {nrm}   tail = {tail}")


if __name__ == '__main__':
    main()
