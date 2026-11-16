# Shared unit footsteps

All UnitBehavior units, including enemies and newly spawned units, automatically
register with one shared UnitFootstepManager. No prefab setup or animation events
are required. Disabled/destroyed units unregister. Preview/placement units,
awakening/dead units and units being knocked back do not leave marks.

Edit Assets/Resources/FootstepVFXSettings.asset to tune the army-wide budgets,
ground collider layers, lifetime, opacity/color, and camera range. Defaults are
256 unit samples, 16 ground queries and 16 emitted marks maximum per frame,
200 marks per second, and 1024 live particles. When budgets are exhausted, excess
steps are dropped. Sampling rotates through units so large armies share the work.
Marks outside the main camera's range/frustum are skipped. Particle aging and
fading happen entirely in Shuriken, without per-mark scripts or coroutines.

Each unit prefab has Footsteps settings: Emit Footsteps, Footstep Spacing (world
distance between steps), Footstep Size (width/length), and Footstep Spread.
The system alternates sides, follows actual horizontal movement, rejects big
teleports, and does not emit while a unit is blocked. It estimates footsteps
from travel distance rather than matching individual animation foot contacts.

The default unlit material uses a procedural sole/heel silhouette and fades over
2.5 seconds. Assign an alpha texture to Footstep.mat and turn off Procedural Sole
Shape to use your own footprint artwork. Marks render after platform overlays,
test against normal scene depth, and do not cast shadows or use particle physics.

Raycasts use the nearest non-unit, non-trigger floor with a suitable normal.
Include both Ground and platform collider layers in Ground Layers. Ground Offset
prevents z-fighting; Ray Start Height and Ground Reach assume unit pivots at their
feet. Adjust them for models with different pivots. Small flat marks align to the
floor normal; they do not wrap across sharp terrain edges or follow moving floors.

The persistent manager clears old marks on a single-scene level transition.
Settings are loaded once from Resources; existing particles finish naturally
when footsteps are disabled. Registration records are recycled when units
unregister, clearing their references so despawned units are not kept alive.
