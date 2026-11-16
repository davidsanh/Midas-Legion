# Groundrock Platform

Create one with GameObject > 3D Object > Groundrock Platform, or drag
GroundrockPlatform.prefab into your scene. Place the object at ground level.

Select it and use the Scene view:

- Drag numbered gold boundary handles to change the outline in local X/Z.
- Click a green + at an edge midpoint to insert another boundary point.
- Select a point in the Inspector and use Remove Selected Point to remove it.
- Drag the cyan Top Height arrow to raise or lower the flat surface.
- Drag Wall Bottom to set where the vertical edge walls end.
- Use the normal object Scale tool to resize the whole platform.

Top Height defaults to 0.6 and Bottom Height to 0, both relative to the object's
local origin. Rock borders automatically join every top edge to Bottom Height. Bottom
Height is a flat baseline, not an automatic terrain/raycast fit; lower it below
the surrounding terrain if necessary. Close Bottom optionally caps the underside.
Top and side materials are independent and use Midas/Groundrock. On GroundrockTop,
drop your seamless ground texture into Seamless Texture and optionally add a
Normal Map. Set Tint to white if the texture already contains its intended colors.
Texture Scale on the component sets local units per repeat on the top and bevel;
the material's Tiling and Offset are also available. Side Texture Scale controls
the wall mapping independently. The same top UV projection continues over the
bevel, avoiding a texture seam at the upper edge.

## Stylized rock borders

Stylized Edges is enabled by default. The flat, playable top connects to an
irregular upper bevel, two faceted side bands, and a tapered base. The included
prefab now has an eight-point clipped outline instead of the original square.

- Bevel Width / Bevel Depth: size of the chipped upper rim.
- Bevel Variation: uneven widths and shoulder heights.
- Facet Size: length of the generated border facets; smaller means more detail.
- Edge Roughness: small chips between the authored boundary handles.
- Side Roughness: lateral variation in the lower rock faces.
- Bottom Inset: how much the base tapers inward.
- Rock Seed / New Rock Variation: repeatable variations without changing the
  authored outline or Unity's global random state.
- Rock Facet Shading on the material: strength of the subtle per-face color changes.

The authored handles describe the flat top. Bevels can extend outward beyond
that guide. At very narrow concave corners the generator reduces lateral offsets
to keep the rings from folding over themselves. The top always stays flat; only
the border shoulders and walls vary in height. Disable Stylized Edges to return
to the original straight walls. The collider follows either generated shape.
Surface cracks, pebbles and other painted detail should come from your ground
texture/normal map; the generator supplies the rock silhouette and facets.

Concave outlines are supported. Keep points in perimeter order and avoid crossing
edges or duplicate points. An invalid outline clears the generated mesh and
collider and displays an Inspector error; correct the points or use Undo.
Each instance owns its mesh. Auto Rebuild keeps edits live, or disable it and
press Rebuild Platform after making several Inspector changes.

The optional MeshCollider rebuilds with the shape. It is intended as static level
geometry; concave MeshColliders cannot be used with non-kinematic Rigidbodies.
Transforms may position and scale the platform; keep it upright for vertical walls.
This tool does not update baked navigation data automatically.

Navigation uses an explicit environment-only source list. Use Tools > Midas
Legion > Bake Level Navigation after editing the level. Terrain and platforms
are marked Walkable; tree prefab hierarchies are marked Not Walkable. Units
and their entire equipment hierarchies are ignored, as are decorative dirt
overlays. Unmarked objects such as debug cubes do not enter the bake. The
NavMeshSurface uses NavMeshModifier Component Only collection; add a suitable
NavMeshModifier explicitly if another static environment object should affect it.

For dynamic spawning from the prepared prefab:

```csharp
GroundrockPlatform platform = Instantiate(platformPrefab, position, Quaternion.identity);
platform.topHeight = 0.8f;
platform.bottomHeight = -0.2f;
platform.SetBoundary(new[] {
    new Vector2(-3, -2), new Vector2(3, -2),
    new Vector2(2, 2), new Vector2(-2, 3)
});
```

Here platformPrefab is a serialized GroundrockPlatform reference to the provided
prefab. SetBoundary rebuilds immediately and returns false for invalid geometry.
You can also call GroundrockPlatform.Create(position, points, height, baseHeight,
topMaterial, sideMaterial) to create a new object directly. Supply materials when
using Create. Call Rebuild after changing public height/material settings in code.

Tools > Midas Legion > Create Groundrock Platform Assets creates any missing
default materials, preview mesh and prefab without replacing existing assets.
Tools > Midas Legion > Update Groundrock Rock Style updates the existing default
prefab and its baked preview mesh while preserving asset GUIDs and custom outlines.
It upgrades the default top/side materials from URP Lit while retaining textures.
