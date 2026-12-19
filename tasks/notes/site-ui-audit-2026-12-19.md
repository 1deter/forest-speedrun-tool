# Site UI/UX audit, 2026-12-19 (T-0961)

Read-only. The author (2026-12-19): the site is "a non-mocked one-shot";
go through every frame so it looks like the in-game tool and still
navigates as a website; find the pain points and the features the tool
has outgrown. Nothing in `site/` changed. Next: one mock per page for the
author (before / now side by side, one clean design each), `forest-ux` on
each mock, then the build.

How it was read: the code in `site/ForestSite/wwwroot`, and every page
rendered from a local build at 1366 px and 375 px (the smoke fixture's
data: one spot, one run, one unfinished attempt, one empty published
board). Pictures: project files `shots/site-audit-2026-12-19/<page>-d.png`
(desktop) and `-m.png` (phone). No page scrolls sideways at 375 px. Not
seen with real data: a full board, a finished attempt's replay, the 3D
view, the live site (not reachable from the cloud). **Keep / cut below
are suggestions; each is the author's call.**

## The whole site

| # | Finding | Suggestion |
|---|---|---|
| S1 | **Two looks.** The site is the game's loading screen (Anton wordmark and 40 px headings, everything yellow on black, grey spaced-out mini headings, boxed chips). The overlay since the UI pass is white text with yellow only for the selected / live thing, Montserrat throughout, headings as dark bands (white capitals on #262626), 44 px rows with hairlines, bare-capital actions, grey tags after a name. | Rebuild `style.css` on the overlay's tokens; one shared sheet of them, so a mock change lands on both. Anton stays for the wordmark at most. |
| S2 | **Yellow carries no meaning.** Body text, notes, names, times, links and the selected tab are all yellow, so nothing reads as "selected" or "a link". | White text, grey secondary, yellow = selected / own / best only (the overlay's rule). |
| S3 | **The name.** Wordmark "THE FOREST practice runs", titles "Forest Practice Runs". Decided 2026-12-13: the tool is "Forest Overlay" wherever it is described. The site is also no longer only practice (official runs, boards, attempts). | "FOREST OVERLAY" as the wordmark and in titles. |
| S4 | **The nav does not match what the site is.** Spots / Compare / About. No way to a category board (nothing on the site links to `/category/<id>`, only the game does), none to Sign in until signed in, none to the download. Every page but Compare / About lights "Spots", attempt and board included. | Nav by what a runner comes for: RUNS (boards), PRACTICE (spots), COMPARE, GET THE TOOL; sign-in state on the right. In the overlay's tab form (large words, the open one yellow). |
| S5 | **No way back.** Spot, attempt and board pages have no breadcrumb or parent link (ux.md check 34). An attempt does not link its category board or its runner. | A one-line trail under the nav (RUNS / Any% / attempt). |
| S6 | **Explaining paragraphs on every page** (home, board, compare, check a code, every admin tab, sign in), in dim yellow. Against "each fact once, 2-3 words". | Cut to a label or a tooltip; the long form lives on About. |
| S7 | **Three kinds of button for one job**: boxed chip, filled segment (map tools), `.btn`, plus native selects, checkboxes and radios in browser grey. | The overlay's set: segment row, tick box, hairline slider with a number, bare-capital action. |
| S8 | **Loading and errors**: "LOADING" alone, "Could not load: <message>"; an unknown address shows the spot list, no "not found". | Say what is loading; a real not-found page. |
| S9 | Dates differ: "Sep 27", "Dec 19", `12/19/2026, 6:18:16 PM` (attempt facts). | One format. |
| S10 | Footer disclaimer only. No link to GitHub, the Discord, speedrun.com or the install. | Add them, small. |

## Page by page

### 1. Home `/` (h1 "Spots")
- The h1 says Spots but the first block is Official runs; two different things share a page and a nav word.
- Official runs duplicates the category board (each runner's best per category, and "Show recent runs" = the board's Recent view) and gives no link to the board.
- Three levels of fold (section, category, list) with counts in dim yellow; the fold state is per browser. Deeper than ux.md's two levels.
- "Community spots" is a group nothing can fill since the packs were dropped (I-0029).
- Row: name, then "Test · by Runner 0000" in grey, "1 runner", best. No difficulty / kind; a teleport spot shows "teleport" where others show runners.
- Suggest: split into RUNS (the boards, one row per category with its record, into the board) and PRACTICE (spots, search, one level of grouping). **Cut:** the Community spots group, "Show recent runs" on home, the intro paragraph.

### 2. Category board `/category/<id>`
- Built to the game board's mock (T-0639), so the closest page to the overlay, but in the old skin (chips, yellow text).
- Two rows of chips (difficulty, order) plus a "0 runners" line plus a sentence.
- Not reachable from the site (S4). An unknown id says "No such board".
- "When set" column: is it used? (suggest keep on desktop only, as now.)
- Suggest: the reference frame for the new look; do it first so the rest follows it.

### 3. Spot `/spot/<id>[/<route>]`
- The strongest page (map, scrub, board, splits) and the most crowded: map tools in three boxes over the map (2D / 3D / Follow, Photo / Ground / Relief / Water, Buildings / Markers) plus a hint line that overlaps the map.
- **State panel** (speed, health, stamina, every 5 Hz channel, "Show all", Carrying, Last done) sits between the map and the board and pushes the board below the fold. Author, 2026-12-11 (I-0012): the replay shows too many values and lags.
- Board and splits are stacked full width with mostly empty rows; the splits table repeats the runner's name in its heading and again in a "Compared to" row beside the Compare select (said three times).
- "Your spot? Delete it from the game..." paragraph on every runner's spot.
- "Older version" route chips; "Download .run".
- Suggest: map left, board + splits right at desktop (the game's Practice tab layout). **Cut or fold away:** the state panel (keep speed only, or behind one "values" switch, T-0436), the "Compared to" row, the delete paragraph (to About), the hint line (to a ? tooltip). **Ask:** Photo / Ground / Relief / Water and Buildings / Markers: which does anyone use? Keep 2D / 3D.

### 4. Attempt `/attempt/<id>`
- h1 is always "RUN ATTEMPT"; the category, runner and time (what the page is about) are a small grey line. The verdict box is the one clear element.
- Facts table of ten rows, several "-" while unfinished, raw ids (`s-5a0ce0000001`, the attempt id at the bottom), "yes - 0 checkpoint(s)".
- Seven sections stacked: verdict, facts, the route (replay), the category's rules, moves the game saw, what happened, checks on the log, check a code, what the site saw, what ran in the game. A viewer, the runner and a moderator all get the same page.
- "Check a code" has a four-line paragraph.
- Suggest: heading = time, runner, category, verdict tag; the replay first; the moderator's material (rules, checks, code, what ran) as a second level under one "For moderators" switch. Hide empty facts and raw ids. Simpler replay per I-0012.

### 5. Compare `/compare`
- Works without the tool's data at all (two YouTube links). 20 frame-step chips (-10k..+10k per side), two transport rows, a four-line key help paragraph at the bottom, a big empty gap under the step chips.
- Built for one request (T-0037, still waiting for the author's look).
- **Ask:** keep before 1.0? If kept: one transport row, step buttons to -10 / -1 / +1 / +10 with the rest on keys, the key list as a row of key caps (the overlay's bottom row).

### 6. Sign in `/signin`
- Reached only from the game or by typing the address (S4). Reads well, but all text; the speedrun.com key steps are the page's bulk.
- The runner's name in the nav links here once signed in, with no word saying what it is.
- Suggest: an account entry in the nav; the page as two short blocks.

### 7. About `/about`
- Partly out of date: "practice tool", "Install ForestOverlay (BepInEx plugin)" with no link to the one-command installer (`install.ps1`, T-0529), "the runner id ... not tied to your Steam account" (check against T-0478), nothing on official runs, verdict colours or what green means (T-0479).
- Suggest: becomes GET THE TOOL (install command, what it does, a link to the README) plus a short "how runs are checked". Rewrite once the README rewrite lands, from the same text.

### 8. Admin `/admin/<tab>` (twelve tabs for the owner)
Submissions, Under review, Amber runs, Spots, Runners, Categories, Allowed mods, Activity, Bot, PB posts, Problem reports, Admins.
- Twelve chips in two rows, each tab opening with a paragraph. No link to it anywhere (fine), sign-in is the raw server token.
- **Submissions:** nothing sends a submission since T-0495 / T-0563 (I-0029). **Cut** with `POST /api/submissions`.
- **PB posts > Community spots:** a kind nothing fills (I-0029). **Cut**; and the red "Off: no webhook" lines read as errors for a choice.
- **Bot:** the bot is paused (decisions.md *Knowledge bot*). Suggest hide while paused, keep the code.
- **Under review** (a time much faster than the golds) and **Amber runs** (attempt verdicts) are two review queues from two eras. Suggest one REVIEW tab.
- **Categories:** T-0607 already plans this (configuration, generated rules, redundant toggles gone); it waits for this pass.
- Suggest groups: REVIEW (amber, flagged, problem reports), CATEGORIES (+ allowed mods), PEOPLE (runners, admins), SITE (spots, PB posts, activity, bot). Four tabs, sub-tabs as the overlay's Settings.

### 9. No page for these
- **A runner.** Names are plain text everywhere; `?view=mine&runner=` on a board is the nearest. A runner page (their PBs per category and spot) is the usual thing on a speedrun site. **Ask:** in 1.0 or after?
- **Not found** (S8).
- **Live sessions, problem reports, the installer:** API only, no page needed.

## Style direction: what the UI pass already decided, carried to the site

The author (2026-12-19): use the tool's redesign notes and mocks, and
researched web practice. Each line is a decision already made for the
overlay (docs/ui-pass.md *The closing review*, decisions.md, the T-0712
mocks) and what it means on a web page. Proposals until a mock is
accepted.

| The overlay's rule (who, when) | On the site |
|---|---|
| Meaning of colour: yellow = picked or changed, green = ahead / complete, red = behind / clash, grey = missing or off; one yellow (227,195,0), one green, one red, three neutrals (closing pass 2026-12-13, first read 2026-12-16) | White text; yellow only for the open tab, the focused run, a link under the pointer. The splits' green / red and the best-time gold stay as in the timer. |
| A heading is a band: white capitals on #262626, full width, no rule under it (author, 2026-12-16) | Section headings (RUNNERS, SPLITS, the rules, admin groups) as bands in place of the grey spaced-out mini headings. |
| Rows 44 px, 36 px in lists, hairline between; type scale 12 / 15 / 19 / 22-24 / 40 / 56 (first read) | Board, spot and admin rows on the same heights and sizes; 44 px is also the comfortable touch height on a phone. |
| Tabs as large words, the open one yellow; sub-tabs smaller with a yellow underline (the menu frame, mocks) | The site nav as the menu's tab row; a page's views (Top times / Recent, difficulty, admin sub-pages) as underlined words, not chips. |
| A choose-one is underlined words up to four, a list beyond; a list opens in place under its row, no box, one thin chevron always visible (rounds 5-11) | Difficulty, order, 2D / 3D, map background, playback speed, "Compare to": words or the in-place list; no native select. |
| An action is bare capitals; no boxed buttons; "boxes inside a boxed UI look strange" (author, round 6) | DOWNLOAD .RUN, SIGN OUT, COPY LINK, admin actions as bare capitals; chips go. |
| A number is a hairline slider with its number, typeable, no unit mark (2026-12-13, rounds 6, 12) | The replay scrub and compare's frame rate. |
| A source or label is a grey tag after the name, never a column; columns are for data a runner works with; one spacing rule for table columns (T-0639, decisions.md) | SRC, "under review", ModAPI, Held back as tags; the facts table loses label-only rows. |
| Each fact once, 2-3 words; no "your / mine" (2026-12-13 / 14) | S6; "Your spot?", "your own attempts" reworded (LOCAL / ONLINE style). |
| LOCAL / ONLINE style section headings are larger (2026-12-14) | RUNS / PRACTICE on home. |
| A key cap holds only the key; a mode's keys as one bottom row; hints can be hidden (rounds 3, 5, key hints) | The replay's and compare's keys as one row of caps under the player, replacing the hint text over the map and compare's paragraph. |
| The replay is keyboard first: arrows 5 s, SHIFT 1 s, comma / period a frame, up / down the speed; SPLITS / INPUTS / ACTIONS as words on the bar; actions merge on the timeline (drafts rounds 4-6, T-0545-watch) | The spot and attempt replays take the same keys and the same bar, so a runner learns one replay. The state panel's job moves to SPLITS / ACTIONS toggles. |
| A long name is cut with an ellipsis, numbers keep their columns (round 7-8) | Boards on a phone: the name gives way, never the time. |
| No sideways scrolling, block scrolling inside a frame, headings stick (round 5, closing pass) | Pages scroll as pages (the web's habit); a long table keeps a sticky band header. No inner scroll boxes. |
| One empty state per page (NOTHING YET) | One line per empty page that says why (ux.md 35). |
| The tool is "Forest Overlay"; the title line is fixed at the menu title's size (2026-12-13) | S3. |
| No themes in 1.0 (2026-12-13) | Dark only; no light mode. |
| Never repeat what is already shown; he judges from before / now pictures showing only what changed (2026-12-13 / 16) | Each mock: the current page's picture beside the new one. |

## Where the site should not copy the overlay

The author (2026-12-19): the notes fit a game menu; infer what suits a
website. The overlay is a fixed 1920 x 1080 frame read mid-run and driven
by keys; a page is any width, read at rest, driven by pointer or thumb.
So the site takes the overlay's **look** (colour meaning, bands, type,
tags, terse words) and not its **mechanics**. The designer's proposals:

| The overlay does | The site does instead | Why |
|---|---|---|
| Fixed pixel layout, 640 px columns | A fluid page: one column on a phone, two from about 900 px (map beside board), text lines capped near 70 characters, content capped near 1200 px | Screens from 375 px to ultrawide |
| Block scrolling inside a frame, one row per wheel step | The page scrolls, natively; only the band header of a long table sticks | Scroll-jacking and inner scroll boxes are among the web's most disliked patterns |
| Keys first, key caps on screen | Pointer and touch first; keys as shortcuts on the replay and compare only, shown as a small cap row on desktop, hidden on a phone | No keyboard on a phone; a page must not steal keys from the browser |
| Everything picked is a state | Navigation is links with addresses: a board view, a difficulty, a focused run and a replay time can be shared, opened in a new tab and come back with Back | Runs are shared in Discord; the address is the share button |
| Bare-capital actions, nothing marks them | Same look, plus hover (white to yellow), a drawn focus ring and a pointer cursor; a destructive admin action asks once | A web visitor has no controller hint to say what is clickable |
| Capitals for most labels | Capitals for nav, bands and actions; sentence case for names, notes and anything longer than three words | Long capitals read slowly; runner and spot names keep their own case |
| Typing on a value with a caret, lists opening in place | Real inputs and selects underneath (so phone keyboards, autofill, screen readers and password managers work), drawn in the overlay's look | Custom controls on the web lose what the browser gives free |
| No hover states (a menu has a lit row) | The lit row on hover for every clickable row; the whole row is the link | Bigger target, clearer on a pointer |
| One density | Roomier on a phone (44 px rows), tighter tables on desktop (36 px) | Thumb against mouse |
| Text is drawn, not selectable | Times, names, codes and ids can be selected and copied; a COPY action beside a code or a link | Moderators paste these |
| The game behind it | Black page; the map and the replay are the only pictures, so they get the width | Content first; no hero art, no decoration |

## Web practice to hold the mocks to

Where a website differs from a game menu. Sources named; the pages were
not re-read for this note, these are their well-known points.

- **Trail on deep pages.** Breadcrumbs for a site with levels (board, attempt), a secondary aid in one line, the current page last and not a link (NN/g, *Breadcrumbs: 11 Design Guidelines*). The site has levels and no trail (S5).
- **Links look like links, and are links.** Navigation as `<a>`, so middle-click, copy address and Back work; the address holds the view (the board already does this; the home folds do not). A runner's name and a category name are always links (NN/g on link affordance).
- **Tables.** Numbers right-aligned in tabular figures, text left, headers aligned with their column, no zebra where hairlines do the job (A List Apart, *Web Typography: Designing Tables to be Read, Not Looked At*). The site does most of this; times should use tabular figures everywhere (the nav and chips do not).
- **Contrast (WCAG 2.2, 1.4.3: 4.5:1 for text).** Today's grey `--muted` #6b6b6b on black is 3.9:1 and is used for 11-13 px text (nav, meta, dates, footer): a fail. The overlay's grey 125 (#7d7d7d) is 5.1:1 and passes; its 201 is 12.7:1.
- **Text size.** About ten styles in `style.css` are 9-11 px. Body 15-16 px, nothing under 12 px (the overlay's own floor on its scale).
- **Targets and focus (WCAG 2.2, 2.5.8 and 2.4.7).** Controls at least 24 px, 44 px on a phone; a visible focus ring on every control (bare-capital actions need one drawn: yellow outline, as the fold buttons have).
- **Phone first for a board.** A link from Discord opens on a phone: the time, the name and the verdict fit one row at 375 px, extra columns drop (the site does this), the map is not taller than the screen.
- **A link's preview.** Spot and attempt pages already send their own title and description for Discord embeds (`Pages.WithMeta`); the category board does not, and the titles carry the old name (S3).
- **Speed.** Fonts from Google's server block the first paint and are a third-party request; self-host Montserrat (the CSP rule already forbids CDN scripts). Drop Anton with the headings and save a font.
- **States.** Loading as a skeleton of the page's rows, not a word; an error says what to do next (NN/g heuristics 1 and 9; ux.md C).

## Keep or cut, for the author

| # | Item | Suggest |
|---|---|---|
| K1 | Community spots group, Submissions tab, `POST /api/submissions`, PB posts' community kind (I-0029) | cut |
| K2 | Official runs block on home (duplicates the boards) | replace with a list of boards |
| K3 | "Show recent runs" on home | cut (the board has Recent) |
| K4 | Spot page state panel (all player values, Show all, Carrying, Last done) | fold behind one switch; speed stays |
| K5 | Map backgrounds Photo / Ground / Relief / Water | ask: keep Photo + one? |
| K6 | Buildings / Markers switches | keep, as one segment row with the rest |
| K7 | "Older version" routes on a spot | keep, as a small picker |
| K8 | Compare page before 1.0 | ask |
| K9 | Compare's -10k..+10k step chips | cut to four, rest on keys |
| K10 | Admin Bot tab while the bot is paused | hide |
| K11 | Under review + Amber runs as two tabs | merge |
| K12 | A runner page | ask: 1.0 or after |
| K13 | Wordmark "THE FOREST practice runs" | "FOREST OVERLAY" |
| K14 | Anton headings | wordmark only, or gone |
| K15 | Explaining paragraphs per page | cut to labels; long form on About |

## Suggested order of the mocks

1. The shell (wordmark, nav, trail, tokens) with the **category board** in it: the frame every other page copies.
2. Home, split into RUNS and PRACTICE.
3. Spot page.
4. Attempt page.
5. Sign in, About / Get the tool, not found.
6. Compare (if kept).
7. Admin (with T-0607).
