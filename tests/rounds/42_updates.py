"""Round 42 of the test plan (final-test-plan.md): the Updates page in every state, against a stand-in for GitHub's releases
that the round runs on this PC (Dev build: UpdateChecker.BaseOverride; laid out as src/Data/UpdateUrls.cs says). The game
never asks GitHub: a round's config checks nothing at a start (round_site.GAME_CONFIG), and the address stays the round's own until the game closes. What it downloads is the plugin that runs
already, so a file left behind by a crash would install the same version; the round deletes it. By hand and not here: the
switch and the restart themselves (T-0606, T-0990, T-1750), a game with ModAPI (T-1387). Played by scripts/play-round.py."""
import hashlib
import json
import re
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import e2e
import round_site

NAME = "Updates"
FILES = "both"
START = "title"
SITE = {}
RUN, PACK, SUMS = "ForestOverlay.dll", "ForestOverlay.Practice.dll", "SHA256SUMS.txt"
SLOW = 40.0       # seconds the slow download takes: past the 30 s that once ended it (T-1387)
OK = "- Changed: The option menus use crisp arrows and a WINDOW MODE row.\n- Fixed: Closing the overlay with F2 while the Options page is open no longer draws the pause menu over it.\n- Fixed: Overlay values such as Speed no longer draw over the Options page.\n"
NEW = "- New: The 100% tab shows everything the category asks for on one screen.\n- New: Hold a key in a run to see what is still missing.\n- Changed: Deaths is a page of Settings.\n- Fixed: A 100% run no longer ends before the nature guide is complete.\n"
LONG = NEW.replace("- Fixed", "- Changed: The Inventory tab is gone: track an item as a value in Edit HUD.\n- Fixed") + "- Fixed: The timer keeps its place after a resolution change.\n"


# how build.yml closes a release's notes: they begin without a heading, and the page stops at this one
CLOSING = "\n### SHA-256\n\n```\n%s  ForestOverlay.dll\n```\n" % ("0" * 64)


class Releases:
    """One release, as the round sets it. `asked`: the paths the game asked for, in order."""

    def __init__(self, files):
        self.files, self.asked, self.lock = files, [], threading.Lock()
        self.offer("0.0.1", "")
        self.server = ThreadingHTTPServer(("127.0.0.1", 0), self.handler())
        self.server.daemon_threads = True
        self.base = "http://127.0.0.1:%d" % self.server.server_address[1]
        threading.Thread(target=self.server.serve_forever, daemon=True).start()

    def offer(self, version, notes, dll=True, wait=0.0, seconds=0.0, pack_seconds=0.0, cut=False, wrong=False, missing=False):
        """`wait` before the check is answered; `seconds` the plugin's download takes, `pack_seconds` the practice file's;
        `cut`: the line breaks half way; `wrong`: the hash list is another file's; `missing`: listed, but 404."""
        self.now = dict(version=version, notes=notes, dll=dll, wait=wait, seconds=seconds, pack_seconds=pack_seconds, cut=cut, wrong=wrong, missing=missing)

    def release(self):
        n = self.now
        names = ([RUN, PACK] if n["dll"] else []) + [SUMS]
        return {"tag_name": "v" + n["version"], "name": "v" + n["version"], "prerelease": True, "body": "\n%s%s" % (n["notes"], CLOSING) if n["notes"] else "",
                "assets": [{"name": a, "state": "uploaded", "browser_download_url": "%s/releases/download/v%s/%s" % (self.base, n["version"], a)} for a in names]}

    def handler(self):
        s = self

        class Handler(BaseHTTPRequestHandler):
            def log_message(self, *a):
                pass

            def answer(self, code, body, seconds=0.0, cut=False):
                self.send_response(code)
                self.send_header("Content-Length", str(len(body)))
                self.send_header("Connection", "close")
                self.end_headers()
                body = body[:len(body) // 2] if cut else body
                step = max(1, len(body) // 100 if seconds else len(body))
                for i in range(0, len(body), step):
                    self.wfile.write(body[i:i + step])
                    time.sleep(seconds / 100)

            def do_GET(self):
                with s.lock:
                    s.asked.append(self.path)
                n, name = s.now, self.path.rsplit("/", 1)[-1]
                try:
                    if self.path == "/releases/latest" or self.path.startswith("/releases?"):
                        time.sleep(n["wait"])
                        one = s.release()
                        return self.answer(200, json.dumps(one if "?" not in self.path else [one]).encode("utf-8"))
                    if name == SUMS:
                        return self.answer(200, "".join("%s  %s\n" % (hashlib.sha256(b"another" if n["wrong"] else data).hexdigest(), a) for a, data in s.files.items()).encode("ascii"))
                    if name in s.files and n["dll"] and not n["missing"]:
                        return self.answer(200, s.files[name], n["seconds"] if name == RUN else n["pack_seconds"], n["cut"] and name == RUN)
                    self.answer(404, b"Not Found")
                except (ConnectionError, OSError):
                    pass   # the game hung up

        return Handler


def pages(r):
    return r.shared("pages")


def get(r, field):
    return r.g.get(e2e.PLUGIN, r.g.mod("update") + "." + field).strip('"')


def line(r):
    """[the version, the tag, the action, the grey reason] as the page has them."""
    return [get(r, f + ".text") for f in ("_headline", "_tagText", "_actionText", "_reasonText")]


def act(r):
    """What ENTER on the page does. Never the restart: that would close the game."""
    if get(r, "_line.Action") == "Restart":
        r.stop("the page offers RESTART TO INSTALL, which is not pressed here")
    r.g.run('call %s %s.DoAction "round 42"' % (e2e.PLUGIN, r.g.mod("update")))


def pending():
    return [e2e.GAME_ROOT / "BepInEx" / "plugins" / (n + ".pending") for n in (RUN, PACK)]


def ready(r):
    """The stand-in, the game sent to it, the page open. The address is not taken back: it ends with the game."""
    if any(p.exists() for p in pending()):
        r.stop("an update waits to be installed in this game (a .pending file beside the plugin): start it once first")
    if not hasattr(r, "releases"):
        r.releases = Releases({n: (e2e.GAME_ROOT / "BepInEx" / "plugins" / n).read_bytes() for n in (RUN, PACK)})
    to(r, r.releases.base)
    r.window(*pages(r).BIG)
    pages(r).typed(r, "open updates")
    return r.releases


def to(r, base):
    r.g.run("set %s %s._checker.BaseOverride %s" % (e2e.PLUGIN, r.g.mod("update"), base))
    if get(r, "_checker.BaseOverride") != base:
        r.stop("the update requests can't be sent to %s, so nothing is asked: is this a Dev build?" % base)


def check(r, wait=True):
    """CHECK FOR UPDATES, whatever the page offered before."""
    r.g.run("set %s %s._checker.State Idle" % (e2e.PLUGIN, r.g.mod("update")), "wait 0.3")
    if get(r, "_line.Action") != "Check":
        r.stop("the page offers %s, not CHECK FOR UPDATES" % (get(r, "_line.Action") or "nothing"))
    act(r)
    if wait:
        tag(r, lambda t: t not in ("CHECKING", "NOT CHECKED"), "an answer to the check", 20)


def tag(r, holds, what, seconds):
    r.until(what, lambda: holds(get(r, "_tagText.text")), seconds)
    r.g.run("wait 0.3")


def shown(r, name, mock, here):
    """The page as it is, measured, beside its mock."""
    m = pages(r)
    frame = m.take(r, name)
    m.judge(r, name, frame, here, m.M.read(m.MOCKS / (mock + ".tsv")) if mock else None)
    if mock:
        m.with_mock(r, mock, name, frame, here)
    else:
        r.look(here, name)
    return frame


def states(r):
    s, m, own = ready(r), pages(r), e2e.expected_version()
    for name, mock, what, version, notes, want in (
            ("ok", "updates-ok", "no newer version", own, OK, ["V" + own, "UP TO DATE", "CHECK FOR UPDATES", ""]),
            ("new", "updates-new", "a newer version", "0.99.1", NEW, ["V0.99.1", "AVAILABLE", "UPDATE", ""])):
        s.offer(version, notes)
        check(r)
        r.read("%s: the version, the tag, the action, the grey line" % what, want, line(r), lambda v, w=want: v == w)
        shown(r, name, mock, "the page with " + what)
    r.window(*m.NARROW)
    shown(r, "new-1024", None, "the same page at 1024x768: the action under the version, the notes beside them, nothing cut")
    r.window(*m.BIG)

    s.offer("0.99.2", LONG * 4)
    check(r)
    shown(r, "long", "updates-long", "a long changelog, its bar at the right")
    at = "%s._notes" % r.g.mod("update")
    r.g.run("call %s %s.Step 99" % (e2e.PLUGIN, at), "wait 0.4")
    r.read("a long changelog scrolled to its end: the first line shown, the last it can be", "the same, above 0", [int(get(r, "_notes.First")), int(get(r, "_notes.MaxFirst"))], lambda v: v[0] == v[1] > 0)
    shown(r, "long-end", None, "its end: the last line whole, no line cut at the top, New / Changed / Fixed in one column")

    for name, what, version in (("none-new", "a newer version", "0.99.3"), ("none-own", "this version", own)):
        s.offer(version, "")
        check(r)
        r.read("%s without notes: which texts are missing" % what, "none", m.says(shown(r, name, None, "%s without notes: the right side says so in one line" % what), "No changelog"), lambda v: v == [])

    s.offer(own, OK, wait=5.0)
    check(r, wait=False)
    r.g.run("wait 1")
    r.read("a slow answer to the check: the tag, the action", "CHECKING, none", line(r)[1:3], lambda v: v == ["CHECKING", ""])
    shown(r, "checking", None, "while it checks: the tag alone, no action")
    tag(r, lambda t: t == "UP TO DATE", "the slow answer", 20)

    to(r, "http://127.0.0.1:9")   # nothing listens there
    check(r, wait=False)
    r.g.run("wait 0.3")
    tag(r, lambda t: t != "CHECKING", "the check to give up", 60)
    r.read("no connection: the version, the tag, the action, the grey line", "this one, NOT CHECKED, CHECK FOR UPDATES, No connection", line(r),
           lambda v: v == ["V" + own, "NOT CHECKED", "CHECK FOR UPDATES", "No connection"])
    shown(r, "err", "updates-err", "the page without a connection")
    to(r, s.base)
    check(r)
    r.read("connected again, checked again: the tag", "UP TO DATE", line(r)[1], lambda v: v == "UP TO DATE")


def staged(r):
    """Which of the two files wait to be installed, and are what was served."""
    return [p.name for p in pending() if p.exists() and p.read_bytes() == r.releases.files[p.name[:-len(".pending")]]]


BOTH = [RUN + ".pending", PACK + ".pending"]


def download(r, version, **how):
    r.releases.offer(version, NEW, **how)
    check(r)
    if line(r)[1:3] != ["AVAILABLE", "UPDATE"]:
        r.stop("v%s is not offered: %s" % (version, ", ".join(line(r))))
    act(r)
    r.g.run("wait 0.5")


def downloads(r):
    s = ready(r)
    try:
        slow(r, s)
        broken(r, s)
        waiting(r, s)
    finally:
        # a download that still runs would write its file after this: let it end
        try:
            r.until("the last download to end", lambda: get(r, "_tagText.text") not in ("DOWNLOADING", "CHECKING"), 70)
        finally:
            s.offer(e2e.expected_version(), OK)
            try:
                check(r)     # ends the page's own next try too, which would write the files again
            finally:
                e2e.remove(pending())
    r.read("the round's downloads deleted, checked again: the tag, the files left", "UP TO DATE, none", [line(r)[1], len([p for p in pending() if p.exists()])], lambda v: v == ["UP TO DATE", 0])


def slow(r, s):
    began = time.time()
    download(r, "0.99.11", seconds=SLOW, pack_seconds=8)
    r.until("33 s of the slow download", lambda: time.time() - began > 33 or get(r, "_tagText.text") != "DOWNLOADING", 40)
    r.read("a download of %d s, past 33 s: the tag, the bar" % SLOW, "DOWNLOADING, 0.5 to 1", [get(r, "_tagText.text"), float(get(r, "_checker.Progress"))], lambda v: v[0] == "DOWNLOADING" and 0.5 < v[1] < 1)
    shown(r, "dl", "updates-dl", "a download under way: the bar where the action was")
    r.until("the practice file asked for", lambda: any(p.endswith(PACK) for p in s.asked), 40)
    r.g.run("wait 0.5")
    r.read("the run file is there, the practice file still comes: the tag, the action", "DOWNLOADING, none: no restart is offered yet", line(r)[1:3], lambda v: v == ["DOWNLOADING", ""])
    tag(r, lambda t: t != "DOWNLOADING", "the end of the slow download", 40)
    r.read("its end: the version, the tag, the action, the grey line", "V0.99.11, DOWNLOADED, RESTART TO INSTALL", line(r), lambda v: v == ["V0.99.11", "DOWNLOADED", "RESTART TO INSTALL", ""])
    r.read("the files that wait beside the plugin, byte for byte what was served", "both", staged(r), lambda v: v == BOTH)
    shown(r, "ready", "updates-ready", "downloaded")
    e2e.remove(pending())


def broken(r, s):
    download(r, "0.99.12", cut=True)
    tag(r, lambda t: t != "DOWNLOADING", "the end of the cut download", 60)
    r.read("a line that breaks half way: the version, the tag, the action, the grey line", "V0.99.12, NOT INSTALLED, TRY AGAIN, a reason", line(r), lambda v: v[:3] == ["V0.99.12", "NOT INSTALLED", "TRY AGAIN"] and v[3])
    r.read("the files that wait after it", "none", [p.name for p in pending() if p.exists()], lambda v: v == [])
    s.offer("0.99.12", NEW)
    act(r)
    r.g.run("wait 0.5")
    tag(r, lambda t: t != "DOWNLOADING", "the end of the second try", 60)
    r.read("TRY AGAIN with the line whole: the tag, the files that wait", "DOWNLOADED, both", [line(r)[1], staged(r)], lambda v: v == ["DOWNLOADED", BOTH])
    e2e.remove(pending())

    download(r, "0.99.13", wrong=True)
    tag(r, lambda t: t != "DOWNLOADING", "the end of the wrong download", 60)
    r.read("a file that is not the release's: the version, the tag, the action, the grey line", "V0.99.13, NOT INSTALLED, TRY AGAIN, The download does not match the release", line(r),
           lambda v: v == ["V0.99.13", "NOT INSTALLED", "TRY AGAIN", "The download does not match the release"])
    r.read("the files that wait after it", "none", [p.name for p in pending() if p.exists()], lambda v: v == [])
    frame = shown(r, "fail", "updates-fail", "a download that failed: the tag red, the reason in one grey line")
    r.read("NOT INSTALLED's colour (red, green, blue)", "red", next((t[0].color for t in frame.texts() if t[0].text == "NOT INSTALLED"), None), lambda v: v[0] > 200 and v[1] < 120 and v[2] < 120)


def waiting(r, s):
    s.offer("0.99.14", NEW, dll=False)
    check(r)
    r.read("a release whose file is not there yet: the version, the tag, the action, the grey line", "V0.99.14, WAITING, none, still being published", line(r),
           lambda v: v[:3] == ["V0.99.14", "WAITING", ""] and v[3].startswith("Still being published"))
    shown(r, "waiting", None, "a release still being published: a grey tag and one grey line")
    s.offer("0.99.14", NEW)
    since = time.time()
    tag(r, lambda t: t != "WAITING", "the page to look again by itself", 90)
    r.read("the file is there now, nothing pressed: the tag, after how many s", "AVAILABLE, within 75", [line(r)[1], round(time.time() - since)], lambda v: v[0] == "AVAILABLE" and v[1] <= 75)

    download(r, "0.99.15", missing=True)
    tag(r, lambda t: t != "DOWNLOADING", "the answer 404", 30)
    r.read("a file that is listed and not served yet: the tag, the action", "WAITING, TRY AGAIN", line(r)[1:3], lambda v: v == ["WAITING", "TRY AGAIN"])
    s.offer("0.99.15", NEW)
    tag(r, lambda t: t == "DOWNLOADED", "the download to try again by itself", 60)
    r.read("served now, nothing pressed: the files that wait", "both", staged(r), lambda v: v == BOTH)


def switch(r):
    s, m = ready(r), pages(r)
    s.offer(e2e.expected_version(), OK)
    check(r)
    r.undo("call %s %s.CloseSwitch \"round 42\"" % (e2e.PLUGIN, r.g.mod("update")))
    r.g.run("call %s %s.OpenSwitch" % (e2e.PLUGIN, r.g.mod("update")), "wait 0.4")
    frame = shown(r, "switch", "updates-switch", "the box that asks before the tool is switched, the page behind it shaded")
    r.read("the box: how wide it is, in px", "640, as the mock", sorted({round(x.ink[2]) for x in frame.rows if x.kind == "fill" and 100 < x.ink[3] < 500 and 400 < x.ink[2] < 900}), lambda v: v == [640])
    missing = m.says(frame, "Switch to the run tool", "The game restarts", "BACK", "RESTART")
    r.read("which of its words are missing", "none", missing, lambda v: v == [])
    r.window(*m.NARROW)
    shown(r, "switch-1024", None, "the box at 1024x768: whole on the screen, nothing cut")
    r.by_hand("ENTER in this box, Steam closed and Steam open: one game, no console window, the run tool (T-0606, T-0990: session 12)")


def at_start(r):
    s = ready(r)
    s.offer("0.99.21", NEW)
    r.g.run("tab close")
    del s.asked[:]
    r.restart_game(lambda: e2e.CFG.write_text(round_site.with_values(e2e.CFG.read_text(encoding="utf-8-sig"),
                   {("Network", "DevUpdateBaseUrl"): s.base, ("Network", "CheckAtStartup"): "true", ("Network", "TestVersions"): "false"}), encoding="utf-8"))
    r.g.run("wait 3")
    r.flush()
    said = re.findall(r"Update check: Dev override - update requests go to (\S+)", e2e.LOG.read_text(encoding="utf-8", errors="replace"))
    r.read("a start with the address in the config: the log names it", "once, " + s.base, said, lambda v: v == [s.base])
    r.read("what that start asked for", "/releases/latest, once", list(s.asked), lambda v: v == ["/releases/latest"])
    r.read("the tag and the action", "AVAILABLE, UPDATE", line(r)[1:3], lambda v: v == ["AVAILABLE", "UPDATE"])
    r.look("the title, nothing pressed: Updates has opened by itself with the new version, one notice says so", r.shot("start"))


STEPS = [
    ("1", "the page's states beside its mock", ["T-0760", "T-0811"], states, False),
    ("2", "downloads: slow, cut, wrong, not there yet", ["T-0760", "T-1387"], downloads, False),
    ("3", "the box that switches the tool", ["T-0907", "T-0990"], switch, False),
    ("4", "a start that checks", ["T-0864"], at_start, False),
]
LEFT = {"T-1387": "ModAPI, an update while a run is going, and the site's installer after a download: by hand", "T-0990": "ENTER in the box: by hand"}
