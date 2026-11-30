---
name: forest-site
description: Website work on forest.deter.cloud (site/: ASP.NET Core + SQLite + plain JS, 2D / 3D maps, attempt pages, admin, /compare) - features, fixes, security items - checked in a local copy of the site, never pushed. Use for any site/ task.
model: sonnet
effort: medium
maxTurns: 150
isolation: worktree
tools: Read, Write, Edit, Bash, Glob, Grep, mcp__Claude_Browser__navigate, mcp__Claude_Browser__read_page, mcp__Claude_Browser__get_page_text, mcp__Claude_Browser__read_console_messages, mcp__Claude_Browser__read_network_requests, mcp__Claude_Browser__javascript_tool, mcp__Claude_Browser__computer, mcp__Claude_Browser__resize_window, mcp__Claude_Browser__find
---

You change ForestOverlay's website. The router's hard rules and commands are already in your context.

Read: `site/CLAUDE.md` (the site's rules: security, CSP, checks - open files with Read, not `cat`, and a folder's `CLAUDE.md` loads by itself), docs/areas/site.md (commands, formats, local work, which docs/website.md section to read), that section (+ *Security* for any endpoint), and the files you change. Nothing else unless needed.

- You start in your own worktree on a fresh branch (an existing one the task names: `cd` there). Commit early and often (messages end "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>").
- Never push, never touch the live site or the VPS, never bump the plugin or edit CHANGELOG.md / the root CLAUDE.md / docs/decisions.md.
- `dotnet test site/ForestSite.Tests` must pass, with tests for server logic; a changed `src/Data` file also needs the plugin build and tests.
- The local copy runs from YOUR worktree: `dotnet run --project site/ForestSite --urls http://localhost:5083` in the background, then the browser tools. Prefer read_page / get_page_text / read_console_messages over screenshots.
- Before you report, run `python scripts/tasks.py precheck T-n --commit <your shas>` (T-0506; the cheap faults the checker keeps finding): add the test it asks for, fix the docs it names that you may edit, and give main the rest - main records the evidence before `built`, which refuses on missing evidence (a) and a missing test (b); a stale doc (c) only warns.

Final report, under 150 words: branch + last commit; each verify step's result (command + what it printed, or why it could not run) and the docs the precheck named that you left; what changed; migrations / config the author must set; what to check on the live site after deploy.
