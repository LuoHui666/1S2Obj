from codecs import StreamReader
import math
import os
import struct
import bpy
import mathutils
from mathutils import Euler, Matrix, Vector

from .Import_Kart import read_kart
from .Import_Charater import read_character
from . import Import_Scene
from . import BlenderCompat

#animation AA 47 2A 05 4B 22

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
        self.child = []
        self.coord = []
        self.scale_base = []
        self.scale_what = []
        self.rotation = []

        self.bbmax = []
        self.bbmin = []

lattice_axis = [[[1, 3, 5, 7],[0, 2, 4, 6]], [[2, 3, 6, 7],[0, 1, 4, 5]], [[4, 5, 6, 7],[0, 1, 2, 3]]]


def _texture_search_roots(filepath):
    obj_dir = os.path.dirname(os.path.abspath(filepath))
    data_root = os.path.abspath(os.path.join(obj_dir, "..", ".."))
    theme_name = os.path.basename(obj_dir).split("_")[0]
    return [
        (obj_dir, False),
        (os.path.join(data_root, "theme", theme_name, "texture"), False),
        (os.path.join(data_root, "theme_", theme_name, "texture"), False),
        (os.path.join(data_root, "theme", "common", "texture"), False),
        (os.path.join(data_root, "theme_", "common", "texture"), False),
        (os.path.join(data_root, "zeta_"), True),
        (os.path.join(data_root, "stuff"), True),
    ]


def find_texture(filepath, texture_name):
    if not texture_name:
        return None
    wanted = texture_name.lower()
    for root, recursive in _texture_search_roots(filepath):
        if not os.path.isdir(root):
            continue
        if recursive:
            for current, _dirs, files in os.walk(root):
                lower_files = {name.lower(): name for name in files}
                for ext in (".tga", ".png", ".dds"):
                    match = lower_files.get(wanted + ext)
                    if match:
                        return os.path.join(current, match)
        else:
            try:
                lower_files = {name.lower(): name for name in os.listdir(root)}
            except OSError:
                continue
            for ext in (".tga", ".png", ".dds"):
                match = lower_files.get(wanted + ext)
                if match:
                    return os.path.join(root, match)
    obj_dir = os.path.dirname(os.path.abspath(filepath))
    data_root = os.path.abspath(os.path.join(obj_dir, "..", ".."))
    for theme_root_name in ("theme", "theme_"):
        theme_root = os.path.join(data_root, theme_root_name)
        if not os.path.isdir(theme_root):
            continue
        try:
            theme_dirs = os.listdir(theme_root)
        except OSError:
            continue
        for theme_dir in theme_dirs:
            texture_dir = os.path.join(theme_root, theme_dir, "texture")
            if not os.path.isdir(texture_dir):
                continue
            try:
                lower_files = {name.lower(): name for name in os.listdir(texture_dir)}
            except OSError:
                continue
            for ext in (".tga", ".png", ".dds"):
                match = lower_files.get(wanted + ext)
                if match:
                    return os.path.join(texture_dir, match)
    return None


def _scene_material(texture_name, filepath, material_cache, missing_textures):
    if not texture_name:
        return None
    if texture_name in material_cache:
        return material_cache[texture_name]
    material = bpy.data.materials.new(name="1S_" + texture_name)
    material.use_nodes = True
    texture_path = find_texture(filepath, texture_name)
    if texture_path:
        image = bpy.data.images.load(texture_path, check_existing=True)
        nodes = material.node_tree.nodes
        texture_node = nodes.new('ShaderNodeTexImage')
        texture_node.image = image
        BlenderCompat.connect_image_texture(material, texture_node, connect_alpha=True)
    else:
        missing_textures.add(texture_name)
    material_cache[texture_name] = material
    return material


def _matrix_for_scene_node(node):
    if getattr(node, 'world_matrix', None):
        return mathutils.Matrix(node.world_matrix)
    basis = node.basis or ((1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0))
    sx, sy, sz = node.scale if len(node.scale) == 3 else (1.0, 1.0, 1.0)
    tx, ty, tz = node.coord if len(node.coord) == 3 else (0.0, 0.0, 0.0)
    return mathutils.Matrix((
        (basis[0][0] * sx, basis[0][1] * sy, basis[0][2] * sz, tx),
        (basis[1][0] * sx, basis[1][1] * sy, basis[1][2] * sz, ty),
        (basis[2][0] * sx, basis[2][1] * sy, basis[2][2] * sz, tz),
        (0.0, 0.0, 0.0, 1.0),
    ))


def build_scene(scene_data, filepath, collection_name=None):
    """Build a decoded Import_Scene.SceneData in the active Blender scene."""
    name = collection_name or (scene_data.kind + "_" + os.path.basename(os.path.dirname(filepath)))
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    mesh_cache = {}
    material_cache = {}
    missing_textures = set()
    objects = []

    for node in scene_data.iter_mesh_nodes():
        mesh_data = node.mesh
        # Model IDs are scoped and may repeat in different branches.  AA27
        # definitions produce distinct MeshData objects while BB27 references
        # share the same object, so identity is the safe instance key.
        cache_key = id(mesh_data)
        mesh = mesh_cache.get(cache_key)
        if mesh is None:
            mesh = bpy.data.meshes.new(node.name + "_Mesh")
            mesh.from_pydata(mesh_data.vertices, [], mesh_data.faces)
            mesh.update(calc_edges=False)
            if mesh_data.uvs and len(mesh_data.uvs) == len(mesh_data.vertices):
                uv_layer = mesh.uv_layers.new(name="UVMap")
                for loop in mesh.loops:
                    uv_layer.data[loop.index].uv = mesh_data.uvs[loop.vertex_index]
            BlenderCompat.configure_mesh_shading(
                mesh,
                True,
                vertex_normals=mesh_data.normals,
            )
            mesh_cache[cache_key] = mesh

        obj = bpy.data.objects.new(node.name, mesh)
        collection.objects.link(obj)
        obj.matrix_world = _matrix_for_scene_node(node)
        obj["1s_source_offset"] = node.source_offset
        obj["1s_model_id"] = mesh_data.model_id
        obj["1s_primitive"] = node.properties.get("primitive", "")
        material = _scene_material(mesh_data.texture_name, filepath, material_cache, missing_textures)
        if material and material.name not in mesh.materials:
            mesh.materials.append(material)
        objects.append(obj)

    return {
        "collection": collection,
        "objects": len(objects),
        "meshes": len(mesh_cache),
        "materials": len(material_cache),
        "missing_textures": sorted(missing_textures),
        "unsupported": list(scene_data.unsupported),
        "warnings": list(scene_data.warnings),
    }


def _reset_collection_scale(collection):
    """Bake Skydome scale into meshes without changing world geometry."""
    objects = [obj for obj in collection.objects if obj.type == 'MESH']
    for obj in objects:
        scale = tuple(obj.scale)
        if all(abs(value - 1.0) < 1e-6 for value in scale):
            continue
        mesh = obj.data.copy()
        mesh.transform(Matrix.Diagonal((*scale, 1.0)))
        if scale[0] * scale[1] * scale[2] < 0.0:
            flip_normals = getattr(mesh, 'flip_normals', None)
            if flip_normals is not None:
                flip_normals()
        mesh.update()
        obj.data = mesh
        obj.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()


def _visible_bounds_center(objects):
    points = [
        obj.matrix_world @ Vector(corner)
        for obj in objects
        if obj.type == 'MESH'
        for corner in obj.bound_box
    ]
    if not points:
        return Vector((0.0, 0.0, 0.0))
    low = Vector(tuple(min(point[index] for point in points) for index in range(3)))
    high = Vector(tuple(max(point[index] for point in points) for index in range(3)))
    return (low + high) * 0.5


def _center_scene_results(result, sky_result=None):
    collections = [result['collection']]
    if sky_result:
        collections.append(sky_result['collection'])
    objects = [obj for collection in collections for obj in collection.objects]
    main_objects = [obj for obj in result['collection'].objects if obj.type == 'MESH']
    center = _visible_bounds_center(main_objects)
    anchor = min(
        main_objects,
        key=lambda obj: (obj.matrix_world.translation - center).length_squared,
    )
    anchor_position = anchor.matrix_world.translation.copy()
    root = bpy.data.objects.new(result['collection'].name + '_Origin', None)
    result['collection'].objects.link(root)
    for obj in objects:
        world_matrix = obj.matrix_world.copy()
        obj.parent = root
        obj.matrix_world = Matrix.Translation(-anchor_position) @ world_matrix
    bpy.context.view_layer.update()
    result['root'] = root
    result['origin_offset'] = tuple(-anchor_position)
    result['origin_anchor'] = anchor.name
    if sky_result is not None:
        sky_result['root'] = root
        sky_result['origin_offset'] = tuple(-anchor_position)
        sky_result['origin_anchor'] = anchor.name
    return root


def _zero_skydome_location(collection):
    """Center skydome objects without changing rotation, scale, or mesh data."""
    for obj in collection.objects:
        if obj.type == 'MESH':
            obj.location = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()


def _correct_character_face_vertices(vertices, body_bounds):
    """Translate low face meshes to the body-relative anchor measured from Dao."""
    if not vertices or not body_bounds:
        return vertices
    face_low = [min(vertex[index] for vertex in vertices) for index in range(3)]
    face_high = [max(vertex[index] for vertex in vertices) for index in range(3)]
    face_center = [(face_low[index] + face_high[index]) * 0.5 for index in range(3)]
    body_low, body_high = body_bounds
    body_size = [body_high[index] - body_low[index] for index in range(3)]
    if body_size[2] <= 0.0:
        return vertices
    current_height_ratio = (face_center[2] - body_low[2]) / body_size[2]
    if current_height_ratio >= 0.4:
        return vertices
    target = (
        (body_low[0] + body_high[0]) * 0.5,
        body_low[1] + body_size[1] * 0.1095,
        body_low[2] + body_size[2] * 0.5847,
    )
    offset = [target[index] - face_center[index] for index in range(3)]
    return [
        tuple(vertex[index] + offset[index] for index in range(3))
        for vertex in vertices
    ]


def _correct_pet_head_vertices(vertices, body_bounds):
    """Center a pet expression shell on its body instead of the human face plane."""
    if not vertices or not body_bounds:
        return vertices
    head_low = [min(vertex[index] for vertex in vertices) for index in range(3)]
    head_high = [max(vertex[index] for vertex in vertices) for index in range(3)]
    head_center = [(head_low[index] + head_high[index]) * 0.5 for index in range(3)]
    body_low, body_high = body_bounds
    body_size = [body_high[index] - body_low[index] for index in range(3)]
    if body_size[2] <= 0.0:
        return vertices
    target = (
        (body_low[0] + body_high[0]) * 0.5,
        (body_low[1] + body_high[1]) * 0.5,
        body_low[2] + body_size[2] * 0.64,
    )
    offset = [target[index] - head_center[index] for index in range(3)]
    return [
        tuple(vertex[index] + offset[index] for index in range(3))
        for vertex in vertices
    ]


def write_obj(
    Obj: PartObj, use_smooth, type: str, filepath,
    character_body_bounds=None, is_face_part=False, is_pet_head_part=False,
):
    mesh = bpy.data.meshes.new("mesh")  # 创建新网格
    indices = []
    for indice in Obj.indices:
        for i in range(0, len(indice), 3):
            indices.append((indice[i]-1, indice[i+1]-1, indice[i+2]-1))
    vertices = Obj.vertices
    if type == 'character' and is_pet_head_part:
        vertices = _correct_pet_head_vertices(vertices, character_body_bounds)
    elif type == 'character' and (Obj.name == 'face' or is_face_part):
        vertices = _correct_character_face_vertices(vertices, character_body_bounds)
    mesh.from_pydata(vertices, [], indices)
    mesh.update()
    obj = bpy.data.objects.new(Obj.name, mesh)
    obj.data = mesh

    BlenderCompat.configure_mesh_shading(
        mesh,
        True,
        angle=BlenderCompat.DEFAULT_SMOOTH_ANGLE,
        vertex_normals=Obj.normals,
    )

    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.location = Obj.coord

    obj.select_set(True)

    # 方向盘旋转
    if Obj.name.lower() == "handle":
        obj.rotation_euler = (math.radians(45), 0, math.radians(180))

    mesh = bpy.context.selected_objects[0].data

    mesh.uv_layers.new(name="UVMap")

    for face in obj.data.polygons:
        asdf = 0
        for loop_idx in face.loop_indices:
            obj.data.uv_layers.active.data[loop_idx].uv = Obj.uvs[Obj.uvindices[face.index][asdf]]
            asdf += 1
            if asdf == 3:
                asdf = 0

    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.object.mode_set(mode='OBJECT')

    obj.select_set(False)

    if len(Obj.child) != 0:
        for child in Obj.child:
            childobj = write_obj(
                child, True, type, filepath,
                character_body_bounds=character_body_bounds,
                is_face_part=False,
            )
            childobj.parent = bpy.data.objects[Obj.name]


    print(f"名称-----：{obj.name}")
    # 贴图
    name = ""
    if type == 'kart':
        name = "1.png"
    elif type == 'character':
        if Obj.name == "face" or is_face_part: # 人物、宠物或飞宠脸
            name = "f00.png"
        elif obj.name == "物体.001": # 宠物脸
            name = "f00.png"
        else:
            name = "1.png"
    print(f"名称-----：{name}")
    folder_path = os.path.dirname(filepath) + "\\"
    texture_file = os.path.join(folder_path, name)

    # 应用贴图
    if os.path.exists(texture_file):
        texture = bpy.data.images.load(texture_file)
        material = bpy.data.materials.new(name=f"Material_{obj.name}")
        material.use_nodes = True
        
        tex_image = material.node_tree.nodes.new('ShaderNodeTexImage')
        tex_image.image = texture
        BlenderCompat.connect_image_texture(material, tex_image, connect_alpha=False)
        obj.data.materials.append(material)

    return obj

def _scene_kind_from_path(filepath, magic):
    normalized = os.path.abspath(filepath).replace('/', '\\').lower()
    filename = os.path.basename(normalized)
    if magic == Import_Scene.TRACK_CONTAINER or '\\track_\\' in normalized:
        return 'track'
    if '\\myroom_\\' in normalized or filename.startswith('room@'):
        return 'myroom'
    return None


def _configure_view(screen=None, scene_kind=None):
    screen = screen or getattr(bpy.context, 'screen', None)
    if not screen:
        return
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            shading = getattr(space, 'shading', None)
            if shading is not None:
                shading.type = 'MATERIAL'
            overlay = getattr(space, 'overlay', None)
            if overlay is not None:
                overlay.show_relationship_lines = False
            if scene_kind in ('track', 'myroom'):
                space.clip_end = 100000.0


def read_1s(filepath):
    with open(filepath, 'rb') as stream:
        magic_number = stream.read(6)

    scene_kind = _scene_kind_from_path(filepath, magic_number)
    if scene_kind:
        scene_data = Import_Scene.read_scene(filepath, scene_kind)
        result = build_scene(scene_data, filepath)
        result['scene_kind'] = scene_kind
        result['skydome'] = None
        filename = os.path.basename(filepath).lower()
        skydome_path = os.path.join(os.path.dirname(filepath), 'skydome.1s')
        if filename != 'skydome.1s' and os.path.isfile(skydome_path):
            sky_data = Import_Scene.read_scene(skydome_path, scene_kind)
            result['skydome'] = build_scene(
                sky_data,
                skydome_path,
                collection_name='Skydome_' + os.path.basename(os.path.dirname(filepath)),
            )
            _reset_collection_scale(result['skydome']['collection'])
            bpy.context.view_layer.update()
        _center_scene_results(result, result['skydome'])
        if result['skydome'] is not None:
            _zero_skydome_location(result['skydome']['collection'])
        _configure_view(scene_kind=scene_kind)
        return result

    if magic_number == b'\xAA\x47\x49\x02\x8C\x07':
        read_kart(filepath)
        resource_kind = 'kart'
    elif magic_number in (
        b'\xAA\x47\x44\x04\x6F\x18',
        b'\xAA\x47\x12\x02\x6E\x07',
        b'\xAA\x47\x3C\x03\x07\x0E',
    ):
        read_character(filepath)
        resource_kind = 'character_or_pet'
    else:
        raise Import_Scene.SceneParseError(
            'Unsupported KartRider 1S type', filepath, 0, magic_number
        )
    _configure_view()
    return {'scene_kind': resource_kind, 'legacy': True}
