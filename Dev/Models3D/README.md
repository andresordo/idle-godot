# Humanoid animation

Open [Humanoid.blend](Humanoid.blend) to animate. The file contains the rig, a skinned mesh with the texture packed inside, and seven Blender Actions. Every player uses the same [Character.tscn](../../Characters/Character.tscn).

| Change | Edit here | Handoff |
| --- | --- | --- |
| Poses, timing or hand alignment | Blender | Export the saved Actions to the game GLB. |
| Cube geometry or texture | [BlankCharacter.bbmodel](BlankCharacter.bbmodel) in Blockbench | Refresh the mesh in a copy of the Blender file. |
| Movement speed, layers, transitions and gameplay timing | Godot and C# | Update the controller or animation tree. |

Blockbench holds the rest model and atlas. Blender owns all animation. Exporting directly from Blockbench over [the game GLB](../../Assets/Models/BlankCharacter.glb) would remove the skeleton and Actions. The two Python scripts run inside Blender only. Godot uses the checked-in GLB and its import settings.

## Preview in game

Play the main scene. Use the number row or keypad.

| Key | Motion |
| --- | --- |
| 1 | Swing once |
| 2 | Swing and backhand |
| 3 | Start or stop repeated chopping |
| 4 | Walk in place |
| 5 | Return to idle |
| 6 | Run in place |

Keys 4–6 clear the current destination and action. Click a reachable tile to resume normal movement. Try **5 then 1** to see the lead step, weight transfer and recovery. Try **6 then 1** or press **1** while running to a destination to check the same swing over a running stride.

## Edit and play an existing Action

1. Open the Blender file. Press Space in **Layout** to preview the walk. Switch to **Animation**, select `Humanoid`, enter **Pose Mode**, and choose the Action in the Action Editor. The larger viewport shows the bones. The other gives a clean preview.
2. Set the playback range to the clip you are editing. Use whole frames and linear keys. Keep the armature at the origin. Translate `Body` for weight shifts. Leave movement across the island to the controller.
3. Save the Blender file. Run the following command from the repository root on macOS. It reads the saved file in a background Blender process, exports all Actions together and checks for the required clips, bones and atlas before replacing the GLB.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
  Dev/Models3D/Humanoid.blend --python-exit-code 1 \
  --python Dev/Models3D/export_humanoid.py
```

4. Blender bakes the rotation constraints into sampled poses. Its glTF exporter may report warnings about unsupported constraints during this step. Return to Godot and let it reimport. If needed, select `Assets/Models/BlankCharacter.glb` and click **Reimport**. Try the preview keys in the main scene.
5. Keep the edited `.blend` and exported `.glb` together in version control. Preserve the GLB's `.import` file. An existing clip can be edited without changing C#.

## Match the game’s movement

Author and import at **24 FPS**. [CharacterAnimator](../../Characters/CharacterAnimator.cs) advances the entire animation tree, including blends, once per pose. The GLB stores linear samples so the gait layers can stay in phase. Scrubbing between keys in the imported AnimationPlayer can show intermediate poses. In game each pose holds for 1/24 second while travel and the camera update every render frame.

Keep the model dimensions, mesh, weights and rest pose intact. Each limb remains a continuous block. Blender's **Pose limits** constraints guide edits in local bone space. The exporter checks every sampled frame of every Action, including combined rotation across axes for knees and head. It stops before replacing the game GLB if a pose exceeds a limit.

| Joint | Limit | How to pose it |
| --- | --- | --- |
| Elbow | 20° | Bend `Forearm_R` and `Forearm_L` on negative local X. Lead the swing with the shoulders. |
| Knee | 25° | Bend `Shin_R` and `Shin_L` forward. Include any sideways correction for foot contact in the total. |
| Chest | 3° relative yaw | Rotate `Body` to turn the hips and chest together. Keep the waist square. |
| Head | 16° | Counter the body turn with `HeadControl`. |

The exporter checks that all four top corners of each 4×4 leg fit within the 8×4 torso at the waist, in model pixels. In a straight stride, center the upper legs at ±2 pixels from the body center. Adjust the hip positions and chest height as the legs swing. Check the back and sides during transitions in Godot, where blending can introduce a small overhang between valid poses.

| Action | Key range | Playback | Reference |
| --- | --- | --- | --- |
| `animation_Idle` | 0–124 | Loop | Breathing, weight shift and a glance |
| `animation_Walk` | 0–20 | Loop | Ten frames between footfalls |
| `animation_Run` | 0–14 | Loop | Seven frames between footfalls |
| `animation_CombatStance` | 0–1 | Pose | Reference pose for authoring attacks |
| `animation_Swing` | 0–18 | One shot | Step, sweep through frame 8, recover |
| `animation_SwingCombo` | 0–26 | One shot | Same opening, backhand through frames 14–16 |
| `animation_Chop` | 0–22 | Loop | Tool contact on frames 14–16 |

For a loop, match the final key to the first and stop the viewport preview one frame before the duplicate. Run previews on frames 0–13 and exports through frame 14. The export uses each Action’s range independently of the scene preview.

## Add a new clip

1. Duplicate the nearest Action, rename the copy `animation_Name`, and enable **Fake User** (shield) to keep it when unused. Set its manual frame range and key the start and end. Keep one Action per motion and one armature for all players. Keep scratch Actions outside the publishing file.
2. Author the whole action, including the feet. While standing, Godot plays the full pose. During movement, `Body`, `Chest`, legs and shins follow the walk or run cycle together. The head, arms and grip follow the action. Keep the swing readable without the hip turn. Check hand positions while idle, walking and running.
3. Export, then check the clip in Godot's advanced import settings. Enable looping there for repeated actions. Preserve the existing loops for Idle, Walk, Run and Chop.
4. To trigger a new action in game, add an animation node in [Character.tscn](../../Characters/Character.tscn) for `animation_Name`. Connect it to a new `Action` transition input called `Name`. Enable reset and advance on start. Add the matching member to [UpperBodyAction](../../Characters/CharacterAnimator.cs). Gameplay chooses when to play it.

Attach held equipment to `CharacterAnimator.ToolGrip`. Godot follows the `ToolGrip` bone under `Forearm_R`. Animate the arms for the swing and rotate the grip for tool-specific alignment. Review gameplay contact timing separately after retiming an attack.

```csharp
character.Movement = CharacterAnimator.Locomotion.Run;
character.PlayAction(CharacterAnimator.UpperBodyAction.SwingCombo);
```

Trigger an action once on entry. Repeating the active request keeps its playback position. A one-shot ends at the imported clip length. Use `StopAction()` to end Chop.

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

4. Open the refreshed copy. Check the texture, limb bends and tool alignment against Run and Chop. If satisfied, save it as `Dev/Models3D/Humanoid.blend`, then use the normal export step. Commit the source model alongside the Blender and game files.

The refresh assumes the shared humanoid proportions. A creature with different anatomy needs its own rigging pass.
