# PC tester "tester-1", 2026-12-24 from 03:48 UTC: IL for I-1170, T-2153's read

No game started for either (tester-2 was playing on the copy). `il/dump.sh` makes the listings again.

**The listings named below (`il/*.txt`, `il2/*.txt`) are not on main** (merge thread, 2026-12-24): about 8,900 lines of the game's own code, and the
repository is public. Run `il/dump.sh` for them; the answers are in the notes.

## I-1170: files

- `il/playerEnterCaveAction-type.txt`, `-body.txt`: every field and method, with `<doCave>c__Iterator0` (its only nested type).
- `il/callers-refs.txt` (references by member: only the type itself), `callers-strings.txt` (string messages, also looked for in the
  firstpass and UnityScript assemblies: none there), `callers-bodies.txt` (those methods whole). The one real caller is `activateCave.Update`; the
  others only hash the name `enterCave`. `doCave` invokes `resetCaveParams` by name.
- `il/activateCave-type.txt`, `activateCave-Update.txt`.
- `il/playerAnimatorControl-exitClimbMode.txt`; `writers-enteringACave.txt`, `writers-useRootMotion.txt`, `writers-lockGravity.txt` (every
  writer in the game), `playerAnimatorControl-writers.txt` (its own writers whole).
- `il/exitClimb-*`, `CaveTriggers-*` (it has `OnTriggerEnter`, `Update`, `CaveDoorRoutine`, no Stay or Exit), `CaveDoor-OnTriggerExit.txt`,
  `FirstPersonCharacter-LockView.txt`, `-UnLockView.txt`, `CaveMapDrawer-*`.
- `log-quickload-0.6s.txt`, `log-quickload-1.0s.txt`, `log-quickload-after-exit.txt` (v0.24.502's build d164887a2, whole lines).
- `exceptions.txt`: all that was kept of the two stacks. The plugin's line cuts a stack, and the Unity log of that start is gone.

## T-2153

Answers in `tasks/notes/T-2153-answers.md`; listings and scripts in `il2/`.
