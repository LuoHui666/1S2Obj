#!/usr/bin/env python3
"""Binary FBX reader for the 1S2Obj round-trip work — no Aspose/FBX SDK needed.

Why: FBX 7700 records are `<QQQ>`(end,nProps,propLen) at 64-bit, `<III>` at 32-bit,
properties are `C/B/Y/I/F/D/L` (fixed), `f/d/l/i/b` (array, header is `<III>` =
alen,enc,clen with enc!=0 meaning zlib), `S/R` (`<I>` len + bytes).
Hierarchy lives in `Connections`, NOT in the node tree:
  `C: "OO", childUid, parentUid`   (props[0] is the TYPE string!)
  `C: "OP", childUid, parentUid, "PropName"`
Model `Properties70` P records are `P: name, type, label, flags, v0, v1, v2`
so the NUMERIC values start at index 4, not 3.

Usage:
  python fbx_hierarchy.py <file.fbx> [nameSubstring ...]
    - no substrings -> per-root child counts + total node/Model counts
    - with substrings -> prints Lcl T/R/S + the root->leaf chain and the summed
      Lcl Translation of every Model whose name contains one of them
"""
import sys, struct, zlib

BIG = [False]
ELEM = {'C': 1, 'B': 1, 'Y': 2, 'I': 4, 'F': 4, 'D': 8, 'L': 8}
ARR = {'f': 4, 'd': 8, 'l': 8, 'i': 4, 'b': 1}
FMT = {'C': '?', 'B': 'b', 'Y': 'h', 'I': 'i', 'F': 'f', 'D': 'd', 'L': 'q'}


class N:
    __slots__ = ('name', 'props', 'children')

    def __init__(self, name, props, kids):
        self.name, self.props, self.children = name, props, kids

    def count(self):
        return 1 + sum(c.count() for c in self.children)


def parse_record(d, p):
    if BIG[0]:
        end, nprops, proplen = struct.unpack_from('<QQQ', d, p); p += 24
    else:
        end, nprops, proplen = struct.unpack_from('<III', d, p); p += 12
    nullsz = 25 if BIG[0] else 13
    if end == 0 and nprops == 0 and proplen == 0:
        return None, p + nullsz
    namelen = d[p]; p += 1
    name = d[p:p + namelen].decode('utf-8', 'replace'); p += namelen
    pls = p
    props = []
    for _ in range(nprops):
        t = chr(d[p]); p += 1
        if t in ELEM:
            props.append(struct.unpack_from('<' + FMT[t], d, p)[0]); p += ELEM[t]
        elif t in ARR:
            alen, enc, clen = struct.unpack_from('<III', d, p); p += 12
            if enc == 0:
                raw = d[p:p + alen * ARR[t]]; p += alen * ARR[t]
            else:
                raw = d[p:p + clen]; p += clen
                try:
                    raw = zlib.decompress(raw)
                except Exception:
                    raw = b''
            props.append(('arr', t, alen, raw))
        elif t in ('S', 'R'):
            ln = struct.unpack_from('<I', d, p)[0]; p += 4
            val = d[p:p + ln]; p += ln
            props.append(val.decode('utf-8', 'replace') if t == 'S' else val)
        else:
            raise Exception(f'unknown prop type {t!r} at {p} in {name}')
    if proplen:
        p = pls + proplen
    kids = []
    while p < end - 1:
        c, np_ = parse_record(d, p)
        if c is None:
            p = np_; break
        kids.append(c); p = np_
    return N(name, props, kids), (end if end else p)


def load(path):
    d = open(path, 'rb').read()
    ver = struct.unpack_from('<I', d, 23)[0]
    BIG[0] = ver >= 7500
    p = 27
    roots = []
    while p < len(d):
        try:
            n, np_ = parse_record(d, p)
        except Exception:
            break
        if n is None:
            p = np_; break
        roots.append(n); p = np_
    return ver, roots


def walk(n):
    yield n
    for c in n.children:
        yield from walk(c)


def model_name(n):
    for pr in n.props:
        if isinstance(pr, str) and '\x00' in pr:
            return pr.split('\x00')[0]
    return None


def props70(n):
    out = {}
    for c in n.children:
        if c.name == 'Properties70':
            for p in c.children:
                if p.name == 'P' and isinstance(p.props[0], str):
                    out[p.props[0]] = p.props[4:]     # values start at index 4
    return out


def vec(v):
    a = [x for x in (v or []) if isinstance(x, (int, float))]
    while len(a) < 3:
        a.append(0.0)
    return tuple(float(x) for x in a[:3])


def load_scene(path):
    _, roots = load(path)
    models, other, raw = {}, {}, []
    for r in roots:
        for n in walk(r):
            if n.name == 'Model':
                models[n.props[0]] = (model_name(n), props70(n))
            elif n.name == 'Connections':
                for c in n.children:
                    if c.name == 'C' and len(c.props) >= 3 and c.props[0] == 'OO':
                        raw.append((c.props[1], c.props[2]))     # (child, parent)
            elif n.props and isinstance(n.props[0], int):
                other[n.props[0]] = n.name                      # uid -> non-Model name

    # A child can have SEVERAL `C OO` parents. 3ds Max re-saves add
    # `C OO <model> <CollectionExclusive>` for every model, and a naive
    # "last one wins" map then reports every node as root-level (which is
    # wrong and misleading). Prefer a Model parent; otherwise any parent
    # that is not a CollectionExclusive grouping object.
    cand = {}
    for child, par in raw:
        cand.setdefault(child, []).append(par)
    parent = {}
    for child, pars in cand.items():
        if child not in models:
            continue
        pick = next((p for p in pars if p in models), None)
        if pick is None:
            pick = next((p for p in pars if other.get(p) != 'CollectionExclusive'), pars[0])
        parent[child] = pick
    return models, parent


def chain(models, parent, uid):
    out, u, seen = [], uid, set()
    while u in models and u not in seen:
        seen.add(u); out.append(u); u = parent.get(u)
    return out            # child .. root


def main():
    path = sys.argv[1]
    subs = sys.argv[2:]
    models, parent = load_scene(path)
    total = 0
    ver, roots = load(path)
    for r in roots:
        total += r.count()
    print(f'{path}  version={ver}  roots={len(roots)}  totalNodes={total}  models={len(models)}')
    for r in roots[:8]:
        print(f'    root {r.name}  count={r.count()}')
    if not subs:
        return
    for uid, (nm, p) in models.items():
        if nm is None or not any(s in nm for s in subs):
            continue
        ch = chain(models, parent, uid)
        summed = [0.0, 0.0, 0.0]
        for u in ch:
            lt = vec(models[u][1].get('Lcl Translation'))
            summed = [summed[i] + lt[i] for i in range(3)]
        print(f"\n=== '{nm}'  LclT={vec(p.get('Lcl Translation'))} R={vec(p.get('Lcl Rotation'))}")
        print('    chain(root->leaf): ' + '  ->  '.join(
            f'{models[u][0]}{vec(models[u][1].get("Lcl Translation"))}' for u in reversed(ch)))
        print(f'    summed Lcl Translation = {summed}')


if __name__ == '__main__':
    main()
