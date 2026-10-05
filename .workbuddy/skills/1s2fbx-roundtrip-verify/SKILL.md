---
name: 1s2fbx-roundtrip-verify
description: >-
  Verify (and debug) the round-trip fidelity of the 1S2Obj project's binary .1s <-> FBX converter.
  Use when asked whether a change to 1S2Obj/FBXExporter.cs, 1S2Obj/Program.cs, Obj21S/FbxParser.cs
  or Obj21S/Program.cs preserves a KartRider .1s track through export-to-FBX-and-back, or when a
  round-trip loses objects/animation, hangs, or produces a "缺少嵌套 object 子節點" / "no handle" log.
agent_created: true
---

# 1S2Obj round-trip verification

## What this project is
Two console apps in `1S2Obj.sln` (net46/net8, Aspose.ThreeD for FBX):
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
1. Build: `dotnet build 1S2Obj.sln -c Release -v m -nologo` (expect 0 errors).
2. Export: `1S2Obj/bin/Release/1S2Obj.exe <in.1s> <saveDir>`
   -> writes `<saveDir>/<parentFolderName>_<fileBase>.fbx` (see `Program.cs` L248).
   So `_rt3/moonhill_I04/track.1s` with saveDir `_rt3` -> `_rt3/moonhill_I04_track.fbx`.
3. Import: `Obj21S/bin/Release/Obj21S.exe <in.fbx> <out.1s> < /dev/null`
   **`< /dev/null` is mandatory** — `CheckTransformModify` calls `Console.ReadLine()` at startup and
   will hang forever without EOF on stdin (the process then looks stuck / gets SIGTERM, out.1s 0 bytes).
4. Compare markers (python, see `scripts/marker_diff.py`): scan both `.1s` for `AA 47 <4 bytes>`,
   tally by decoded type, diff the tallies. Identical tallies == structurally lossless.
5. (Optional, strongest) Dump FBX node trees with the `fbxdump` tool and diff the `#mo_*` /
   `ToMovableObject_*` sections and `total nodes` count. Byte-identical section == nesting preserved.

## FBX node-dump tool
`C:/Users/Administrator/Desktop/1/_rt_work/fbxdump` (net8 + Aspose.3D + `Aspose.3Dfor.NET.lic`
copied next to the exe). Run `bin/Debug/net8.0/fbxdump.exe <fbx>`. It prints `total nodes`,
`ObjByLuoHui children (n)`, all `ToMovableObject_*` and `#mo_*` nodes with parent/children/T/globalT.

## Known gotchas
- Long exports: the shell wrapper may report SIGTERM while the exe actually finished — always check
  the output `.fbx` mtime/size and the log's last line (`FBX export success: ...`) before concluding failure.
- A truncated FBX (`Malformed FBX file` on load) means the export was killed mid-write; re-export in foreground.
- A `AA 47 XXXX` hit inside float arrays is a **false positive** (e.g. `c3 43 23 b8` is the float
  -163.7, not a marker). Confirm the offset sits on an object boundary before trusting it.
- `#mo_*` nodes are Relements nested under `ToMovableObject_*`; the importer writes them through the
  `default` (dummy) branch of `AA47Select` -> `StructurePRS` + `Modelattr`, so no `#mo_` name branch is needed.
- The exporter only embeds property values whose key contains `Property` into FBX `UDP3DSMAX`
  (`FBXExporter.cs` L107-117). Any `.1s` property the importer wants back must be stored under a
  `*Property*` key. `BB 27` (copy-reuse) branches that only fill `keyframeDataList` silently lose data.
