bl_info = {
    "name": "KartRider 1s 解析器",
    "author": "LuoHui",
    "version": (0, 5, 3),
    "blender": (4, 2, 0),
    "location": "File > Import-Export",
    "description": "Import/Export KartRider .1s with editable control empties, split normals, and experimental topology export",
    "category": "Import-Export",
}

import bpy
import bmesh
import struct
import os
from mathutils import Matrix, Vector
from collections import defaultdict, Counter
from bpy.props import StringProperty, FloatProperty, BoolProperty
from bpy_extras.io_utils import ImportHelper, ExportHelper

MESH_FLAG = bytes.fromhex('AA4746042A19')
DUMMY_FLAG = bytes.fromhex('AA473C03070E')
REKART_FLAG = bytes.fromhex('AA4749028C07')
MODEL_MARKER = bytes.fromhex('AA27')
MODEL_COPY_MARKER = bytes.fromhex('BB27')
MODELATTR_HEADER = bytes.fromhex('00 00 00 00 00 EE E3 6C 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 01')
TRANSFORM_SIZE = 130
MESH_SKIP_BEFORE = 40
MESH_SKIP_AFTER = 50
PROGRAM_PRS_SIZE = 84
DEBUG_TEXT_NAME = "1S_IO_Debug.log"


# ------------------------------
# Debug
# ------------------------------
def _ensure_debug_text(clear=False):
    txt = bpy.data.texts.get(DEBUG_TEXT_NAME)
    if txt is None:
        txt = bpy.data.texts.new(DEBUG_TEXT_NAME)
    if clear:
        txt.clear()
    return txt


def debug_log(msg: str, enabled: bool = True):
    if not enabled:
        return
    line = str(msg)
    print(f"[1S IO] {line}")
    try:
        txt = _ensure_debug_text(False)
        txt.write(line + "\n")
    except Exception:
        pass


# ------------------------------
# Transform helpers
# ------------------------------
def unpack_transform(raw: bytes) -> dict:
    floats = struct.unpack('<12f', raw[:48])
    basis = Matrix((
        (floats[0], floats[1], floats[2]),
        (floats[3], floats[4], floats[5]),
        (floats[6], floats[7], floats[8]),
    ))
    pos = Vector((floats[9], floats[10], floats[11]))
    return {
        'raw': raw,
        'basis': basis,
        'pos': pos,
        'rest': raw[48:],
    }


def pack_transform(xf: dict) -> bytes:
    basis = xf['basis']
    pos = xf['pos']
    vals = [
        basis[0][0], basis[0][1], basis[0][2],
        basis[1][0], basis[1][1], basis[1][2],
        basis[2][0], basis[2][1], basis[2][2],
        pos.x, pos.y, pos.z,
    ]
    return struct.pack('<12f', *vals) + xf['rest']


def matrix_from_transform(xf: dict, scale: float = 1.0) -> Matrix:
    m = xf['basis'].to_4x4()
    p = xf['pos'] * scale
    m.translation = p
    return m


def transform_from_matrix(local_matrix: Matrix, original_xf: dict, scale: float = 1.0) -> dict:
    lm = local_matrix.copy()
    basis = lm.to_3x3()
    pos = lm.to_translation() / scale
    out = dict(original_xf)
    out['basis'] = basis
    out['pos'] = pos
    return out


# ------------------------------
# Parser / Writer
# ------------------------------
class OneS_Reader:
    def __init__(self, data: bytes, debug_enabled: bool = False):
        self.data = data
        self.offset = 0
        self.debug_enabled = debug_enabled

    def log(self, msg: str):
        debug_log(msg, self.debug_enabled)

    def rb(self, n: int) -> bytes:
        v = self.data[self.offset:self.offset + n]
        self.offset += n
        return v

    def r(self, fmt: str, size: int):
        v = struct.unpack_from(fmt, self.data, self.offset)
        self.offset += size
        return v

    def r1(self, fmt: str, size: int):
        return self.r(fmt, size)[0]

    def read_name(self, nc: int) -> str:
        chars = []
        for _ in range(nc):
            ch = struct.unpack_from('<H', self.data, self.offset)[0]
            self.offset += 2
            chars.append(chr(ch))
        return ''.join(chars)

    def read_program_prs(self) -> dict:
        name = self.read_name(self.r1('<i', 4))
        nchild = self.r1('<H', 2)
        ver = self.r1('<H', 2)
        children = []
        for _ in range(nchild):
            child = self.read_program_object()
            if child is not None:
                children.append(child)
        raw = self.rb(PROGRAM_PRS_SIZE)
        xf = unpack_transform(raw + bytes(max(0, TRANSFORM_SIZE - PROGRAM_PRS_SIZE)))
        return {'name': name, 'children': children, 'self_xform': xf, 'program_prs': raw, 'program_ver': ver}

    def skip_modelattr(self):
        start = self.offset
        self.rb(0x21)
        self.rb(1)
        for _ in range(11):
            if self.r1('<?', 1):
                self.read_program_object(skip_only=True)
        if self.r1('<?', 1):
            check = self.rb(2)
            self.r1('<H', 2)
            if check == MODEL_MARKER:
                self.skip_property_tree()
        return self.data[start:self.offset]

    def skip_property_tree(self):
        nc = self.r1('<i', 4)
        self.read_name(nc)
        ac = self.r1('<i', 4)
        for _ in range(ac):
            self.read_name(self.r1('<i', 4))
            vtype = self.r1('<B', 1)
            if vtype == 0:
                self.r1('<i', 4)
            elif vtype == 1:
                self.r1('<f', 4)
            elif vtype == 2:
                self.read_name(self.r1('<i', 4))
            elif vtype == 3:
                self.r1('<?', 1)
            elif vtype == 4:
                self.rb(8)
            else:
                return
        cc = self.r1('<i', 4)
        for _ in range(cc):
            self.skip_property_tree()

    def read_program_object(self, skip_only=False):
        start = self.offset
        flag = self.rb(6)
        if flag == MESH_FLAG:
            id_ = self.r1('<H', 2)
            obj = self.read_program_mesh_body()
            obj['id'] = id_
            obj['oflag'] = flag
            obj['cflag'] = flag
            return None if skip_only else obj
        if flag == DUMMY_FLAG:
            id_ = self.r1('<H', 2)
            prs = self.read_program_prs()
            modelattr = self.skip_modelattr()
            obj = {'type': 'DUMMY', 'name': prs['name'], 'children': prs['children'], 'self_xform': prs['self_xform'], 'id': id_, 'oflag': flag, 'cflag': flag, 'program_ver': prs.get('program_ver'), 'modelattr_raw': modelattr}
            return None if skip_only else obj
        if flag == REKART_FLAG:
            id_ = self.r1('<H', 2)
            prs = self.read_program_prs()
            modelattr = self.skip_modelattr()
            obj = {'type': 'DUMMY', 'name': 'ReKart', 'children': prs['children'], 'self_xform': prs['self_xform'], 'id': id_, 'oflag': flag, 'cflag': flag, 'program_ver': prs.get('program_ver'), 'modelattr_raw': modelattr}
            obj['rekart_extra'] = self.rb(40) if self.offset + 40 <= len(self.data) else b''
            return None if skip_only else obj
        if flag == bytes.fromhex('AA474B055923'):
            self.rb(17)
            return None
        if flag == bytes.fromhex('AA4745063932'):
            self.rb(6)
            return None
        if flag == bytes.fromhex('AA478104AA19'):
            self.rb(26)
            return None
        if flag == bytes.fromhex('AA479204561A'):
            self.rb(30)
            return None
        if flag[:2] == b'\xBB\x47':
            self.offset = start + 4
            return None
        raise ValueError(f"Unknown Program.cs flag {flag.hex()} at {start}")

    def read_program_mesh_body(self) -> dict:
        body_start = self.offset
        prs = self.read_program_prs()
        modelattr = self.skip_modelattr()
        alpha = b''
        if prs['name'] != 'face':
            alpha = self.rb(4)

        mflag = self.rb(2)
        mid = self.r1('<H', 2)
        if mflag == MODEL_COPY_MARKER:
            self.log(f"MESH COPY skipped name={prs['name']!r} model_id={mid} off=0x{body_start:08X}")
            return {'type': 'DUMMY', 'name': prs['name'], 'children': prs['children'], 'self_xform': prs['self_xform'], 'program_prs': prs.get('program_prs'), 'program_ver': prs.get('program_ver'), 'modelattr_raw': modelattr}
        if mflag != MODEL_MARKER:
            raise ValueError(f"MESH ERROR:{mflag.hex()} at {self.offset - 4}")

        vc = self.r1('<i', 4)
        verts = [self.r('<3f', 12) for _ in range(vc)]
        nc = self.r1('<i', 4)
        normals = [self.r('<3f', 12) for _ in range(nc)]
        uvc = self.r1('<i', 4)
        uvs = []
        for _ in range(uvc):
            id1, id2 = self.r('<2H', 4)
            u, v = self.r('<2f', 8)
            uvs.append((id1, id2, u, v))
        fc = self.r1('<i', 4)
        faces = []
        for _ in range(fc):
            uvi = self.r('<3H', 6)
            adj = self.r('<3H', 6)
            vi = self.r('<3H', 6)
            pad_bytes = self.rb(2)
            faces.append((uvi, adj, vi, pad_bytes))

        self.log(f"PROGRAM MESH name={prs['name']!r} off=0x{body_start:08X} model_id={mid} verts={vc} normals={nc} uvs={uvc} faces={fc}")
        return {
            'type': 'MESH', 'name': prs['name'], 'children': prs['children'],
            'skip40': b'', 'skip50': b'',
            'pos': tuple(prs['self_xform']['pos']), 'scale': (1.0, 1.0, 1.0), 'bbmin': (0.0, 0.0, 0.0), 'bbmax': (0.0, 0.0, 0.0),
            'marker': mflag, 'model_id': mid,
            'program_prs': prs.get('program_prs'), 'program_ver': prs.get('program_ver'), 'self_xform': prs['self_xform'], 'modelattr_raw': modelattr, 'alpha_raw': alpha,
            'verts': verts, 'normals': normals, 'uvs': uvs, 'faces': faces,
        }

    def read_mesh_body(self, name: str) -> dict:
        body_start = self.offset
        skip40 = self.rb(MESH_SKIP_BEFORE)
        pos = self.r('<3f', 12)
        scale = self.r('<3f', 12)
        bbmin = self.r('<3f', 12)
        bbmax = self.r('<3f', 12)
        skip50 = self.rb(MESH_SKIP_AFTER)

        mflag = self.rb(2)
        mid = self.r1('<h', 2)
        vc = self.r1('<i', 4)
        verts = [self.r('<3f', 12) for _ in range(vc)]
        nc = self.r1('<i', 4)
        normals = [self.r('<3f', 12) for _ in range(nc)]
        uvc = self.r1('<i', 4)
        uvs = []
        for _ in range(uvc):
            id1, id2 = self.r('<2h', 4)
            u, v = self.r('<2f', 8)
            uvs.append((id1, id2, u, v))
        fc = self.r1('<i', 4)
        faces = []
        for _ in range(fc):
            uvi = self.r('<3h', 6)
            adj = self.r('<3h', 6)
            vi = self.r('<3h', 6)
            pad_bytes = self.rb(2)
            faces.append((uvi, adj, vi, pad_bytes))

        body_end = self.offset
        self.log(
            f"MESH name={name!r} off=0x{body_start:08X}..0x{body_end:08X} model_id={mid} "
            f"verts={vc} normals={nc} uvs={uvc} faces={fc} pos={pos} scale={scale} bbmin={bbmin} bbmax={bbmax} marker={mflag.hex()}"
        )
        sample = []
        for fe in faces[:5]:
            sample.append({'uvi': fe[0], 'adj': fe[1], 'vi': fe[2], 'pad': int.from_bytes(fe[3], 'little')})
        self.log(f"  FACE SAMPLE name={name!r} sample={sample}")

        return {
            'type': 'MESH', 'name': name,
            'skip40': skip40, 'skip50': skip50,
            'pos': pos, 'scale': scale, 'bbmin': bbmin, 'bbmax': bbmax,
            'marker': mflag, 'model_id': mid,
            'verts': verts, 'normals': normals, 'uvs': uvs, 'faces': faces,
        }

    def read_transform(self) -> dict:
        start = self.offset
        raw = self.rb(TRANSFORM_SIZE)
        xf = unpack_transform(raw)
        self.log(
            f"XFORM off=0x{start:08X}..0x{self.offset:08X} pos=({xf['pos'].x}, {xf['pos'].y}, {xf['pos'].z}) "
            f"basis={[tuple(round(x,6) for x in row) for row in xf['basis']]}"
        )
        return xf

    def read_dummy_body(self, name: str) -> dict:
        body_start = self.offset
        nchild = self.r1('<i', 4)
        self.log(f"DUMMY name={name!r} off=0x{body_start:08X} child_count={nchild}")
        children = []
        for _ in range(nchild):
            child_hdr = self.offset
            cflag = self.rb(6)
            cid = self.r1('<h', 2)
            cnc = self.r1('<i', 4)
            cname = self.read_name(cnc)
            self.log(f"  child flag={cflag.hex()} id={cid} name={cname!r} hdr_off=0x{child_hdr:08X}")
            if cflag == MESH_FLAG:
                child = self.read_mesh_body(cname)
            elif cflag == DUMMY_FLAG:
                child = self.read_dummy_body(cname)
            else:
                raise ValueError(f"Unknown flag {cflag.hex()} at {self.offset - 6}")
            child['id'] = cid
            child['cflag'] = cflag
            children.append(child)
        self_xform = self.read_transform()
        return {'type': 'DUMMY', 'name': name, 'children': children, 'self_xform': self_xform}

    def parse(self) -> dict:
        start = self.offset
        hflag = self.rb(6)
        if hflag == REKART_FLAG:
            self.offset = start
            obj = self.read_program_object()
            trailer = self.data[self.offset:]
            self.log(f"PROGRAM FILE trailer_offset=0x{self.offset:08X} trailer_size={len(trailer)}")
            return {'hflag': hflag, 'skip6': b'', 'obj_count': 1, 'objects': [obj], 'trailer': trailer}

        skip6 = self.rb(6)
        obj_count = self.r1('<i', 4)
        self.log(f"FILE header_off=0x{start:08X} hflag={hflag.hex()} skip6={skip6.hex()} obj_count={obj_count}")
        objects = []
        for i in range(obj_count):
            hdr_off = self.offset
            flag = self.rb(6)
            id_ = self.r1('<h', 2)
            nc = self.r1('<i', 4)
            name = self.read_name(nc)
            self.log(f"TOP obj_index={i} hdr_off=0x{hdr_off:08X} flag={flag.hex()} id={id_} name={name!r}")
            if flag == MESH_FLAG:
                obj = self.read_mesh_body(name)
            elif flag == DUMMY_FLAG:
                obj = self.read_dummy_body(name)
            else:
                raise ValueError(f"Unknown top-level flag {flag.hex()} at {self.offset - 6} (Obj {i})")
            obj['id'] = id_
            obj['oflag'] = flag
            objects.append(obj)
        trailer = self.data[self.offset:]
        self.log(f"FILE trailer_offset=0x{self.offset:08X} trailer_size={len(trailer)}")
        return {'hflag': hflag, 'skip6': skip6, 'obj_count': obj_count, 'objects': objects, 'trailer': trailer}


class OneS_Writer:
    def __init__(self):
        self.buf = bytearray()

    def wb(self, b):
        self.buf.extend(b)

    def w(self, fmt, *v):
        self.buf.extend(struct.pack(fmt, *v))

    def write_name(self, n):
        for c in n:
            self.w('<H', ord(c))

    def write_program_prs(self, obj, name_override=None):
        nm = obj.get('name', '') if name_override is None else name_override
        self.w('<i', len(nm))
        self.write_name(nm)
        cs = obj.get('children', [])
        self.w('<H', len(cs))
        self.w('<H', int(obj.get('program_ver', 0)))
        for c in cs:
            self.write_program_object(c)
        self.wb(pack_transform(obj['self_xform'])[:PROGRAM_PRS_SIZE])

    def write_modelattr(self, obj):
        self.wb(obj.get('modelattr_raw') or MODELATTR_HEADER)

    def write_program_mesh_body(self, obj):
        self.write_program_prs(obj)
        self.write_modelattr(obj)
        if obj.get('name') != 'face':
            self.wb(obj.get('alpha_raw') or struct.pack('<f', 0.0))
        self.wb(obj.get('marker', MODEL_MARKER))
        self.w('<H', int(obj.get('model_id', 0)))
        self.w('<i', len(obj['verts']))
        for vx, vy, vz in obj['verts']:
            self.w('<3f', vx, vy, vz)
        self.w('<i', len(obj['normals']))
        for nx, ny, nz in obj['normals']:
            self.w('<3f', nx, ny, nz)
        self.w('<i', len(obj['uvs']))
        for id1, id2, u, v in obj['uvs']:
            self.w('<2H', int(id1), int(id2))
            self.w('<2f', u, v)
        self.w('<i', len(obj['faces']))
        for fe in obj['faces']:
            self.w('<3H', *(int(x) & 0xFFFF for x in fe[0]))
            self.w('<3H', *(((0xFFFF if int(x) < 0 else int(x)) & 0xFFFF) for x in fe[1]))
            self.w('<3H', *(int(x) & 0xFFFF for x in fe[2]))
            pad_bytes = fe[3] if isinstance(fe[3], (bytes, bytearray)) else struct.pack('<H', int(fe[3]) & 0xFFFF)
            self.wb(pad_bytes)

    def write_program_object(self, obj):
        self.wb(obj.get('oflag', obj.get('cflag')))
        self.w('<H', int(obj['id']))
        if obj['type'] == 'MESH':
            self.write_program_mesh_body(obj)
        else:
            name_override = '' if obj.get('oflag') == REKART_FLAG else None
            self.write_program_prs(obj, name_override)
            self.write_modelattr(obj)
            if obj.get('oflag') == REKART_FLAG:
                self.wb(obj.get('rekart_extra', b''))

    def write_program(self, sd):
        for obj in sd['objects']:
            self.write_program_object(obj)
        self.wb(sd.get('trailer', b''))
        return bytes(self.buf)

    def write_mesh_body(self, obj):
        self.wb(obj['skip40'])
        self.w('<3f', *obj['pos'])
        self.w('<3f', *obj['scale'])
        self.w('<3f', *obj['bbmin'])
        self.w('<3f', *obj['bbmax'])
        self.wb(obj['skip50'])
        self.wb(obj.get('marker', MODEL_MARKER))
        self.w('<h', obj['model_id'])
        self.w('<i', len(obj['verts']))
        for vx, vy, vz in obj['verts']:
            self.w('<3f', vx, vy, vz)
        self.w('<i', len(obj['normals']))
        for nx, ny, nz in obj['normals']:
            self.w('<3f', nx, ny, nz)
        self.w('<i', len(obj['uvs']))
        for id1, id2, u, v in obj['uvs']:
            self.w('<2h', id1, id2)
            self.w('<2f', u, v)
        self.w('<i', len(obj['faces']))
        for fe in obj['faces']:
            self.w('<3h', *fe[0])
            self.w('<3h', *fe[1])
            self.w('<3h', *fe[2])
            pad_bytes = fe[3] if isinstance(fe[3], (bytes, bytearray)) else struct.pack('<H', int(fe[3]))
            self.wb(pad_bytes)

    def write_transform(self, xf):
        self.wb(pack_transform(xf))

    def write_dummy_body(self, obj):
        cs = obj['children']
        self.w('<i', len(cs))
        for c in cs:
            self.wb(c.get('cflag', c.get('oflag')))
            self.w('<h', c['id'])
            nm = c.get('name', '') or ''
            self.w('<i', len(nm))
            self.write_name(nm)
            if c['type'] == 'MESH':
                self.write_mesh_body(c)
            else:
                self.write_dummy_body(c)
        self.write_transform(obj['self_xform'])

    def write_object(self, obj):
        self.wb(obj['oflag'])
        self.w('<h', obj['id'])
        nm = obj.get('name', '') or ''
        self.w('<i', len(nm))
        self.write_name(nm)
        if obj['type'] == 'MESH':
            self.write_mesh_body(obj)
        else:
            self.write_dummy_body(obj)

    def write(self, sd):
        self.wb(sd['hflag'])
        self.wb(sd['skip6'])
        self.w('<i', sd['obj_count'])
        for obj in sd['objects']:
            self.write_object(obj)
        self.wb(sd.get('trailer', b''))
        return bytes(self.buf)


# ------------------------------
# Blender conversion helpers
# ------------------------------
def ensure_materials(obj_data, me):
    pads = [int.from_bytes(fe[3], 'little') for fe in obj_data['faces']]
    need_flag1 = any(p & 1 for p in pads)
    mat0 = bpy.data.materials.get('1S_Flag0') or bpy.data.materials.new('1S_Flag0')
    if not me.materials:
        me.materials.append(mat0)
    if need_flag1:
        mat1 = bpy.data.materials.get('1S_Flag1') or bpy.data.materials.new('1S_Flag1')
        if len(me.materials) < 2:
            me.materials.append(mat1)
    for poly, p in zip(me.polygons, pads):
        poly.material_index = 1 if ((p & 1) and len(me.materials) > 1) else 0


def apply_custom_normals(me, obj_data, reverse_winding, debug_enabled=False, name=''):
    if not obj_data['normals'] or not obj_data['uvs']:
        return
    loop_normals = []
    order = [0, 1, 2] if not reverse_winding else [0, 2, 1]
    for fe in obj_data['faces']:
        for k in order:
            ui = int(fe[0][k])
            if 0 <= ui < len(obj_data['uvs']):
                nidx = int(obj_data['uvs'][ui][1])
                if 0 <= nidx < len(obj_data['normals']):
                    loop_normals.append(Vector(obj_data['normals'][nidx]).normalized())
                else:
                    loop_normals.append(Vector((0.0, 0.0, 1.0)))
            else:
                loop_normals.append(Vector((0.0, 0.0, 1.0)))
    try:
        for poly in me.polygons:
            poly.use_smooth = True
        me.normals_split_custom_set(loop_normals)
        me.use_auto_smooth = True if hasattr(me, 'use_auto_smooth') else False
        me.update()
        debug_log(f"  CUSTOM NORMALS applied name={name!r} loop_count={len(loop_normals)}", debug_enabled)
    except Exception as e:
        debug_log(f"  WARN custom normals failed name={name!r} err={e}", debug_enabled)


ROLE_WHEEL = 'wheel'
ROLE_FIRE = 'fire'
ROLE_PORT = 'port'
ROLE_SEAT_ANCHOR = 'seat_anchor'
ROLE_GENERIC = 'generic'


def dummy_role(obj_data):
    name = obj_data.get('name', '') or ''
    if name.startswith('wheel'):
        return ROLE_WHEEL
    if name.startswith('fire'):
        return ROLE_FIRE
    if name.startswith('port'):
        return ROLE_PORT
    if name == '' and not obj_data.get('children'):
        return ROLE_SEAT_ANCHOR
    return ROLE_GENERIC


def styled_empty(role):
    ob = bpy.data.objects.new('Empty', None)
    if role in {ROLE_WHEEL, ROLE_SEAT_ANCHOR}:
        ob.empty_display_type = 'PLAIN_AXES'
        ob.empty_display_size = 0.12
    elif role in {ROLE_FIRE, ROLE_PORT}:
        ob.empty_display_type = 'CUBE'
        ob.empty_display_size = 0.08
    else:
        ob.empty_display_type = 'SPHERE'
        ob.empty_display_size = 0.05
    return ob


def set_obj_tags(ob, *, collection_name, node_id, node_type, original_name, role=''):
    ob['1s_collection'] = collection_name
    ob['1s_node_id'] = int(node_id)
    ob['1s_node_type'] = node_type
    ob['1s_original_name'] = original_name
    if role:
        ob['1s_role'] = role


def find_obj_by_id(collection, node_id, node_type):
    for ob in collection.all_objects:
        if ob.get('1s_node_id') == int(node_id) and ob.get('1s_node_type') == node_type:
            return ob
    return None


def build_mesh_object(obj_data, collection, scale=1.0, reverse_winding=False, debug_enabled=False, display_name=None):
    name = display_name or (obj_data.get('name') or 'mesh')
    verts = [(v[0] * scale, v[1] * scale, v[2] * scale) for v in obj_data['verts']]
    order = [0, 1, 2] if not reverse_winding else [0, 2, 1]
    faces = [tuple(int(fe[2][k]) for k in order) for fe in obj_data['faces']]
    me = bpy.data.meshes.new(name + '_mesh')
    me.from_pydata(verts, [], faces)
    if obj_data['uvs']:
        uv_layer = me.uv_layers.new(name='UVMap').data
        li = 0
        for fe in obj_data['faces']:
            for k in order:
                ui = int(fe[0][k])
                uv = obj_data['uvs'][ui] if 0 <= ui < len(obj_data['uvs']) else (0, 0, 0.0, 0.0)
                if li < len(uv_layer):
                    uv_layer[li].uv = (uv[2], 1.0 - uv[3])
                li += 1
    me.validate(verbose=debug_enabled)
    me.update()
    ensure_materials(obj_data, me)
    apply_custom_normals(me, obj_data, reverse_winding, debug_enabled, name)
    ob = bpy.data.objects.new(name, me)
    collection.objects.link(ob)
    p, s = obj_data['pos'], obj_data['scale']
    ob.location = (p[0] * scale, p[1] * scale, p[2] * scale)
    ob.scale = (s[0], s[1], s[2])
    wiremode = infer_wiremode_from_faces(obj_data.get('faces', []))
    if wiremode:
        ob['wiremode'] = wiremode
    return ob


def build_dummy_object(obj_data, collection, scale=1.0, debug_enabled=False):
    role = dummy_role(obj_data)
    display_name = obj_data.get('name') or ({ROLE_SEAT_ANCHOR: 'seat_anchor'}.get(role) or f"dummy_{obj_data.get('id', 0)}")
    ob = styled_empty(role)
    ob.name = display_name
    collection.objects.link(ob)
    ob.matrix_local = matrix_from_transform(obj_data['self_xform'], scale)
    return ob, role


def build_scene_node(obj_data, collection, parent_obj=None, parent_display_name=None, collection_name='', scale=1.0, reverse_winding=False, debug_enabled=False):
    created = []
    if obj_data['type'] == 'MESH':
        display_name = 'seat_mesh' if obj_data.get('name') == 'seat' and parent_obj is None else ((parent_display_name + '_mesh') if parent_display_name else (obj_data.get('name') or 'mesh'))
        ob = build_mesh_object(obj_data, collection, scale, reverse_winding, debug_enabled, display_name)
        if parent_obj:
            ob.parent = parent_obj
        set_obj_tags(ob, collection_name=collection_name, node_id=obj_data['id'], node_type='MESH', original_name=obj_data.get('name',''))
        created.append(ob)
        for child in obj_data.get('children', []):
            created.extend(build_scene_node(child, collection, ob, ob.name, collection_name, scale, reverse_winding, debug_enabled))
    else:
        ob, role = build_dummy_object(obj_data, collection, scale, debug_enabled)
        if parent_obj:
            ob.parent = parent_obj
        set_obj_tags(ob, collection_name=collection_name, node_id=obj_data['id'], node_type='DUMMY', original_name=obj_data.get('name',''), role=role)
        created.append(ob)
        for child in obj_data.get('children', []):
            created.extend(build_scene_node(child, collection, ob, ob.name, collection_name, scale, reverse_winding, debug_enabled))
    return created


# ------------------------------
# Experimental topology export
# ------------------------------
def quantize_vec(v, nd=6):
    return (round(float(v[0]), nd), round(float(v[1]), nd), round(float(v[2]), nd))


def get_wiremode_from_object(ob):
    for target in (ob, getattr(ob, 'parent', None)):
        if target is None:
            continue
        value = str(target.get('wiremode', '')).strip().lower()
        if value in {'wire', 'nowire'}:
            return value
    return ''


def infer_wiremode_from_faces(faces):
    vals = [int.from_bytes(f[3], 'little') if isinstance(f[3], (bytes, bytearray)) else int(f[3]) for f in faces]
    if vals and any(v & 0x100 for v in vals):
        return 'wire'
    if vals and any(v & 1 for v in vals):
        return 'nowire'
    return ''


def reconstruct_mesh_body_from_blender(ob, original_obj, scale=1.0, debug_enabled=False):
    src_me = ob.data
    tmp_me = src_me.copy()

    # Triangulate if needed
    if any(len(p.vertices) != 3 for p in tmp_me.polygons):
        bm = bmesh.new()
        bm.from_mesh(tmp_me)
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bm.to_mesh(tmp_me)
        bm.free()
    if hasattr(tmp_me, 'calc_normals'):
        tmp_me.calc_normals()
    tmp_me.update()

    source_verts = [(v.co.x / scale, v.co.y / scale, v.co.z / scale) for v in tmp_me.vertices]
    wiremode = get_wiremode_from_object(ob)
    # Blender 導出的角法線可能已被合併；模式需要按實測結果映射。
    if wiremode == 'wire':
        flags = True
        outline_flags = True
        split_outline_topology = True
        force_unique_topology = True
    elif wiremode == 'nowire':
        flags = True
        outline_flags = False
        split_outline_topology = True
        force_unique_topology = True
    else:
        flags = True
        outline_flags = True
        split_outline_topology = True
        force_unique_topology = False

    # Get per-loop normals
    corner_normals = []
    try:
        cns = tmp_me.corner_normals
        if len(cns) == len(tmp_me.loops):
            for cn in cns:
                vec = getattr(cn, 'vector', None)
                if vec is None:
                    vec = Vector((cn[0], cn[1], cn[2]))
                corner_normals.append(Vector(vec))
    except Exception:
        pass
    if len(corner_normals) != len(tmp_me.loops):
        corner_normals = [Vector(loop.normal) for loop in tmp_me.loops]

    uv_layer = tmp_me.uv_layers.active.data if tmp_me.uv_layers.active else None

    verts = []
    split_vertex_map = {}
    normal_map = {}
    normals = []
    uv_map = {}
    uvs = []
    faces = []

    loop_face_index = {}
    for poly in tmp_me.polygons:
        for li in poly.loop_indices:
            loop_face_index[li] = poly.index

    # build faces and wedge table
    for poly in tmp_me.polygons:
        loop_ids = list(poly.loop_indices)
        if len(loop_ids) != 3:
            continue
        uvi = []
        vi = []
        lowbit = 1 if poly.material_index > 0 else 0
        for li in loop_ids:
            loop = tmp_me.loops[li]
            vid = int(loop.vertex_index)
            n = corner_normals[li]
            nk = quantize_vec(n, 6)
            if nk not in normal_map:
                normal_map[nk] = len(normals)
                normals.append((float(n[0]), float(n[1]), float(n[2])))
            nid = normal_map[nk]
            split_key = (poly.index, li) if force_unique_topology else (vid, nid if split_outline_topology else -1)
            if split_key not in split_vertex_map:
                split_vertex_map[split_key] = len(verts)
                verts.append(source_verts[vid])
            split_vid = split_vertex_map[split_key]
            vi.append(split_vid)
            if uv_layer:
                u, v = uv_layer[li].uv.x, 1.0 - uv_layer[li].uv.y
            else:
                u, v = 0.0, 0.0
            key = (split_vid, nid, round(float(u), 6), round(float(v), 6))
            if key not in uv_map:
                uv_map[key] = len(uvs)
                uvs.append((split_vid, nid, float(u), float(v)))
            uvi.append(uv_map[key])
        faces.append([tuple(uvi), None, tuple(vi), lowbit])

    # adjacency + high-bit pad
    edge_to_face = defaultdict(list)
    for fi, face in enumerate(faces):
        vi = face[2]
        for ei, pair in enumerate(((vi[0], vi[1]), (vi[1], vi[2]), (vi[2], vi[0]))):
            edge_to_face[tuple(sorted(pair))].append((fi, ei))

    boundary_faces = set()
    for fi, face in enumerate(faces):
        adj = [-1, -1, -1]
        vi = face[2]
        for ei, pair in enumerate(((vi[0], vi[1]), (vi[1], vi[2]), (vi[2], vi[0]))):
            refs = edge_to_face[tuple(sorted(pair))]
            if len(refs) == 1:
                boundary_faces.add(fi)
            else:
                for other_fi, _other_ei in refs:
                    if other_fi != fi:
                        adj[ei] = other_fi
                        break
        if outline_flags:
            pad_val = 0x0101
        elif flags:
            pad_val = 0x0001
        else:
            pad_val = 0x0000
        faces[fi] = (face[0], tuple(adj), face[2], struct.pack('<H', pad_val))

    # update bounds
    if verts:
        xs, ys, zs = zip(*verts)
        bbmin = (min(xs), min(ys), min(zs))
        bbmax = (max(xs), max(ys), max(zs))
    else:
        bbmin = original_obj['bbmin']
        bbmax = original_obj['bbmax']

    pad_counts = Counter(int.from_bytes(f[3], 'little') for f in faces)
    debug_log(
        f"EXPORT MESH name={ob.name!r} wiremode={wiremode or 'border'} split={split_outline_topology} unique={force_unique_topology} verts={len(verts)} normals={len(normals)} uvs={len(uvs)} faces={len(faces)} boundary_faces={len(boundary_faces)} pad_counts={dict(pad_counts)}",
        debug_enabled,
    )

    bpy.data.meshes.remove(tmp_me)

    out = dict(original_obj)
    out['verts'] = verts
    out['normals'] = normals
    out['uvs'] = uvs
    out['faces'] = faces
    out['bbmin'] = bbmin
    out['bbmax'] = bbmax
    out['pos'] = (ob.location.x / scale, ob.location.y / scale, ob.location.z / scale)
    out['scale'] = (ob.scale.x, ob.scale.y, ob.scale.z)
    if 'self_xform' in original_obj:
        out['self_xform'] = transform_from_matrix(ob.matrix_local, original_obj['self_xform'], scale)
    return out


def update_scene_node_from_blender(obj_data, collection, scale=1.0, debug_enabled=False):
    if obj_data['type'] == 'MESH':
        ob = find_obj_by_id(collection, obj_data['id'], 'MESH')
        if ob and ob.type == 'MESH':
            return reconstruct_mesh_body_from_blender(ob, obj_data, scale, debug_enabled)
        return obj_data
    else:
        ob = find_obj_by_id(collection, obj_data['id'], 'DUMMY')
        out = dict(obj_data)
        if ob:
            out['self_xform'] = transform_from_matrix(ob.matrix_local, obj_data['self_xform'], scale)
        out['children'] = [update_scene_node_from_blender(c, collection, scale, debug_enabled) for c in obj_data.get('children', [])]
        return out

def collect_all_ids_from_node(obj_data, out_set):
    out_set.add(int(obj_data['id']))
    if obj_data.get('type') == 'DUMMY':
        for c in obj_data.get('children', []):
            collect_all_ids_from_node(c, out_set)


def collect_all_ids(sd):
    used = set()
    for od in sd.get('objects', []):
        collect_all_ids_from_node(od, used)
    return used


def find_split_seat_meshes(collection, original_obj):
    """
    查找 Blender 里所有属于 seat 的分段物体。
    优先按原始属性匹配；再按名字兜底。
    """
    original_name = original_obj.get('name', '') or ''
    candidates = []

    for ob in collection.all_objects:
        if ob.type != 'MESH':
            continue

        same_original_name = (ob.get('1s_original_name', '') == original_name)

        # 兼容 Blender Separate 后的默认命名
        name_ok = (
            ob.name == 'seat_mesh' or
            ob.name.startswith('seat_mesh.') or
            ob.name.startswith('seat_mesh_') or
            ob.name == 'seat' or
            ob.name.startswith('seat.')
        )

        if original_name == 'seat':
            if same_original_name or name_ok:
                candidates.append(ob)

    # 去重 + 排序，保证导出稳定
    uniq = {}
    for ob in candidates:
        uniq[ob.name] = ob

    result = list(uniq.values())
    result.sort(key=lambda x: x.name.lower())
    return result


def build_split_seat_objects_for_export(original_obj, collection, used_ids, scale=1.0, debug_enabled=False):
    """
    将 Blender 中拆开的多个 seat mesh，
    扩展为多个 top-level .1s MESH 对象。
    """
    seat_parts = find_split_seat_meshes(collection, original_obj)

    # 没拆开时，保持原逻辑
    if not seat_parts:
        ob = find_obj_by_id(collection, original_obj['id'], 'MESH')
        if ob and ob.type == 'MESH':
            return [reconstruct_mesh_body_from_blender(ob, original_obj, scale, debug_enabled)]
        return [original_obj]

    new_objects = []
    next_id = max(used_ids) + 1 if used_ids else 1

    for idx, ob in enumerate(seat_parts):
        part_obj = reconstruct_mesh_body_from_blender(ob, original_obj, scale, debug_enabled)

        # 第一段保留原始 seat 名称和 id
        if idx == 0:
            part_obj['name'] = original_obj.get('name', 'seat') or 'seat'
            part_obj['id'] = original_obj['id']
            part_obj['oflag'] = original_obj['oflag']
        else:
            # 后续分段自动编号
            part_obj['name'] = f"seat_{idx:02d}"
            while next_id in used_ids:
                next_id += 1
            part_obj['id'] = next_id
            part_obj['oflag'] = original_obj['oflag']
            used_ids.add(next_id)
            next_id += 1

        new_objects.append(part_obj)

    debug_log(
        f"EXPAND seat into {len(new_objects)} top-level mesh objects: "
        f"{[obj['name'] for obj in new_objects]}",
        debug_enabled
    )

    return new_objects
# ------------------------------
# Import / Export API
# ------------------------------
def import_1s(filepath, scale=1.0, reverse_winding=False, debug_enabled=True):
    if debug_enabled:
        _ensure_debug_text(True)
        debug_log('IMPORT START', True)
    with open(filepath, 'rb') as f:
        data = f.read()
    sd = OneS_Reader(data, debug_enabled=debug_enabled).parse()
    name = os.path.splitext(os.path.basename(filepath))[0]
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    try:
        col['_1s_original_data'] = data
    except Exception:
        pass
    col['_1s_source_path'] = filepath
    col['_1s_reverse_winding'] = bool(reverse_winding)

    for od in sd['objects']:
        build_scene_node(od, col, None, None, col.name, scale, reverse_winding, debug_enabled)

    debug_log(f"IMPORT OPTIONS scale={scale} reverse_winding={reverse_winding}", debug_enabled)
    debug_log(f"IMPORT DONE collection={col.name} object_count={len(sd['objects'])}", debug_enabled)
    return col


# def export_1s(filepath, collection, scale=1.0, debug_enabled=True):
#     raw = collection.get('_1s_original_data')
#     if not raw:
#         raise RuntimeError("This collection doesn't have original .1s data.")
#     if debug_enabled:
#         _ensure_debug_text(False)
#         debug_log(f"EXPORT START file={filepath} collection={collection.name}", True)
#     sd = OneS_Reader(bytes(raw), debug_enabled=False).parse()
#     new_sd = dict(sd)
#     new_sd['objects'] = [update_scene_node_from_blender(od, collection, scale, debug_enabled) for od in sd['objects']]
#     out = OneS_Writer().write(new_sd)
#     with open(filepath, 'wb') as f:
#         f.write(out)
#     debug_log(f"EXPORT DONE file={filepath} size={len(out)}", debug_enabled)
#     return len(out)

def export_1s(filepath, collection, scale=1.0, debug_enabled=True):
    raw = collection.get('_1s_original_data')
    if not raw:
        raise RuntimeError("This collection doesn't have original .1s data.")

    if debug_enabled:
        _ensure_debug_text(False)
        debug_log(f"EXPORT START file={filepath} collection={collection.name}", True)

    raw_bytes = bytes(raw)
    sd = OneS_Reader(raw_bytes, debug_enabled=False).parse()
    if raw_bytes[:6] == REKART_FLAG:
        new_sd = dict(sd)
        new_sd['objects'] = [update_scene_node_from_blender(od, collection, scale, debug_enabled) for od in sd['objects']]
        out = OneS_Writer().write_program(new_sd)
        with open(filepath, 'wb') as f:
            f.write(out)
        debug_log(f"EXPORT DONE file={filepath} size={len(out)} mode=program_rekart", debug_enabled)
        return len(out)

    used_ids = collect_all_ids(sd)
    expanded_objects = []

    for od in sd['objects']:
        # 只扩展顶层的 seat mesh
        if od['type'] == 'MESH' and (od.get('name', '') or '') == 'seat':
            seat_parts = build_split_seat_objects_for_export(
                od, collection, used_ids, scale, debug_enabled
            )
            expanded_objects.extend(seat_parts)
        else:
            expanded_objects.append(
                update_scene_node_from_blender(od, collection, scale, debug_enabled)
            )

    new_sd = dict(sd)
    new_sd['objects'] = expanded_objects
    new_sd['obj_count'] = len(expanded_objects)

    out = OneS_Writer().write(new_sd)

    with open(filepath, 'wb') as f:
        f.write(out)

    debug_log(
        f"EXPORT DONE file={filepath} size={len(out)} obj_count={new_sd['obj_count']}",
        debug_enabled
    )
    return len(out)


# ------------------------------
# Operators
# ------------------------------
class IMPORT_OT_kartrider_1s_controls(bpy.types.Operator, ImportHelper):
    bl_idname = 'import_scene.kartrider_1s_controls'
    bl_label = 'Import KartRider 1s (Controls)'
    filename_ext = '.1s'
    filter_glob: StringProperty(default='*.1s', options={'HIDDEN'})
    scale: FloatProperty(name='Scale', default=1.0, min=0.01)
    reverse_winding: BoolProperty(name='Reverse Winding', default=False)
    debug_logging: BoolProperty(name='Debug Logging', default=True)

    def execute(self, context):
        import_1s(self.filepath, self.scale, self.reverse_winding, self.debug_logging)
        self.report({'INFO'}, f'Imported .1s. Debug log text: {DEBUG_TEXT_NAME}')
        return {'FINISHED'}


class EXPORT_OT_kartrider_1s_controls(bpy.types.Operator, ExportHelper):
    bl_idname = 'export_scene.kartrider_1s_controls'
    bl_label = 'Export KartRider 1s (Controls)'
    filename_ext = '.1s'
    filter_glob: StringProperty(default='*.1s', options={'HIDDEN'})
    scale: FloatProperty(name='Scale', default=1.0, min=0.01)
    debug_logging: BoolProperty(name='Debug Logging', default=True)

    def execute(self, context):
        target_col = context.collection
        if not target_col or '_1s_source_path' not in target_col:
            if context.active_object:
                for col in context.active_object.users_collection:
                    if '_1s_source_path' in col:
                        target_col = col
                        break
        if not target_col:
            for col in bpy.data.collections:
                if '_1s_source_path' in col:
                    target_col = col
                    break
        if not target_col:
            self.report({'ERROR'}, '找不到可导出的 1S Collection，请先重新导入。')
            return {'CANCELLED'}
        try:
            size = export_1s(self.filepath, target_col, self.scale, self.debug_logging)
            self.report({'INFO'}, f'导出完成: {size} bytes (Collection: {target_col.name})')
            return {'FINISHED'}
        except Exception as e:
            self.report({'ERROR'}, f'导出失败: {e}')
            return {'CANCELLED'}


def menu_func_import(self, context):
    self.layout.operator(IMPORT_OT_kartrider_1s_controls.bl_idname, text='KartRider .1s (Controls Edition)')


def menu_func_export(self, context):
    self.layout.operator(EXPORT_OT_kartrider_1s_controls.bl_idname, text='KartRider .1s (Controls Edition)')


def register():
    bpy.utils.register_class(IMPORT_OT_kartrider_1s_controls)
    bpy.utils.register_class(EXPORT_OT_kartrider_1s_controls)
    bpy.types.TOPBAR_MT_file_import.append(menu_func_import)
    bpy.types.TOPBAR_MT_file_export.append(menu_func_export)


def unregister():
    bpy.utils.unregister_class(IMPORT_OT_kartrider_1s_controls)
    bpy.utils.unregister_class(EXPORT_OT_kartrider_1s_controls)
    bpy.types.TOPBAR_MT_file_import.remove(menu_func_import)
    bpy.types.TOPBAR_MT_file_export.remove(menu_func_export)


if __name__ == '__main__':
    register()
