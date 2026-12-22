# PC tester-2, 2026-12-22 02:24 UTC on

Game copy 2 (C:\ForestCopies\2), slot 4, Dev build of PR 103 + 108 with main merged (local merge, not pushed). Bridge only, no real input.
Live tests used a throwaway probe DLL loaded into the running game (`tools/`), no plugin code changed.

## T-0979 the ghost as the player's own model: possible, all of it proven live

`ArmsReplica` already builds the right body. Three things hide the rest:

| What | Cause (live) | What showed it |
|---|---|---|
| Head | The live player HAS a head (`player_BASE/clothingParent/char_head1_geo`, 1,827 vertices, enabled). It is on layer 27, which the view camera's mask leaves out (mask -134218017: layers 5, 8 and 27 off) | the copy's 9 renderers on masked layers moved to layer 18: head there (`figure-head.jpg`) |
| Hair, beard | `char_HairStyle1`, `char_Beard` are `ShadowsOnly` on the live player | `shadowCastingMode = On` on the copy (`figure-tints.jpg`, second picture) |
| Keep hidden | `char_head1_geoShadowOnly` is a second head for the shadow | leave it `ShadowsOnly`. `Plane_Axe` was `ShadowsOnly` too: only touch hair / beard by name or from `CoopPlayerVariations.Variations[n].Head / Hair`, not everything |

- game-notes *A copy of the player's body* says "headless": true for what the camera draws, not for the model. To correct there.
- **First person must not get this:** its camera sits 5 cm from the head joint. Head / hair shown only for the outside views.
- **Runs without the animation track:** a fresh copy with `Anim.speed = 1` and nothing played stands idle; with `overallSpeed` and `vSpeed` set it
  walks (1.1) and runs (2.2). Live values: `overallSpeed` = horizontal speed / 5.71 (6.4 m/s = 1.12, 12.8 = 2.24); `vSpeed` / `hSpeed` = forward /
  sideways, smoothed, negative backwards. So old runs can have a moving figure from path + yaw. Jump, crouch and swing without the track: not tried.
- **Tint** (`figure-tints.jpg`: as copied, with hair, running, tinted, see-through, lit see-through):
  - the game's own materials with `_Color`: works on all, after `SetPropertyBlock(null)` (the skin's colour comes from a property block); follows the light, so dark in a cave
  - `Sprites/Default` with the texture and alpha 0.45: unlit, visible in the dark, washed out
  - `Transparent/Diffuse`: works, nearly invisible in the dark
- **Cost:** 15-16 ms once (118 ms the very first time in a session), 0.22-0.23 ms a frame posed from the live animator, 10 renderers shown. No exceptions, live player unchanged.
- **Whose look:** the copy wears what the watching player wears. A run file holds no variation / clothes, so another runner's ghost has the viewer's face and clothes.
- The multiplayer prefab `player_net` (`PrefabDatabase.Instance.Prefabs[581]`) also has head, hair and 4 faces and is loaded in single player. Not needed.
- NOT CHECKED: feet on the ground (rock hid the legs), the figure inside a real replay, two ghosts at once.

