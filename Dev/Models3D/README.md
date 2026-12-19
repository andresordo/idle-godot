# Layered character animation

## Experimental run

Build the C# project before importing the model. [CharacterImport.cs](../../Characters/CharacterImport.cs) replaces the Run clip during Godot import. Each arm and leg stays a single mesh. The importer adds horizontal subdivisions and two curved shapes at 24° and 48°, then animates their weights with the shoulder and hip rotations. The original Blockbench file and GLB keep their straight limbs.

To tune the run, edit the poses in the importer, rebuild, then select `BlankCharacter.glb` and click **Reimport**. The 16 frames loop at 30 FPS. The left side follows the right by eight frames. Other clips still come from Blockbench.

## Edit an existing clip

1. Open [BlankCharacter.bbmodel](BlankCharacter.bbmodel) in Blockbench. Edit the clip and save the project. Keep the clip and group names and the hierarchy intact. Use the six-cube character for export. Leave any temporary weapon in its preview project.
2. Export glTF from Blockbench and overwrite [BlankCharacter.glb](../../Assets/Models/BlankCharacter.glb). Choose **Binary (glb)**, scale **16**, embedded textures and all animations. Leave **Export Groups as Armature** off. Saving the Blockbench project alone leaves the game asset unchanged.
3. Switch back to Godot and let it reimport the GLB. If needed, select it in the FileSystem dock and click **Reimport** in the Import dock. Check the action in [Character.tscn](../../Characters/Character.tscn) while stationary, walking and running.

Keyframe edits need no C# or AnimationTree changes. One-shots finish at the imported clip length. If you retime an attack, review any gameplay triggers tied to its contact frames separately. Keep the source and export together in version control and preserve the GLB import settings.

## Play an action

Instance [Character.tscn](../../Characters/Character.tscn) and use its root as a `CharacterAnimator`. Movement is in place. The caller owns world position, facing, and gameplay timing. Each instance has its own playback state.

```csharp
character.Movement = CharacterAnimator.Locomotion.Run;
character.PlayAction(CharacterAnimator.UpperBodyAction.SwingCombo);
```

Set `Movement` to `Idle`, `Walk`, or `Run` whenever it changes. Trigger `PlayAction` once on action entry. Requesting the active action again leaves its playback intact. `CurrentAction` reports the requested action during a blend.

| Action | Motion | Playback |
| --- | --- | --- |
| `Swing` | Single slash | Finishes automatically after 0.93 s |
| `SwingCombo` | Forward slash and return slash in one clip | Finishes automatically after 1.40 s |
| `Chop` | Tool strike | Loops until `StopAction()` or another action replaces it |

Parent equipment to `ToolGrip` after the character is ready. Its rest rotation holds the sword aligned with the hand through movement and both slashes. Animate the arm for sword swings. Chop has its own tool rotation.

## How the layers combine

| Layer | Role |
| --- | --- |
| Stance | Blends the neutral pose into a staggered stance for standing swings. |
| Gait | Keeps Walk and Run in phase as speed changes. |
| Movement | Blends between stance and gait over 0.16 seconds. |
| Action | Crossfades between actions over 0.1 seconds. |
| UpperBody | Applies the action to the chest, head, arms, and grip. The body and legs continue their current movement. |

The [preview](BlankCharacter-Layered.gif) uses transforms recorded from three Godot scene instances. It shows Swing, Chop, and SwingCombo without equipment.

## Add an upper-body action

1. Name the clip `animation.Name` and animate the Chest hierarchy. Keep Body and the legs available for locomotion. Save and export as above.
2. Set the clip's loop mode in Godot's advanced import settings. Preserve the existing loops for Idle, Walk, Run, and Chop.
3. In the character's AnimationTree, connect an animation node playing `animation_Name` to a new `Action` input called `Name`. Enable reset on that input and advance on start on the clip.
4. Add `Name` to [CharacterAnimator.UpperBodyAction](../../Characters/CharacterAnimator.cs). If it needs a staggered standing stance, include it in the `combatStance` condition. The existing filter covers the current upper-body nodes. Include any new animated upper-body nodes in that filter.
