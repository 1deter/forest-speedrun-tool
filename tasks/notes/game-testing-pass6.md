# Game-testing pass 6 - hand-over (2026-12-12)

## Done (confirmed)
T-0212 (lab, cheap restart puts the elevator back), T-0340 (readable mesh
collider = a CreatePrimitive Plane; _meshVerts 121, shot t340-plane), T-0226
(shots of the folds; Benchmarks / Experimental / Memory census / Dumps
contents by code only), T-0475 (Dev .459 -> update_game newest: run file
swapped, practice file fetched at .460, SHA-256 equal SHA256SUMS), T-0557
(Release: no Flight / Boost group in Edit HUD), T-0474 + T-0545 (run file
alone: tabs, "not installed", mismatched practice file refused and refetched;
Runs tab has board / picked run / compare), T-0551 + T-0611 (one P4 sample).

## Not confirmed
- T-0471: Race profile line confirmed (16 modules, 2 skipped, 74 patched),
  but e2e `06_runmode` FAILS: it expects "Run mode: attempt n started" while
  the log says the spot "loads as practice - no official run while the
  practice pack is loaded" (T-0474's rule). The journey is stale; needs a
  run-file-only variant or a rewrite.
- T-0500 guard half: no live_connect tool for this agent; raw admin-token
  calls to the live site were refused. Session KJ8BKN was opened and stopped.
  Guard from the file bridge is not testable (Guarded is set per command).
- T-0306: only the code paths / folds seen; not confirmed.
- Parity: x3 samples and parity-compare not run.

## Recipes
- Readable mesh collider: `call static:UnityEngine.GameObject CreatePrimitive
  Plane`, `set <h> Transform.position x,y,z`; read DebugDrawBehaviour
  (#-96) `_meshVerts`; ShowColliders / Radius / MaxSize are settable.
- Release screens without a bridge: `python scripts/sendinput.py key 0.5 3C
  0.1` (F2), `click` in frame pixels (frame = grab - (320,180), ~x1.0 of
  the 1920 frame), PIL ImageGrab to a file, then Read it.
- Run file alone has no bridge (Dev too): check by log + screen grabs.
- Parity drive needs `parity-side.py sampler install` (build tools/
  ParitySampler first) and [Deaths] OnDeath = ReloadSave for tool P4.
- The updater fetches the practice file at the current version on the launch
  after a run-file update; a mismatched one is replaced the same way.

## State left
Game closed; install = Dev build of main (both files); cfg restored from a
copy; sampler removed; Slot1 / Slot2 identical to *.deter-backup-pass6
(kept); test spots and savestates removed; uploads off as found; game lock
released. 3 queued attempts untouched. Nothing pushed.
