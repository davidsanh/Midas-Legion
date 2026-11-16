# Spearman blood

EnemySpearman emits blood after accepted body damage, including lethal hits.
Blocked/defensive attachment hits do not bleed. Skeleton classes have no blood
hook, and the shared manager independently rejects non-Spearman targets.
Legacy TakeDamage also emits blood, using a fallback direction when no hit data
exists. Combat hits use HitPoint, HitDirection and HitNormal; Reflect Off Wound
reflects inward force against the wound normal. The resolved direction is then
reversed by 180 degrees for the desired hit response, for both droplets and the
ballistic surface trace. Disable reflection to use the reversed impact directly.

One shared Shuriken system renders the droplets and handles static-world
collisions. Collision contacts create depth-projected surface stains. These
conform to the visible surface and do not change shared environment materials.
Native particle collision marks are supplemented by a small, budgeted ballistic
surface trace. Nearby contacts coalesce to limit overlapping stains.

Edit Assets/Resources/BloodVFXSettings.asset for colors, spray size/speed, spread,
and lifetimes. Defaults: 512 airborne particles, 192 retained stains, 8 hit bursts,
12 new stains and 16 supplementary surface queries maximum per frame. Hit bursts
are additionally capped at 40 per second and culled outside the main camera.
Oldest stains are recycled when the pool fills. Stains last 45 seconds and fade
during their last 8 seconds. Disable Blood stops new effects; existing effects age
out normally. Pools and shader variants are prepared when a Spearman spawns.

Blood must hit a collider to generate a contact. Terrain/platform colliders work
already. Run Tools > Midas Legion > Prepare Blood Surface Colliders and save the
scene for rocks, fences and yurts that only have render meshes. Bake Level
Navigation also performs this preparation. Existing colliders are preserved;
new mesh colliders are static and reuse the imported meshes. Trees use only
their small trunk navigation proxy, never their canopy. Small decorative stones
are left alone. Moving actors are excluded from blood-surface collision tests.

No per-droplet GameObjects, rigidbodies, materials, coroutines, or update scripts
are created. Projected stains use one instanced cube mesh and reusable arrays.
The URP camera depth texture is requested for projection. Old marks are cleared
when a new single-scene level is loaded. Stains are intended for static surfaces;
they do not attach to moving props. The supplied shader variant collection keeps
the instanced stain variants available in builds.
