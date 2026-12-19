import json
import struct
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy


def export_humanoid():
    rig = bpy.data.objects["Humanoid"]
    body = bpy.data.objects["HumanoidMesh"]
    scene = bpy.context.scene
    if scene.render.fps != 30 or scene.render.fps_base != 1:
        raise ValueError("Humanoid animation timing requires 30 FPS")
    if body.find_armature() != rig:
        raise ValueError("HumanoidMesh must use the Humanoid armature")
    if bpy.context.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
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
        authored = {action.name for action in bpy.data.actions if action.name.startswith("animation_")}
        if missing := (required | authored) - clips:
            raise ValueError(f"Missing animations: {sorted(missing)}")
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
