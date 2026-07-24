"""Compatibility helpers for Blender 3.6 and Blender 4.x."""

import math

import bpy


def supported_runtime():
    return tuple(bpy.app.version[:2]) >= (3, 6)


def configure_mesh_shading(mesh, use_smooth, angle=None, vertex_normals=None):
    """Apply mesh shading without relying on one Blender API generation."""
    for polygon in mesh.polygons:
        polygon.use_smooth = bool(use_smooth)

    if vertex_normals and len(vertex_normals) == len(mesh.vertices):
        setter = getattr(mesh, "normals_split_custom_set_from_vertices", None)
        if setter is not None:
            try:
                setter(vertex_normals)
            except (RuntimeError, TypeError, ValueError):
                pass

    if hasattr(mesh, "use_auto_smooth"):
        mesh.use_auto_smooth = bool(use_smooth)
        if angle is not None and hasattr(mesh, "auto_smooth_angle"):
            mesh.auto_smooth_angle = float(angle)
    elif use_smooth and angle is not None:
        sharp_from_angle = getattr(mesh, "set_sharp_from_angle", None)
        if sharp_from_angle is not None:
            sharp_from_angle(angle=float(angle))


def principled_bsdf(material):
    if not material or not material.use_nodes or not material.node_tree:
        return None
    return next(
        (node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED"),
        None,
    )


def find_socket(sockets, *names):
    for name in names:
        socket = sockets.get(name)
        if socket is not None:
            return socket
    return None


def connect_image_texture(material, texture_node, connect_alpha=False):
    """Connect an image to Principled BSDF, optionally including alpha."""
    bsdf = principled_bsdf(material)
    if bsdf is None:
        return False
    color_input = find_socket(bsdf.inputs, "Base Color")
    alpha_input = find_socket(bsdf.inputs, "Alpha")
    color_output = find_socket(texture_node.outputs, "Color")
    alpha_output = find_socket(texture_node.outputs, "Alpha")
    if color_input is not None and color_output is not None:
        material.node_tree.links.new(color_output, color_input)
    if connect_alpha and alpha_input is not None and alpha_output is not None:
        material.node_tree.links.new(alpha_output, alpha_input)
    return color_input is not None and color_output is not None


DEFAULT_SMOOTH_ANGLE = math.radians(80.0)
