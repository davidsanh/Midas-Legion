# Tree wind and environment controls

The three prefabs in Assets/Prefabs/Environment/Trees use the FBX's two material
slots. TreeSet01Trunk.mat and TreeSet01Leaves.mat both use Midas/Tree Wind.
Tree Part is Trunk Material (no flutter) or Leaves Material (extra flutter).
Both receive identical height-based bending so the canopy follows the trunk.
Navigation baking excludes the visual tree hierarchy and fits a small Not Walkable
modifier volume to the lowest 8% of actual trunk vertices. This keeps canopies
and expanded wind bounds out of navigation. Tree Navigation Footprint controls
the sample height and padding; disable Auto Fit to set a manual footprint size.
Unity still adds the NavMesh agent's normal clearance around the trunk.
Tools > Midas Legion > Bake Level Navigation applies this to existing scene
trees, includes rock meshes from Environment/Rocks, and excludes Environment/Stones.
Imported and unpacked rock meshes are recognized from their source mesh asset.
No vertex-color mask is needed for this model version.

TreeVar002 currently exports only a trunk slot. It receives height-based bending
without leaf flutter. If it should have leaves, assign the Leaves material to
those faces in the source model and re-export, then update the prefabs.

Add Assets/Prefabs/Environment/EnvironmentManager.prefab once to each scene
that needs wind controls. Change these settings in its Inspector:

- Wind Strength: 0 is calm, 1 is the authored material sway, 2 is stronger wind.
- Wind Speed: motion speed; 0 freezes the animation.
- Wind Direction: world X/Z direction.
- Leaf Flutter: scales leaf motion independently of trunk bending.
- Gust Strength / Gust Speed: variation around the wind strength.
- Transition Time: how quickly setting changes blend; 0 applies immediately.
- Preview In Edit Mode: animate wind in the Scene view outside Play mode.

Example presets: calm = strength 0, breeze = strength 0.6 / speed 0.8 /
gusts 0.15, strong wind = strength 2 / speed 1.7 / gusts 0.4.

Weather scripts can call environmentManager.SetWind(strength, speed), or change
the public settings. ApplyImmediately() snaps to the settings. Speed changes
integrate into the wind clock so the animation does not jump. Strength controls
amplitude, including leaf flutter and gusts; speed controls rate. Time follows
game time in Play mode, so pausing the game also pauses the managed wind.

Controls are global for all Midas/Tree Wind materials, including spawned trees.
Use one enabled manager across simultaneously loaded scenes; the first enabled
manager owns the wind and another takes over when it is disabled. Disabling or
removing all managers restores standalone material settings. Prefab previews
do not take control of the scene wind.

The material's Trunk Sway, Height Bend Power, Leaf Flutter and Leaf Flutter Speed
define the tree's response. Keep trunk sway, bend power and wind speed equal on
the two materials so the tree bends together. All shadow and depth passes use
the same wind displacement.

Tools > Midas Legion > Create or Update Tree Prefabs refreshes the meshes and
ordered material slots while keeping the existing prefab assets and components.
Tools > Midas Legion > Reimport Tree Wind Data rebuilds normalized mesh heights.
The importer reserves UV3 (TEXCOORD2) for that data. Do not statically batch
wind-animated renderers; GPU instancing is enabled on both materials.

Large sway may need larger mesh bounds. Lighting uses original vertex normals,
colliders stay static, and the shader does not output wind motion vectors or
baked-lighting passes. TreeSet01.mat remains as a legacy material; the updated
prefabs use the two new materials instead.
