---
name: 1s2fbx-roundtrip-verify
description: >-
  Verify (and debug) the round-trip fidelity of the 1S2Obj project's binary .1s <-> FBX converter.
  Use when asked whether a change to 1S2Obj/FBXExporter.cs, 1S2Obj/Program.cs, Obj21S/FbxParser.cs
  or Obj21S/Program.cs preserves a KartRider .1s track through export-to-FBX-and-back, or when a
  round-trip loses objects / collision bodies / animation, hangs, or produces a
  "缺少嵌套 object 子節點" / "no handle" log.
agent_created: true
---

# 1S2Obj round-trip verification

## ⚠️ FIRST: where the conversion actually runs
**Do not assume the user is running the local exe.** The user's `Desktop/1/1s.bat` does FBX→1S by
POSTing to a **remote API**:

```
curl -X POST http://frp.luohui666.com:7005/api/fbx/upload -F "file=@<x.fbx>" -H "apiKey: BaboYa!" -o <x>.1s
```

Server source: `C:\Users\Administrator\source\repos\ApiServices\ObjController.cs`
(`FbxController.Fbx21S`). It saves the upload to `fbx21s/` and spawns the **deployed binary**
`<AppContext.BaseDirectory>/libs/Obj21S.exe` — on the live host that is `D:\apiserver\libs\`.

Consequences you MUST check before debugging any "nothing changed" report:
1. **Local source edits/rebuilds never reach that endpoint.** Verify the deployed binary's mtime
   (e.g. `ApiServices/bin/.../libs/Obj21S.exe` was `2026-06-26` while the fixes landed `10-03..10-05`)
   and tell the user to copy the fresh `Obj21S.exe` into `D:\apiserver\libs\` and restart the service.
   `Obj21S.exe.config` / `Aspose.3D.dll` / `Aspose.3Dfor.NET.lic` are byte-identical across builds,
   so only the `.exe` needs replacing.
2. The endpoint wraps the exe in `process.WaitForExit(40000)` — a **40 second** cap. A big FBX
   (e.g. the 118 MB `Desktop/1/1.fbx`) exceeds it and the API returns **HTTP 408** with a JSON
   `{"console": "...exe stdout..."}` body. `1s.bat` has no `-f/--fail`, so that JSON is silently
   written to `<name>.1s` as a bogus 1S. Always check the HTTP code
   (`curl -w "http=%{http_code}"`) — a real result is a binary ~9.4 MB `AA 47` stream.
3. `1S2Obj.exe` for the 1S→FBX direction is also deployed the same way (`libs\1S2Obj.exe`).

## What this project is
Two console apps in `1S2Obj.sln` (**TargetFrameworkVersion `v4.8`**, Aspose.ThreeD 26.4.0 for FBX):
- `1S2Obj` = `.1s -> FBX` exporter (entry `1S2Obj/Program.cs Main`, exporter `1S2Obj/FBXExporter.cs`).
- `Obj21S` = `FBX -> .1s` importer (entry `Obj21S/Program.cs`, parser `Obj21S/FbxParser.cs`).

## The .1s marker scheme
Every object starts with `AA 47` + 4 bytes = little-endian **Adler32(typeName)**
(Adler32 with `a=0,b=0`, `MOD=65521`, over ASCII bytes).
Useful hashes:
`ToMovableObject=E005612E Relement=3C03070E FloatTontroller=2B06FF2F PRSTontroller=2A054B22
TexProperty=9604791A BackFaceProperty=45063932 AlphaProperty=4B055923 ToDummy=CF02A80A
ToBlackPlane=9004F81C ReTriList=8203D410 TrackContainer=9805F928`.

To decode an unknown 4-byte hash run the Adler32 over candidate type names.

## Procedure (always run the full loop, never trust a partial test)
1. Build: `dotnet build 1S2Obj.sln -c Release -v m -nologo`
   (expect **0 errors**; **3 pre-existing `CS0162` unreachable-code warnings** in `FbxParser.cs`
   L1064/1763/2158 are normal — don't chase them).
2. Export: `1S2Obj/bin/Release/1S2Obj.exe <in.1s> <saveDir>`
   -> writes `<saveDir>/<parentFolderName>_<fileBase>.fbx` (see `Program.cs` L248).
   So `_rt3/moonhill_I04/track.1s` with saveDir `_rt3` -> `_rt3/moonhill_I04_track.fbx`.
3. Import: `Obj21S/bin/Release/Obj21S.exe <in.fbx> <out.1s> < /dev/null`
   **`< /dev/null` is mandatory** — `CheckTransformModify` calls `Console.ReadLine()` at startup and
   will hang forever without EOF on stdin (the process then looks stuck / gets SIGTERM, out.1s 0 bytes).
4. Compare markers (`scripts/marker_diff.py`): scan both `.1s` for `AA 47 <4 bytes>`, tally by
   decoded type, diff the tallies. Identical tallies == structurally lossless.
5. Compare the ToMovableObject **container Coords** (the "collision bodies") with a
   container-dump script (see `scripts/` or `Desktop/1/_fix/cmp_mo.py`): read every
   `ToMovableObject_*` container's `ScaleBase/Coord/Scale` from both `.1s` and report per-index
   mismatches. **Mismatches must be 0.** (Marker tallies alone will NOT catch a container whose
   Coord was silently zeroed — the marker count is unchanged. This is the #1 regression to check.)
6. (Strongest, structural) Read the FBX hierarchy directly with `scripts/fbx_hierarchy.py <fbx> [nameSub]`
   (stdlib only, no Aspose/SDK). It prints `totalNodes`/`models` and, given a substring, the
   root->leaf `Connections` chain + summed `Lcl Translation`. Use it to confirm the container node is
   `LclT=(0,0,0)` and the child `#mo_*` still carries the world transform.
7. **Collision-marker check (do NOT skip if the complaint is "碰撞體沒了 / no collision")**:
   `python scripts/fbx_udp.py <fbx> <collisionNodeName>` must show `AdditionalProperty=` on the
   node that owns the collision mesh; then run the game parser
   (`npx tsx .tmp/mo_check.ts <roundtrip.1s>`) and confirm `tris>0`, `profile=[ob]`, `issues=0`
   — matching the original file's numbers. See "The collision marker" section.

## ToMovableObject invariants (the thing that keeps breaking)
- `.1s` semantics: for each `ToMovableObject_<name>` the **container node's own Coord/ScaleBase/Scale**
  and the nested occurrence `#mo_<Name>` (a `Relement`) **each independently store the same WORLD
  transform**. With no animation they are equal; with animation the occurrence's
  `PRSTontrollerPosition` keyframes are world coords and **first key == container Coord**.
  They are **NOT a parent x child composition** — but FBX can only express hierarchy via
  parent x child multiplication.
- Consequence: the exporter keeps the container node at `Matrix4.Identity` (structural placeholder)
  and lets the child carry the true world transform + world-space animation. If the container's real
  matrix is hung on the node too, FBX applies it a second time and every `mo_*` animation position
  goes wrong (that was the `9e12285` regression, fixed by forcing Identity).
- **But** forcing Identity destroys the container's own Coord on the FBX side. Since FBX vertices
  live in Model.Properties70 (not in a place the importer re-derives), the container Coord must be
  carried out-of-band. The exporter therefore writes a `ToMovableObjectTransformProperty` UDP
  string (15 space-separated floats `"R"` format: 9 ScaleBase + 3 Coord + 3 Scale), which the
  property-aggregation at `FBXExporter.cs` L~119-152 folds into FBX `UDP3DSMAX` because the key
  contains `Property`.
- On import (`FbxParser.cs` `ToMovableObject_` branch, ~L526-544), the container transform is filled
  from three sources in order:
  1. `功能.EvaluateGlobalTransform(false)` — **only if non-identity** (user dragged the container in Max);
  2. `TryWriteContainerTransform(dict, bw)` — parse the `ToMovableObjectTransformProperty` side-channel (L3131);
  3. legacy fallback — `ChildNodes[0].EvaluateGlobalTransform(false)` (for FBX made before the side-channel existed).

### ⚠️ CORRECTED: what `EvaluateGlobalTransform` actually returns
Earlier notes here claimed `EvaluateGlobalTransform(false)` "returns the node's OWN local matrix".
**That was wrong.** Verified by a direct Aspose probe (see `scripts/`/notes, 2026-10-07):
- `node.EvaluateGlobalTransform(bool withGeometricTransform)` returns the **GLOBAL / world matrix** —
  it multiplies the whole ancestor chain. The `bool` only decides whether the node's *geometric*
  transform (pivot offset) is folded in; it has nothing to do with ancestors.
- `node.Transform.TransformMatrix` is the **LOCAL** matrix.

So why did the old A/B "prove" they were equal? Because in that test the parent (`ToMovableObject`
container) had been forced to `Identity`, so global == local — **the A/B was inconclusive, not proof.**
The tell-tale is `ObjByLuoHui`: in the raw exported FBX it carries `Lcl Rotation=(-90,0,0)` and
`Lcl Scaling=(0.01,0.01,0.01)`, and the probe shows `bp.EvaluateGlobalTransform(false).row3` scaled by
0.01.

**Why the importer still behaves correctly:** `Write1S` (L170-172) rewrites `ObjByLuoHui` to
`Matrix4.Translate(pos)`, i.e. it **drops the 0.01 scale and the -90°X rotation**, keeping only its
translation. So for a node that is a *direct child of `ObjByLuoHui` with zero translation*, the global
matrix is numerically equal to its local matrix. That coincidence is what made the wrong note look right.
For a node nested deeper, global and local differ — and **global is the one you want** when a `.1s`
field has no transform slot of its own (BP, minimap): it captures a user's grouping/moving in Max.

- `Matrix4 * Vector4` is the only defined order (`Vector4 * Matrix4` does not compile in Aspose 26.4).
  Its semantics are **row-vector** `v·M`: translation comes from the last ROW (`m30,m31,m32`), and a
  direction with `w=0` automatically drops translation. Probe: `M*v` for `v=(1,0,0,1)`, translation
  `(10,20,30)`, col0 `(0,1,0)` → `(10,19,30)`.
  Then `AA47Select(ChildNodes[0], bw)` writes the occurrence (its local == world, no parent/child conversion) and the `u32` ordinal.
- **Do not** reintroduce a parent-local `P⁻¹·W` conversion: it would also force converting the
  animation (1701 position keys + ~308 **quaternion** rotation keys) and the importer writes rotations
  back as **Euler type4**, so Euler<->Quaternion round-trips are risky. Keeping the container Identity
  avoids touching animation entirely.

## The collision marker (why `mo_*` "loses its collision body" in game)
kartsim is the authoritative reader (`C:\Users\Administrator\source\repos\kartsim`,
`src/resources/track/TrackObstacleProjection.ts`). It only emits collision triangles for a
`ToMovableObject` when **both** hold:
1. the container's property tree has `<object type="obstacle">` (carried by `ToMovableObjectProperty`), and
2. some **descendant** `Relement` (not the container, and not the mesh) has its own
   `additionalProperty` containing `ob` (and usually `press`) — that node's `ReTriList` is what
   becomes the collision triangles.
- Condition 2 lives in `.1s` as the `Relement` tail's trailing `AA 27`/`BB 27` binary-XML block
  (index 12 of `Modelattr`), **not** in `TexProperty`/`AlphaProperty`/`ZBufProperty`.
- **The two-sided bug that made collision vanish on every round-trip** (fixed `2026-10-06`):
  - export: `Program.cs Modelattr` stored it under `PartObj.Properties["_additionalProp"]` —
    `"_additionalProp"` does **not** contain the substring `Property`, so `FBXExporter`'s
    `UDP3DSMAX` filter dropped the whole tree. Fixed by renaming the key (and the matching
    `CopyChildList` template key) to **`AdditionalProperty`**.
  - import: `FbxParser.cs Modelattr` ended the property block with a hardcoded
    `//_additionalProp  bw.Write(false);` — it never restored the tree even when present.
    Fixed to read `dict["AdditionalProperty"]` and emit `AA 27` + `MeshId++` +
    `Program.WriteProperty(ParsePropertyText(value), bw)`, mirroring the `ToMovableObjectProperty`
    path. Both the `AA 27` (declare) and `BB 27` (copy-reuse) export branches are covered
    because both go through `Copy.Item1`.
- Verify with the game's own parser, not by eye:
  `cd C:\Users\Administrator\source\repos\kartsim && npx tsx .tmp/mo_check.ts <file.1s>`
  (`mo_check.ts` is a local scratch script, git-ignored). A healthy file prints
  `ADMIT mo_box1880 tris=10 hasPrs=true press=directional profile=[ob]` and
  `runtime issues total=0`. `tris=0 … profile=[]` == the collision flag was lost.
- **A pre-existing FBX (e.g. made by the old exporter) cannot be rescued by the importer fix** —
  the flag was already gone before the FBX was written. The source `.1s` must be re-exported with
  the fixed `1S2Obj.exe`. Proven: importing `Desktop/1/1.fbx` with the fixed importer produced a
  `test.1s` byte-identical (same MD5) to the old one.

## `ToBlackPlane` (BP) must be baked to world — it has no transform slot in `.1s`
`ToBlackPlane` (`AA 47 90 04 F8 1C`) is a 4-vertex occlusion plane. Its `.1s` layout is
**name, optional property, 4 verts, 1 normal, 4 bytes** — there is **no node-transform field**.
Therefore the 4 stored vertices ARE world coordinates; official maps work because their BP nodes
happen to be identity, so local == world.
- The importer used to write `Mesh.ControlPoints` raw. Any BP the user moved / merged in Max (node
  transform != identity) then landed at its *original* map position with a wrong normal — the classic
  "R02's bp01 stayed where R02 put it instead of following the placement into R11" report.
- Fix (2026-10-07, same idiom as `xt_minimap`): bake with the node's **global** matrix —
  `Matrix4 m = 功能.EvaluateGlobalTransform(false);` then `Vector4 w = m * new Vector4(x,y,z,1)`
  per vertex, and `m * new Vector4(nx,ny,nz,0)` + normalize for the normal (w=0 drops translation).
- No exporter change is needed: the exporter already writes the world verts as the mesh's local
  coords with an identity node, which is exactly the inverse.
- Verified: built a probe that sets `bp01.Translation=(100,200,300)` and rotates `bp02` 90° about Z;
  the round-tripped `.1s` gave `bp01` verts = original+(100,200,300) and `bp02` normal = `(-1,0,0)`.
  Untouched `bp03..bp05` unchanged. Full round-trip of `moonhill_R02` (8 BP) and the bumpy
  `village_R11` cases = **0 mismatches** vs the official files.
- `scripts/bp_dump.py <file.1s>` dumps every BP block (id / name / 4 verts / normal / 4 tail bytes)
  for exactly this comparison.

## Known gotchas
- Container Coord silently becoming ~0 after a round-trip = the side-channel is missing/not read. Fix
  by checking both `TryWriteContainerTransform` (import) and the `partObj.Properties[...]` write (export);
  the property key MUST contain the substring `Property` to survive into `UDP3DSMAX`.
- Long exports: the shell wrapper may report SIGTERM while the exe actually finished — always check
  the output `.fbx` mtime/size and the log's last line (`FBX export success: ...`) before concluding failure.
- A truncated FBX (`Malformed FBX file` on load) means the export was killed mid-write; re-export in foreground.
- A `AA 47 XXXX` hit inside float arrays is a **false positive** (e.g. `c3 43 23 b8` is the float
  -163.7, not a marker). Confirm the offset sits on an object boundary before trusting it.
- `#mo_*` nodes are Relements nested under `ToMovableObject_*`; the importer writes them through the
  `default` (dummy) branch of `AA47Select` -> `StructurePRS` + `Modelattr`, so no `#mo_` name branch is needed.
- `StructurePRS` writes `bw.Write((short)node.ChildNodes.Count); bw.Write((short)0);` then recurses
  `AA47Select`, confirming the `#mo_*` occurrence carries only its own transform.
- The exporter only embeds property values whose key contains `Property` into FBX `UDP3DSMAX`
  (around `FBXExporter.cs` L119-152). Any `.1s` property the importer wants back must be stored under a
  `*Property*` key. `BB 27` (copy-reuse) branches that only fill `keyframeDataList` silently lose data.
- Binary-FBX parsing traps (see `scripts/fbx_hierarchy.py`): Model `Properties70` `P` records are
  `[name,type,label,flags,v0,v1,v2]` so **numeric values start at index 4**; `Connections` `C` props
  are `[typeString, childUid, parentUid]` so **props[0] is the type string** — filter numerics before
  reading a vector.
- **A node can have more than one `C OO` parent.** 3ds Max re-saves add
  `C OO <model> <CollectionExclusive>` for every model. A naive `parent[child] = parentUid` map lets
  that overwrite the real parent and makes **every** node look root-level — which produced a completely
  wrong (and confidently reported) "the nodes are flat, not nested" conclusion once. `load_scene()` now
  prefers a `Model` parent and ignores `CollectionExclusive`. If a hierarchy ever looks suspiciously
  flat, dump the raw connections per node instead of trusting the map.
- A 3ds Max-exported FBX is **FBX 7400** and carries `CollectionExclusive` groups; the exporter here
  writes **FBX 7700** with no collections. Same hierarchy either way, so a version/`CollectionExclusive`
  difference is NOT a structural difference and NOT the cause of a lost object.
- Comparing two `.1s` by size/markers/containers is not enough to locate a defect: tally the differing
  byte offsets against the nearest preceding `AA 47` marker and report counts **per marker type**. A
  clean round-trip here still shows ~814 differing bytes — 534 inside `ReTriList` (vertex float LSBs),
  94 in `TexProperty`, 1 in a `ToMovableObject` basis-vector component of magnitude ~1e-18 (a sign
  flip). Those are noise, not loss; don't chase them.

## Scripts in this skill
- `scripts/marker_diff.py <a.1s> <b.1s>` — tally/diff `AA 47 <type>` markers between two `.1s` files (step 4).
- `scripts/mo_containers.py <a.1s> [b.1s]` — dump and diff every `ToMovableObject_*` container's
  `ScaleBase`/`Coord`/`Scale` (the "collision body" placement). **Run this on every round-trip**;
  marker tallies alone cannot see a Coord silently zeroed to the origin (step 5).
- `scripts/fbx_hierarchy.py <fbx> [nameSub ...]` — stdlib-only binary-FBX reader; node/model counts and
  the root->leaf transform chain + summed Lcl Translation for matching Models (step 6).
  (Ported from the proven `Desktop/1/_fix/fbx_chain.py`; runs without Aspose or the FBX SDK.)
  Honours multi-parent nodes — prefer a `Model` parent over `CollectionExclusive`.
- `scripts/fbx_udp.py <fbx> [nameSub ...]` — dump the `UDP3DSMAX` blob of matching Models. The fastest
  way to prove a property survived EX>FBX (see "The collision marker" above; e.g.
  `python scripts/fbx_udp.py 1.fbx box01` should show an `AdditionalProperty=` line).
- `scripts/bp_dump.py <file.1s>` — dump every `ToBlackPlane` block (id / name / 4 verts / normal / tail
  bytes). Use it to diff BP placement before/after a round-trip (all values must be identical when the
  source BP node was identity; if the user moved it, the round-trip should show the moved coords).
