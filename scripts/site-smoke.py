"""Smoke the website in a real browser over a throwaway local copy.

    python scripts/site-smoke.py [--no-build] [--keep] [--headed]

Builds site/ForestSite (Release), starts it on a free port with an empty
temp data folder (no Discord webhook, no speedrun.com sync), seeds it over
the API - a runner, the run in site/ForestSite.Tests/smoke-run.foseg (its
test keeps it uploadable), a started attempt (private, so its API and page are opened with the admin
token) - then opens each page in
headless Chromium (Python Playwright): every page in PAGES below. A page passes when it renders its content (no
"Loading", no .error) with no console error, no page exception (CSP
violations are console errors) and no failed same-origin request. The API
is checked too, pages left while they load draw nothing over the next (check_leaving),
and /compare plays two stand-in videos (check_compare).
Exit 0 = all passed; the report names each failure.

CI: .github/workflows/site.yml runs it before Publish, so a broken page
stops the deploy (docs/harness.md 8c, T-0011). Setup once:
pip install playwright && python -m playwright install chromium.
Tests: scripts/tests/test_site_smoke.py.
"""
import argparse
import json
import os
import secrets
import shutil
import socket
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SITE = os.path.join(ROOT, "site", "ForestSite")
PLAYER = os.path.join(ROOT, "site", "ForestSite.Tests", "compare-player.html")   # stands in for YouTube's embed
FIXTURE = os.path.join(ROOT, "site", "ForestSite.Tests", "smoke-run.foseg")
SPOT = "s-5a0ce0000001"   # the fixture's segment
RUNNER = "r-00000000000000aa"  # the fixture run's runner (an upload must come from its owner)
WAIT_START = 90            # s for the site to answer
WAIT_PAGE = 20             # s for a page to render
ADMIN = secrets.token_hex(16)   # this run's owner token (the temp site's only admin)
BOARD = "smoke-board"      # a category published after the API checks (its board page)

# (path, text the rendered page must show); {spot} / {attempt} filled in.
NO_PAGE = "/practice/no-such-page"
PAGES = [
    ("/", "Smoke board"),
    ("/practice", "Test dash"),
    ("/practice?q=tdash", "Test dash"),   # the search: letters in order
    ("/install", "Open PowerShell and paste"),
    ("/about", "Open PowerShell and paste"),   # INSTALL's old name: redirected
    ("/signin", "Paste the key"),
    (NO_PAGE, "Nothing at this address."),   # answers 404
    ("/admin", "Submissions"),
    ("/compare", "Paste a YouTube link"),
    ("/spot/{spot}", "Test dash"),
    ("/attempt/{attempt}", "In progress"),
    ("/category/" + BOARD, "Smoke board"),
]


def free_port():
    with socket.socket() as s:
        s.bind(("127.0.0.1", 0))
        return s.getsockname()[1]


def http(base, method, path, body=None, token=None, ctype="application/json", admin=None):
    """(status, text) - never raises on an HTTP error status."""
    data = None
    if body is not None:
        data = (json.dumps(body) if ctype == "application/json" else body).encode("utf-8")
    req = urllib.request.Request(base + path, data=data, method=method)
    if data is not None:
        req.add_header("Content-Type", ctype)
    if token:
        req.add_header("Authorization", "Bearer " + token)
    if admin:
        req.add_header("X-Admin-Token", admin)
    try:
        with urllib.request.urlopen(req, timeout=15) as r:
            return r.status, r.read().decode("utf-8", "replace")
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode("utf-8", "replace")


def site_env(data_dir):
    env = dict(os.environ)
    for k in ("FOREST_DISCORD_WEBHOOK", "FOREST_SITE_URL", "FOREST_ORIGIN_SECRET"):
        env.pop(k, None)
    env.update({"FOREST_DATA": data_dir, "FOREST_SRC_SYNC": "off",
                "FOREST_ADMIN_TOKEN": ADMIN, "ASPNETCORE_ENVIRONMENT": "Production",
                "Logging__LogLevel__Default": "Warning"})
    return env


def start_site(port, data_dir, log):
    dll = os.path.join(SITE, "bin", "Release", "net10.0", "ForestSite.dll")
    if not os.path.exists(dll):
        raise SystemExit("not built: " + dll + " (run without --no-build)")
    # The DLL, not `dotnet run` (no child process left behind); the
    # content root is the project folder (wwwroot). stdin closed (gotcha 95).
    return subprocess.Popen(["dotnet", dll, "--urls", "http://127.0.0.1:%d" % port], cwd=SITE,
                            env=site_env(data_dir), stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT)


def wait_up(base, proc):
    deadline = time.time() + WAIT_START
    while time.time() < deadline:
        if proc.poll() is not None:
            return "the site exited (code %s)" % proc.returncode
        try:
            if http(base, "GET", "/api/spots")[0] == 200:
                return None
        except OSError:
            pass
        time.sleep(0.5)
    return "the site did not answer in %d s" % WAIT_START


def seed(base):
    """Runner + the fixture run + a started attempt; returns (attempt id, failures)."""
    fails = []
    st, text = http(base, "POST", "/api/register", {"runner": RUNNER, "name": "Smoke"})
    if st != 200:
        return None, ["register: %d %s" % (st, text[:200])]
    token = json.loads(text)["token"]
    with open(FIXTURE, encoding="utf-8") as f:
        st, text = http(base, "POST", "/api/runs", f.read(), token, "text/plain")
    if st != 200 or not json.loads(text).get("added"):
        fails.append("upload the fixture run: %d %s" % (st, text[:200]))
    attempt = "a-" + secrets.token_hex(8)
    st, text = http(base, "POST", "/api/attempts", {"attempt": attempt, "category": "Any%", "spot": SPOT}, token)
    if st != 200:
        fails.append("start an attempt: %d %s" % (st, text[:200]))
    return attempt, fails


def put_category(base, text):
    """(status, body) of an admin save of one [category] block."""
    req = urllib.request.Request(base + "/api/admin/categories/" + BOARD, data=text.encode("utf-8"), method="PUT")
    req.add_header("X-Admin-Token", ADMIN)
    try:
        with urllib.request.urlopen(req, timeout=15) as r:
            return r.status, ""
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode("utf-8", "replace")


# The run's start rule and end (T-0536): saved, served to the plugin, and
# an end that is not a game event the tool records refused.
BOARD_RULE = ("clock = control", "end = event megan-to-machine")


def publish_board(base):
    """A published category with no runs, for its board page (T-0545).
    After check_api: until then nothing is published, as on the live site."""
    text = "[category]\nid = %s\nname = Smoke board\nversion = 0\nstatus = published\n" % BOARD
    st, body = put_category(base, text + "\n".join(BOARD_RULE) + "\n")
    if st != 200:
        return ["publish the board's category: %d %s" % (st, body[:200])]
    fails = []
    st, body = http(base, "GET", "/api/categories.txt")
    for line in BOARD_RULE:
        if st != 200 or line + "\n" not in body:
            fails.append("GET /api/categories.txt: no %r in the published category (%d)" % (line, st))
    st, body = put_category(base, text + "end = zone 1 2 3 4\n")
    if st != 400 or "zone" not in body:
        fails.append("a category that ends on a zone was not refused: %d %s" % (st, body[:200]))
    st, body = put_category(base, text + "end = event end-buton\n")   # a typo: no event has that name
    if st != 400 or "not a game event" not in body:
        fails.append("a category that ends on an unknown event was not refused: %d %s" % (st, body[:200]))
    st, body = http(base, "GET", "/api/categories/%s/board.txt" % BOARD)
    return fails if st == 200 and body.startswith("forest-category-board 1") else \
        fails + ["GET the category board: %d %s" % (st, body[:200])]


def check_api(base, attempt):
    fails = []
    # The seeded attempt is unfinished, so private (T-0650): hidden from a
    # stranger, shown to the admin.
    st, text = http(base, "GET", "/api/attempts/" + attempt)
    if st != 404:
        fails.append("GET /api/attempts/%s with no token: %d, expected 404 (unfinished is private)" % (attempt, st))
    st, text = http(base, "GET", "/api/attempts/" + attempt, admin=ADMIN)
    if st != 200 or attempt not in text:
        fails.append("GET /api/attempts/%s as the admin: %d, expected 200" % (attempt, st))
    for path, want in (("/api/spots", SPOT), ("/api/spots/" + SPOT, "Test dash"),
                       ("/api/categories.txt", None),
                       ("/api/official", "[]"),   # nothing published here: no category named
                       ("/api/nope", None)):
        st, text = http(base, "GET", path)
        expect = 404 if path == "/api/nope" else 200
        if st != expect:
            fails.append("GET %s: %d, expected %d" % (path, st, expect))
        elif want and want not in text:
            fails.append("GET %s: no %r in the answer" % (path, want))
    return fails


def page_problems(console, errors, failed, bad_status, answered, origin):
    """The failures for one page from what the browser reported. A request
    that got an answer is not "failed" even when Chromium says aborted (a
    204, like /aerial/aerial.json with no photo layer); its status counts."""
    out = ["console: " + m for m in console]
    out += ["exception: " + m for m in errors]
    out += ["request failed: %s (%s)" % (u, why) for u, why in failed if u.startswith(origin) and u not in answered]
    out += ["HTTP %d: %s" % (st, u) for u, st in bad_status if u.startswith(origin)]
    return out


def launch(p, headed):
    """Playwright's Chromium (CI installs it), else the machine's Edge or
    Chrome - Windows always has Edge, so no browser download locally."""
    last = None
    for channel in (None, "msedge", "chrome"):
        try:
            return p.chromium.launch(headless=not headed, channel=channel)
        except Exception as e:
            last = e
    raise SystemExit("no browser for Playwright: " + str(last).splitlines()[0] +
                     "\n(python -m playwright install chromium)")


def check_pages(base, attempt, headed):
    from playwright.sync_api import sync_playwright
    results = []
    with sync_playwright() as p:
        browser = launch(p, headed)
        for path, want in PAGES:
            url = base + path.format(spot=SPOT, attempt=attempt)
            page = browser.new_page()
            # the attempt page as the admin: the seeded attempt is private (T-0650)
            page.add_init_script("localStorage.setItem('forest-admin-token', %s)" % json.dumps(ADMIN))
            console, errors, failed, bad_status, answered = [], [], [], [], set()

            def on_response(r, bad=bad_status, seen=answered):
                seen.add(r.url)
                if r.status >= 400:
                    bad.append((r.url, r.status))
            page.on("console", lambda m, c=console: c.append(m.text) if m.type == "error" else None)
            page.on("pageerror", lambda e, c=errors: c.append(str(e)))
            page.on("requestfailed", lambda r, c=failed: c.append((r.url, r.failure or "")))
            page.on("response", on_response)
            problems = []
            try:
                resp = page.goto(url, wait_until="networkidle", timeout=WAIT_PAGE * 1000)
                if resp is None or resp.status != (404 if path == NO_PAGE else 200):
                    problems.append("status %s" % (resp.status if resp else "none"))
                page.wait_for_function(
                    "() => { const v = document.getElementById('view');"
                    " return v && v.children.length > 0 && !v.querySelector('.loading'); }",
                    timeout=WAIT_PAGE * 1000)
                said = [e.inner_text().strip() for e in page.query_selector_all("#view .error")]
                said = [e for e in said if e]   # a form keeps its empty message line
                if said:
                    problems.append("shows an error: " + said[0][:200])
                # text_content: inner_text follows CSS text-transform (the h1s are upper case)
                # the frame: the header with who is signed in, on every page
                if not page.locator(".top .acct").inner_text():
                    problems.append("the header does not say who is signed in")
                if want and want not in (page.text_content("#view") or "") + (page.evaluate("[...document.querySelectorAll('#view input')].map(i => i.placeholder).join(' ')")):
                    problems.append("no %r on the page" % want)
            except Exception as e:  # a timeout names the page, the run goes on
                problems.append("did not render: " + str(e).splitlines()[0])
            if path == NO_PAGE:   # its own 404, which Chromium also writes to the console
                bad_status = [(u, st) for u, st in bad_status if u != url]
                console = [m for m in console if not (m.startswith("Failed to load resource") and "404" in m)]
            problems += page_problems(console, errors, failed, bad_status, answered, base)
            results.append((path, problems))
            page.close()
        browser.close()
    return results


def check_leaving(base, attempt, headed):
    """A page left before its answer came must not draw over the next one, a
    map page left must keep nothing, and a refusal without words says so."""
    from playwright.sync_api import sync_playwright
    problems, errors = [], []
    with sync_playwright() as p:
        browser = launch(p, headed)
        page = browser.new_page()
        page.add_init_script("localStorage.setItem('forest-admin-token', %s)" % json.dumps(ADMIN))
        page.on("pageerror", lambda e: errors.append(str(e)))
        try:
            for path, slow in (("/attempt/" + attempt, "**/api/attempts/*"), ("/admin/bot", "**/api/admin/bot")):
                held = []
                page.route(slow, lambda r: held.append(r))
                page.goto(base + path, timeout=WAIT_PAGE * 1000)
                end = time.time() + WAIT_PAGE
                while not held and time.time() < end:
                    page.wait_for_timeout(50)
                page.locator(".tabs a[data-tab=install]").click()
                for r in held:
                    r.abort() if "attempts" in slow else r.continue_()
                page.wait_for_timeout(500)
                page.unroute(slow)
                if not held or "Open PowerShell and paste" not in page.text_content("#view"):
                    problems.append("%s, left while it loaded, drew over INSTALL" % path)
            page.goto(base + "/spot/" + SPOT, timeout=WAIT_PAGE * 1000)
            page.wait_for_selector(".spotgrid")
            page.locator(".tabs a[data-tab=install]").click()
            kept = page.evaluate("RunMap.terrain.maps.size")
            if kept:
                problems.append("%d map(s) kept after leaving a spot" % kept)
            if not page.evaluate("apiError(new Response(null, { status: 429 })).then(e => e.message)"):
                problems.append("a refusal without words shows nothing")
        except Exception as e:
            problems.append("did not run: " + str(e).splitlines()[0])
        browser.close()
    return problems + ["exception: " + e for e in errors]


def check_signin_link(base, headed):
    """The game's link asks "Sign in as X?" before anybody is signed in:
    CANCEL signs nobody in, SIGN IN does, a runner already in is not asked,
    another runner's link asks again."""
    from playwright.sync_api import sync_playwright
    problems, errors, tokens, codes = [], [], {}, []
    for runner, name in (("r-00000000000000c1", "Link one"), ("r-00000000000000c2", "Link two")):
        st, text = http(base, "POST", "/api/register", {"runner": runner, "name": name})
        if st != 200:
            return ["register %s: %d %s" % (name, st, text[:200])]
        tokens[name] = json.loads(text)["token"]

    with sync_playwright() as p:
        browser = launch(p, headed)
        page = browser.new_page()
        page.set_default_timeout(WAIT_PAGE * 1000)
        page.on("pageerror", lambda e: errors.append(str(e)))

        def follow(name):
            code = json.loads(http(base, "POST", "/api/runner/signin", token=tokens[name])[1])["code"]
            codes.append(code)
            page.goto("about:blank")   # a link that only changes the fragment loads nothing
            page.goto(base + "/signin#" + code)

        def expect(step, heading, signed_in):
            try:
                page.wait_for_function("t => (document.querySelector('#view h1') || {}).textContent === t", arg=heading)
            except Exception:
                problems.append("%s: no heading %r but %r" % (step, heading, page.text_content("#view")[:120]))
            who = page.evaluate("fetch('/api/me').then(r => r.json()).then(m => m.name)")
            if who != signed_in:
                problems.append("%s: signed in as %r, expected %r" % (step, who, signed_in))

        try:
            follow("Link one")
            expect("the link", "Sign in as Link one?", None)
            page.get_by_role("button", name="Cancel", exact=True).click()
            expect("CANCEL", "Sign in", None)
            follow("Link one")
            page.locator("#view").get_by_role("button", name="Sign in", exact=True).click()
            expect("SIGN IN", "Link one", "Link one")
            follow("Link one")
            expect("the same runner's link", "Link one", "Link one")
            follow("Link two")
            expect("another runner's link", "Sign in as Link two?", "Link one")
            http(base, "POST", "/api/signin", {"code": codes[-1]})   # spent elsewhere while the question is open
            page.locator("#view").get_by_role("button", name="Sign in", exact=True).click()
            expect("a link spent meanwhile", "Link one", "Link one")
            if "used or too old" not in page.locator("#view .error:not([hidden])").inner_text():
                problems.append("a link spent meanwhile: no message")
        except Exception as e:
            problems.append("did not run: " + str(e).splitlines()[0])
        browser.close()
    return problems + ["exception: " + e for e in errors]


def compare_problems(before, after, marked):
    """The failures of /compare's two videos: `before` / `after` = per video
    { time, state, seen } when both had started and seconds later, one of them
    having stalled in between; `marked` = the frames the page showed for A
    before and after one step forward."""
    out = []
    for name, b, a in zip("AB", before, after):
        sought = [c for c in a["seen"][len(b["seen"]):] if c["func"] == "seekTo"]
        if sought:
            out.append("video %s was sought %d time(s) while playing" % (name, len(sought)))
        if a["time"] - b["time"] < 2:
            out.append("video %s moved %.2f s in 6 s" % (name, a["time"] - b["time"]))
    # Lined up at their starts: A's at 10 s, B's at 20 s.
    apart = abs((after[0]["time"] - 10) - (after[1]["time"] - 20))
    if apart > 0.25:
        out.append("the videos are %.2f s apart after a stall" % apart)
    if marked[1] != marked[0] + 1:
        out.append("a step forward went from frame %d to %d" % tuple(marked))
    return out


def check_compare(base, headed):
    """Two stand-in videos on /compare, B stalling once: played together they
    end up together and neither is sought on the way (T-1480; the old page's
    seeks made the two chase each other)."""
    from playwright.sync_api import sync_playwright
    problems, console, errors = [], [], []
    with sync_playwright() as p:
        browser = launch(p, headed)
        page = browser.new_page()
        page.on("console", lambda m: console.append(m.text) if m.type == "error" else None)
        page.on("pageerror", lambda e: errors.append(str(e)))
        with open(PLAYER, encoding="utf-8") as f:
            html = f.read()
        page.route("https://www.youtube-nocookie.com/**", lambda r: r.fulfill(content_type="text/html", body=html))
        try:
            page.goto(base + "/compare?a=plays-fine0~60~10000&b=stalls-once~60~20000", timeout=WAIT_PAGE * 1000)

            def videos():
                return [f.evaluate("() => ({ ...place, seen })") for f in page.frames if "youtube-nocookie" in f.url]

            def until(what, ok, seconds=10):
                end = time.time() + seconds
                while time.time() < end:
                    if ok(videos()):
                        return
                    page.wait_for_timeout(100)
                raise RuntimeError(what)

            def frame():
                return int(page.locator(".cfacts dd b").first.evaluate("b => b.firstChild.data.replace(/ /g, '')"))
            page.wait_for_selector(".vid iframe >> nth=1")
            page.wait_for_timeout(500)
            until("the first frames did not show", lambda v: all(x["state"] == 2 and x["time"] >= 10 for x in v))
            page.keyboard.press("Space")
            until("the videos did not start together", lambda v: all(x["state"] == 1 for x in v))
            before = videos()
            page.wait_for_timeout(6000)
            after = videos()
            page.keyboard.press("Space")
            until("the videos did not pause", lambda v: all(x["state"] == 2 for x in v))
            page.wait_for_timeout(500)
            marked = [frame()]
            shown = int(videos()[0]["picture"] * 60)
            page.locator(".cfacts .steps button").nth(2).click()   # A: +1
            page.wait_for_timeout(500)
            marked.append(frame())
            problems = compare_problems(before, after, marked)
            if marked[0] != shown:
                problems.append("paused at frame %d with the picture of frame %d" % (marked[0], shown))
            # Paused, then the page shown again with an older picture up (a hidden page's): it is put right (T-1353).
            for f in page.frames:
                if "youtube-nocookie" in f.url:
                    f.evaluate("() => { picture = Math.max(0, picture - 0.3); }")
            page.evaluate("() => document.dispatchEvent(new Event('visibilitychange'))")
            page.wait_for_timeout(800)
            if int(videos()[0]["picture"] * 60) != frame() or videos()[0]["state"] != 2:
                problems.append("shown again while paused: frame %d, the picture of frame %d" % (frame(), int(videos()[0]["picture"] * 60)))
            # ... and a step while it draws again wins: one frame on, number and picture (checker, T-1353).
            was = frame()
            page.evaluate("() => document.dispatchEvent(new Event('visibilitychange'))")
            page.wait_for_timeout(180)
            page.locator(".cfacts .steps button").nth(2).click()   # A: +1
            page.wait_for_timeout(800)
            if frame() != was + 1 or int(videos()[0]["picture"] * 60) != was + 1:
                problems.append("stepped while drawing again: frame %d, then %d, the picture of frame %d" % (was, frame(), int(videos()[0]["picture"] * 60)))
            # Stepped while playing: the frame said is the one on screen.
            page.keyboard.press("Space")
            until("the videos did not play on", lambda v: all(x["state"] == 1 for x in v))
            # ... and stepped right after PLAY, before the player has answered it.
            for wait in (700, 30, 130, 200):
                page.wait_for_timeout(wait)
                for _ in range(3):
                    page.locator(".cfacts .steps button").nth(2).click()
                page.wait_for_timeout(100)   # drawn on the next frame
                said = frame()
                page.wait_for_timeout(900)
                shown = int(videos()[0]["time"] * 60)
                if said != shown or frame() != shown:
                    problems.append("stepped %d ms into playing: said frame %d, then %d, on screen %d" % (wait, said, frame(), shown))
                page.keyboard.press("Space")
            # Lined up at a split: the videos go there and the bar says so.
            page.goto(base + "/compare?a=plays-fine0~60~10000~~14000&b=stalls-once~60~20000~~25000&n=Cave", timeout=WAIT_PAGE * 1000)
            page.wait_for_selector(".vid iframe >> nth=1")
            page.wait_for_timeout(500)
            until("the videos of a split did not show", lambda v: all(x["state"] == 2 and x["time"] >= 10 for x in v))
            for pick, label, at in ((1, "From Cave", (14, 25)), (0, "From start", (10, 20))):
                page.locator("[aria-controls=from]").click()
                page.locator("#from button").nth(pick).click()
                page.wait_for_timeout(600)
                places, says = [x["time"] for x in videos()], page.text_content("[aria-controls=from]")
                if says != label or any(abs(p - want) > 0.05 for p, want in zip(places, at)):
                    problems.append("%s: the bar says %r, the videos stand at %s" % (label, says, places))
            # No starts yet, 60 and 30 fps: stepped together they keep their offset.
            page.goto(base + "/compare?a=plays-fine0~60&b=stalls-once~30", timeout=WAIT_PAGE * 1000)
            page.wait_for_selector(".vid iframe >> nth=1")
            page.wait_for_timeout(500)
            until("the first frames did not show again",
                  lambda v: all(x["state"] == 2 and any(c["func"] == "unMute" for c in x["seen"]) for x in v))
            for _ in range(20):
                page.keyboard.press(".")
            page.wait_for_timeout(500)
            frames = page.eval_on_selector_all(".cfacts dd:nth-of-type(1) b", "bs => bs.map(b => b.firstChild.data)")
            if frames != ["20", "10"]:
                problems.append("20 steps of both, 60 and 30 fps, went to frames %s, not 20 and 10" % " and ".join(frames))
            # Played to its end, one press of PLAY starts it over.
            page.goto(base + "/compare?a=ends-early0~60", timeout=WAIT_PAGE * 1000)
            page.wait_for_selector(".vid iframe")
            page.wait_for_timeout(500)
            until("the short video did not show", lambda v: v and v[0]["state"] == 2 and any(c["func"] == "unMute" for c in v[0]["seen"]))
            page.keyboard.press("Space")
            until("the short video did not end", lambda v: v[0]["state"] == 0)
            page.wait_for_timeout(300)
            page.keyboard.press("Space")
            until("an ended video did not play again on one press", lambda v: v[0]["state"] == 1 and v[0]["time"] > 0.5, 5)
        except Exception as e:
            problems.append("did not play: " + str(e).splitlines()[0])
        browser.close()
    return problems + page_problems(console, errors, [], [], set(), base)


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--no-build", action="store_true", help="use the existing Release build")
    ap.add_argument("--keep", action="store_true", help="keep the temp data folder and the site log")
    ap.add_argument("--headed", action="store_true", help="show the browser")
    a = ap.parse_args(argv)

    if not a.no_build:
        b = subprocess.run(["dotnet", "build", SITE, "-c", "Release", "--nologo", "-v", "q"],
                           stdin=subprocess.DEVNULL, timeout=600)
        if b.returncode != 0:
            print("FAIL: the site does not build")
            return 1

    tmp = tempfile.mkdtemp(prefix="forest-site-smoke-")
    port = free_port()
    base = "http://127.0.0.1:%d" % port
    log_path = os.path.join(tmp, "site.log")
    fails, results = [], []
    with open(log_path, "w", encoding="utf-8") as log:
        proc = start_site(port, os.path.join(tmp, "data"), log)
        try:
            err = wait_up(base, proc)
            if err:
                fails.append(err)
            else:
                attempt, fails = seed(base)
                if attempt:
                    fails += check_api(base, attempt)
                    fails += publish_board(base)
                    results = check_pages(base, attempt, a.headed)
                    results.append(("pages left early", check_leaving(base, attempt, a.headed)))
                    results.append(("/signin, the game's link", check_signin_link(base, a.headed)))
                    results.append(("/compare, playing", check_compare(base, a.headed)))
        finally:
            proc.terminate()
            try:
                proc.wait(timeout=15)
            except subprocess.TimeoutExpired:
                proc.kill()

    for path, problems in results:
        print(("ok    " if not problems else "FAIL  ") + path)
        for pr in problems:
            print("        " + pr)
    for f in fails:
        print("FAIL  " + f)
    bad = len(fails) + sum(1 for _, p in results if p)
    print("site smoke: %s (%d pages, %d failure(s))" % ("passed" if bad == 0 else "FAILED", len(results), bad))
    if bad:
        with open(log_path, encoding="utf-8", errors="replace") as f:
            print("--- site log (last 30 lines) ---\n" + "".join(f.readlines()[-30:]))
    if a.keep:
        print("kept: " + tmp)
    else:
        shutil.rmtree(tmp, ignore_errors=True)
    return 0 if bad == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
