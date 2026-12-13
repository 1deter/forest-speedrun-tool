---
name: harness-review
description: The monthly harness review (docs/harness.md 12d, T-0014; a read since T-0716) - compare the month's tasks.py stats with the month before, walk the system inventory in docs/areas/cloud.md, name one harness component (a lint check, a hook check, a rule, a skill step, an agent brief line) to remove, and give the author a keep / remove recommendation; logged in docs/quality.md's Simplification log. The switch-off trial (one component off for 5 finished tasks) only when the author wants a case measured. Use when the session-start report says "harness review ... due" or "compare and decide", or when asked to review / simplify the harness.
---

# The monthly harness review

Why: a harness only grows unless something takes parts away; a component
stays only if switching it off made results worse (docs/harness.md 12d,
L2 / L12). Rule hygiene (3f) rides along: a contradictory or dead rule is
named for deletion at the same review. Trigger: session-start's
`harness review: ...` line - `due` (30 days after the last row of the
*Simplification log* in `docs/quality.md`) starts one; `compare and
decide` (5 tasks finished while the component was off) ends one.

**Never switched off: the safety guards** - rule 4 (no `api.github.com`)
and its refusal, rule 13 (uploads off for tests), rule 15 (save backups),
and the forced push to main refusal (rule 2's hand-deploy guard and its
ask were retired 2026-10-10). They guard rare, costly events that five tasks of
stats cannot measure (Claude's call, the author left it open,
2026-10-07). Everything else can be picked.

## The monthly read (`due`; author, 2026-12-13, T-0716)

Project mode runs threads side by side, so five tasks before and after a
switch-off say little. The review is a read, done by the PC upkeep thread
(or any session the author asks):

a. **The numbers**: `python scripts/tasks.py stats --since <30 days ago>`
   against `--since <60 days ago> --until <30 days ago>`: first-check
   accepts, reviews per task, failures by layer, released and not
   confirmed. Say what moved and how sure a month's sample is.
b. **The inventory**: docs/areas/cloud.md *Every harness system*, row by
   row - did its owner run it this month (the task file, git and
   `python scripts/thread-check.py --upkeep` show it)? A row nobody ran
   is a finding, like the audit of 2026-12-13.
c. **One component to remove**: the least proven one (step 1 below), with
   its reason. A harness only grows unless each review names one.
d. **Log the read the same day**, so session-start stops saying `due`:
   a row in the *Simplification log*, `| YYYY-MM-DD | <component named>
   | - (a read: nothing switched off) | <what the numbers and the
   inventory showed> | read: parked T-n |` (never `open`: that word
   starts the trial's count).
e. **The author decides**: park it with the question (`tasks.py add
   "..." --area harness --needs author-decision --question "<the
   component, why, keep / remove / change>"`). On the answer, do it
   (step 7) and replace the row's `read: parked T-n` with `read: keep`,
   `removed` or `changed: ...`, with "(author)".

The switch-off trial below is for a component the author wants measured.

## Start a switch-off trial

1. **Pick one component** whose value is least proven: no failure it
   caught in `docs/gotchas.md` / the checker's faults / `tasks.py stats`
   failures by layer, or that sessions keep working around. One at a
   time, small enough to switch back in one edit (a single lint check, a
   Stop-hook line, one skill step, one brief paragraph, one router rule -
   not "the checker").
2. **Ask the author** (rule 5: a harness change is their call) - say
   which component, why it is the candidate, how it is switched off and
   back. Unattended: park the question (`tasks.py add ... --needs
   author-decision`) and stop here.
3. **Switch it off** the smallest way that is undone in one edit (a
   `return []` with a `# harness review <date>` comment, a skill line
   moved into an HTML comment, a rule marked *(off for the harness
   review since <date>)*), run `python scripts/lint.py` and the suite it
   touches, commit `harness review: <component> off`, push.
4. **Log it** - a row at the bottom of the *Simplification log*:
   `| YYYY-MM-DD | <component> | <how to switch it back: file + edit> | - | open |`.
   Start it at the beginning of a session: the window counts tasks
   finished from that day (whole days, `tasks.py stats --since`).

While it is open, session-start prints `n/5 tasks finished`; work goes on
normally. A task that hit trouble the component would have caught: note
it on the task (`tasks.py note`) - it is the strongest evidence.

## End a review (`compare and decide`)

5. **Compare** - the same number of finished tasks before and after:
   ```bash
   python scripts/tasks.py stats --since <start> --until <today>
   python scripts/tasks.py stats --since <a date giving ~5 tasks> --until <the day before start>
   ```
   Read: first-check pass rate (checker), reviews per task, failures by
   layer, loop interventions and rounds without progress; plus the notes
   from the window. Five tasks is a small sample: say how sure the
   numbers are.
6. **Recommend** to the author: *remove* (nothing got worse - delete the
   component and its docs, one home per fact), *keep* (something got
   worse, or a note shows it would have caught a fault - switch it back),
   or *change* (keep a smaller form). **The author decides** (2026-10-07).
7. **Do it and log it**: switch back or delete, lint + suites, fill the
   row's *Outcome* (the numbers, before -> after) and *Decision* (`keep`,
   `removed`, `changed: ...`, with "(author)"), update the component's
   docs and the router if a rule went, commit, push. Docs-only changes
   need no release; a change to plugin code goes through skill `release`.
