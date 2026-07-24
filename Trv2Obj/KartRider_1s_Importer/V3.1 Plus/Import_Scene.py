"""Pure Python reader for KartRider scene-style .1s files.

The scene format is used by tracks and rooms.  It is deliberately kept free
of bpy so the binary decoder can be regression-tested outside Blender.
"""

from dataclasses import dataclass, field
import os
import struct


RELEMENT = b"\xAA\x47\x3C\x03\x07\x0E"
TRACK_CONTAINER = b"\xAA\x47\x98\x05\xF9\x28"
RE_TRI_LIST = b"\xAA\x47\x82\x03\xD4\x10"
RE_TRI_STRIP = b"\xAA\x47\xF8\x03\xFC\x14"
RE_CAMERA = b"\xAA\x47\x00\x03\xF2\x0C"
AA27 = b"\xAA\x27"
BB27 = b"\xBB\x27"
TEX_PROPERTY = b"\xAA\x47\x96\x04\x79\x1A"
BB47 = b"\xBB\x47"
MODEL_ATTR_HEADER = b"\x00\x00\x00\x00\x00\xEE\xE3\x6C"
IDENTITY_MATRIX = (
    (1.0, 0.0, 0.0, 0.0),
    (0.0, 1.0, 0.0, 0.0),
    (0.0, 0.0, 1.0, 0.0),
    (0.0, 0.0, 0.0, 1.0),
)


class SceneParseError(Exception):
    def __init__(self, message, filepath="", offset=None, marker=None):
        details = []
        if filepath:
            details.append(filepath)
        if offset is not None:
            details.append("offset=0x%X" % offset)
        if marker:
            details.append("marker=" + marker.hex(" ").upper())
        super().__init__(message + (" (" + ", ".join(details) + ")" if details else ""))
        self.filepath = filepath
        self.offset = offset
        self.marker = marker


@dataclass
class MeshData:
    vertices: list = field(default_factory=list)
    normals: list = field(default_factory=list)
    uvs: list = field(default_factory=list)
    faces: list = field(default_factory=list)
    model_id: int = -1
    texture_name: str = ""


@dataclass
class SceneNode:
    name: str = ""
    children: list = field(default_factory=list)
    mesh: object = None
    coord: tuple = (0.0, 0.0, 0.0)
    scale: tuple = (1.0, 1.0, 1.0)
    basis: tuple = field(default_factory=tuple)
    properties: dict = field(default_factory=dict)
    source_offset: int = 0
    world_matrix: tuple = IDENTITY_MATRIX

    def walk(self):
        yield self
        for child in self.children:
            yield from child.walk()


@dataclass
class SceneData:
    kind: str
    filepath: str
    roots: list = field(default_factory=list)
    warnings: list = field(default_factory=list)
    unsupported: list = field(default_factory=list)

    def iter_nodes(self):
        for root in self.roots:
            yield from root.walk()

    def iter_mesh_nodes(self):
        for node in self.iter_nodes():
            if node.mesh and node.mesh.vertices and node.mesh.faces:
                yield node


class _Reader:
    def __init__(self, data, filepath):
        self.data = data
        self.filepath = filepath

    def ensure(self, offset, size):
        if offset < 0 or offset + size > len(self.data):
            raise SceneParseError("Unexpected end of 1S data", self.filepath, offset)

    def u8(self, offset):
        self.ensure(offset, 1)
        return self.data[offset]

    def i16(self, offset):
        self.ensure(offset, 2)
        return struct.unpack_from("<h", self.data, offset)[0]

    def u16(self, offset):
        self.ensure(offset, 2)
        return struct.unpack_from("<H", self.data, offset)[0]

    def i32(self, offset):
        self.ensure(offset, 4)
        return struct.unpack_from("<i", self.data, offset)[0]

    def f32(self, offset):
        self.ensure(offset, 4)
        return struct.unpack_from("<f", self.data, offset)[0]

    def vec3(self, offset):
        self.ensure(offset, 12)
        return struct.unpack_from("<3f", self.data, offset)

    def utf16(self, offset):
        count = self.i32(offset)
        if count < 0 or count > 1_000_000:
            raise SceneParseError("Invalid UTF-16 length", self.filepath, offset)
        start = offset + 4
        self.ensure(start, count * 2)
        return self.data[start:start + count * 2].decode("utf-16le").rstrip("\0"), start + count * 2


def multiply_matrix(left, right):
    return tuple(
        tuple(sum(left[row][index] * right[index][column] for index in range(4))
              for column in range(4))
        for row in range(4)
    )


def transform_point(matrix, point):
    x, y, z = point
    return tuple(
        matrix[row][0] * x + matrix[row][1] * y + matrix[row][2] * z + matrix[row][3]
        for row in range(3)
    )


def _local_matrix(node):
    basis = node.basis or ((1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0))
    sx, sy, sz = node.scale
    return (
        (basis[0][0] * sx, basis[0][1] * sy, basis[0][2] * sz, node.coord[0]),
        (basis[1][0] * sx, basis[1][1] * sy, basis[1][2] * sz, node.coord[1]),
        (basis[2][0] * sx, basis[2][1] * sy, basis[2][2] * sz, node.coord[2]),
        (0.0, 0.0, 0.0, 1.0),
    )


def triangle_strip_to_faces(indices):
    faces = []
    for index in range(2, len(indices)):
        if index % 2 == 0:
            face = (indices[index - 2], indices[index - 1], indices[index])
        else:
            face = (indices[index - 1], indices[index - 2], indices[index])
        if len(set(face)) == 3:
            faces.append(face)
    return faces


def _parse_prs(reader, offset):
    """Read StructurePRS for a render node; geometry nodes have no children."""
    name, cursor = reader.utf16(offset)
    child_count = reader.u16(cursor)
    unknown = reader.u16(cursor + 2)
    cursor += 4
    if child_count:
        raise SceneParseError(
            "Geometry node unexpectedly contains children", reader.filepath, cursor - 4
        )
    basis = tuple(reader.vec3(cursor + i * 12) for i in range(3))
    cursor += 36
    coord = reader.vec3(cursor)
    scale = reader.vec3(cursor + 12)
    bbmin = reader.vec3(cursor + 24)
    bbmax = reader.vec3(cursor + 36)
    cursor += 48
    return SceneNode(
        name=name or "Mesh",
        coord=coord,
        scale=scale,
        basis=basis,
        properties={
            "structure_unknown": unknown,
            "bbmin": bbmin,
            "bbmax": bbmax,
            "original_name_empty": not bool(name),
        },
    ), cursor


def _read_vectors(reader, cursor, count):
    values = [reader.vec3(cursor + index * 12) for index in range(count)]
    return values, cursor + count * 12


def _faces_from_indices(indices, is_strip):
    if is_strip:
        return triangle_strip_to_faces(indices)
    if len(indices) % 3:
        return []
    return [tuple(indices[index:index + 3]) for index in range(0, len(indices), 3)
            if len(set(indices[index:index + 3])) == 3]


def _find_face_block(reader, start, limit, vertex_count, is_strip):
    """Locate the final index block after optional UV animation controllers."""
    best = None
    # Every field in this tail is 16-bit aligned.  Validate indices in place
    # before materialising a list; random controller bytes otherwise create
    # millions of temporary arrays on large tracks.
    for cursor in range(start, max(start, limit - 2), 2):
        count = reader.i16(cursor)
        if count <= 0 or count > 65535 or (not is_strip and count % 3):
            continue
        end = cursor + 2 + count * 2
        if end > limit:
            continue
        valid = True
        for index in range(count):
            if reader.u16(cursor + 2 + index * 2) >= vertex_count:
                valid = False
                break
        if not valid:
            continue
        indices = [reader.u16(cursor + 2 + i * 2) for i in range(count)]
        faces = _faces_from_indices(indices, is_strip)
        if not faces:
            continue
        # Parent attributes can contain short integer sequences that look like
        # a tiny face block.  The actual mesh block carries the richest valid
        # topology; only use position as a tie-breaker.
        score = (len(faces), end)
        if best is None or score > best[0]:
            best = (score, faces, end)
    return None if best is None else (best[1], best[2])


def _try_mesh(reader, marker_offset, limit, is_strip, model_cache):
    marker = reader.data[marker_offset:marker_offset + 2]
    model_id = reader.u16(marker_offset + 2)
    if marker == BB27:
        cached = model_cache.get(model_id)
        return cached, marker_offset + 4
    if marker != AA27:
        return None, marker_offset

    cursor = marker_offset + 4
    vertex_count = reader.i16(cursor)
    cursor += 2
    if vertex_count <= 0 or vertex_count > 65535:
        return None, cursor
    has_vertices = reader.u8(cursor)
    cursor += 1
    if has_vertices != 1:
        return None, cursor
    vertices, cursor = _read_vectors(reader, cursor, vertex_count)
    has_normals = reader.u8(cursor)
    cursor += 1
    if has_normals not in (0, 1):
        return None, cursor
    normals = []
    if has_normals:
        normals, cursor = _read_vectors(reader, cursor, vertex_count)

    unknown_block = reader.u8(cursor)
    cursor += 1
    if unknown_block:
        # The original reader stores an undocumented FF-filled stream here.
        # It terminates immediately before the HasUV boolean (01).
        while cursor < limit and reader.u8(cursor) != 1:
            cursor += 1
    has_uv = reader.u8(cursor)
    cursor += 1
    if has_uv not in (0, 1):
        return None, cursor
    uvs = []
    if has_uv:
        cursor += 1  # reserved byte
        for _ in range(vertex_count):
            u = reader.f32(cursor)
            v = 1.0 - reader.f32(cursor + 4)
            uvs.append((u, v))
            cursor += 8
        cursor += 1  # optional UV controller flag; face scan skips its payload
    else:
        cursor += 2

    found = _find_face_block(reader, cursor, limit, vertex_count, is_strip)
    if not found:
        return None, cursor
    faces, end = found
    mesh = MeshData(vertices=vertices, normals=normals, uvs=uvs,
                    faces=faces, model_id=model_id)
    model_cache[model_id] = mesh
    return mesh, end


def _find_texture_name(reader, start, limit, texture_cache):
    """Decode TexProperty references in a render node's attribute range."""
    value = ""
    cursor = start
    while cursor < limit:
        prop = reader.data.find(TEX_PROPERTY, cursor, limit)
        reused = reader.data.find(BB47, cursor, limit)
        choices = [(pos, "new") for pos in (prop,) if pos >= 0]
        choices += [(pos, "reuse") for pos in (reused,) if pos >= 0]
        if not choices:
            break
        position, kind = min(choices)
        cursor = position + 2
        try:
            if kind == "reuse":
                reference_id = reader.u16(position + 2)
                value = texture_cache.get(reference_id, value)
                continue
            property_id = reader.u16(position + 6)
            payload = position + 12
            if reader.u8(payload) != 1:
                continue
            ref_marker = reader.data[payload + 1:payload + 3]
            texture_id = reader.u16(payload + 3)
            if ref_marker == BB27:
                value = texture_cache.get(texture_id, value)
                if value:
                    texture_cache[property_id] = value
            elif ref_marker == AA27:
                name, _ = reader.utf16(payload + 5)
                if name:
                    value = name
                    texture_cache[property_id] = name
                    texture_cache[texture_id] = name
        except (SceneParseError, UnicodeError, struct.error):
            continue
    return value


def _skip_property_node(reader, cursor):
    _name, cursor = reader.utf16(cursor)
    _description, cursor = reader.utf16(cursor)
    attribute_count = reader.i32(cursor)
    cursor += 4
    if attribute_count < 0 or attribute_count > 100000:
        raise SceneParseError("Invalid property attribute count", reader.filepath, cursor - 4)
    for _ in range(attribute_count):
        _key, cursor = reader.utf16(cursor)
        _value, cursor = reader.utf16(cursor)
    child_count = reader.i32(cursor)
    cursor += 4
    if child_count < 0 or child_count > 100000:
        raise SceneParseError("Invalid property child count", reader.filepath, cursor - 4)
    for _ in range(child_count):
        cursor = _skip_property_node(reader, cursor)
    return cursor


def _skip_group_model_attributes(reader, cursor):
    """Advance over Relement group attributes, matching 1S2Obj Modelattr."""
    reader.ensure(cursor, 0x22)
    cursor += 0x21
    cursor += 1

    if reader.u8(cursor):
        cursor += 1 + 6 + 2 + 0x20
        marker = reader.data[cursor:cursor + 2]
        cursor += 2
        cursor += 2
        if marker == AA27:
            cursor += 4
            count = reader.i32(cursor)
            cursor += 4 + count * 5
    else:
        cursor += 1

    is_prs = bool(reader.u8(cursor))
    cursor += 1
    if is_prs:
        cursor += 6 + 2 + 0x20

    if reader.u8(cursor):
        cursor += 1 + 2 + 2
        controller_type = reader.i32(cursor)
        count = reader.i32(cursor + 4)
        cursor += 8
        cursor += count * (16 if controller_type == 1 else 40)
    else:
        cursor += 1

    if reader.u8(cursor):
        cursor += 1 + 2 + 2
        controller_type = reader.i32(cursor)
        cursor += 4
        if controller_type == 4:
            cursor += 8 + 16 + 4
            count = reader.i32(cursor)
            cursor += 4 + count * 16
            cursor += 4
            count = reader.i32(cursor)
            cursor += 4 + count * 16
            subtype = reader.i32(cursor)
            cursor += 4
            count = reader.i32(cursor)
            cursor += 4 + count * (16 if subtype == 0 else 8)
        elif controller_type == 1:
            count = reader.i32(cursor)
            cursor += 4 + count * 20
        else:
            raise SceneParseError("Unsupported group PRS controller", reader.filepath, cursor - 4)
    else:
        cursor += 1

    if reader.u8(cursor):
        cursor += 1 + 2 + 2
        controller_type = reader.i32(cursor)
        count = reader.i32(cursor + 4)
        cursor += 8 + count * (16 if controller_type == 1 else 40)
    else:
        cursor += 1

    if is_prs:
        cursor += 0x1B

    for _ in range(5):
        cursor += 1
    if reader.u8(cursor):
        cursor += 1 + 6 + 2 + 4 + 1
    else:
        cursor += 1
    if reader.u8(cursor):
        cursor += 1
        marker = reader.data[cursor:cursor + 2]
        cursor += 2 + 2
        if marker == BB27:
            cursor += 4
        elif marker == AA27:
            cursor = _skip_property_node(reader, cursor)
    else:
        cursor += 1
    return cursor


def _read_transform_before_header(reader, search_from):
    header = reader.data.find(MODEL_ATTR_HEADER, search_from)
    if header < 84:
        raise SceneParseError("Cannot locate Relement transform", reader.filepath, search_from)
    transform_start = header - 84
    basis = tuple(reader.vec3(transform_start + index * 12) for index in range(3))
    coord = reader.vec3(transform_start + 36)
    scale = reader.vec3(transform_start + 48)
    bbmin = reader.vec3(transform_start + 60)
    bbmax = reader.vec3(transform_start + 72)
    return basis, coord, scale, bbmin, bbmax, header


def _next_render_object(data, start):
    positions = [data.find(marker, start) for marker in (RELEMENT, RE_TRI_LIST, RE_TRI_STRIP, RE_CAMERA)]
    positions = [position for position in positions if position >= 0]
    return min(positions) if positions else -1


def _parse_hierarchy_object(reader, offset, mesh_by_offset, texture_cache):
    marker = reader.data[offset:offset + 6]
    if marker in (RE_TRI_LIST, RE_TRI_STRIP):
        node = mesh_by_offset.get(offset)
        if node is None:
            raise SceneParseError("Render mesh was not decoded", reader.filepath, offset, marker)
        return node, node.properties["payload_end"]
    if marker not in (RELEMENT, RE_CAMERA):
        raise SceneParseError("Unsupported hierarchy object", reader.filepath, offset, marker)

    object_id = reader.u16(offset + 6)
    name, cursor = reader.utf16(offset + 8)
    child_count = reader.u16(cursor)
    structure_unknown = reader.u16(cursor + 2)
    cursor += 4
    children = []
    for _ in range(child_count):
        child, cursor = _parse_hierarchy_object(reader, cursor, mesh_by_offset, texture_cache)
        children.append(child)

    try:
        basis, coord, scale, bbmin, bbmax, attribute_header = _read_transform_before_header(
            reader, cursor
        )
    except SceneParseError:
        # Some tracks omit the trailing transform/attribute block on outer
        # grouping Relements.  Their children are still complete and carry
        # the actual placement transforms, so retain the hierarchy with an
        # identity group instead of discarding every parent transform.
        if children and reader.data.find(MODEL_ATTR_HEADER, cursor) < 0:
            return SceneNode(
                name=name or "Relement",
                children=children,
                source_offset=offset,
                properties={
                    "object_id": object_id,
                    "structure_unknown": structure_unknown,
                    "recovered_missing_transform": True,
                },
            ), cursor
        raise
    node = SceneNode(
        name=name or "Relement",
        children=children,
        basis=basis,
        coord=coord,
        scale=scale,
        source_offset=offset,
        properties={
            "object_id": object_id,
            "structure_unknown": structure_unknown,
            "bbmin": bbmin,
            "bbmax": bbmax,
        },
    )

    if marker == RE_CAMERA:
        end = attribute_header + 0x21 + 4 + 5 * 5
        reader.ensure(attribute_header, end - attribute_header)
        return node, end

    is_special_sky = "skydome" in name.lower() and len(children) == 1 and children[0].name == "Mesh"
    if is_special_sky:
        next_object = _next_render_object(reader.data, attribute_header + 1)
        next_header = reader.data.find(MODEL_ATTR_HEADER, attribute_header + len(MODEL_ATTR_HEADER))
        if next_object >= 0 and (next_header < 0 or next_object < next_header):
            end = next_object
        elif next_header >= 84:
            end = next_header - 84
        else:
            end = len(reader.data)
    else:
        try:
            end = _skip_group_model_attributes(reader, attribute_header)
        except SceneParseError as exc:
            raise SceneParseError(
                "%s [Relement=%s, children=%d, attr=0x%X]" % (
                    exc, name or "<unnamed>", child_count, attribute_header
                ),
                reader.filepath,
                attribute_header,
            ) from exc
    node.properties["texture_name"] = _find_texture_name(
        reader, attribute_header, max(attribute_header, end), texture_cache
    )
    return node, end


def _apply_hierarchy(node, parent_matrix=IDENTITY_MATRIX, inherited_texture=""):
    node.world_matrix = multiply_matrix(parent_matrix, _local_matrix(node))
    texture = node.properties.get("texture_name") or inherited_texture
    if node.mesh and not node.mesh.texture_name and texture:
        node.mesh.texture_name = texture
    if node.name == "Mesh" and texture and len(node.children) == 0:
        node.properties["inherited_name"] = True
    for child in node.children:
        _apply_hierarchy(child, node.world_matrix, texture)


def _build_hierarchy(reader, scene, mesh_by_offset, texture_cache):
    if reader.data.startswith(TRACK_CONTAINER):
        _container_id = reader.u16(6)
        container_name, cursor = reader.utf16(8)
        child, _end = _parse_hierarchy_object(reader, cursor, mesh_by_offset, texture_cache)
        root = SceneNode(name=container_name or "TrackContainer", children=[child], source_offset=0)
    else:
        root, _end = _parse_hierarchy_object(reader, 0, mesh_by_offset, texture_cache)
    _apply_hierarchy(root)
    used_offsets = {node.source_offset for node in root.walk() if node.mesh}
    extra_roots = [node for offset, node in mesh_by_offset.items() if offset not in used_offsets]
    for extra in extra_roots:
        _apply_hierarchy(extra)
    scene.roots = [root] + extra_roots


def _all_offsets(data, patterns):
    result = []
    for marker, is_strip in patterns:
        cursor = 0
        while True:
            cursor = data.find(marker, cursor)
            if cursor < 0:
                break
            result.append((cursor, marker, is_strip))
            cursor += len(marker)
    result.sort(key=lambda item: item[0])
    return result


def _read_visible_meshes(reader, scene):
    geometry = _all_offsets(reader.data, ((RE_TRI_LIST, False), (RE_TRI_STRIP, True)))
    model_cache = {}
    texture_cache = {}
    mesh_by_offset = {}
    for index, (offset, marker, is_strip) in enumerate(geometry):
        limit = geometry[index + 1][0] if index + 1 < len(geometry) else len(reader.data)
        try:
            object_id = reader.u16(offset + 6)
            node, attr_start = _parse_prs(reader, offset + 8)
            node.source_offset = offset
            node.properties["object_id"] = object_id
            node.properties["primitive"] = "TRI_STRIP" if is_strip else "TRI_LIST"
            candidates = []
            cursor = attr_start
            while cursor < limit - 3:
                aa = reader.data.find(AA27, cursor, limit)
                bb = reader.data.find(BB27, cursor, limit)
                choices = [value for value in (aa, bb) if value >= 0]
                if not choices:
                    break
                candidate = min(choices)
                candidates.append(candidate)
                cursor = candidate + 2
            selected = None
            for candidate in candidates:
                mesh, end = _try_mesh(reader, candidate, limit, is_strip, model_cache)
                if mesh and mesh.vertices and mesh.faces:
                    selected = (candidate, mesh)
            if selected:
                mesh_offset, node.mesh = selected
                node.mesh.texture_name = _find_texture_name(
                    reader, attr_start, mesh_offset, texture_cache
                )
                _mesh, payload_end = _try_mesh(
                    reader, mesh_offset, limit, is_strip, model_cache
                )
                node.properties["payload_end"] = payload_end
                scene.roots.append(node)
                mesh_by_offset[offset] = node
            else:
                scene.warnings.append("No mesh payload at 0x%X (%s)" % (offset, node.name))
        except (SceneParseError, struct.error, UnicodeError, ValueError) as exc:
            scene.warnings.append("Geometry at 0x%X: %s" % (offset, exc))
    return mesh_by_offset, texture_cache


def read_scene(filepath, scene_kind):
    if scene_kind not in ("track", "myroom"):
        raise ValueError("scene_kind must be 'track' or 'myroom'")
    with open(filepath, "rb") as stream:
        data = stream.read()
    if len(data) < 6:
        raise SceneParseError("1S file is too short", filepath, 0)
    magic = data[:6]
    if scene_kind == "track" and magic not in (TRACK_CONTAINER, RELEMENT):
        raise SceneParseError("Not a track scene 1S", filepath, 0, magic)
    if scene_kind == "myroom" and magic != RELEMENT:
        raise SceneParseError("Not a room scene 1S", filepath, 0, magic)
    scene = SceneData(kind=scene_kind, filepath=os.path.abspath(filepath))
    reader = _Reader(data, filepath)
    mesh_by_offset, texture_cache = _read_visible_meshes(reader, scene)
    if not scene.roots:
        raise SceneParseError("No visible scene meshes decoded", filepath, 0, magic)
    try:
        _build_hierarchy(reader, scene, mesh_by_offset, texture_cache)
    except (SceneParseError, struct.error, UnicodeError, ValueError) as exc:
        scene.warnings.append("Hierarchy: %s" % exc)
        for root in scene.roots:
            _apply_hierarchy(root)
    return scene
