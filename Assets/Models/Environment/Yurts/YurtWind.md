# Yurt wind

Only YurtSway.mat uses Midas/Tree Wind. The Yurt material remains rigid.
YurtSway follows the existing Environment Manager's wind direction and gusts,
with Trunk Sway set to 0.04 and Leaf Flutter to 0.01 for a gentler fabric motion.
Leaf Flutter Speed is 2. Its existing texture, tint, and normal map are retained.

The importer prepares normalized height weights and conservative displacement
bounds only for meshes with a YurtSway slot. UV0/UV1 are preserved; UV3 is reserved
for wind weights, as with trees. Reimport Yurt00.fbx after changing the model.
If the model contains multiple material slots in one mesh, only the YurtSway
submesh moves, since the other materials do not use the wind shader.

Adjust Trunk Sway and Leaf Flutter on YurtSway to tune this material independently.
Use Normal Map is enabled here; other wind materials keep it off by default.
