# Bush wind

Bush00.fbx already maps GrassMaterial.mat to its imported GrassMaterial slot.
That material now uses Midas/Tree Wind with Bend Weight Source set to UV Vertical.
The scene Environment Manager controls bush direction, speed, strength and gusts
alongside the trees.

Use UV0 with V increasing from the roots to the tips. UV V Anchored Below is
0.05 by default: everything at or below this V stays completely still, including
leaf flutter. UV V Full Bend At is 1. Bend Power controls how strongly bending
is concentrated near the tips. These weights use the original mesh UVs, so
texture tiling and offsets do not change which vertices stay anchored.

Adjust GrassMaterial's Trunk Sway (overall bush sway), Leaf Flutter and their
speeds to tune this bush independently. Alpha Cutoff defaults to 0.35 and uses
LeafTexture00.png's alpha channel. The material renders both sides of the leaf
cards. Texture holes also apply in shadows and depth passes; the bush uses
alpha cutout, rather than drawing solid rectangular cards.

The model importer preserves the authored UVs and expands bush mesh bounds to
allow wind displacement. Reimport Bush00.fbx after changing the model. Avoid
static batching for wind-animated foliage. Extremely strong wind or very small
instance scales may require more bounds padding. As with trees, lighting uses
the original vertex normals and colliders do not sway.
