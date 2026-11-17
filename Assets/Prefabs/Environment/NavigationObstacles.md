# Environment navigation obstacles

Use Tools > Midas Legion > Bake Level Navigation after placing environment props.
The command configures obstacles, rebuilds navigation, and saves the level.

- Fences: each section receives a narrow, oriented, solid footprint so units
  cannot walk through gaps between ropes and posts. Gaps between sections remain.
- Yurts: the whole imported building receives one solid footprint. YurtSway
  cloth is excluded when measuring it, avoiding wind-expanded rendering bounds.
- Rocks: solid footprints cut the floor beneath each rock, including raised or
  hollow meshes that previously left walkable space underneath.
- Stones: decorative stone geometry is excluded.
- Trees: only the fitted lower-trunk footprint blocks navigation.

Classification uses the source mesh's Models/Environment category, falling back
to the prefab's Prefabs/Environment category. It also works for unpacked meshes.
Source mesh categories take precedence inside mixed prefabs. GroundrockPlatform
surfaces remain walkable, and units/equipment and texture overlays are excluded.

For other props, add Baked Environment Obstacle before baking. To tune a generated
fence/building footprint manually, disable Auto Fit on that component and edit
the child Navigation Obstacle's modifier volume. Padding and Depth Below Base
adjust automatically fitted footprints. These are static bake volumes with no
runtime carving, colliders, or per-frame update scripts.

The baker also uses a voxel size of at most 0.1 units to retain thin fence
footprints. Use this command rather than the NavMesh Surface inspector's Bake
button, which does not prepare environment footprints first.
