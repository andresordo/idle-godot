# Humanoid animation

Open [Humanoid.blend](Humanoid.blend) to animate. The file contains the rig, a skinned mesh with the texture packed inside, and seven Blender Actions. Every player uses the same [Character.tscn](../../Characters/Character.tscn).

| Change | Edit here | Handoff |
| --- | --- | --- |
| Poses, timing or hand alignment | Blender | Export the saved Actions to the game GLB. |
| Cube geometry or texture | [BlankCharacter.bbmodel](BlankCharacter.bbmodel) in Blockbench | Refresh the mesh in a copy of the Blender file. |
| Movement speed, layers, transitions and gameplay timing | Godot and C# | Update the controller or animation tree. |

The animations in the Blockbench file are historical references. Exporting it directly over [the game GLB](../../Assets/Models/BlankCharacter.glb) would remove the skeleton. The two Python scripts run inside Blender only. Godot uses the checked-in GLB and its import settings.

## Edit and play an existing Action

1. Open the Blender file. Press Space in **Layout** to preview the run. Switch to **Animation**, select `Humanoid`, enter **Pose Mode**, and choose the Action in the Action Editor. The larger viewport shows the bones. The other gives a clean preview.
2. Set the playback range to the clip you are editing. Rotate the bones and insert keys on the edited channels. Keep the armature object at the origin. Translate `Body` for weight shifts. Leave movement across the island to the controller.
3. Save the Blender file. Run the following command from the repository root on macOS. It reads the saved file in a background Blender process, exports all Actions together and checks for the required clips, bones and atlas before replacing the GLB.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
  Dev/Models3D/Humanoid.blend --python-exit-code 1 \
  --python Dev/Models3D/export_humanoid.py
```

4. Return to Godot and let it reimport. If needed, select `Assets/Models/BlankCharacter.glb` and click **Reimport**. Play the main scene and click across the bridge to see Run. For other clips, open the imported model and scrub its AnimationPlayer. Review layered playback in the character scene.
5. Keep the edited `.blend` and exported `.glb` together in version control. Preserve the GLB's `.import` file. An existing clip can be edited without changing C#.

## Match the game’s movement

Author at **30 FPS**. Each limb is one continuous block. Rotate `Arm_R` and `Arm_L` for shoulder motion, `Forearm_R` and `Forearm_L` for the bend, `Leg_R` and `Leg_L` for the hip swing, and `Shin_R` and `Shin_L` for the knee. The weight gradient around the middle gives the curve. Keep the square ends, UVs, scale and rest pose intact.

| Action | Key range | Playback | Reference |
| --- | --- | --- | --- |
| `animation_Idle` | 0–216 | Loop | Breathing and subtle head movement |
| `animation_Walk` | 0–30 | Loop | Relaxed stride |
| `animation_Run` | 0–16 | Loop | Moderate bend, eight frames between opposite footfalls |
| `animation_CombatStance` | 0–1 | Pose | Lower-body foundation for attacks |
| `animation_Swing` | 0–28 | One shot | Single slash |
| `animation_SwingCombo` | 0–42 | One shot | Slash and return |
| `animation_Chop` | 0–36 | Loop | Repeated tool strike |

For a loop, match the final key to the first and stop the viewport preview one frame before the duplicate. Run previews on frames 0–15 and exports through frame 16. The export uses each Action’s range independently of the scene preview.

Use Run as the style reference. It has about 9° of chest lean, up to 42° of arm bend and 48° of leg bend. The head counters the chest rotation. Keep the silhouette readable at gameplay distance. Check both sides and the back, then check the foot contact and the grip at full speed. You can exceed these angles when a pose calls for it.

## Add a new clip

1. Duplicate the nearest Action, rename the copy `animation_Name`, and enable **Fake User** (shield) to keep it when unused. Set its manual frame range and key the start and end. Keep one Action per motion and one armature for all players. Keep scratch Actions outside the publishing file.
2. For an upper-body action, key the chest, head, arms and grip. The Godot upper-body filter leaves `Body` and the legs available for locomotion. Review hand positions while idle, walking and running.
3. Export, then check the clip in Godot's advanced import settings. Enable looping there for repeated actions. Preserve the existing loops for Idle, Walk, Run and Chop.
4. To trigger a new upper-body action in game, add an animation node in [Character.tscn](../../Characters/Character.tscn) for `animation_Name`. Connect it to a new `Action` transition input called `Name`. Enable reset and advance on start. Add the matching member to [UpperBodyAction](../../Characters/CharacterAnimator.cs) and include it in the combat stance condition if needed. Exporting alone makes the clip available to the AnimationPlayer. Gameplay still chooses when to play it.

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
