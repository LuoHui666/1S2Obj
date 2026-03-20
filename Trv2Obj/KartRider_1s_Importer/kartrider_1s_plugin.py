"""
KartRider 1s Format - Blender 5.0.1 Plugin (Robust Edition)
- Fixed export flag issues by storing data per-collection.
- Improved binary storage stability.
"""

bl_info = {
    "name": "KartRider 1s Format",
    "author": "Custom Plugin",
    "version": (1, 1, 0),
    "blender": (5, 0, 1),
    "location": "File > Import-Export",
    "description": "Import/Export KartRider .1s model files",
    "category": "Import-Export",
}

import bpy
import struct
import os
import mathutils

from bpy.props import StringProperty, FloatProperty
from bpy_extras.io_utils import ImportHelper, ExportHelper


# ─────────────────────────────────────────────────────────────────────────────
#  CONSTANTS
# ─────────────────────────────────────────────────────────────────────────────

MESH_FLAG    = bytes.fromhex('AA4746042A19')
DUMMY_FLAG   = bytes.fromhex('AA473C03070E')
MODEL_MARKER = bytes.fromhex('AA27')

TRANSFORM_SIZE         = 130
MESH_SKIP_BEFORE       = 40
MESH_SKIP_AFTER        = 50
TRANSFORM_INNER_SKIP1  = 12
TRANSFORM_INNER_SKIP2  = 46


# ─────────────────────────────────────────────────────────────────────────────
#  PARSER / WRITER
# ─────────────────────────────────────────────────────────────────────────────

class OneS_Reader:
    def __init__(self, data: bytes):
        self.data   = data
        self.offset = 0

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

    def read_mesh_body(self, name: str) -> dict:
        skip40  = self.rb(MESH_SKIP_BEFORE)
        pos     = self.r('<3f', 12)
        scale   = self.r('<3f', 12)
        bbmin   = self.r('<3f', 12)
        bbmax   = self.r('<3f', 12)
        skip50  = self.rb(MESH_SKIP_AFTER)

        mflag = self.rb(2)
        mid   = self.r1('<h', 2)
        vc = self.r1('<i', 4)
        verts = [self.r('<3f', 12) for _ in range(vc)]
        nc = self.r1('<i', 4)
        normals = [self.r('<3f', 12) for _ in range(nc)]
        uvc = self.r1('<i', 4)
        uvs = []
        for _ in range(uvc):
            id1, id2 = self.r('<2h', 4)
            u, v     = self.r('<2f', 8)
            uvs.append((id1, id2, u, v))

        fc = self.r1('<i', 4)
        faces = []
        for _ in range(fc):
            uvi = self.r('<3h', 6)
            ni  = self.r('<3h', 6)
            vi  = self.r('<3h', 6)
            pad = self.rb(2)
            faces.append((uvi, ni, vi, pad))

        return {'type':'MESH','name':name,'pos':pos,'scale':scale,'bbmin':bbmin,'bbmax':bbmax,
                'skip40':skip40,'skip50':skip50,'model_id':mid,
                'verts':verts,'normals':normals,'uvs':uvs,'faces':faces}

    def read_transform(self) -> dict:
        sx = self.r1('<f', 4)
        sk12 = self.rb(12)
        sy = self.r1('<f', 4)
        rot = self.r('<3f', 12)
        sz = self.r1('<f', 4)
        pos = self.r('<3f', 12)
        sc2 = self.r('<3f', 12)
        bbmin = self.r('<3f', 12)
        bbmax = self.r('<3f', 12)
        sk46 = self.rb(46)
        return {'scale1':(sx,sy,sz),'skip12':sk12,'rot':rot,'pos':pos,'scale2':sc2,
                'bbmin':bbmin,'bbmax':bbmax,'skip46':sk46}

    def read_dummy_body(self, name: str) -> dict:
        nchild = self.r1('<i', 4)
        children = []
        for _ in range(nchild):
            cflag = self.rb(6)
            cid = self.r1('<h', 2)
            cnc = self.r1('<i', 4)
            cname = self.read_name(cnc)
            if cflag == MESH_FLAG: child = self.read_mesh_body(cname)
            elif cflag == DUMMY_FLAG: child = self.read_dummy_body(cname)
            else: raise ValueError(f"Unknown flag {cflag.hex()} at {self.offset-6}")
            child['id'] = cid; child['cflag'] = cflag; children.append(child)
        self_xform = self.read_transform()
        return {'type':'DUMMY','name':name,'children':children,'self_xform':self_xform}

    def parse(self) -> dict:
        hflag = self.rb(6); skip6 = self.rb(6); obj_count = self.r1('<i', 4)
        objects = []
        for i in range(obj_count):
            flag = self.rb(6); id_ = self.r1('<h', 2); nc = self.r1('<i', 4); name = self.read_name(nc)
            if flag == MESH_FLAG: obj = self.read_mesh_body(name)
            elif flag == DUMMY_FLAG: obj = self.read_dummy_body(name)
            else: raise ValueError(f"Unknown top-level flag {flag.hex()} at {self.offset-6} (Obj {i})")
            obj['id'] = id_; obj['oflag'] = flag; objects.append(obj)
        return {'hflag':hflag,'skip6':skip6,'obj_count':obj_count,'objects':objects,'trailer':self.data[self.offset:]}


class OneS_Writer:
    def __init__(self): self.buf = bytearray()
    def wb(self, b): self.buf.extend(b)
    def w(self, fmt, *v): self.buf.extend(struct.pack(fmt, *v))
    def write_name(self, n):
        for c in n: self.w('<H', ord(c))
    def write_mesh_body(self, obj):
        self.wb(obj['skip40']); self.w('<3f',*obj['pos']); self.w('<3f',*obj['scale'])
        self.w('<3f',*obj['bbmin']); self.w('<3f',*obj['bbmax']); self.wb(obj['skip50'])
        self.wb(MODEL_MARKER); self.w('<h',obj['model_id'])
        self.w('<i',len(obj['verts']))
        for vx,vy,vz in obj['verts']: self.w('<3f',vx,vy,vz)
        self.w('<i',len(obj['normals']))
        for nx,ny,nz in obj['normals']: self.w('<3f',nx,ny,nz)
        self.w('<i',len(obj['uvs']))
        for id1,id2,u,v in obj['uvs']: self.w('<2h',id1,id2); self.w('<2f',u,v)
        self.w('<i',len(obj['faces']))
        for fe in obj['faces']:
            self.w('<3h',*fe[0]); self.w('<3h',*fe[1]); self.w('<3h',*fe[2]); self.wb(fe[3])
    def write_transform(self, xf):
        sx,sy,sz = xf['scale1']
        self.w('<f',sx); self.wb(xf['skip12']); self.w('<f',sy); self.w('<3f',*xf['rot'])
        self.w('<f',sz); self.w('<3f',*xf['pos']); self.w('<3f',*xf['scale2'])
        self.w('<3f',*xf['bbmin']); self.w('<3f',*xf['bbmax']); self.wb(xf['skip46'])
    def write_dummy_body(self, obj):
        cs = obj['children']; self.w('<i', len(cs))
        for c in cs:
            self.wb(c['cflag']); self.w('<h',c['id'])
            nm = c.get('name','') or ''; self.w('<i',len(nm)); self.write_name(nm)
            if c['type']=='MESH': self.write_mesh_body(c)
            else: self.write_dummy_body(c)
        self.write_transform(obj['self_xform'])
    def write_object(self, obj):
        self.wb(obj['oflag']); self.w('<h',obj['id'])
        nm = obj.get('name','') or ''; self.w('<i',len(nm)); self.write_name(nm)
        if obj['type']=='MESH': self.write_mesh_body(obj)
        else: self.write_dummy_body(obj)
    def write(self, sd):
        self.wb(sd['hflag']); self.wb(sd['skip6']); self.w('<i',sd['obj_count'])
        for obj in sd['objects']: self.write_object(obj)
        self.wb(sd.get('trailer',b''))
        return bytes(self.buf)


# ─────────────────────────────────────────────────────────────────────────────
#  BLENDER CONVERSION
# ─────────────────────────────────────────────────────────────────────────────

def build_blender_mesh(obj_data, parent_obj=None, collection=None, scale=1.0):
    name = obj_data.get('name') or "Object"
    col  = collection or bpy.context.scene.collection
    if obj_data['type'] == 'MESH':
        verts = [(v[0]*scale, v[1]*scale, v[2]*scale) for v in obj_data['verts']]
        faces = [(int(f[2][0]), int(f[2][2]), int(f[2][1])) for f in obj_data['faces']]
        me = bpy.data.meshes.new(name + "_mesh")
        me.from_pydata(verts, [], faces)
        if obj_data['uvs']:
            uv_layer = me.uv_layers.new(name="UVMap").data
            loop_idx = 0
            for fe in obj_data['faces']:
                for k in [0, 2, 1]:  # match winding
                    ui = int(fe[0][k])
                    uv = obj_data['uvs'][ui] if ui < len(obj_data['uvs']) else (0,0,0,0)
                    if loop_idx < len(uv_layer): uv_layer[loop_idx].uv = (uv[2], 1.0-uv[3])
                    loop_idx += 1
        me.validate(); me.update()
        ob = bpy.data.objects.new(name, me)
        col.objects.link(ob)
    else:
        ob = bpy.data.objects.new(name, None); ob.empty_display_type='ARROWS'; col.objects.link(ob)
        xf = obj_data.get('self_xform')
        if xf:
            p = xf['pos']; s1 = xf['scale1']; r = xf['rot']
            ob.location = (p[0]*scale, p[1]*scale, p[2]*scale)
            ob.scale = (abs(s1[0]), abs(s1[1]), abs(s1[2]))
            ob.rotation_euler = (r[0], r[1], r[2])
        for child in obj_data.get('children', []): build_blender_mesh(child, ob, col, scale)
    if parent_obj: ob.parent = parent_obj
    if obj_data['type'] == 'MESH':
        p, s = obj_data['pos'], obj_data['scale']
        ob.location = (p[0]*scale, p[1]*scale, p[2]*scale)
        ob.scale = (s[0], s[1], s[2])
    return ob

def import_1s(filepath, scale=1.0):
    with open(filepath, 'rb') as f: data = f.read()
    sd = OneS_Reader(data).parse()
    name = os.path.splitext(os.path.basename(filepath))[0]
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    # Store binary data on the collection itself
    col['_1s_original_data'] = data
    for od in sd['objects']: build_blender_mesh(od, None, col, scale)
    return col

def export_1s(filepath, col, scale=1.0):
    raw = col.get('_1s_original_data')
    if not raw: raise RuntimeError("This collection doesn't have original .1s data.")
    sd = OneS_Reader(bytes(raw)).parse()
    
    def update_node(obj_data):
        ob = bpy.data.objects.get(obj_data['name'])
        if ob:
            if obj_data['type'] == 'MESH' and ob.type == 'MESH':
                mv = ob.data.vertices
                if len(mv) == len(obj_data['verts']):
                    obj_data['verts'] = [(v.co.x/scale, v.co.y/scale, v.co.z/scale) for v in mv]
                obj_data['pos'] = (ob.location.x/scale, ob.location.y/scale, ob.location.z/scale)
                obj_data['scale'] = (ob.scale.x, ob.scale.y, ob.scale.z)
            elif obj_data['type'] == 'DUMMY':
                xf = obj_data['self_xform']
                xf['pos'] = (ob.location.x/scale, ob.location.y/scale, ob.location.z/scale)
                xf['scale1'] = (ob.scale.x, ob.scale.y, ob.scale.z)
                xf['rot'] = (ob.rotation_euler.x, ob.rotation_euler.y, ob.rotation_euler.z)
        if 'children' in obj_data:
            for child in obj_data['children']: update_node(child)

    for od in sd['objects']: update_node(od)
    with open(filepath, 'wb') as f: f.write(OneS_Writer().write(sd))
    return os.path.getsize(filepath)


# ─────────────────────────────────────────────────────────────────────────────
#  OPERATORS
# ─────────────────────────────────────────────────────────────────────────────

class IMPORT_OT_kartrider_1s(bpy.types.Operator, ImportHelper):
    bl_idname = "import_scene.kartrider_1s"; bl_label = "Import KartRider 1s"
    filename_ext = ".1s"; filter_glob: StringProperty(default="*.1s", options={'HIDDEN'})
    scale: FloatProperty(name="Scale", default=1.0, min=0.01)
    def execute(self, ctx):
        import_1s(self.filepath, self.scale); return {'FINISHED'}

class EXPORT_OT_kartrider_1s(bpy.types.Operator, ExportHelper):
    bl_idname = "export_scene.kartrider_1s"; bl_label = "Export KartRider 1s"
    filename_ext = ".1s"; filter_glob: StringProperty(default="*.1s", options={'HIDDEN'})
    scale: FloatProperty(name="Scale", default=1.0, min=0.01)
    def execute(self, ctx):
        # 1. 현재 활성화된 컬렉션 먼저 확인
        target_col = ctx.collection
        
        # 2. 만약 없다면, 선택된 오브젝트가 속한 컬렉션들 확인
        if not target_col or '_1s_original_data' not in target_col:
            if ctx.active_object:
                for col in ctx.active_object.users_collection:
                    if '_1s_original_data' in col:
                        target_col = col
                        break
        
        # 3. 그래도 없다면, 씬의 모든 컬렉션 검색 (하나만 있을 경우 유용)
        if not target_col or '_1s_original_data' not in target_col:
            for col in bpy.data.collections:
                if '_1s_original_data' in col:
                    target_col = col
                    break

        if not target_col or '_1s_original_data' not in target_col:
            self.report({'ERROR'}, "수출할 원본 데이터를 찾을 수 없습니다. 모델을 다시 Import 해주세요.")
            return {'CANCELLED'}

        try:
            sz = export_1s(self.filepath, target_col, self.scale)
            self.report({'INFO'}, f"성공적으로 수출되었습니다: {sz} bytes (Collection: {target_col.name})")
        except Exception as e:
            self.report({'ERROR'}, f"수출 실패: {str(e)}"); return {'CANCELLED'}
        return {'FINISHED'}

def menu_func_import(self, ctx): self.layout.operator(IMPORT_OT_kartrider_1s.bl_idname, text="KartRider Model (.1s)")
def menu_func_export(self, ctx): self.layout.operator(EXPORT_OT_kartrider_1s.bl_idname, text="KartRider Model (.1s)")

def register():
    bpy.utils.register_class(IMPORT_OT_kartrider_1s)
    bpy.utils.register_class(EXPORT_OT_kartrider_1s)
    bpy.types.TOPBAR_MT_file_import.append(menu_func_import)
    bpy.types.TOPBAR_MT_file_export.append(menu_func_export)

def unregister():
    bpy.utils.unregister_class(IMPORT_OT_kartrider_1s)
    bpy.utils.unregister_class(EXPORT_OT_kartrider_1s)
    bpy.types.TOPBAR_MT_file_import.remove(menu_func_import)
    bpy.types.TOPBAR_MT_file_export.remove(menu_func_export)

if __name__ == "__main__": register()
