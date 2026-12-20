import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
from mathutils import Matrix, Vector


OUTPUT = Path(__file__).resolve().parents[2] / "Assets/Textures/ItemIcons"
SIZE = 48
MARGIN = 3
HORIZONTAL_ITEMS = {"RawShrimp", "RawSardine", "RawTrout"}


def import_item(source):
    bpy.ops.import_scene.gltf(filepath=str(source))
    objects = bpy.context.scene.objects
    if any(obj.type not in {'MESH', 'EMPTY'} or obj.animation_data for obj in objects):
        raise ValueError(f"{source} must be a static Blockbench export without lights or cameras")
    meshes = [obj for obj in objects if obj.type == 'MESH' and obj.data.polygons]
    if not meshes:
        raise ValueError(f"No mesh faces in {source}")

    for material in bpy.data.materials:
        for node in material.node_tree.nodes:
            if node.type == 'TEX_IMAGE':
                if not node.image or not node.image.packed_file or not all(node.image.size):
                    raise ValueError(f"Missing embedded texture in {source}")
                node.interpolation = 'Closest'
            elif node.type == 'BSDF_PRINCIPLED':
                node.inputs["Specular IOR Level"].default_value = 0
    return meshes


def orient_item(scene, name, camera_rotation):
    if name == "StarterFishingRod":
        turn = Matrix.Rotation(math.pi, 4, 'Z')
    elif name in HORIZONTAL_ITEMS:
        screen_up = camera_rotation.col[1]
        turn = Matrix.Rotation(-math.atan2(screen_up.y, screen_up.z), 4, 'X')
    else:
        return

    for obj in scene.objects:
        if obj.parent is None:
            obj.matrix_world = turn @ obj.matrix_world
    bpy.context.view_layer.update()


def frame_item(scene, meshes, rotation):
    view = rotation.transposed().to_4x4()
    points = []
    for obj in meshes:
        transform = view @ obj.matrix_world
        points.extend(transform @ vertex.co for vertex in obj.data.vertices)

    low = Vector(min(point[axis] for point in points) for axis in range(3))
    high = Vector(max(point[axis] for point in points) for axis in range(3))
    span = max(high.x - low.x, high.y - low.y)
    if span <= 0:
        raise ValueError("Item has no visible extent")

    bpy.ops.object.camera_add()
    camera = bpy.context.object
    camera.rotation_euler = rotation.to_euler()
    center = (low + high) / 2
    center.z = high.z + 1
    camera.location = rotation @ center
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = span * SIZE / (SIZE - 2 * MARGIN)
    camera.data.clip_end = high.z - low.z + 2
    scene.camera = camera


def set_lighting(scene):
    scene.world = bpy.data.worlds.new("Ambient")
    ambient = scene.world.node_tree.nodes["Background"]
    ambient.inputs["Color"].default_value = (0.86, 0.92, 1, 1)
    ambient.inputs["Strength"].default_value = 0.56
    bpy.ops.object.light_add(type='SUN')
    sun = bpy.context.object
    sun.rotation_euler = Vector((-0.55, 0.82, -1.15)).to_track_quat('-Z', 'Y').to_euler()
    sun.data.energy = 3
    sun.data.angle = math.radians(15)


def remove_render_metadata(icon):
    png = icon.read_bytes()
    offset = 8
    output = bytearray(png[:offset])
    while offset < len(png):
        length = int.from_bytes(png[offset:offset + 4], "big")
        end = offset + 12 + length
        if png[offset + 4:offset + 8] != b'tEXt':
            output.extend(png[offset:end])
        offset = end
    icon.write_bytes(output)


def render_icon(source, destination):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    meshes = import_item(source)
    camera_rotation = Vector((-1, 0.6, -0.65)).to_track_quat('-Z', 'Y').to_matrix()
    orient_item(scene, source.stem, camera_rotation)
    frame_item(scene, meshes, camera_rotation)
    set_lighting(scene)

    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 128
    scene.cycles.pixel_filter_type = 'BLACKMAN_HARRIS'
    scene.cycles.filter_width = 0.8
    scene.cycles.max_bounces = 1
    scene.cycles.use_adaptive_sampling = False
    scene.cycles.use_denoising = False
    scene.view_settings.view_transform = 'Standard'
    render = scene.render
    render.resolution_x = render.resolution_y = SIZE
    render.resolution_percentage = 100
    render.film_transparent = True
    render.dither_intensity = 0
    render.image_settings.file_format = 'PNG'
    render.image_settings.color_mode = 'RGBA'
    render.image_settings.color_depth = '8'
    render.filepath = str(destination)
    bpy.ops.render.render(write_still=True)
    remove_render_metadata(destination)


def main():
    if not bpy.app.background:
        raise RuntimeError("Run in background mode to keep the open Blender scene intact")
    parser = argparse.ArgumentParser(description="Render static Blockbench GLBs as Godot item icons.")
    parser.add_argument("models", type=Path, nargs="+")
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    models = parser.parse_args(args).models
    for source in models:
        if not source.is_file() or source.suffix.lower() != ".glb":
            parser.error(f"Expected a GLB file, got {source}")
    if len({source.stem.casefold() for source in models}) != len(models):
        parser.error("Each item needs a unique filename")

    OUTPUT.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=Path(__file__).parent) as folder:
        for source in models:
            icon = Path(folder) / f"{source.stem}.png"
            render_icon(source.resolve(), icon)
            destination = OUTPUT / icon.name
            if not destination.exists() or destination.read_bytes() != icon.read_bytes():
                icon.replace(destination)
            print(f"Rendered {destination}")


if __name__ == "__main__":
    main()
