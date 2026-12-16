# Animations

- Edit shared humanoid movement (`Idle`, `Walk`, `Run`, `Chop`) in `Player.aseprite`. Use `Humanoid` as the Head layer’s user data.
- Use other humanoid files such as `Lumberjack.aseprite` for artwork only. Set the Head layer’s user data to `Appearance`.
- Preserve layer names, order and pose names in cel user data. Supply new poses for every appearance that uses them.
- Animate non-humanoids independently in their own files, such as `Bee.aseprite`.
- Author timing in Aseprite with forward loop tags. Target 30 FPS during movement. Reuse drawings and set holds through frame durations.
- Use whole-pixel steps. Never use motion blur, pixel blending or frame interpolation.
- Adjust playback speed with `AnimationPlayer.SpeedScale`.
- Export only unique images. Run this command for each changed source, substituting its path. Never hand-edit generated files.

```sh
dotnet run --file Tools/ExportSprites.cs -- Assets/Sprites/Characters/Player.aseprite
```

Review playback for all affected characters in Godot.
