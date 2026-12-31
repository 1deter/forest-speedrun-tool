# Session 2a: round 35's lines by hand. "tester-2", 2026-12-30, 21:34 to 22:18 UTC

Dev build of 3467cabf6 (it calls itself v0.24.530), test copy 2, slot 5, practice file and bridge, sends off. Two starts (21:34 to 21:40, 22:05 to 22:18), about 19 minutes of game: between them tester-1 held `alone`. Before each load the slot list was looked at: ANONYMOUS, build id 12345678 (`slot-list.jpg`), with Steam running. Output: `output.txt`; what was played by hand: `tools/` (each behind `hand.py`).

| Line | Result | What was seen |
|---|---|---|
| 35 step 1, by its script | PASS | female, pale, armsy, vags came, no male; 6 copies of 5 kinds; after each of 6 freezes the copy 0.04 to 0.15 m from the live one (moved 0.3 to 1.9 m); six pairs of pictures alike (`pale-armsy-vags.jpg`) |
| 35 step 1, by hand: male and female | PASS | a male (skull at the belt) and a female (spotted skirt): the same parts, place and pose at 5 moments (`female.jpg`; of these the female's second is hidden by leaves) |
| clean, then bloody | PASS | a male's four damage values 0, then 1 / 0.5 / 1 / 1: clean at 2 moments before, the same red on back, shoulder and arm at 4 after, and a pale one beside him still pale (`male-clean.jpg`, `male-bloody.jpg`). The blood was put on by the game's own `EnemyHealth.setSkinDamage` over the bridge, not by the axe |
| 35 step 4, by its script | PASS | the nearest animal was a tortoise: alive, dead, gone as in the run; not skinned |
| 35 step 4, by hand: a deer | PASS | called by the game's `spawnanimal deer`, killed by `animalHealth.Hit`, skinned by a held Take. In the run the hide changed between 15.74 and 15.92 s; in the replay the copy has fur at 15.60 and 15.72, is skinned at 15.94 and 16.10, and has fur again dragged back to 15.60 (`deer-alive.jpg`, `deer-skinned.jpg`) |
| the boss | NOT PLAYED | the endgame never loaded, see below. T-1074, T-1075, T-1278 stay open: nothing about her, her panels or T-1278's turn in a freeze was seen |

Closed: T-1150 T-1176 T-1352 T-1151 T-1191. T-1342 was seen right and has its evidence, but `tasks.py` refuses to confirm it: it has commits its accepted review did not see, so it needs `Check T-1342` first. Of T-1352 not seen: a burnt one, and the size of the looks after 20 hits. Of T-1176 only the recording in the test settings was seen, not a config without the line.

## The boss: what was tried

`EndgameEntrance/LoadEndgame` is found by name only while it is on. From the flat place it is off: `call EndgameEntrance/LoadEndgame ...` answers "no GameObject named". By its handle (`type SceneLoadTrigger all`), `SetCanLoad true` and `ForceLoad` answer done and nothing loads, 10 s later there is no `setupGirlMutant`. The same after `tp 53.9 -386.8 1319 180` (99 m from it), and there with `SetActive true` on it and on its direct parent: the list still says [inactive]. So something further up is off, not looked at. Next: read `activeSelf` up the parents first, or start from a savestate made in the lab (slot 1's save is in the lab by docs/bridge.md).

## The tool (`play-hands.py`), its first play

- It works: both starts, 14 pieces, the guard, the clean-up.
- **Its picture of the slot list shows the title screen.** `TitleScreen.OnLoad` does not open the list. Looked at instead: `type LoadSaveSlotInfo all`, the handle of `Panel - SP Save slots/.../Slot 5/UILabel - Slot Num`, `call <h> Transform.parent.parent.parent.parent.gameObject.SetActive true`, `shot`, the same with false, then `ok`.
- A piece near x 638 ends the run: that is the finish box. The first deer was lost to it (times read 0.0).

## Seen beside it

- A bird sat on the runner's hand in a run; the replay shows the raised hand and no bird. Birds are not recorded (T-1151's own text).
- "the saved window size was 1920x1080" is the known reading from inside the app: `window-size.py show` says 2560x1664 before and after. A size kept by somebody earlier is still kept, not touched.
- "problems\held\20261225...zip changed": the copy keeps 20 held reports and dropped its oldest when a new one (22:16:20) came. Nothing was sent, reports are off there.

PC after it: game closed, all locks free, checkout off the copy, Steam running (not by this session: it has another process id than at the start). No Windows Firewall question seen.
