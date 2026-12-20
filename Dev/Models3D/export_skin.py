import sys
from itertools import batched, pairwise
from pathlib import Path

import bpy


BODY_PARTS = {
    "Head": "HeadControl", "Torso": "Chest",
    "Right arm": "Arm_R", "Left arm": "Arm_L",
    "Right leg": "Leg_R", "Left leg": "Leg_L",
}
ATLAS_SIZE = 128
TEXELS_PER_UNIT = 32
MAX_COLORS = 16


def atlas_for(parts):
    materials = {material for part in parts for material in part.data.materials}
    if len(materials) != 1 or None in materials:
        raise ValueError("Use one shared material for the entire humanoid")
    nodes = materials.pop().node_tree.nodes
    images = {node.image for node in nodes if node.type == 'TEX_IMAGE'}
    if len(images) != 1 or None in images:
        raise ValueError("Embed a single PNG atlas")
    image = images.pop()
    if image.size[:] != (ATLAS_SIZE, ATLAS_SIZE) or image.file_format != 'PNG' or not image.packed_file:
        raise ValueError(f"Embed a {ATLAS_SIZE} × {ATLAS_SIZE} PNG atlas")
    colors = {(r, g, b) for r, g, b, a in batched(image.pixels[:], 4) if a}
    if len(colors) > MAX_COLORS:
        raise ValueError(f"Atlas uses {len(colors)} colors, limit is {MAX_COLORS}")
    return image.packed_file.data


def cube_corners(part):
    mesh = part.data
    uv = mesh.uv_layers.active.data
    ends = {mesh.vertices[i].co[:] for face in mesh.polygons if abs(face.normal.z) > 0.999
            for i in face.vertices}
    corners = set()
    for face in mesh.polygons:
        for index in face.loop_indices:
            position = mesh.vertices[mesh.loops[index].vertex_index].co[:]
            if position in ends:
                values = (*position, *face.normal, *uv[index].uv)
                corners.add(tuple(round(value, 5) for value in values))
    return corners


def validate_detail(part):
    mesh = part.data
    uv = mesh.uv_layers.active.data
    for vertex in mesh.vertices:
        x, y, z = vertex.co * 16
        if max(abs(x), abs(y)) > 6.501 or not -3.001 <= z <= 12.001:
            raise ValueError(f"{part.name} extends too far from the head")
    for face in mesh.polygons:
        for start, end in pairwise((*face.loop_indices, face.loop_start)):
            a, b = (mesh.vertices[mesh.loops[i].vertex_index].co for i in (start, end))
            if any(value < 0 or value > 1 for value in uv[start].uv):
                raise ValueError(f"{part.name} has UVs outside the atlas")
            pixels = (uv[start].uv - uv[end].uv).length * ATLAS_SIZE
            if abs(pixels - (a - b).length * TEXELS_PER_UNIT) > 0.001:
                raise ValueError(f"{part.name} must use two texels per Blockbench unit")


def export_skin(source):
    if source.suffix != ".glb":
        raise ValueError("Supply the Blockbench rest GLB")
    if bpy.context.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    bones = bpy.data.objects["Humanoid"].data.bones
    remaining = cube_corners(bpy.data.objects["HumanoidMesh"])
    bpy.ops.import_scene.gltf(filepath=str(source))
    parts = [obj for obj in bpy.context.selected_objects if obj.type == 'MESH']
    atlas = atlas_for(parts)
    if missing := BODY_PARTS.keys() - {part.name for part in parts}:
        raise ValueError(f"Missing player cubes: {sorted(missing)}")
    details = []
    for part in parts:
        bone = BODY_PARTS.get(part.name, "HeadControl")
        if not part.parent or part.parent.name != bone:
            raise ValueError(f"Place {part.name} directly under {bone}")
        pivot = bones[bone].head_local
        if (part.parent.matrix_world.translation - pivot).length > 0.0001:
            raise ValueError(f"{bone} pivot changed. Check export scale 16 and the rest pose")
        part.data.transform(part.matrix_world)
        part.parent = None
        part.matrix_world.identity()
        if part.name in BODY_PARTS:
            points = cube_corners(part)
            if len(part.data.polygons) != 12 or len(points) != 24 or not points <= remaining:
                raise ValueError(f"Restore the player dimensions and UVs on {part.name}")
            remaining.difference_update(points)
        else:
            for vertex in part.data.vertices:
                vertex.co -= pivot
            validate_detail(part)
            details.append(part)

    assets = Path(__file__).resolve().parents[2] / "Assets"
    texture = assets / "Textures" / f"{source.stem}.png"
    if details:
        bpy.ops.object.select_all(action='DESELECT')
        for part in details:
            part.select_set(True)
        bpy.context.view_layer.objects.active = details[0]
        bpy.ops.object.join()
        model = assets / "Models" / f"{source.stem}Head.obj"
        bpy.context.object.name = model.stem
        bpy.ops.wm.obj_export(filepath=str(model), export_selected_objects=True, export_materials=False)
    texture.write_bytes(atlas)
    print(f"Exported {texture} with {len(details)} head details")


export_skin(Path(sys.argv[sys.argv.index("--") + 1]).resolve())
