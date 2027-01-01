# UX framework and review checklist

The one design framework for everything a runner sees: the plugin's
window and HUD, forest.deter.cloud, and the knowledge bot's Discord
messages. `forest-ux` (`.claude/agents/forest-ux.md`, T-0252) reviews
against it and keeps it current; anyone building UI reads it first.

**The goal** (author, 2026-10-09): a tool that looks good and is easy to
learn without flooding a new runner. Less on screen and fewer clicks is
faster to learn. The author's rules are the floor; the researched
guidance below fills in what they do not cover.

**Functional, aesthetic minimalism** (author, 2026-11-30, a standing goal
for every surface, not one task): only what the runner needs is on
screen, it looks clean, and **every action the runner takes gets
feedback**, so there is no room for error or confusion. Controls are
mouse-first and intuitive where the mouse fits (scroll to turn, right
click to undo), and a mode's keys are a compact key list (a key cap plus
one or two words, bottom-right; Arc Raiders' HUD is the author's
example), never a block of text. See *K* below and decisions.md *A tool
that grows with the runner*.

Where the other facts live (one home each):
- The author's UI rules: `docs/decisions.md` *Plugin* (*Easy to learn,
  little at once*, naming) and memory `ui-design-preferences`; the
  module rules (`UiText`, vertical layout, show why on screen) in
  `src/CLAUDE.md`.
- The plugin's visual tokens (palette, radius, spacing, type scale):
  `src/Core/UiKit.cs` and `docs/ui-redesign.md`, both on the
  `ui-redesign` branch until T-0025 merges it. The look is yellow on
  black, like the original game (`docs/decisions.md` *Plugin: Look*):
  anything else on screen is a finding.
- The site's tokens: `:root` in `site/ForestSite/wwwroot/style.css`.
- Runner-facing words: `knowledge/glossary.md`; UI names fixed by the
  author (Quick load, Full load, Reload save on death, spot, segment):
  `docs/decisions.md` *Plugin: Naming*.

## The checks

Each check is a question with a yes / no answer on what is on screen.
A "no" is a finding. The source is in brackets.

### A. Little at once (progressive disclosure)

1. Does the first view of each tab show only what most runners use
   most often, the rest one labelled click away? [NN/g progressive
   disclosure; author: advanced as a per-tab toggle]
2. Two levels at most: common, then advanced. Is anything three deep
   (a fold inside the advanced view inside a sub-tab)? [NN/g: beyond two
   levels "typically" fails]
3. Does the control that opens the advanced view sit in a visible,
   predictable spot with a label that says what is behind it? [NN/g:
   information scent]
4. Is the advanced view organised in its own right, not the old long
   list back? [author, 2026-10-09]
5. Is there exactly one way to reach each option (or each route clearly
   labelled)? [NN/g; author: one journey, one place]
6. Does a task that spans tabs (start a timed segment: spot, state,
   practice mode, arm) finish in one place? Count the tabs and clicks.
   Baseline 2026-10-10 (T-0256): 5 clicks, 2 tabs, practice mode off
   (the default); with the start strip (dcc4161, code only): 2 clicks, 1 tab. [author: one journey, one place]

### B. Say it once, short, where it is used

7. Is each feature its name + a toggle, the description on hover, no
   paragraph on the page? [author, 2026-10-05]
8. Is anything needed to finish a task only in a tooltip (a rule, a
   required order, a key)? Tooltips vanish - that belongs on the page.
   [NN/g tooltips]
9. Does a tooltip add something its label does not already say? An
   empty-calorie tooltip is a finding. [NN/g tooltips]
10. Are instructions a runner must read and apply turned into a picture
    on the thing itself (a legend, a marker)? [author: pictures over
    instructions]

### C. Status, feedback, errors

11. Does every click show a result within ~0.4 s, under the control
    that caused it? [Nielsen 1; Doherty threshold; author: messages
    where the click was]
12. Can a runner tell what state everything is in without opening
    anything (armed, practice, recording, uploads on)? [Nielsen 1;
    honest labelling stays] A picture held over a wait (a cover showing a copy of a screen): is anything in it that moves (bar, spinner) frozen so it reads as a hang? A cover drawn to look like a game screen: does its state say what the real one says (a bar lit to 100% over a LOADING line)? (T-0949)
13. If something does nothing (dead toggle, empty list, a timer that
    will not start), does the screen say why? [`src/CLAUDE.md`] A page of a switched-off thing (an Edit HUD element page) is such a case: its options change nothing on screen. Several `UiText.Note` hover hints one after another cover the same row: only the last shows, a status among them never does (T-0451).
14. Does an error say what happened and what to do, in runner words?
    [Nielsen 9]
15. Can anything that creates, overwrites or deletes happen by
    accident? It needs its own button and a confirm or undo when it
    destroys; everything else is automatic. [Nielsen 3, 5; author:
    automatic unless it can lose work; a key-capture control must also swallow the key's own hotkey, T-0375]

### D. Consistency

16. Same thing, same word everywhere - plugin, site, bot, the glossary?
    [Nielsen 4; Jakob's law]
17. Same control, same look and place on every tab (the primary action,
    the advanced toggle, close)? [Nielsen 4] A typed row that keeps its own copy of the text: does ESC put it back? The window's Esc ladder cancels the edit before the tab draws, so the row never sees the key (T-0451).
18. Is colour only ever meaning (ahead green, behind red, gold best,
    orange changes the game, the accent for the primary / active), and
    never the only signal? [LiveSplit convention; WCAG 1.4.1]
    Known exception (author, 2026-12-19, T-0994): the finish screen's SAVED / LOST cells show the amount in its colour alone (the column heading names it, the Delta column's sign is cumulative); not a finding unless a colour-blind option or a sign is asked for.
19. Are settings functionally separate - one setting, one feature; no
    hidden setting that still does something? [author, 2026-10-09]
20. One button, one job? [author, 2026-09-23]

### E. Recognition over recall

21. Can a runner use the tab without remembering anything from another
    tab (an id, a key, which spot is armed)? When two controls share a
    word (Restart in the strip, F7, the Runs tab), do they act on the same
    thing? [Nielsen 6]
22. Are hotkeys shown next to the action they trigger? [Nielsen 6, 7]
23. Fewer, clearer choices: does any single view offer more than ~7
    peer choices without grouping? [Hick's law; Miller as a rough
    guide, not a limit] A list built from data the tool records (channels, names) can run to 80+: count it on a real recorded run, not on the test data (T-0388: 82 toggles, ~528 px).
23a. Is a list picked with < > arrow buttons? Every such list is a
    finding: a dropdown with a type-to-filter box instead. Are
    coordinates, raw numbers or sliders in a runner's first view? [author,
    2026-11-30]

23b. Is each fact on screen once? Text that repeats what a tag, a
    heading or the row already says is a finding, and so is a sentence
    where two or three words would do: on a screen full of data runners
    stop reading. [author, 2026-12-13]

23c. Does a line appear only after a click or a confirm? It is a finding
    unless it says something the screen does not already show: a
    success whose result is on screen (saved, deleted, added, reset,
    cleared, opened in the browser) gets no line; a failure or a refusal
    gets a few words ("Not saved: <why>."), wrapped inside its frame
    (`UiText.Draw`, never a one-line `MenuRows.Text`, which overflows);
    a confirm box's second line names only what else goes. "On screen"
    means it changes at once where the click was: a tick fed by the
    website's list, not re-read yet, does not count. [author,
    2026-12-21, T-1068: "trying to explain itself all the time"]

### F. Readable and reachable

24. No clipped text at the smallest supported window (1366 x 768) and
    at UI scale extremes - every scrolled frame, not the first view.
    [author; `UiText`]
25. Is body text large enough to read at a glance? XAG 101 sets 18 px
    body height (lowest descender to highest ascender) at 1080p for PC;
    measure on a screenshot and report the number - the size itself is
    the author's call. [Xbox Accessibility Guidelines 101]
26. Lines of text under ~80 characters; no all-caps sentences. [XAG 101]
27. Text contrast at least 4.5:1 (3:1 for large text and for control
    edges) against what is behind it - the game shows through panels.
    [WCAG 1.4.3 / 1.4.11]
28. Are frequent targets big and near where the eye already is; nothing
    that destroys sits next to something used often? [Fitts's law]
29. Related things grouped by proximity or a shared box, unrelated
    things apart? Does a group that moves between columns by a rule (T-0964) move only when the page needs it, never under the runner's hand, and is one state always one layout? [Gestalt: proximity, common region]
30. Does the HUD show values only, one function per widget, with the
    timer the most readable thing? [author, 2026-10-05; LiveSplit]
51. Does every field's value sit the same small gap after its label, measured
    on the screen (or in code: the value's x minus the label's right edge) with
    the field's shortest and its longest value, the picked value's mark
    (SUGGESTED) included? Do the fields after it keep their place and never
    overlap, whatever is picked? A value right-aligned in a box as wide as the
    longest choice fails with a short one (PLANE SPAWN, CAVE 2). [author,
    2026-12-24; Gestalt: proximity]
52. Is the run code box readable at every moment of a run: nothing of ours
    over it (notices, the fullscreen menu, open lists, panels)? A
    `GUI.Window` draws over everything drawn outside a window, whatever
    the call order. Moderators read the code from the video. [decisions.md
    *Plugin*: the code box stays big and centred; T-2544]
    Measure its tallest form too (NOT VALID and the reason, the next-run
    line) and HUD scale 1 on a 768-high screen, and what the box itself
    hides of what it is drawn over.

53. A piece that moves out of a box's way (the notice stack off the code and the timer card): work out
    where it lands with each box at its default place and size at 1366 x 768 and 1024 x 768, with a tall card
    too (not only the box dragged onto it), and does every box drawn at that place count (the free timer
    shares the splits panel's)? [T-2552 review]

54. A form that hides rows by rule or cuts its hints: can each hidden row still be found (the value
    that reveals it is written on the page), does a row never vanish while it is being typed in, and
    is every cut consequence ("empty: nothing counts") still said where it bites? A summary of a fold
    is counted with every item on: it must stay one or two lines and not repeat the open list. [T-2168 review]

### G. First run

Play a new runner who has never opened the tool (a fresh config if the
review needs it - back it up, rule 15):
31. On first open, is it obvious what to do first?
32. Can they, in two clicks or fewer from the window: practise a spot,
    start a timed run, read their last result, change a hotkey, find
    the update? Record the click count for each; one over two is a
    finding.
33. Is there anything on the first screen a new runner does not need
    yet?

### H. The site (forest.deter.cloud)

The same checks A-F on each page at 1366 px and at phone width (375 px,
no sideways scroll), plus:
34. Does every page answer "where am I and how do I get back"? [Nielsen
    1, 3]
35. Do loading and empty states say what is coming / why it is empty?
47. At 375 wide, do the states the test data does not show (a 32-character name, a failed load, a refused write) keep the page from scrolling sideways, and does a sign-in link opened in an already open tab still work?
48. A list page with one long value (a 32-character name in one column) and a board with 30 rows, at 900-1100 wide: does the name column stay whole, and is what a row press changes still on screen? Does leaving a tool page by a header tab and coming back keep what was entered? [T-1304 read]

### K. Modes and in-world controls (editors, replay, freecam)

42. Is the mode's help a compact key list (key cap + one or two words),
    out of the way (bottom-left, Core/KeyRow, the accepted mocks; the 2026-11-30 rule said
    bottom-right), naming every key the mode uses - not notices or a paragraph? Does it
    keep clear of a piece the runner may place there (a picked HUD element)? [author, 2026-11-30]
43. Does the mouse do what a runner expects (scroll to turn / step,
    right click to undo or cancel the last click) before any key?
    [author, 2026-11-30]
44. Does every action in the mode show its result at once (the status
    line, the thing in the world), and does leaving the mode put
    everything back (no preview left behind)? [author, 2026-11-30]
45. A view with a list (the command line): is the selected row
    always on screen, does a click on every control still work in every
    mode (a drag strip drawn before a button eats its click), does the
    mode's own key work after the window was used (a stale
    `GUIUtility.keyboardControl` is normal), and can a runner get from each
    mode to the other two and to Edit HUD the same way? [T-0482 review]
    An open dropdown menu: does only the menu react (hover and click), the
    page not scroll under it, and a click outside close it? [T-0545 review] An in-place list (T-0774) near the bottom of a scrolling frame: is the whole list reachable (the frame moves to it on open), and does a list with nothing to offer say so, not open empty? [T-0774 review] Does a press or drag on the open list's scroll bar scroll it (never close it), and after a wheel notch is the row under the still pointer lit? Does every list drawn outside the overlay's window (the game's Options rows, a box over the game) hold typed keys from the hotkeys too? [T-0512 review]

46. A mode piece drawn with no block behind it (word, cap, bar, mark, dot): does each part have its own dark edge or fill, so it reads over snow, sky and a dark cave, in every state (a dimmed key, a played stretch, a small count)? Is it clear of the other pieces at 1366 x 768 and 1024 x 768 (key row, bar, input block, title)? [T-0783 review; WCAG 1.4.11]

49. Is every key hint and action white at rest, its cap and its word alike, yellow only under
    the mouse, and faint while it cannot act (`MenuRows.Hint`)? Yellow at rest is a state only: the
    picked tab, page, row or word, a tick that is on, a row or field being typed in or waiting for a
    key, an armed SURE?, a best time or a gold, PRACTICE. A removal's red stays. [author, 2026-12-23]
    In code, look past the footers: hints written as a sentence or a grey line ("Esc or Enter: ...", ESC CANCELS,
    ENTER KEEPS IT), `Link(..., CDim)`, `MenuRows.Grey` / `Dim` on an `Action`. The small marks (x, +, a changed key's reset) are no hints: grey at rest. [T-0936 review]
50. Do key hints stay on one row at 16:10 and 4:3 by getting smaller, never under 11 px, before
    they wrap? [author, 2026-12-23]

### I. The bot's Discord messages

36. Does the answer lead with the answer, then the detail? A runner
    reads the first two lines in a busy channel.
37. Discord markdown only where it renders (bold, lists, headers up to
    `###`, code); no tables (Discord shows them as raw pipes); under
    2000 characters a message.
38. Same words as the plugin and the site (check 16), sources as
    links, not pasted URLs in prose.

### J. Discord posts the site sends (PB posts, embeds)

39. Does the first line say what happened and the time, with the kind of spot told in words as well as the bar colour? Does the embed still work as a phone notification (no `content` line = no preview)?
40. Does every field label say what its value is, and does a field with a default or empty value stay out (a plugin default like "My spots" is no information)?
41. Are the kind words the site's own (Community spots, Runners' spots, run spot), and is one word never used for two things ("Category" field vs "Main category" footer)? Judge from the expected JSON in the tests when Discord cannot be rendered, and say so.

## A mock and the game

A mock in `docs/mocks/` is HTML; the plugin draws with Unity 5.6 IMGUI.
What a browser gives for free and IMGUI does not: smooth diagonal lines
and curves (a shape drawn from rotated quads has stepped edges at small
sizes), letter spacing, font weights other than the font's own, glyphs
outside the game font (arrows, triangles, check marks), shadows,
gradients, sub-pixel positions, transitions. So:
- **The builder names the gaps**: a UI task's evidence lists what the
  mock shows that IMGUI cannot draw the same way and what was drawn
  instead. A small shape (a chevron, an arrow, a ring) is a texture made
  once at the size it is shown, not lines rotated every frame.
- **The tester compares**: an in-game check of a UI task is a screenshot
  next to the mock at the same size; a difference a runner would notice
  is a fault on the task, not a new idea for the inbox.
- **The mock says so**: a new mock keeps to what the game can draw, or
  marks the part that is a sketch.
(From the author's review of the dropdown and menu builds, 2026-12-13:
the mock looked right and the built chevrons did not.)

## Severity

[Nielsen's severity scale]: **4** blocks a task or loses work; **3** a
runner gets it wrong or gives up often; **2** slows them or confuses
once; **1** cosmetic; **0** not a problem. A finding carries its number
and becomes the task's priority: 4 -> P1, 3 -> P2, 2 -> P3, 1 -> P4.

## How a review runs

`forest-ux` (Sonnet; Opus for a first full audit, set at spawn):
1. Reads this file, the decisions it points to, and the task under
   review (`tasks.py brief T-n`) when there is one.
2. Tours every tab the change touches (a full audit: every tab) with
   `open_tab` + `scroll_tour`, each sub-view too (switch it on with
   `set`, e.g. Settings' `_hudView`, then tour again). A view named
   "not drawn now" is a sub-view to open, never one to skip.
3. Reads the drawing code of what it saw, for what the screen hides
   (states it did not reach, strings longer than the test data).
4. Site: the local preview (`.claude/launch.json` "forest-site") at both
   widths. Bot: the answers in `knowledge/eval/` runs or the answer log.
5. Files each finding as a task (`--source forest-ux:<date>`), with the
   check number, the severity, and the screenshot; a design choice (what
   to cut, a new word, a layout) is parked for the author with
   `--needs author-decision --question`. It never edits code.
   Method notes (2026-10-09): measure text height on the PNG the shot
   printed (the file on disk is the full frame; `region` crops only the
   returned image) - rows of bright pixels, ascender to descender, then
   scale to 1080p for check 25 (the F2 window scales with the screen's
   height from 768p since T-0324, so a 768p shot x1.41 is the 1080p size;
   before it the window stayed in pixels); read every `set` flag back at the end
   (`fields` on the module); `Hotkeys.Bindings.Count` and `HudLines.All`
   give the true list sizes for check 23.
   Method notes (2026-12-09): a real key or click is `python scripts/sendinput.py key <delay> <scan hex> <hold>` / `click <delay> <x> <y>` (1920x1080 frame pixels); the bridge's `press Esc` is the game's input and does NOT take the path a real Esc takes - test Esc, `/` and Enter with SendInput. PIL is not installed and PowerShell scripts are blocked, so a shot is copied as the PNG into tasks/notes/shots/. The game starts with `forest-bridge-mcp.dll --call game '{"action":"launch"}'` and loads Slot 1 with `--call run '{"commands":[...]}'` (docs/bridge.md *Loading a save*).
   Method notes (2026-10-11): the bridge has no click and `set` cannot index a dictionary, so a fold (`UiKit.Open`) or a
   button cannot be reached by it; when the game is closed, launch via `steam://rungameid/242760`, press the launcher's Play with a
   WM_COMMAND to its button (Launcher.cs does the same) and click / scroll the window with `mouse_event` (client origin from
   `ClientToScreen`; the window is not at 0,0). Edit HUD is not an `open_tab` name: open it from Settings > HUD. A confirm
   button (Sure?) can be tested by one click: it lapses after 3 s.
6. Adds what it learned to this file (a new check, a sharper one, a
   section for a new surface) and a line to the log below.

## Sources

- NN/g, [Progressive disclosure](https://www.nngroup.com/articles/progressive-disclosure/)
- NN/g, [10 usability heuristics](https://www.nngroup.com/articles/ten-usability-heuristics/)
- NN/g, [Tooltip guidelines](https://www.nngroup.com/articles/tooltip-guidelines/)
- NN/g, [Severity ratings](https://www.nngroup.com/articles/how-to-rate-the-severity-of-usability-problems/)
- [Laws of UX](https://lawsofux.com/) (Hick, Fitts, Miller, Jakob, proximity, common region, Doherty)
- Xbox Accessibility Guidelines, [XAG 101 text display](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101)
- W3C, [WCAG 2.2](https://www.w3.org/TR/WCAG22/) (1.4.1 use of colour, 1.4.3 / 1.4.11 contrast)
- Momentum Mod and LiveSplit (HUD conventions): `docs/ui-redesign.md` *Research*

## Review log

- 2026-10-09 - written (T-0252); no review run yet.
- 2026-10-09 - smoke run: plugin Settings tab on v0.24.260, Keys and Info box (HUD) views, checks A-F; 6 tasks (T-0259..T-0264, 2 parked), notes on T-0226 and T-0021. First review: the brief's `open_tab` schema listed no `scroll_tour` but it worked.
- 2026-10-10 - T-0256 design proposal (not a review): Practice + Runs flow read on ui-redesign, toured on v0.24.267; 3 options in tasks/notes/T-0256.md, parked; 0 findings filed. Click baseline for check 6 / 32 added.
- 2026-10-10 - T-0256 review (dcc4161, code only: PracticeModule strip, StartStrip, Runs Restart; branch not in game): 3 findings (T-0270..T-0272, 2 parked), note on T-0262. First-run counts for check 32 from code: timed start 2 (was 5).
- 2026-10-10 - T-0232 review (Discord PB embed, code + test JSON only, no render): 4 findings (T-0285..T-0288, all parked for the author), note on T-0232. Section J added (checks 39-41).
- 2026-10-11 - T-0306 (t0306 build on ui-redesign): Settings > HUD (trend swatches, value headings), Edit HUD (Reset profile, headings), Developer (Experimental, Keys), run-mode marker (code only: no ModAPI session); checks A-F + first run; 5 tasks (T-0320..T-0324, all parked), a note on T-0264 (on ui-redesign). Method: game was closed - launched it by hand (see method notes).
- 2026-10-11 - T-0255 review (Map tab key + hover hint, ui-redesign 9dd92ef, in game at the title screen): 3 findings, all severity 1 and parked (colour overlap zones/categories, hint repeats the status line, key rows cut on a short map - code only). Method: the hover hint is reached by moving the real pointer (`SetCursorPos` + a few `mouse_event` moves over the client origin); a plain `SetCursorPos` alone did not register.
- 2026-10-15 - T-0302 review (Input overlay, v0.24.294 in game, Edit HUD > Panels): checks A-G; 5 findings (T-0353..T-0357, 3 parked). First-run counts (check 32) for turning it on: F2, Edit HUD, scroll, toggle = 2 clicks from the window (off by default). Method: Edit HUD is reached by clicking its button with `mouse_event` (client origin from `ClientToScreen`); a real W / E press by `SendInput` with a scan code lights a tile and feeds `+ Key`; a click that misses the scrolled list toggles a neighbour (I flipped Dump status once and put it back) - screenshot before each click, scroll with `mouse_event` wheel (-120 per tick, a tick moves ~1 row group).
- 2026-10-15 - T-0359 review (Input overlay as a whole, v0.24.309 in game at 1920x1200 + code for the unbuilt dynamic mode / action source / any-input add flow): 4 findings (T-0375..T-0378, 2 parked), option sets (no picks) as notes on T-0358, T-0356, T-0361. Method: a key capture is tested with a benign bound key (F2) to see whether the plugin's own hotkeys also fire; real W / mouse input via scripts/sendinput.py moves the player, so use it only with the author's say or send keys that do nothing in game; a tile moved by a drag test is put back with `set` on the module's `_layout.Tiles[i].X / .Y` and `_layoutCfg.Value` (the bridge has no `call`).
- 2026-10-16 - T-0388 review (checkpoint markers choice, v0.24.333 in game at the title screen, Runs > Run options, code for the label builder): 3 findings (T-0400..T-0402, all parked), no comparison run in the title scene so the 82-channel wall was measured from a runs/ file. Method: a fold is opened by a `mouse_event` click on its header (put it back the same way); the wheel burst can stall, `set` on the module's `_pageScroll` reaches any depth.
- 2026-10-16 - T-0400 review (checkpoint label picker, v0.24.334 in game, Runs > Run options > Checkpoints, Label shows and Items fold; the label drawn on the line not reachable, T-0403): 5 findings (T-0404..T-0408, 3 parked). First-run counts: change a label stat = 3 clicks from the window (Runs, Run options, tick), an item = 4. Method: `SetCursorPos` + `mouse_event` click at client coords (`ClientToScreen` origin, SetProcessDPIAware) worked on a fold header and the Items fold; the full-size PNG pixel = client pixel; scroll with `set` on `_pageScroll`. A fold built as a check box (not UiKit.Section) is a check 17 finding: look at how the toggle and the fold differ in the same row.
- 2026-10-19 - T-0356 review (Input overlay Tiles fold, Sure? on x, Add input capture; v0.24.377 in game at 1366x768 then 2560x1417; Edit HUD > Input overlay): 6 findings (T-0442..T-0447, 2 parked), a note on T-0376. First-run count to add a tile from the window: 4 clicks (Edit HUD, tick, Tiles fold, Add input). Method: look at a confirm button's word at full size (a fixed-width button clips 'Sure?' - check 24 covers states a click creates, not just the resting view); a side button comes from `mouse_event` XDOWN (0x80 / 0x100, data 1); before each scripted click check the game window is not minimized (`IsIconic`; a minimized window's client origin is -32000 and the click lands on whatever window is under the cursor) and restore it with `ShowWindow(h, 9)`.
- 2026-12-03 - T-0469 review (spot editor Run row + Save game here, start strip; branch worktree-agent-a3e3ecee6cf3c7bfe, code only: game closed, not launched): 5 findings (T-0540..T-0544, 4 parked). Method: a hover hint set by `UiText.Note` is a hover on the row ABOVE it (takes no space), a `UiKit.Hint` on a button is separate - read which one a string is before calling it page text; a 3 s armed confirm must also clear its own line when it lapses (check 11).
- 2026-12-09 - T-0482 review (Dev build of main in game at 1920x1080, Slot 1: pause entry, window / panels / search modes, `/`, Esc ladder, Runs tab, Edit HUD corner snaps; the run-file-only Runs tab seen only in the checker's shot): 11 findings (T-0575..T-0586, 6 parked), 3 hold the release (search MODE button dead, `/` dead after any text focus, search selection off screen). Check 45 added. First-run counts (check 32), window open: practise a spot 2 (spot, Restart; 3 if the window opens on another tab), timed run 2 (needs a timed spot; the two spots here are not), last result 1 (Runs), change a hotkey 2 (Settings opens on Keys, click the key), find the update 1 (Updates).
- 2026-12-11 - T-0549 review (Dev build of pending/T-0549 deployed by hand and run at the title screen: F2 two-question dialog, one-question dialog, Runs > Upload to the website switch off / on, the held-reports offer; site admin Problem reports tab by code only, no login): 5 inbox items (I-0003..I-0007, 1 design choice). First-run counts (check 32): answer both questions 2 clicks; change the problem-report answer later 3 clicks + scroll (Runs, open the Upload fold, tick) - one over. Method: `forest-bridge-mcp.dll --call game|run` from a shell works when the MCP has no `run` / `game` tool; `problems unasked` + `asked on` shows the one-question dialog; `problemtest` with reports off adds a held zip, delete it by hand after (the offer's own No deletes every held report, the real crash one too).
- 2026-12-11 - T-0545 slice 2 review (the run file's Runs tab, Dev build at the title screen, handed to the run file over the bridge; 1920x1080, 1280x720, 1024x768 stacked): dropdowns, filters, picked runs, Compare, Watch stub, switches; 10 inbox items (I-0016..I-0025, 1 design choice), builder's choices listed on T-0545. Check 45 gained the open-menu line. Method: the computer-use app tools found no Forest window - `scripts/sendinput.py click <delay> <x> <y>` (1920x1080 frame pixels) clicks the IMGUI controls; a tiny glyph is read by upscaling the shot's crop with System.Drawing in the PowerShell tool (no PIL); with the practice file loaded and `RunsTabOwner` nulled, its Runs tab calls `TabShown(false)` each frame, so per-open resets (runner name field, own-runs re-read) run every frame - judge those with the run file alone.
- 2026-12-11 - T-0545 slice 2 re-look (fixes 14a19fcb; Dev build, handed over at 1920x1080 / 1280x720 / 1024x768, then the run file alone via `deploy.ps1 -NoPractice`): I-0016, I-0017, I-0018, I-0019, I-0021, I-0022 a-f, I-0023, I-0024 and the stacked scroll-into-view all pass; the run file alone settles 'Reading your runs...' at once, shows the Runner name field and an active Start run. 2 inbox items (I-0026, I-0027, severity 1). Method: computer use works once `theforest.exe` (not "The Forest") is granted and the window is restored with open_application; move the pointer, wait ~0.3 s, then click - an instant move-and-click on a control that moved can miss in IMGUI.
- 2026-12-11 - T-0545 slice 2 fixes re-look (e98ab40b; Dev build handed over at 1920x1080): Compare to picks, Watch note, 'Reading your runs...' and the status line hold the page still; Runner name font / width and Compare to across a restart pass; COMPARE on a board run and the run file alone not reached (background clicks into the game need full-screen control, not approved). 1 inbox item (I-0028, severity 2: a board's first load collapses the page). Method: also null `practicerun._runsTab` after the hand-over - then `TabShown` is called once a frame and messages stay; drive the tab with `call ...runstab.PickCompare n`, `set ..._view`, `call ...runmode.SetDifficulty`, and diff the bridge shots' pixels (System.Drawing in a PowerShell C# type) to see what moved.
- 2026-12-12 - T-0622 review (fullscreen menu + Runs tab, Dev build of the branch in game at 1920x1080 and 1024x768 with the practice file; mock docs/mocks/T-0622.html rev 10): 7 tasks (T-0624..T-0630) and 2 inbox design choices (I-0039, I-0040). First-run counts (check 32), menu open: practise a spot 2 (spot, Restart), timed run 2 (pick the category, START RUN), last result 2 (Runs, MY RUNS), change a hotkey 2 (Settings, the key), find the update 1 (Updates). Method: with the practice file loaded the Runs tab is the practice one; hand it over with `set BepInEx_Manager OverlayPlugin._host._ctx.RunsTabOwner null`, `..._tabs null` (rebuilds the tab list: two RUNS tabs, click the second with sendinput), `..._modules[14]._runsTab null` (else the tab resets every frame), pick the category by a click, then serve a fixture `board.txt` from a local python server and point `_modules[20]._url.Value` at it (put back after); own-run splits come from runs/newgame-<id>/*.run, so give the category the id of such a folder minus 'newgame-'; the handover cannot be undone over the bridge (no handle for a module), it goes at the next launch. Resolution: `forest-bridge-mcp.dll --call run` with `call static:UnityEngine.Screen SetResolution 1024 768 false` (put back after). Measure positions on the PNG with PIL (bright-pixel row / column spans).
- 2026-12-12 - T-0622 re-review (fixes 725572c6 / 13e99e82 / 9b50f040, fresh launch, 1920x1080 and 1024x768): T-0624..T-0630 and the two author decisions pass; 2 new severity 1 tasks. Method: a `region` is [x, y, width, height], not two corners - a click computed from a crop with corners hit the rows above (and toggled four Settings checkboxes; put back); compute click coordinates from a full-frame shot only, and close a fold before the layout under it moves.
- 2026-12-12 - T-0622 run file alone (Dev build of 80329875 via deploy.ps1 -NoPractice, no bridge, real SendInput + full-screen captures; 1920x1080 at the title and in Slot 1, 1024x768 at the title): frame, Esc / BACK / F2, EDIT HUD, all six tabs to their end and the Runs tab pass against the mock; 5 inbox items (I-0041..I-0045, 2 design choices), I-0041 severity 3 (categories collide with START RUN). Method: a local python fixture server answering /api/categories.txt and /api/categories/<id>/board.txt (cfg `[Site] Url` pointed at it, so nothing uploads) fills the run file's Runs tab without the bridge; copy runs/newgame-<other> to runs/newgame-<category id> for own runs; test layouts with 6+ and long category names (a many-category state the live site does not have yet); `scripts/launch-with-args.py -screen-width 1024 -screen-height 768 -screen-fullscreen 0` with FOREST_ROOT set sets the resolution (the launcher resets the registry values otherwise); put back the registry Screenmanager values, the cfg and categories.txt (a served list overwrites it). A control drawn under another control receives the click too - never click START RUN while a category label lies under it.
- 2026-12-12 - T-0253 / T-0302 / T-0495 / T-0498 review (Dev build of main f6d1d5b in game at the title, 1920x1080; fullscreen menu: Runs tab folds, Settings > HUD, Edit HUD Panels + Input overlay tiles, Practice Share on a website spot, the send dialog at 1920x1080 / 2560x1440 / 1366x768 and one theme): contracts pass; 5 inbox items (I-0062..I-0066, 2 design choices), a note on T-0524. First-run counts (check 32), menu open: input overlay on 2 (Edit HUD, tick). Method: folds, Edit HUD and a theme are changed by `scripts/sendinput.py click` at 1920x1080 frame pixels (compute from a full-frame shot, close a fold again after); Edit HUD's list scrolls by `set BepInEx_Manager OverlayPlugin._host._hud.Widgets._scroll 0,<y>`; the Runs tab folds by `..._modules[14]._pageScroll`; resolution by `dotnet tools/BridgeMcp/bin/Release/net8.0/forest-bridge-mcp.dll --call run '{"commands":["call static:UnityEngine.Screen SetResolution 2560 1440 false","wait 3"]}'` (put back after); the send dialog by `set ..._modules[upload]._asked.Value false` and `..._modules[problems]._asked.Value false` (record, restore); `set` on the theme config does NOT restyle (UiKit.Apply runs only from the Theme fold's click). A text label's pixel height: scan the full PNG for rows with min(r,g,b) above ~110 inside the tile.
- 2026-12-13 - T-0728 review (Practice Share upload button 'No saved runs to upload', code only, cloud thread: no game): contract passes; 1 inbox item (I-0113, severity 1: status line and button name the upload differently). Screen part pending.
- 2026-12-13 - T-0736 review (Hold back switch also in Settings > Network, code only, cloud thread: no game): placement passes; 2 inbox items (I-0114 folded section hides the on-state, sev 2, design choice; I-0115 tooltip-only / no 'needs uploads' note / 4 px indent, sev 1). Lesson: a switch whose on-state must be plain, placed in a folded section, needs the section's summary to carry it (check 12). Screen part pending.
- 2026-12-13 - T-0710 review (Dev build of cb1153e9 in game at 1920x1080, pause Options > Gameplay, tester's title / pause shots; closed, hover and open states of the tint row): 3 inbox items (I-0070..I-0072, 1 design choice). Method: a graphic's contrast is the brightest face pixel of the cube against the row behind it (PIL, WCAG luminance); a hover shows what a cover hides, so shoot the closed row with the pointer on it as well as away; the tester's repo copy in the Temp folder has `scripts/sendinput.py`.
- 2026-12-13 - T-0739 / T-0740 review (cloud, code and the mock docs/mocks/T-0712-hud.html rev 3 only; no game, no bridge): lean HUD, PRACTICE title, code box third line, PLAY warning box, results list; 2 inbox design choices (I-0079, I-0080, severity 1). First-run counts (check 32, from code): timed run start 2 (3 with a mod or ModAPI loaded: the warning box). Method: a fixed-character budget for text in a box (NotValidWords.BoxChars) is not the real limit - read which cut (TextCut.Ellipsis) is the one that decides, and ask the in-game tester to measure at the smallest size.
- 2026-12-13 - T-0742 review (cloud, code and the mock docs/mocks/T-0712-timer.html rev 3c only; no game, no bridge): timer (looks, rows window, count, ABORTED, Edit HUD options) and finish screen (header, tag, columns / lines, scroll, key hints); 5 inbox items (I-0086..I-0090, 1 design choice). First-run counts (check 32, from code): timer shows by itself 0, last result shown by itself 0, change the timer's look 3 from the window (Edit HUD, open the fold, pick; one over; the way into Edit HUD not walked). Method: a setting that only some layouts read (Background under Transparent / Compact) is found by grepping where its value is used, not by the Edit HUD page.
- 2026-12-13 - T-0745 review (cloud, code and the mock docs/mocks/T-0712-timer.html IDEA: LIVE DELTA only; no game, no bridge): the current split's live delta cell, the Live delta toggle and tip, the HUD Delta tip; 4 inbox items (I-0125, I-0092..I-0094, 2 design choices). First-run counts (check 32): live delta shows by itself on a PB / last-run comparison (on by default) 0; turn it off 3 from the window (Edit HUD, open the timer's options, untick; the way into Edit HUD not walked). Method: a toggle that needs a certain input (a recording) is checked for what the screen says when the input is missing - the tip is not the screen (check 8, 13).
- 2026-12-13 - T-0743 review (cloud, code and the mock docs/mocks/T-0712-edithud.html rev 1b only; no game, no bridge): Edit HUD list, Timer / Finish screen / Values / Value / Profile pages, the under-the-clock order list, the list's side; 8 inbox items (I-0138..I-0142, I-0096..I-0098, 3 design choices). First-run counts (check 32, from code): change the timer's look 3 from the window (Edit HUD, Timer row, pick; one over, the way into Edit HUD not walked), timer or input overlay on 2 (Edit HUD, tick). Method: a mock's key list or tag position is read from its CSS (grep the class), not its text; read what a shared row helper does when its content is wider than the width (EditRows.Choice) before trusting a page's layout at 330 units.
- 2026-12-13 - T-0746 review (cloud, code and the mock rev 3b Inputs screens only; no game, no bridge): Edit HUD Inputs page (rows, ADD KEY capture, DEFAULT KEYS, picked key, status line), block drawing and frame; 6 inbox items (I-0100..I-0105, 2 design choices). First-run counts (check 32, from code): input overlay on 2 (Edit HUD, tick; default keys are taken on the first tick), add a key 3 (Inputs row, ADD KEY, press). Method: a colour's contrast is computed from the RGB in the code (WCAG luminance), not read off a shot; a key list that migrates on first use (MigrateIfUnset) means no empty first view - read it before calling a page's empty state.
- 2026-12-13 - T-0752 review (cloud, code against the mock docs/mocks/T-0712-lists.html rev 10 only; no game, no bridge): 100% tab (blocks, ALL / MISSING), held-key panel, pick-up notice, 100% lines under the clock, Edit HUD item values; 5 inbox items (I-0144..I-0146 and I-0126, I-0127, 2 sev 2 design choices). First-run counts (check 32, from code): open the 100% list 1, track an item 3 from the window (Edit HUD, Values, +, then type and Enter), a 100% line under the clock 3 (Edit HUD, Timer, scroll, tick: one over), the held-key list needs 3 (Settings, Keys, bind) because it has no default key. Method: a feature behind a hold key is found by reading where its binding is registered (KeyCode.None = invisible on first run); count a tick list's rows from the data function that builds it (HundredTimerLines.Choices), not from the page.
- 2026-12-13 - T-0748 review (Settings pages, first-start box; cloud thread: no game, no bridge; code of cb5c3627 against the mock docs/mocks/T-0712-settings.html rev 5a, not rendered): 6 inbox items (I-0132..I-0137, 1 design choice), notes on T-0589 and T-0749; pass in code: capture / clash / reset slot, delete box (typed phrase, Esc / Enter, grey until typed), first-start box (all off, answered installs not asked). First-run counts (check 32, from code): change a hotkey 2 (Settings, the key; Keys is the first page); say yes to runs at first start 2 (tick, CONTINUE; ENTER alone answers all off); change a send switch later 3 (Settings, GENERAL, tick) - one over, was Runs, fold, tick; delete my runs 3 + typing. Method: with no game, a width-dependent layout is checked by arithmetic (menu units: the screen is 800 high, MenuFrame content width 4:3 ~923, 16:9 ~1278) and flagged "needs a shot at 1024x768" - a fixed label rect against a right-anchored control is where it breaks.
- 2026-12-14 - T-0749 review (free timer, cloud, code and the mocks docs/mocks/T-0712-timer.html / -settings.html only; no game, no bridge): 4 inbox items (I-0147..I-0150, 1 design choice). First-run counts (check 32, from code): a free timer is 2 clicks to bind the key (Settings, the key) then a press; nothing on screen says it exists until bound. Method: a key whose result is drawn only in some looks (Clock only) is checked per look - the key needs a result in every one (check 11, 44); a state change done by a rule, not a key (a run starting clears the free timer) needs its own on-screen line.
- 2026-12-16 - T-0748 run-39 fixes review (cloud, code and the mock docs/mocks/T-0712-settings.html KEY REMAPS / REMAPS: ADDING only; no game, no bridge): KEY REMAPS redraw, HOLD group above PAINT, merge notice after the title screen; 2 inbox items (I-0152 picker repeats the game's internal name and the Enter default is unmarked, sev 1; I-0153 design choice, hold group order vs the mock, sev 1). The dropped intro needs nothing kept (extra bindings are allowed in runs and nothing flags them, decisions.md; the arrow row says what happens). First-run counts (check 32, from code): add a remap 4 clicks + typing + a press (Settings, KEY REMAPS, +, the action; was the same count in the fold). Method: a notice drawn from a single-slot Notice can be overwritten by another module's notice in the same seconds - the tester should see it on the title screen with the update check on.
- 2026-12-14 - T-0760 review (Updates tab and Tool switch box, cloud, code of 5171de9e..c13a00a1 against the mock docs/mocks/T-0712-updates.html rev 5; no game, no bridge): 6 findings reported to main (1 severity 3 restart in a run with no 'Your run ends', 1 severity 3 left column at 4:3 by arithmetic, needs a shot at 1024x768). First-run counts (check 32, from code): find the update 1 (Updates), install it 3 (Updates, UPDATE, RESTART TO INSTALL), switch the tool 3 (Updates, the other tool, RESTART). Method: a view built from a state machine (UpdateView.Of) is checked state by state against the checker's real Message strings, not the mock's sample words; a one-key action (ENTER) is checked for what it can destroy.
- 2026-12-14 - T-0757 / T-0758 / T-0756 review (cloud, code and the mock docs/mocks/T-0712-hud.html PLACED VALUES rendered with Playwright; no game): placed values, dash off the path, fresh slate toast; 6 inbox items (I-0154, I-0155, I-0128..I-0131, 1 design choice). First-run counts (check 32): placed value shows by itself once ticked, but needs a run first (0 more clicks; ticking is 3 from the window: Edit HUD, tick); not walked. Method: render a mock at a tall viewport (the bottom row is cut at 768 high) and compare its CSS (colour, weight) with the style the code builds; a toast shown from plugin load is checked for when it is first drawn (check 11).
- 2026-12-16 - T-0761 review (cloud, code, the mock docs/mocks/T-0712-notices.html and ui-pass 6.2-6.4 only; no game, no bridge): NoticeView sizes match the mock at 1080 (strip, 44 px row, 6 px edge, 1150 max, gaps, colours; only the mock's letter-spacing is not reproducible in IMGUI); the rewritten run-file notices; 5 inbox items (I-0160..I-0164, 1 design choice). Method: a mock drawn at 1080 is not proof for 1366 x 768 - compute the scaled px of each text (check 25); a reason table is checked by following each cause string to the notice, not by reading the table (a cause the table names but nothing passes is a silent refusal).
- 2026-12-16 - T-0759 review (Deaths as a Settings page, cloud, code against the mock docs/mocks/T-0712-deaths.html rev 5 only; no game, no bridge): rows, answers, greying, page order, hooks on Developer pass; 5 inbox items (I-0166..I-0170, 2 design choices). First-run counts (check 32, from code): change what a death does 3 (Settings, DEATHS, the answer). Method: when a status line or plan text is removed from a page, grep where its reasons now go (a fallback reason that only reaches `_status` is a silent refusal, check 13); a greyed control that shows config instead of the applied state is found by reading what the module's Tick computes.
- 2026-12-16 - T-0751 review (cloud, style.css table.facts + local-site shots at 1280 / 1024 / 375; no game): attempt report facts table, long start-state hash wraps in the cell; 0 findings. Click count (check 32): 0. Method: a global td { white-space: nowrap } needs a per-table override - grep the base td rule before judging a wrap fix.
- 2026-12-16 - T-0776 review (cloud, code of 48bec8e7..5b165d49 against docs/mocks/T-0712-settings.html keys2 / practice / practice2, -modes.html, -practice-settings.html PAINT; no game, no bridge): KEYS groups, mode-owned keys, key caps on PAINT / Views, bound keys in the legends; 6 inbox items (I-0175..I-0180, 1 design choice), notes on T-0523 and T-0524. First-run counts (check 32, from code): change a zone / replay / fly key 2 (Settings, the key), from PAINT or Views 2 (the cap, the key). Screen part pending. Method: a capture that swallows a click is checked for what a click elsewhere does (cancel or bind); a highlight's contrast is computed from its alpha, not seen.
- 2026-12-16 - T-0778 review (cloud, code of bf231485..e999b20c against docs/mocks/T-0712-modes.html zsw / zsm and ui-pass *In-world modes carry no background blocks*; no game, no bridge): zone box, camera pose, legend and replay bar without blocks; 4 inbox items (I-0181..I-0184, none a design choice). Method: when a card is removed, list every widget that sat on it (skin toggles, ticks, a crosshair) and ask whether each has its own dark edge or outline - only the text had one; bare text over bright snow relies on the outline alone, so check what is drawn by a style that does not go through CrispText.
- 2026-12-16 - T-0779 review (cloud, code of e2b62dda against docs/mocks/T-0712-timer.html load / long / longr and -hud.html; no game, no bridge): HUD gate by piece over loads and the title, PRACTICE yellow, code box without a run number, Attempts value, cut split names; 3 inbox items (I-0185..I-0187, 1 design choice). Cut names, title line, code box sizing and Attempts pass in code. First-run counts (check 32): Attempts as a value 3 from the window (Edit HUD, Values, tick), not walked. Method: a gate keyed on a coarse state (Run.Active = run mode on) is checked against the finer state the mock shows (an attempt open); list what each piece draws that is not the piece (docked values inside the timer panel).
- 2026-12-16 - T-0775 review (cloud, code of a1c89276..5cab33f7 against docs/mocks/T-0712-settings.html keys / keys2 / practice2, -practice.html, -updates.html long, -timer.html manyr; no game, no bridge): block scrolling (BlockScroll, BlockFrame, ListWindow, FlatBar.DrawBlocks) on Settings, Edit HUD, 100%, changelog, practice frames; 6 inbox items (I-0188..I-0193, 1 design choice), a note on T-0773. Method: for a shared frame engine, read what it swallows (events it Uses, clicks it hides) and what it fills (its band's colour against a translucent theme palette: UiPalette default Panel is 0xE0), and walk a block taller than the view through the row-top maths; a stuck heading drawn in three places is one cause.
- 2026-12-16 - T-0774 review (cloud, code of 8e07a03e..57365f7c against docs/mocks/T-0712-deaths.html pracOpen, -practice.html cmp / cpitem / cpevent / new2, -practice-settings.html cap, -edithud.html profile and ui-pass rounds 6-12; no game, no bridge): Core/Dropdown + Data/ListPick in-place list and its callers (Deaths On death, Compare to, Group, cave, checkpoint item / event, item caps, Edit HUD profile, Runs category and strip lists, LiveSplit, QA); 5 inbox items (I-0194..I-0198, 2 design choices). First-run counts (check 32, from code): change what a death does 4 (Settings, DEATHS, open the list, pick; was 3), change Compare to 2 (was 1). Screen part pending. Method: when a popup moves from drawn-over to in-place, list what the old one did for free (FitTop kept it in view) and grep whether anything replaced it; an open list that takes every wheel and press also freezes the page under it, so a list low in a frame needs the frame moved to it.
- 2026-12-16 - T-0773 review (cloud, code of 54d66b4c..0e9c1418 against the T-0712 settings / edithud / views / updates / practice mocks; no game, no bridge): 5 inbox items I-0199..I-0203, 2 design choices (I-0200, I-0203); screen part pending.
- 2026-12-16 - T-0781 review (cloud, code of 0fd2df99 against docs/mocks/T-0712-practice-settings.html GAME / cap / capnum / PAINT / clear / nospot; no game, no bridge): GAME PLAYER / WORLD / ITEM CAPS, typed numbers, new cap row, PAINT keys / colour / size / MARKS / CLEAR box / preview match the mock in code; 3 inbox items (I-0204..I-0206, 1 design choice). First-run counts (check 32, from code): god mode 3 from the window (Settings, GAME, tick), item cap 5 + typing (Settings, GAME, tick the band, + Item, pick; was Inventory tab), clear paint 4 (Settings, PAINT, CLEAR, ENTER). Screen part pending. Method: a label drawn with `TextClipping.Overflow` (MenuRows.St) is never clipped, so a rect cut to a share of the room does not shorten the text - look for CutMemo / Ellipsis wherever a name sits beside a tag; for a typed number list what happens on Enter when it cannot be kept (a silent revert is a check 11 gap).
- 2026-12-16 - T-0780 review (cloud, code of aae4b503 against docs/mocks/T-0588.html rev 6 and ui-pass rounds 9-12; no game, no bridge): game Options rows boxless, two words, in-place lists, title; 2 inbox items (I-0207 list has no screen fit, sev 2; I-0208 design choice, no key / pad focus mark with the box off, sev 2). Screen part pending (disabled NGUI widgets, title against the game's own heading, tint row's value text). First-run counts (check 32): a game option flip 1, a list 2 (open, pick) once the page is open. Method: when a popup form is replaced, grep every helper the old one called (FitTop) for callers - a mock line listed under 'already decided' is a behaviour to find in the code; when the host's own highlight is switched off, ask what showed key focus.
- 2026-12-16 - T-0782 review (cloud, code of 367af025..0599ea3b; no game, no bridge; the parked mock holds drafts images, no frame of the held row to compare): held reports as one notice + SEND / DELETE row, Zones row on Views > WORLD, typed filter to Developer, cuts (title, time save column, free recordings, values chooser, Notes, sphere / polygon); 5 inbox items (I-0209..I-0213, 1 design choice). First-run counts (check 32, from code): answer held reports 2 (F2 via the notice, SEND), Hold back on 2 (Settings, GENERAL, tick). Screen part pending. Method: when a confirm step is slimmed away, check what the old flow's last click protected (check 15); when a module's overrides are deleted with a moved control, grep whether the new host has them (Esc ladder, check 45).
- 2026-12-16 - T-0783 review (cloud, code of 768cedec..a5646c59 against docs/mocks/T-0712-modes.html and ui-pass *For the builders*; no game, no bridge): Core/ModeHud + KeyRow outlined words and caps, zone editor z0 / z2 / zD / zn, replay rp / ra / rc / rf / rn, freecam fc, paint pt / pf, KEY HINTS ticks, hide key; 6 inbox items (I-0214..I-0219, 1 design choice), I-0181..I-0183 look fixed in code. Check 46 added. First-run counts (check 32, from code): key hints off for a mode 3 (Settings, GENERAL, tick); leaving a mode 1 (Esc). Screen part pending. Method: a layout of text with no block is checked by arithmetic from the font's cap widths (Montserrat, em fractions summed per word) against the next piece's place - the mock's word (TOP) was swapped for the glossary's (TRAJECTORY) in the build and nothing flagged it; list what a default-placed piece (input block, timer) does in the new mode, not only the pieces the mode draws.
- 2026-12-17 - T-0784 review (cloud, code of 5e9c02d0 against docs/mocks/T-0712-practice-settings.html jump and ui-pass *Drafts feedback, third round*; no game, no bridge): notice target (page + row), Core/LitRow band, Data/RowLight timing, the five notices, KEYS from a key cap; 3 inbox items (I-0220..I-0222, none a design choice). First-run counts (check 32, from code): PAINT FULL / LOGS FULL / held reports to the setting 1 (the window key, row lit); a hotkey from a key cap 2. Screen part pending. Method: a highlight drawn outside its row's rect (a mock's negative margin) is checked against the clip group the page draws in (WinPx.BeginGroup at x 0), not against the mock's CSS; list every notice that names Settings and grep whether it carries a row.
- 2026-12-17 - T-0786 review (cloud, code of 0061a7e9 against docs/mocks/T-0712-first-open.html first / all / empty / lean / title / general*; no game, no bridge): first-open box, OVERLAY FEATURES and KEY HINTS ticks, feature gating of tabs / keys / pages; 6 inbox items (I-0223..I-0229, 2 design choices). First-run counts (check 32, from code): answer the box 1 (ENTER) or ticks + ENTER; turn a feature on later 3 (Settings, GENERAL, tick); a timed run or the last result with Timing off 4+ (Settings, GENERAL, tick, then the tab) - one over. Screen part pending. Method: a box drawn over a live page (not a replacement of it, as the first-start box is) is checked for what lies under it and who gets the click (draw order) and for a mock's shade that the build drops; a migration default ("all off") is read from where the config is bound, and an install that already uses the thing is asked about.
- 2026-12-17 - T-0805 / T-0806 / T-0808 / T-0810 / T-0811 / T-0812 review (cloud, code of the six tasks against docs/mocks/T-0712-edithud / -modes / -updates / -first-open and the mock audit of 2026-12-17; no game, no bridge): the audit's Edit HUD darkening, dev values, KEYS overprint, modes not hiding the HUD, Updates alignment / empty notes and first-open box all close in code; 3 inbox items (I-0232 design choice: 16 flat Values rows vs the mock's 8; I-0233 shorter KEYS labels; I-0235 'No changelog'); the replay's other pieces stay I-0231; screen part pending.
- 2026-12-17 - T-0813 / T-0814 / T-0815 / T-0763 / T-0762 stage 1 review (cloud, code against the mocks T-0712-edithud / -notices / -views / -practice rev 9 and ui-pass 8.1, 8.6; no game, no bridge): Edit HUD key row, hover hint box, typed notices, Views pages and PREVIEW, Practice LOCAL / ONLINE and TIMES; 5 inbox items (I-0239..I-0243, 1 design choice), notes on the four tasks. Check 42 now says bottom-left (the accepted mocks, KeyRow) and asks about a picked element in its place. First-run counts (check 32, from code): last result 1 (pick the spot; its best is in the row, 0). Screen part pending. Method: when a task replaces text with typed notices, grep the callers still on the sentence overload and map each to its module kind (Dev-only is fine) instead of reading the diff alone.
- 2026-12-17 - T-0762 stages 2-3 / T-0819 / T-0820 / T-0821 / T-0822 / T-0823 / T-0826 review (cloud, code against docs/mocks/T-0712-practice.html rev 9 and ui-pass 8.1; no game, no bridge): EDIT frame, typed creation, shared confirm box, ONLINE page, small fault fixes; 5 inbox items (I-0245..I-0249, none a design choice), a note on T-0820. First-run counts (check 32, from code): practise a spot 2 (pick, RESTART), make a spot 2 clicks + typing (Find, ENTER; group typed next), timed run on a new spot 3 (Find + ENTER, tick TIMED, RESTART), last result 1 (pick the spot; best is in the row), change a hotkey 2, find the update 1. Screen part pending. Method: when a removal moves into a shared confirm box, grep every other destructive path in the same frame for the old armed-click pattern (Replace? within 3 s) and for toggles that clear data (ToggleTimed off) - the box's callers are not all the removals.
- 2026-12-17 - T-0797 review (PERFORMANCE > USE 4 PROCESSOR CORES row on Settings > GENERAL, cloud, code only: SettingsModule.Pages DrawGeneralPage + GameFixesModule.ApplyCores; no game, no bridge, row not in the mock rev 5a): placement, name, off / on notes, immediate feedback under the row, 4-core case (row shown, note says why) pass; 1 inbox item (not-limited notes carry 'core(s)', 'affinity', an error number, sev 1). A one-row heading is the author's call to keep (decisions.md *No Performance page* is about a page, not a heading). First-run counts (check 32): unchanged; turn the limit on 3 clicks from the window (Settings, GENERAL, tick) - below the first view, scroll. Method: a string the module builds from a log line (Substring) is checked against the log line's real text, not the note's sample.
- 2026-12-17 - T-0835 / T-0836 / T-0801 review (cloud, code against docs/mocks/T-0712-edithud.html inputs / finish and docs/mocks/T-0588.html title; no game, no bridge): Inputs bare words, Opacity 80, finish sample Delta and Decimals, one title on the option menu; 1 inbox item (I-0251 design choice, sev 2). First-run counts (check 32): unchanged; remove a key 3 from the window (Edit HUD, Inputs, click the key, REMOVE). Method: when a visible instruction line is moved into a tooltip, ask who hovers that control (check 8) and whether the thing it describes shows it can be acted on; a mock that shows mixed decimals under a stated Decimals choice is a sketch, not a number to match.
- 2026-12-17 - T-0861 / T-0862 / T-0863 review (cloud, code of bcbd6ea7 / 74785f6d / c9389c5e against docs/mocks/T-0712-timer #cust, -edithud #inputs, -lists #add; no game, no bridge): finish width, key row lift and action names, item words and tight item search; 1 inbox item (key row lifted over a tall list, sev 2); T-0861 and T-0863 pass in code. Method: a panel width rule is checked by the mock's own sum (columns + name room + padding = its stated width); a row that moves must be checked against every neighbour that sized itself on the row's old place (the list's height).
- 2026-12-17 - mock audit r3 third session (v0.24.475 Dev run file alone, game): Settings first-start / delete / signed-out, HUD pre-start + not valid, Timer ABORTED + NOT VALID finish, Runs start path, Keys order; 6 findings (I-0260..I-0265), first run from the Runs tab 4 clicks plus Enter on the warning box (check 32). Notes tasks/notes/mock-audit-2026-12-17-r3.md.
- 2026-12-17 - T-0865 / T-0866 / T-0867 (cloud, code + mocks, no game): 3 pass; 1 design choice parked (NOTHING SENT YET and the held note are not in the mock). First-run clicks not measured (no game).
- 2026-12-17 - UI sweep of v0.24.477 (Dev build, title screen, game; every reachable tab and Edit HUD list against the T-0712 mocks, measured from full PNGs): 12 tasks (T-0881..T-0892) + 1 inbox item. Method lesson: compare box / rule / row positions, not font ink (mocks render in Segoe fallback); a mock px is 0.74 units of the 800-unit frame, so a spacing copied from a mock as a unit is 35 percent too big. First-run clicks not measured (no game loaded, no clicks over the bridge).
- 2026-12-17 - second opinion on the v0.24.477 UI sweep (shots, mock DOM and code, no game): 16 filed faults checked (1 wrong claim, 3 wrong causes, 2 understated), 4 missed faults filed (T-0898..T-0901). Method lessons: read a mock's boxes from its DOM in the browser pane, not by eye; judge "1:1" at the mock's own 1920 x 1080 on the runner's build (a 1.54-aspect window stacks the Views columns and the Dev tab row steps the tab size down); a mock px is 0.74 units, and a slip is either way (26 units for 26 px, 16 units for 26 px).
- 2026-12-17 - cloud second opinion on ten UI-sweep fixes (T-0884 T-0896 T-0897 T-0878 T-0886 T-0901 T-0890 T-0920 T-0902 T-0912; code against the T-0712 mocks, no game, no shots): 4 tasks (T-0922..T-0925, 2 design choices: Practice time decimals, 16:10 in-world scale), notes on T-0914 / T-0916 / T-0919. Method lessons: a cut made to match a mock is checked for what then has NO home (check 5, zero ways) and for a default-on item that vanishes silently; a mock's sample decimals are a sketch (T-0835) - compare against the settings the same number has elsewhere (check 16); a shared scale constant changed for one piece (key row) moves every piece that reads it.
- 2026-12-18 - T-0750 review (cloud, code of 7e60cba1 against docs/mocks/T-0712-settings.html GENERAL / GENERAL: NOT SIGNED IN; no game, no bridge): SourcedRow, linked and not-linked RUNNER rows, the link request; 4 inbox items (I-0269..I-0272, 1 design choice). First-run counts (check 32, from code): see the linked name 2 (Settings, GENERAL), link speedrun.com 3 + the browser (Settings, GENERAL, SIGN IN) - dead until the first run is sent. Screen part pending. Method: when a build keeps 'the typed value when not linked', grep every write to that value on the linked path (SetRunnerName writes the config); a row that appears after an async answer is checked for what the first frames draw.
- 2026-12-18 - T-0927 review (cloud, code of f2a15de5 against docs/mocks/T-0712-practice.html EDIT sub rows; no game, no bridge): SubRow name cut to the room before its kind word and the cross / END / clock tag passes in code; 0 findings. Screen part pending (long checkpoint / end name at 1366 x 768 and 1024 x 768). Method: for a cut beside a tag, sum the rects (name room + kind word + gaps) against the right-side control's left edge, and check the memo's key covers every input of the cut (text, room, size).
- 2026-12-18 - T-0942 review (cloud, code of 0b7f7f08 against docs/mocks/T-0712-practice.html; no game, no bridge): spot name cut in the Practice pane title, list rows, EDIT's Name and every TextRow value at rest; passes in code, 0 findings. Screen part pending (long name at 1366 x 768 / 1024 x 768). Method: for a shared row helper given a cut, check the cut's room against the rect the helper draws the value in (ValueRow: 0.45 / 0.55 split, minus Edge) and the font (size, bold) the measure uses.
- 2026-12-18 - T-0944 review (cloud, code of 5cb9726d against docs/mocks/T-0712-practice.html online; no game, no bridge): ONLINE list row, head and SPLITS / TOP TIMES cut with '...'; contract passes; 1 inbox item (I-0273, sev 1: the head's cut hides BY). Screen part pending. Method: when a name is cut beside another piece, check every piece that was placed from the name's old width (BY after the head name) and whether the cut's room equals the room FitSize shrank to.
- 2026-12-19 - T-0960 review (cloud, code of c9b5b0ca against docs/mocks/T-0712-settings.html and -first-open.html; no game, no bridge): Settings > GENERAL as two registry columns; 0 faults, 1 design choice (I-0278: a hairline between columns, check 29). First-run counts (check 32, from code): set the runner name 1. Method: when no mock shows a layout whole, judge each column against the mock it came from and count rows per column for balance.
- 2026-12-19 - T-0949 review (cloud, code of f2a15de5 only; no game, no bridge): the new-game start's cover showing a copy of the title's loading screen (CoverFrame, Plugin.DrawStartCover / ReadCoverFrame); 2 inbox items (I-0281 design choice, sev 2: a frozen bar / spinner held for the whole plane and fast-forward; I-0282 sev 1: the copy is never cleared). First-run counts (check 32): none, the cover is automatic. Screen part pending (the frame's real content, colours, the last read mid-fade). Method: when a screen is held as a picture, list the phases it is held across (CoverNow vs GameLoadingShown differ: the live screen shows in Loading, the copy in the phases around it) and what in it moves.
- 2026-12-19 - T-0949 round 4 review (cloud, code of the cover drawn from the game's logo texture and font against the research note tasks/notes/T-0949-loading-research.md; no game, no bridge): rects, font size, pulse and Esc block match the measured screen; 2 inbox items (I-0283 design choice, sev 1: fully lit still logo vs the game's sweep; I-0284 sev 2 until seen: logo alpha / colour, IMGUI vs NGUI text, hint and brush left out). I-0281 and I-0282 no longer apply (the screen copy is gone). First-run counts (check 32): none, the cover is automatic. Screen part pending. Method: when a draw copies a game screen, list per phase what the real one shows (title screen: logo + LOADING + hint; in game, new game: logo only) against what the copy shows throughout, and which texture's channel the copy relies on (a mask's alpha) before it is seen.
- 2026-12-19 - T-0953 review (cloud, code + the admin Performance tab shots at 1280 / 375 px from the maker's seeded local site; no game, no bridge): one-time notice, Settings > General 'Performance data' row, admin tables; 3 inbox items (I-0285..I-0287, 1 design choice). First-run counts (check 32, from code): turn performance data off 3 (Settings, GENERAL, tick; scroll), 1 key press from the notice (the lit row). Screen part pending. Method: a notice that fires from a run's start hook is checked for what else shows then (ATTEMPT N STARTED) and for how long; one thing with three names (hitch / slow frame / stutter burst) across plugin and site is a check 16 finding even when each surface is consistent alone.
- 2026-12-19 - T-1005 / T-1006 / T-1007 / T-1009 review (cloud, code of the branch against ux.md and docs/mocks/T-0712-practice-settings.html PAINT; no game, no bridge): Ctrl+A selection and blinking caret, KEY REMAPS picker bar, plain action words and hidden actions, PAINT MARKS empty state; 2 inbox items (I-0328 sev 2, I-0329 sev 1), a note that I-0152's bracketed names are fixed. First-run counts (check 32, from code): add a remap 4 clicks + typing + a press (unchanged). Screen part pending. Method: when a list gains scrolling, grep every key that acts on 'the first row' (_shown[0]) - it is now not the first one on screen; when a row's empty state replaces the full row, list what the full row said (the spot's name) that the empty one drops.
- 2026-12-20 - T-0983 / T-0985 / T-0988 / T-0989 / T-0990 / T-1012 / T-1013 / T-1015 / T-1025 review (cloud, code of the branch against the T-0712 practice / updates mocks and the author's 2026-12-19 / 2026-12-20 cards; no game, no bridge): dim key caps, self-updating online copies, BY gap, one rule width, empty LOCAL, switch box and Tool row rules, runs list padding, bold field labels, PLAY footer, remap waiting line; 2 inbox items (I-0324 wording repeats the hint, I-0325 ENTER cap on RESTART RUN, both sev 1). First-run counts (check 32, from code): timed run 2 (pick, PLAY), add a remap 4 clicks + typing + a press. Screen part pending for all nine. Method: a rule's thickness is checked by grepping every `Fill(new Rect(..., 1f` (window units, K screen px when scaled) against MenuRows.Px; a drawn-but-missing line is judged by its contrast (#262626 on the panel is about 1.4:1), not by whether the code draws it.
- 2026-12-19 - T-0967 review (cloud, admin Performance tab shots with seeded data at 1280 / 375, no game): 1 finding (I-0290, severity 1: answer column last and off-screen on a phone, 'Physics-step frames' / 'Mostly' unexplained), related to open I-0287 (sort column is 6th of 8). Desktop reads clean: section heading, note says GPU time is inferred, By area / CPU / GPU tables aligned. No runner-facing UI.
- 2026-12-19 - T-0969 review (cloud, code of 18c12c8b..HEAD against docs/mocks/T-0712-edithud.html .foot; no game, no bridge): Edit HUD ESC cap fits the foot (cap h = FootH, group runs over the bottom padding), CapText lift in MenuRows.KeyCap / ModeHud.DrawCap / KeyRow / KeyList and every cap + word pair in the menus passes in code; 2 inbox items (I-0291 the fullscreen menu's own ESC BACK cap is not lifted, I-0292 foot gap / word size / cap padding vs the mock, both sev 1). First-run counts (check 32): unchanged. Screen part pending (1080p and a small window: four cap lines, equal room above / below). Tester in game: the cap fix passes; the lift overshot (v0.24.482 was centred within 1 px) and was taken out, so I-0291 needs nothing. Method: when a fix lands in a shared helper, grep for frames drawn outside it (MFrameRect + MLabel in the fullscreen menu) - the helper's callers are not all the caps.
- 2026-12-19 - T-0964 review (column split by itself, PC tester's shots of the PR build at 1920x1080 / 1024x768: GAME with no caps, 1, 4 and a list open; GENERAL with and without the practice file, Runs on; ColumnSplit / SettingsRegistry.DrawPage code; no game run by me): hairline (x 789, centred in the 64 px gutter, top at the bands, bottom at the taller column), even split on GENERAL and GAME 4 caps, one column at 1024 pass; 1 inbox item (I-0289 on this branch, design choice, sev 2: WORLD jumps at the 4th cap with nothing scrolling; no-caps view is not the author's pick; history-dependent layout). Blocks nothing. First-run counts (check 32): unchanged (god mode 3 from the window: Settings, GAME, tick; item cap 5 + typing). Not reached: the move itself frame by frame, GAME in a run with the new rule, 1366 x 768. Method: read a split's thresholds from the row heights in the shots (44 px row, 26 px gap, hold = one row) and list the cap counts at which each split wins - the jump is then known without a run.
- 2026-12-20 - T-0993 / T-0994 / T-0995 / T-0999 / T-1001 / T-1002 / T-0981 / T-1018 review (cloud, code of the branch against docs/ux.md and the author's 2026-12-19 QA cards; no game, no bridge): key cap borders, SAVED / LOST amount only, whole-pixel HUD text, finish preview wheel, Views preview drag, Live line tip, WATCH only in the Practice tab, title key hint; 4 inbox items (I-0333 sev 2, I-0334, I-0335 design choice, I-0336, sev 1). First-run counts (check 32, from code): watch a comparison run 2 (Practice tab, WATCH). Screen part pending. Method: when a control and its status line move apart (WATCH left Views), grep every other caller of the status writer (the hotkey) for where its text now shows; a tip that says what 'off' does is checked against the neighbouring toggle it depends on.
- 2026-12-20 - T-0997 / T-1020 / T-1027 review (cloud, code diff only, no game): 2 findings (I-0337 parked design choice, I-0338), note on T-1030.
- 2026-12-20 - T-1030 (tint list pictures) and T-0996 (game sliders in our style), code and docs only (cloud, no game): 1 inbox item (I-0340, design choice, default mark), PC look-list on both tasks.
- 2026-12-19 - T-1010 review (cloud, code of 4e95839b / f3c6c6fa against docs/mocks/T-1010.html rev 2; no game, no bridge): Settings > GENERAL SPEEDRUN.COM band, send box, finish footer, Runs tab picked run, RUNNER without SIGN IN; sizes / colours / words match in code (menu units = mock px / 1.35), 4 findings reported to main (1 sev 3: NOT SENT reason is one line, 140 chars, never clipped; 3 sev 1-2). First-run counts (check 32, from code): paste the key 2 (Settings, GENERAL, PASTE) + tick = 3; send from the finish panel 1 key (F8) + paste + ENTER. Screen part pending. Method: units from the mock's px / 1.35 checked against MenuRows.Kit (LabelSize 15 = 20 px, BandSize 10 = 13 px, CapSize 9 = 12 px); a text drawn by MenuRows.Text is never clipped, so a reason a data layer allows up to 140 characters needs a wrap in the box.
- 2026-12-21 - T-0451 stage 1 review (cloud, code of fd6db7d against docs/mocks/T-0451.html rev 2; no game, no bridge): MOVE / SHOW bands, Go to row, ENTER GO line match the mock in code; 3 faults noted on T-0451 (ESC keeps the text, sev 2; a paste that cannot be used is silent, sev 1; greyed row gives no reason, sev 1), 1 inbox item for an older fault on the page (only the last hover note shows, sev 2). First-run counts (check 32, from code): Go to 2 clicks from the window (Views, the row) + typing + ENTER. Screen part pending. Method: for a new typed row, walk Esc, click elsewhere, Ctrl+V of junk and the disabled state through the kit and the window's ladder, not the row's doc comment.
- 2026-12-22 - T-0451 stages 2 and 3 review (cloud, code of c8ea657a against docs/mocks/T-0451.html rev 2; no game, no bridge): Noclip and Fullbright rows, NOCLIP mode pieces, SCROLL SPEED, KEYS rows, notice; 3 faults noted on T-0451 (severity 2, 1, 1), 0 inbox items, 0 parked.
- 2026-12-21 - T-1068 review (after-action text, cloud, code of 3c1e9c85; no game, no bridge; no mock of these lines): wording fixes and missed lines returned to the building thread, 0 inbox items; no click path changed (check 32 not walked). Screen part pending. Method: for a cut success line, check that something on that page really changes (a cached website list, an own spot whose button word stays the same); grep every status field and Say / report call, not only the files in the diff.
- 2026-12-22 - T-1289 review (the spot page beside its mock, local build at 1440 / 1000 / 375): 8 findings; six fixed in the task (lines faint ahead of the clock, 2D and 3D, the note over the bar's keys, crash-site planes over a phone's bar, zone names on a phone's small map, the picked run's dot, a hidden run in the full screen's list), two left (the VS list opens in place and closes on its own word, as the mock; the mock's shadows under the 3D lines are its stand-in drawing). Look at a replay at 0:00 as well as mid-way, and at full screen with no run shown.
- 2026-12-22 - T-1283 review (site frame, INSTALL / sign in / account / not found, replay bar, old pages inside the frame; local build at 1440 / 1000 / 375 beside the mock): 5 inbox items (I-0510..I-0514, 1 design choice), check 47 added. First visit, clicks: install command 2 (INSTALL, Copy), sign in from the home page 1. Method: draw the mock's DOCS and the built page with Playwright and join each pair side by side; long names, linked state and failures through page.route on /api/me and /api/me/best.
- 2026-12-22 - T-1180 review (cloud, code of 2f4694d5; no game, no bridge): replay views FIRST PERSON / THIRD PERSON / FREE, SCROLL ZOOM, Views > REPLAY Camera, KEYS rows, website Follow; 3 inbox items (I-0480..I-0482, 2 design choices: silent restart keys, third person inside walls). Screen part pending (Camera row on one line, bar caps at 1366x768, third person in a cave). Method: when a control changes what a drag or double-click does, read the page's hint line for that mode.
- 2026-12-22 - T-1480 review (site /compare, built vs mock T-0961 COMPARE, stand-in player, 1366 / 375 / 320): 12 findings, returned to the caller, not filed. Method: a phone rule that hides by tag name (`.rw .lf i`) also hid the status line - read status lines at 375, not only at desktop width; empty an input that holds work (cut, delete) to test check 15.
- 2026-12-23 - T-1304 full read (every redesigned page beside the mock, faked long data, 1440 / 1000 / 375 / 320, Back / Forward, empty / loading / failed): 5 inbox items (I-0523..I-0527, 2 design choices), check 48 added.
- 2026-12-22 - T-1321 review (Practice > ONLINE: DELETE ONLINE, TOP TIMES | ATTEMPTS, answers at the pane's foot; cloud, code only; no game, no bridge): 9 findings. Fixed: held edits said when sending is off, a refused delete keeps the queue, DELETE reads DELETE ONLINE, CHECK NOW clear of it. Left for the author: a maker's other PC keeps its older local spot with no line saying so, a moved zone empties the online board with no warning, DELETE ONLINE is offered while others have runs (the website refuses). Looks in game pending.
- 2026-12-22 - T-1340 review (Practice > EDIT timed rows and the zone rows, code and mock only: cloud, no game, no shots): 6 findings and 2 minor, reported to the caller, none filed (brief). First-run counts (check 32) not moved by it. Method: when a line on screen says to pick something again, check the list offers it - `Data/ListPick` never offers the current pick; a `UiText.Note` meant as page text is only a hover.
- 2026-12-23 - T-1359 review (Practice > EDIT Clock row, code of 6bcb4ad1 against docs/mocks/T-0712-practice.html; cloud: no game, no shots): 1 finding (check 24, severity 1, estimated: the first-input note wraps to two lines at 1024x768), reported to the caller, none filed. Method: at 4:3 an EDIT column is about 240 units and a sub row's note about 210 (195 with the bar); 13-unit Montserrat fits some 30 characters there.
- 2026-12-23 - T-0922 / 0923 / 0928 / 0936 / 0937 / 0938 review (one commit, cloud: code only, no game): dim-at-rest hints and actions left, key rows that change size in use; faults handed to the builder, 2 inbox items. First-run click counts not measured.
- 2026-12-25 - T-2544 review (notices off the run code, the timer clock rule; cloud, code and mocks only, screen part pending): 0 findings on the task, 1 outside it (the fullscreen menu covers the code box, inbox); check 52 added.
- 2026-12-25 - T-2544 review of 5041f11bb (code box drawn over the fullscreen menu; cloud, code and mock only, screen part pending): 1 finding (multiplayer line at 4:3, tab names under the taller box; severity 2, inbox design choice).
- 2026-12-25 - T-2552 review (RUN NOT STARTED words, notices off the timer card; cloud, code only at 5ee8dde59, screen part pending): words pass, 4 minors noted on the task, 2 inbox items (1 design choice); check 53 added.
- 2026-12-25 - T-2559 review (code only, no game: KEYS lone-row lift, replay world labels off the HUD, caps at 11 px): 2 faults recorded on the task (stale values-column box hides labels; a wheel notch that draws the same frame), 1 older fault filed (I-1525). Method: a piece that keeps off a drawn box needs that box's drawn-frame stamp (follow every writer of the rect, in modes and with the HUD hidden); a scroll rule is simulated by compiling the pure class in a scratch project and comparing each step's rows with the step before.
- 2026-12-25 - T-2563 review (TIMES names at 4:3, no band alone at a page's foot, preview label off the figure; cloud, code only, screen part pending): no fault; 1 design choice parked (narrowed table gaps), notes on the task.
- 2026-12-27 - T-2619 review (site admin Copy from / Moves the tool detects, board Not allowed; screenshots + code, admin's old look not judged, board at 375 not seen): 6 findings (three severity 2, three severity 1), none filed (returned to the caller).
- 2026-12-30 - T-2168 review (site admin category form; code, built screenshots, and the real admin.js rendered in headless Chrome at 1366 and 375 with a faked API, no server or login): 9 findings (two severity 2 to 3 lead), none filed (returned to the caller); check 54 added.
- 2026-12-30 - T-2811 / T-2810 review (site admin category form and public rules band; code, built shots, the real admin.js in headless Chrome at 1366 / 375 with a faked API and the speedrun.com seeds): 10 findings (two severity 3) and 1 design choice, none filed (returned to the caller). Method: a preview labelled as what runners read is compared with every surface that reads the same data (the plugin's `CategoryList.Rules` shows the saved lines, not the generated rows); a free-text add box is tried typed-then-Save without Enter, and with a line a filter or a tick's pattern swallows.
- 2027-01-01 - T-0512 review (dropdown lists; cloud, code, mock and testers' pictures, no game): accepted; 4 inbox items (I-1746..I-1749, two severity 2), check 45 sharpened.
