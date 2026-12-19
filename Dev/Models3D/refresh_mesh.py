import sys
from pathlib import Path

import bmesh
import bpy


def skin(part, rig, bone, lower):
    mesh = part.data
    mesh.transform(part.matrix_world)
    geometry = bmesh.new()
    geometry.from_mesh(mesh)
    bmesh.ops.remove_doubles(geometry, verts=list(geometry.verts), dist=0.00001)
    bmesh.ops.dissolve_limit(geometry, angle_limit=0.001, verts=list(geometry.verts),
                            edges=list(geometry.edges), delimit={'UV'})
    if len(geometry.faces) != 6 or len(geometry.verts) != 8:
        raise ValueError(f"{part.name} must be a single Blockbench cube")
    for edge in geometry.edges:
        edge.smooth = False
    if lower:
        vertical = [edge for edge in geometry.edges
                    if abs((edge.verts[0].co - edge.verts[1].co).normalized().z) > 0.999]
        if len(vertical) != 4:
            raise ValueError(f"{part.name} must be upright in the rest pose")
        bmesh.ops.subdivide_edges(geometry, edges=vertical, cuts=21, use_grid_fill=True)
    for face in geometry.faces:
        face.smooth = True
    geometry.to_mesh(mesh)
    geometry.free()
    part.parent = None
    part.matrix_world.identity()
    upper_group = part.vertex_groups.new(name=bone)
    if not lower:
        upper_group.add(list(range(len(mesh.vertices))), 1, 'REPLACE')
        return

    lower_group = part.vertex_groups.new(name=lower)
    center = rig.data.bones[lower].head_local.z
    for vertex in mesh.vertices:
        weight = min(1, max(0, 0.5 + (center - vertex.co.z) / (5 / 16)))
        if weight < 1:
            upper_group.add([vertex.index], 1 - weight, 'REPLACE')
        if weight > 0:
            lower_group.add([vertex.index], weight, 'REPLACE')


def replace_mesh(rig, source):
    if bpy.context.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    parts = {"Chest": None, "HeadControl": None, "Leg_R": "Shin_R", "Leg_L": "Shin_L",
             "Arm_R": "Forearm_R", "Arm_L": "Forearm_L"}
    existing = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(source))
    imported = set(bpy.data.objects) - existing
    meshes = [obj for obj in imported if obj.type == 'MESH']
    if any(obj.animation_data for obj in imported):
        raise ValueError("Disable animations when exporting the Blockbench rest model")
    if len(meshes) != 6 or {obj.parent.name for obj in meshes if obj.parent} != parts.keys():
        raise ValueError("Expected a cube under each of Chest, HeadControl, Arm_R, Arm_L, Leg_R and Leg_L")
    bpy.context.view_layer.update()
    for part in sorted(meshes, key=lambda obj: obj.name):
        bone = part.parent.name
        if (part.parent.matrix_world.translation - rig.data.bones[bone].head_local).length > 0.0001:
            raise ValueError(f"{bone} pivot changed. Check scale 16 and the rest pose")
        skin(part, rig, bone, parts[bone])

    for obj in imported - set(meshes):
        bpy.data.objects.remove(obj, do_unlink=True)
    for old in list(rig.children):
        if old.name == "HumanoidMesh":
            old_mesh = old.data
            old_material = old.active_material
            old_images = [node.image for node in old_material.node_tree.nodes if node.type == 'TEX_IMAGE']
            bpy.data.objects.remove(old, do_unlink=True)
            if not old_mesh.users:
                bpy.data.meshes.remove(old_mesh)
            if not old_material.users:
                bpy.data.materials.remove(old_material)
            for image in old_images:
                if image and not image.users:
                    bpy.data.images.remove(image)
    bpy.ops.object.select_all(action='DESELECT')
    for part in meshes:
        part.select_set(True)
    body = min(meshes, key=lambda obj: obj.name)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    body.name = "HumanoidMesh"
    body.data.name = "HumanoidMesh"
    if len(body.data.materials) != 1 or body.active_material is None:
        raise ValueError("All six cubes must use the same textured material")
    nodes = body.active_material.node_tree
    shader = next(node for node in nodes.nodes if node.type == 'BSDF_PRINCIPLED')
    alpha = shader.inputs["Alpha"]
    for link in list(alpha.links):
        nodes.links.remove(link)
    alpha.default_value = 1
    body.parent = rig
    body.modifiers.new("Humanoid", 'ARMATURE').object = rig
    bpy.ops.file.pack_all()
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig


if __name__ == "__main__":
    source, destination = [Path(value).resolve() for value in sys.argv[sys.argv.index("--") + 1:]]
    if source.suffix != ".glb" or destination.suffix != ".blend" or destination.exists():
        raise ValueError("Supply a rest GLB and a new, unused .blend output path")
    replace_mesh(bpy.data.objects["Humanoid"], source)
    bpy.ops.wm.save_as_mainfile(filepath=str(destination))
