# Y Height World surface fade

Edit Custom_Height Fade.mat, assigned to the YHeightWorld renderer feature.

- Noise Projection: Painted Surface XZ anchors the noise to the visible surface
  using world X/Z coordinates. This is the stable, cheaper option for terrain.
- Noise Motion: 0 keeps the pattern fixed on the ground; 1 enables full drift.
- Smoke Flow Direction (World XZ): its first two values set the shared direction
  for both noise layers. Smoke Flow Speed sets world units per second, independent
  of texture scale. Defaults drift toward +X/+Z at 0.5 units per second.
- Smoke Billowing distorts the detail layer using the large noise, with no extra
  samples in the default two-layer configuration. The detail offset avoids both
  layers lining up when they use the same noise texture.
- Noise now creates thinner patches as well as thicker ones, so full-opacity
  fog retains visible drifting structure. Strength and contrast control density.
- Fade Start Y / Fade End Y: world heights where the tint begins and becomes
  fully blended. The boundary is smooth and also supports heights above zero.
- Triplanar projection is available for steep cliffs. Its normal reconstruction
  uses the actual scaled viewport and avoids sampling across depth edges.

This is a surface projection, not a change to the Terrain's painted layers or
source textures. Keep the renderer feature enabled. Depth is explicitly requested
and tracked by RenderGraph; empty sky pixels are excluded. Transparent objects
without their own depth still use the opaque surface behind them, as before.
