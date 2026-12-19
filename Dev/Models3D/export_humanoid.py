import json
import math
import struct
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
from mathutils import Matrix, Vector


ROTATION_LIMITS = {
    "Forearm_R": 20, "Forearm_L": 20,
    "Shin_R": 25, "Shin_L": 25,
    "Chest": 3, "HeadControl": 16,
}
LEG_TOP_CORNERS = [Vector((x, 0, z)) / 16 for x in (-2, 2) for z in (-2, 2)]


def validate_rotation(action, frame, bone, limit):
    rotation = bone.matrix_basis.to_quaternion()
    pitch, yaw, roll = rotation.to_euler('ZXY')
    angle = abs(yaw) if bone.name == "Chest" else rotation.angle
    label = f"{action.name} frame {frame}, {bone.name}"
    tolerance = math.radians(0.001)
    if angle > math.radians(limit) + tolerance:
        raise ValueError(f"{label} rotates {math.degrees(angle):.2f} degrees, limit is {limit}")
    if bone.name.startswith("Forearm_") and max(pitch, abs(yaw), abs(roll)) > tolerance:
        raise ValueError(f"{label} must bend only around negative local X")
    if bone.name.startswith("Shin_") and pitch < -tolerance:
        raise ValueError(f"{label} bends the knee backwards")


def validate_waist(action, frame, bones):
    to_chest = bones["Chest"].matrix.inverted()
    for name in ("Leg_L", "Leg_R"):
        leg = to_chest @ bones[name].matrix
        for corner in LEG_TOP_CORNERS:
            x, y, z = (leg @ corner) * 16
            if abs(x) > 4.001 or abs(z) > 2.001 or y < -0.001:
                raise ValueError(f"{action.name} frame {frame}, top of {name} extends outside the torso")


def validate_poses(scene, rig, actions):
    current = rig.animation_data.action
    frame = scene.frame_current
    try:
        for action in actions:
            start, end = action.frame_range
            if start != 0 or end < 1 or not end.is_integer():
                raise ValueError(f"{action.name} must run from frame 0 to a positive whole frame")
            rig.animation_data.action = None
            for bone in rig.pose.bones:
                bone.matrix_basis = Matrix.Identity(4)
            rig.animation_data.action = action
            for index in range(int(end) + 1):
                scene.frame_set(index)
                validate_waist(action, index, rig.pose.bones)
                for name, limit in ROTATION_LIMITS.items():
                    validate_rotation(action, index, rig.pose.bones[name], limit)
    finally:
        rig.animation_data.action = current
        scene.frame_set(frame)


def export_humanoid():
    rig = bpy.data.objects["Humanoid"]
    body = bpy.data.objects["HumanoidMesh"]
    scene = bpy.context.scene
    if scene.render.fps != 24 or scene.render.fps_base != 1:
        raise ValueError("Humanoid animation timing requires 24 FPS")
    if body.find_armature() != rig:
        raise ValueError("HumanoidMesh must use the Humanoid armature")
    if bpy.context.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    actions = [action for action in bpy.data.actions if action.name.startswith("animation_")]
    validate_poses(scene, rig, actions)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in (rig, body):
        obj.hide_set(False)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig

    destination = Path(__file__).resolve().parents[2] / "Assets/Models/BlankCharacter.glb"
    with TemporaryDirectory(dir=Path(__file__).parent) as folder:
        output = Path(folder) / destination.name
        bpy.ops.export_scene.gltf(
            filepath=str(output), export_format='GLB', use_selection=True,
            export_animation_mode='ACTIONS', export_anim_single_armature=True,
            export_frame_range=False, export_force_sampling=True,
            export_reset_pose_bones=True, export_rest_position_armature=True,
            export_optimize_animation_size=True, export_leaf_bone=False)
        with output.open('rb') as file:
            file.seek(12)
            length, kind = struct.unpack('<I4s', file.read(8))
            if kind != b'JSON':
                raise ValueError("Expected a glTF JSON chunk")
            data = json.loads(file.read(length))
        clips = {clip["name"] for clip in data["animations"]}
        required = {"animation_Idle", "animation_Walk", "animation_Run", "animation_Chop",
                    "animation_Swing", "animation_SwingCombo", "animation_CombatStance"}
        authored = {action.name for action in actions}
        if missing := (required | authored) - clips:
            raise ValueError(f"Missing animations: {sorted(missing)}")
        if unexpected := clips - authored:
            raise ValueError(f"Unvalidated animations: {sorted(unexpected)}")
        if len(data["skins"]) != 1 or len(data["meshes"]) != 1 or len(data["images"]) != 1:
            raise ValueError("Expected one skinned humanoid and one atlas")
        joints = {data["nodes"][index]["name"] for index in data["skins"][0]["joints"]}
        required_bones = {"Body", "Chest", "HeadControl", "ToolGrip", "Arm_L", "Forearm_L",
                          "Arm_R", "Forearm_R", "Leg_L", "Shin_L", "Leg_R", "Shin_R"}
        if missing := required_bones - joints:
            raise ValueError(f"Missing humanoid bones: {sorted(missing)}")
        output.replace(destination)
        print(f"Exported {len(clips)} Actions to {destination}")


export_humanoid()
