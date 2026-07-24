import struct
from codecs import StreamReader
import os
from . import Importer

def read_float32(f):
    return round(struct.unpack('f', f.read(4))[0], 4)


def read_float16(f):
    return round(struct.unpack('f', f.read(2))[0], 4)


def read_int32(f):
    return int.from_bytes(f.read(4), 'little')


def read_int16(f):
    return int.from_bytes(f.read(2), 'little')

class PartObj():
    def __init__(self):
        super().__init__()
        self.name = ''
        self.vertices = []
        self.uvs = []
        self.indices = []
        self.uvindices = []
        self.normals = []
        self.normalindice = []
        self.child = []
        self.coord = []
        self.scale = []

        self.bbmax = []
        self.bbmin = []

def read_dummy(f):
    Obj = PartObj()
    id = read_int16(f)
    namecount = read_int32(f)
    name = f.read(namecount*2).replace(b'\x00', b'').decode('utf-8')
    Obj.name = name
    NumberOfChild = read_int32(f)
    for i in range(NumberOfChild):
        flag = f.read(6)
        if flag == b'\xAA\x47\x46\x04\x2A\x19':
            if NumberOfChild == 1:
                Obj = read_mesh(f, False)
                Obj.name = name
            else:
                Obj.child.append(read_mesh(f, False))
        elif flag == b'\xAA\x47\x3C\x03\x07\x0E':
            Obj.child.append(read_dummy(f))
    print(name)
    f.read(0x20)
    f.read(4)
    print(f.tell())
    z = read_float32(f)
    y = read_float32(f)*-1
    x = 0
    f.read(4)
    Obj.coord = [x,y,z]
    x = read_float32(f)
    y = read_float32(f)
    z = read_float32(f)
    Obj.scale = [x,y,z]
    x = read_float32(f)
    y = read_float32(f)
    z = read_float32(f)
    Obj.bbmin = [x,y,z]
    x = read_float32(f)
    y = read_float32(f)
    z = read_float32(f)
    Obj.bbmax = [x,y,z]
    f.read(0x2E)
    return Obj

# 网格
def read_mesh(f, isbody):
    Obj = PartObj()
    # 读2
    id = read_int16(f)
    # 读4
    namecount = read_int32(f)
    name = f.read(namecount*2).replace(b'\x00', b'').decode('utf-8')
    # 读4
    f.read(4)
    # 读4
    scale_x = read_float32(f)
    # 读12
    f.read(0xC)
    # 读16
    scale_y = read_float32(f)
    Obj.rotation = [(read_float32(f)), (read_float32(f)*-1), (read_float32(f))]
    # 读4
    scale_z = read_float32(f)
    Obj.scale = [scale_x,scale_y,scale_z]
    # 读12
    Obj.coord = [(read_float32(f)),(read_float32(f)),(read_float32(f))]
    # 读12
    Obj.scale_before = [(read_float32(f)),(read_float32(f)),(read_float32(f))]
    # 读12
    Obj.bbmin = [(read_float32(f)),(read_float32(f)),(read_float32(f))]
    # 读12
    Obj.bbmax = [(read_float32(f)),(read_float32(f)),(read_float32(f))]
    # 读50
    f.read(0x32)
    # 读2
    if f.read(2) == b'\xAA\x27':
        # 读2
        f.read(2)

        vertices = []
        uvs = []
        Indices = []
        uvindices = []


        if isbody == True:
            # 读4 获取顶点数量
            VertexCount = read_int32(f)
            VertexOffset = f.tell()
            for i in range(0, VertexCount, 1):
                # 读数量x12
                vertices.append([(read_float32(f)),(read_float32(f)),(read_float32(f))])
                # 读24
                f.read(24)

            #normals
            f.seek(VertexOffset+12)
            for i in range(0, VertexCount, 1):
                x = read_float32(f)
                y = read_float32(f)
                z = read_float32(f)
                f.read(24)

            f.seek(-12, 1)
        else:
            verticescount = read_int32(f)
            for i in range(0, verticescount, 1):
                x = read_float32(f)
                y = read_float32(f)
                z = read_float32(f)
                vertices.append([x, y, z])

            normalcount = read_int32(f)
            for i in range(0, normalcount, 1):
                x = read_float32(f)
                y = read_float32(f)
                z = read_float32(f)

        uvcount = read_int32(f)
        f.read(4)
        for i in range(0, uvcount, 1):
            x = read_float32(f)
            y = 1-read_float32(f)
            uvs.append([x, y])
            f.read(4)

        f.seek(-4, 1)

        StructsLength = read_int32(f)
        StructsOffset = f.tell()

        f.seek(StructsOffset)
        for i in range(0, StructsLength, 1):
            one = read_int16(f)
            two = read_int16(f)
            three = read_int16(f)
            uvindices.append([one, two, three])
            f.read(14)

        f.seek(StructsOffset+12)
        for i in range(0, StructsLength, 1):
            one = read_int16(f)+1
            two = read_int16(f)+1
            three = read_int16(f)+1
            Indices.append([one, two, three])
            f.read(14)

        f.seek(-12, 1)

        Obj.name = name
        Obj.vertices = vertices
        Obj.uvs = uvs
        Obj.indices = Indices
        Obj.uvindices = uvindices
    return Obj



def read_character(filepath):
    f = open(filepath, 'rb')
    # 跳12
    f.seek(0xC)
    # 读4
    NumOfObjs = read_int32(f)
    Objs = []
    for i in range(NumOfObjs):
        print(f.tell())
        # 读6
        flag = f.read(6)
        # 网格 非身体
        if flag == b'\xAA\x47\x46\x04\x2A\x19':
            Objs.append(read_mesh(f, False))
        # 模型
        elif flag == b'\xAA\x47\x3C\x03\x07\x0E':
            Objs.append(read_dummy(f))
        # 网格 身体
        elif flag == b'\xAA\x47\x23\x05\x33\x23':
            Objs.append(read_mesh(f, True))
            count = read_int32(f)
            for i in range(count):
                f.read(0x64)
            f.read(1)
                
    body = next((obj for obj in Objs if obj.name == 'body' and obj.vertices), None)
    if body is None:
        body = next((obj for obj in Objs if obj.vertices), None)
    body_bounds = None
    if body:
        body_bounds = (
            tuple(min(vertex[index] for vertex in body.vertices) for index in range(3)),
            tuple(max(vertex[index] for vertex in body.vertices) for index in range(3)),
        )
    normalized_path = filepath.replace('/', '\\').lower()
    is_pet_resource = '\\pet_\\' in normalized_path or '\\flyingpet_\\' in normalized_path
    pet_face = None
    if is_pet_resource and body is not None:
        pet_face = next(
            (obj for obj in Objs if obj is not body and obj.vertices),
            None,
        )
    for obj in Objs:
        Importer.write_obj(
            obj, False, 'character', filepath,
            character_body_bounds=body_bounds,
            is_face_part=(obj is pet_face),
            is_pet_head_part=(is_pet_resource and obj is pet_face),
        )
