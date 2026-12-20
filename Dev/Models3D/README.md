# Humanoid animation

For inventory art, follow the [Blockbench to Blender item icon workflow](ItemIcons.md).

Open [Humanoid.blend](Humanoid.blend) to animate. The file contains the rig, a skinned mesh with the texture packed inside, and the Blender Actions listed below. The player and humanoid NPCs share [Character.tscn](../../Characters/Character.tscn).

| Change | Edit here | Handoff |
| --- | --- | --- |
| Poses, timing or hand alignment | Blender | Export the saved Actions to the game GLB. |
| NPC appearance | A copy of the player in Blockbench | [Export a skin](#export-a-humanoid-skin) for the shared rig. |
| Cube geometry or texture | [BlankCharacter.bbmodel](BlankCharacter.bbmodel) in Blockbench | Refresh the mesh in a copy of the Blender file. |
| Movement speed and transitions | Godot and C# | Update the controller or animation tree. |

Blockbench holds the rest model and atlas. Blender owns all animation. Exporting directly from Blockbench over [the game GLB](../../Assets/Models/BlankCharacter.glb) would remove the skeleton and Actions. The Python scripts run inside Blender only. Godot uses the checked-in assets and their import settings.

## Export a humanoid skin

Copy [BlankCharacter.bbmodel](BlankCharacter.bbmodel) and give it a unique name. See [Lumberjack.bbmodel](Lumberjack.bbmodel) for a worked example. Keep +Z facing forward. Paint clothing on the body so elbows and knees bend with the player mesh.

| Rule | Limit |
| --- | --- |
| Base | Preserve the six cubes, names, rest positions, pivots and UVs. The body is 16 units across the arms and 30.5 units tall. |
| Texture | One embedded 128 × 128 PNG with up to 16 visible colors. Use flat colors with small areas of pixel shading. |
| Face | Keep the player's two black 2 × 4 pixel eyes at (4, 8) and (12, 8) on the front face. Omit the nose. Paint facial hair directly on the head. |
| Density | Two texels per Blockbench unit, or 32 per world unit. A 9 × 9 head face gets 18 × 18 pixels. Terrain tiles use 16 × 16. |
| Head details | Add cubes directly under `HeadControl`. Stay within 6.5 units of the pivot on X and Z and between −3 and +12 on Y. Use the same atlas and density. |

Export the full rest model from Blockbench to a temporary **Binary glTF** named after the skin. Set scale **16**, embed textures, and disable animations and **Export Groups as Armature**. From the repository root, run

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
  Dev/Models3D/Humanoid.blend --python-exit-code 1 \
  --python Dev/Models3D/export_skin.py -- /tmp/Lumberjack.glb
```

[export_skin.py](export_skin.py) checks the body against the Blender rest mesh and validates the atlas and head details before writing `Assets/Textures/Lumberjack.png` and, when present, `Assets/Models/LumberjackHead.obj`. The OBJ contains only the rigid additions relative to the head pivot. The shared GLB supplies all body geometry, weights and animation.

In Godot, inherit `Character.tscn` as in [Lumberjack.tscn](../../Characters/Lumberjack.tscn). Assign **Body Texture** with lossless compression and mipmaps. For modeled details, attach the OBJ to `HeadControl` with a BoneAttachment3D and assign its MeshInstance3D to **Head Details**. Keep scene scale at 1. Place stationary NPCs directly under **Island** in the `npcs` group on a free tile at surface height. Play the scene to inspect the shared shader and idle pose.

## Edit and play an existing Action

1. Open the Blender file. Press Space in **Layout** to preview Punch. Switch to **Animation**, select `Humanoid`, enter **Pose Mode**, and choose the Action in the Action Editor. The larger viewport shows the bones. The other gives a clean preview.
2. Set the playback range to the clip you are editing. Use whole frames and linear keys. Keep the armature at the origin. Translate `Body` for weight shifts. Leave movement across the island to the controller.
3. Save the Blender file. Run the following command from the repository root on macOS. It reads the saved file in a background Blender process, exports all Actions together and checks for the required clips, bones and atlas before replacing the GLB.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
  Dev/Models3D/Humanoid.blend --python-exit-code 1 \
  --python Dev/Models3D/export_humanoid.py
```

4. Blender bakes the rotation constraints into sampled poses. Its glTF exporter may report warnings about unsupported constraints during this step. Return to Godot and let it reimport. If needed, select `Assets/Models/BlankCharacter.glb` and click **Reimport**. Play the main scene and click a reachable tile to see the player run and return to idle. Preview Walk in Blender or the imported model’s AnimationPlayer.
5. Keep the edited `.blend` and exported `.glb` together in version control. Preserve the GLB's `.import` file. An existing clip can be edited without changing C#.

## Match the game’s movement

Author and import at **24 FPS**. [CharacterAnimator](../../Characters/CharacterAnimator.cs) advances the entire animation tree, including blends, once per pose. The GLB stores linear samples. In game each pose holds for 1/24 second while travel and the camera update every render frame.

The activity transition blends over two poses and resets each clip on entry. Walk and Run share a synchronized gait that starts on the right foot. Stopping on open ground plays Stop once. Keep Stop last and Idle first in the transition inputs so auto-advance returns to Idle. Arriving at a target goes directly from the gait into its action.

Keep the model dimensions, mesh, weights and rest pose intact. Each limb remains a continuous block. Blender's **Pose limits** constraints guide edits in local bone space. The exporter checks every sampled frame of every Action, including combined rotation across axes for knees and head. It stops before replacing the game GLB if a pose exceeds a limit.

| Joint | Limit | How to pose it |
| --- | --- | --- |
| Elbow | 20° | Bend `Forearm_R` and `Forearm_L` on negative local X. Lead arm movement with the shoulders. |
| Knee | 25° | Bend `Shin_R` and `Shin_L` forward. Include any sideways correction for foot contact in the total. |
| Chest | 3° relative yaw | Rotate `Body` to turn the hips and chest together. Keep the waist square. |
| Head | 16° | Counter the body turn with `HeadControl`. |

The exporter checks that all four top corners of each 4×4 leg fit within the 8×4 torso at the waist, in model pixels. In a straight stride, center the upper legs at ±2 pixels from the body center. Adjust the hip positions and chest height as the legs swing. Check the back and sides during transitions in Godot, where blending can introduce a small overhang between valid poses.

| Action | Key range | Playback | Reference |
| --- | --- | --- | --- |
| `animation_Idle` | 0–124 | Loop | Two slow breaths with a glance held on frames 59–70. |
| `animation_Walk` | 0–20 | Loop | Ten frames between footfalls, rising on frames 5 and 15. |
| `animation_Run` | 0–14 | Loop | Plant on frames 0–2 and 7–9. Airborne peaks on frames 5 and 12. |
| `animation_Stop` | 0–8 | Once | Lean into the plant at frame 2 and settle into Idle's opening pose. |
| `animation_Chop` | 0–24 | Loop | Overhead windup at frames 9–10, contact at 14–17, then pull free. |
| `animation_Fish` | 0–120 | Loop | Dip at frames 69–71, then pull sharply into a high hold at 81–83. |
| `animation_Punch` | 0–36 | Loop | Load at 2–3 and 19–21. Land the left hook at 4–5 and the right at 22–23. Return to guard after each strike. |

For a loop, match the final key to the first and stop the viewport preview one frame before the duplicate. Run previews on frames 0–13 and exports through frame 14. The export uses each Action’s range independently of the scene preview.

To preview Chop in Godot, click a reachable oak. The character faces the trunk from the adjacent tile and repeats the swing while woodcutting. Click reachable ground to stop. In Blender, the right hand’s `ToolGrip` uses local +Y along the handle toward the axe head and +Z toward the cutting edge. The reference blade sits 7.5 model pixels along +Y and 3.2 along +Z. Keep the axe separate from the humanoid mesh.

The `FishPond` activity plays Fish. Preview frames 0–119 in Blender. The right hand holds the rod above the left hand. Align the handle with local +Y of `ToolGrip`, with the rod tip in the positive direction and the lower grip about five model pixels toward the butt. Keep the hands together throughout the loop. Godot blends into and out of the grip.

Preview Punch on frames 0–35. Hooks land 18 frames (0.75 seconds) apart, with a one-frame snap into contact and a pause in guard between punches. Each loop matches the 1.5-second combat reward interval. Walking or running interrupts the combo. Stopping while combat is active restarts it from guard. If you retime contact, update `LeftHookPose` and `RightHookPose` in CharacterAnimator.

One pose before each hit, `PunchArm` attaches the [punch wisp](../Textures/PunchWisp.aseprite) to `Forearm_L` or `Forearm_R`. The top of each frame points toward the fist along the bone’s local +Y axis. Draw the streaks fading back toward the elbow and export all five frames in a horizontal strip to [PunchWisp.png](../../Assets/Textures/PunchWisp.png).

## Refresh the Blockbench model

Skip this section for animation edits. The refresh rebuilds the skinned mesh and weights, so manual mesh or weight edits in Blender would be replaced. It preserves the existing skeleton and Actions in a new file.

1. Edit the six cubes and their shared texture in Blockbench. Keep the original group names, pivots and upright rest pose. Each of `Chest`, `HeadControl`, `Arm_R`, `Arm_L`, `Leg_R` and `Leg_L` must own one cube. Keep props separate.
2. Export the rest model to `/tmp/IdleRest.glb` as **Binary glTF** at scale **16**, with embedded textures, animations off and **Export Groups as Armature** off.
3. Save any pending Blender edits. From the repository root, run the following command with an unused output path.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
  Dev/Models3D/Humanoid.blend --python-exit-code 1 \
  --python Dev/Models3D/refresh_mesh.py -- /tmp/IdleRest.glb /tmp/IdleRefreshed.blend
```

4. Open the refreshed copy. Check the texture and limb bends in Idle, Walk and Run. If satisfied, save it as `Dev/Models3D/Humanoid.blend`, then use the normal export step. Commit the source model alongside the Blender and game files.

The refresh assumes the shared humanoid proportions. A creature with different anatomy needs its own rigging pass.
