# Dirt Surface

Select a Groundrock Platform and click Add Median Texture in its Inspector. This
creates a separate child layer, copies the rock's editable outline, and places
the dirt 0.015 world units above its top to avoid z-fighting. You can add more
than one patch to a platform. You can also use GameObject > 3D Object > Dirt
Surface, or drag MedianTexture.prefab into your scene.

Select the dirt object and drag its numbered Scene-view handles to reshape it.
Click + on an edge to insert a point. The Inspector also has Split Selected Edge
and Remove Selected Point buttons. Concave outlines work; crossing edges and
duplicate points are rejected. The mesh has one flat top, no side walls, and no
collider. Collision stays on the rock platform.
The included NavMeshModifier excludes this decorative overlay from navigation
bakes. Use Tools > Midas Legion > Bake Level Navigation to rebuild procedural
platforms and rebake the active level while preserving its NavMesh asset.

The material uses the separate Midas/Dirt Surface shader:

- Seamless Dirt Texture: assign your repeating dirt texture here.
- Dirt Tint: use white for the texture's original colors, or tint it as desired.
- Normal Map / Normal Strength: optional painted surface relief.
- Border Fade Width: width of the transparent edge blend, in local units.
- Border Irregularity / Border Noise Scale: vary the fade inward for a natural edge.
- Opacity: overall coverage, independent of the edge fade.
- Texture Scale on the component: local units per texture repeat. Material
  Tiling/Offset are also supported.

The shader receives shadows and blends over the underlying stone with depth
writing disabled. It does not cast its own shadows or add a depth/collision
surface, so the transparent rim does not leave an invisible solid edge.

Each patch generates its own signed boundary-distance texture. The fade follows
the true polygon perimeter, including concave corners, and works even when all
mesh vertices lie on the boundary. Shared dirt materials can be reused across
patches without sharing their outlines or distance textures. To give individual
patches different fade widths or textures, duplicate the material.

Follow Platform Height tracks changes to the assigned platform's top, keeping
Height Offset in world units. Dirt should be an upright child of that platform;
keep its local rotation identity. The dirt outline remains independent when you
edit the rock outline. Use Copy Rock Platform Outline to copy the new footprint
explicitly. For a standalone layer, set Surface Height in local coordinates.

Distance Resolution 128 suits ordinary platforms. Increase to 256 for larger
patches or fine borders. Very large patches may need a wider fade or multiple
smaller patches. Disable Auto Rebuild to batch many Inspector edits, then press
Rebuild Dirt Surface. Changing a dirt boundary updates its mesh and fade data;
changing material fade settings does not rebuild either.

Runtime creation from a prepared material:

```csharp
DirtSurface dirt = DirtSurface.Create(rockPlatform, dirtMaterial);
dirt.SetBoundary(new[] {
    new Vector2(-1.5f, -1), new Vector2(1.3f, -1.2f),
    new Vector2(1, 1), new Vector2(-1, 1.4f)
});
```

You can also Instantiate a serialized DirtSurface prefab reference and call
AttachToPlatform(rockPlatform), then SetBoundary. Points use the dirt object's
local X/Z coordinates. SetBoundary rebuilds immediately and returns false for an
invalid outline. Call Rebuild after changing other geometry settings in code.

Tools > Midas Legion > Create Dirt Surface Assets creates the default material,
prefab, preview mesh, and preview distance texture without changing existing assets.
