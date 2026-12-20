# Item icons

Model and paint in Blockbench. Export a static GLB, then run [render_item_icons.py](render_item_icons.py) in Blender. Each file produces a transparent **48 × 48 PNG** in [Assets/Textures/ItemIcons](../../Assets/Textures/ItemIcons). The GLB filename determines the PNG filename.

| [StarterAxe.bbmodel](StarterAxe.bbmodel) | [StarterFishingRod.bbmodel](StarterFishingRod.bbmodel) |
| --- | --- |
| ![Axe](../../Assets/Textures/ItemIcons/StarterAxe.png) | ![Fishing rod](../../Assets/Textures/ItemIcons/StarterFishingRod.png) |

## 1. Export from Blockbench

Use **Generic Model** and save the editable `.bbmodel` under `Dev/Models3D`. Choose a unique PascalCase name and use it for the GLB too. Use simple flat colors. The renderer supplies highlights and shadows.

Keep +Y up and point the front of the item toward +Z so it faces left in the icon. The camera looks from the +X and +Z side, slightly above the item. The broad face of the axe faces +X. Preserve the grip and pivot of any model used in the world.

Export **Binary glTF** at scale **16** with **Embed Textures** on, **Animations** off and **Export Groups as Armature** off.

- For an item that appears in the world, reuse its GLB from `Assets/Models`.
- For an icon-only item, export the GLB alongside its source in `Dev/Models3D`. Godot ignores that directory, so only the PNG ships with the game.

## 2. Render one or more items

Run from the repository root with Blender 5.3.1 on macOS. Replace the paths after `--` with the GLBs to render.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
  --python-exit-code 1 --python Dev/Models3D/render_item_icons.py -- \
  Assets/Models/StarterAxe.glb Assets/Models/StarterFishingRod.glb \
  Dev/Models3D/Log.glb Dev/Models3D/RawShrimp.glb \
  Dev/Models3D/RawSardine.glb Dev/Models3D/RawTrout.glb
```

Blender starts with an empty scene for each GLB. The orthographic camera has zero roll, so handles stand upright. The script uses the same directional light, ambient fill, nearest texture sampling and Standard color transform for every item. It centers the projected geometry and fits the longest dimension into 42 pixels, leaving a 3-pixel margin at each end.

Cycles renders directly at the inventory size with a Blackman-Harris pixel filter width of 0.8 pixels. This keeps contours sharp while smoothing the edges of thin features. Inspect the PNG at 100% zoom. If a detail disappears, adjust its thickness or contrast in Blockbench and render again.

For items that lie horizontally like the fish, add the GLB filename without its extension to `HORIZONTAL_ITEMS` in the renderer. Blender levels the item's +Z axis on screen. The starter fishing rod turns half a turn around its upright axis so its float hangs on the left. These adjustments affect only the rendered icons.

Change the shared settings in the script and rerender the whole set together when the art direction changes. For a single model or texture change, re-export that GLB and pass only its path. A render replaces the PNG with the same name and leaves the source model untouched.

## 3. Import into Godot

Select new PNGs together in Godot. Set **Compress → Mode** to **Lossless**, disable **Mipmaps → Generate**, keep **Process → Fix Alpha Border** enabled and click **Reimport**. Keep the PNG and its `.import` file together. Subsequent renders reuse those settings.

For a new inventory item, map its `ItemId` to the PNG in `_itemIcons` in [Main.cs](../../Main.cs). The inventory uses **Keep Centered** and **Nearest** to draw each icon at its native 48 × 48 size, even when a row grows. Keep larger previews at whole multiples such as 96 × 96 (2×). Check the icon against the inventory background alongside its name and quantity.
