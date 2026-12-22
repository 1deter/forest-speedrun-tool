# D. The survival book (IL)

From the readable listing, nothing proved live. Layers, scale, trees and page
names (D3, D4) are data: live questions.

- **Two books**, both on `survivalBookController` (public GameObjects):
  `survivalBookAnimated` (in the hands, seen while opening and closing; its
  renderer is static `LocalPlayer.AnimatedBook`) and `survivalBookReal` (the
  one with live pages, seen while open).
- **`survivalBookReal` is not under the player.** `Awake` of both the
  controller and `SurvivalBook` sets its parent to null, so it is a scene
  root. While open, `Update` and `LateUpdate` put it at `localBookPosTr`
  (public Transform) in the world. That Transform is the place to record or
  to follow. No code here sets its layer.
- **Camera:** the page is ordinary world geometry; the code gives it no
  camera of its own. `HudGui.BookCam` / `bookUICam` only carry the key icons
  and the cursor on top (switched by `SurvivalBook.OnEnable / OnDisable`).
- **Swap to real:** the frame the player's layer 1 is in `upperBody.bookIdle`:
  real on, animated off, `realBookOpen` and `bookIsOpen` true. **Swap back:**
  private `FinalCloseBook()`: animated on, real off, and the controller's
  object goes off 1 s later. The fast close skips the animation
  (`resetBook`, off after 0.2 s).
- **A page:** `SelectPageNumber.OnClick` copies
  `MyPageNew.GetComponent<Renderer>().sharedMaterial` to
  `LocalPlayer.AnimatedBook`, so the picture is the **material of the
  Renderer on the page object itself**. The animated book therefore closes
  showing the right page if a copy gets that material too.
- **Turning a page** is `MyPageNew.SetActive(true)` and the old one (or all
  children of `Pages`, and `IndexPage`) off; no animation. Every click plays
  `LocalPlayer.Sfx.PlayTurnPage()`. Hook `SelectPageNumber.OnClick` (public).
- **On top of a page:** links and tabs are `SelectPageNumber` with a renderer
  shown on hover (tabs swap to `HighlightMaterial`); ticks are objects
  (`TickOffSystem.Entry._tickGo`) set active; stats are text meshes and one
  tiled bar per value (`SurvivalBookStats`); the map is a mesh coloured per
  cell (`CaveMapDrawer._targetMeshFilter`, public `_visitedAreas` /
  `_worldVisitedAreas`) with a pin and a compass.
- **For a copy:** clicks, ticks, stats and the map all come from scripts, so a
  stripped copy shows them **as they were when copied**. A page's background
  is right from any copy; the watcher's own ticks would be wrong for a
  recorded run.
