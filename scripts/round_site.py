"""The local website of a round (scripts/play-round.py, T-2202): what a round with a SITE plays against.

A round's file may hold, beside NAME, FILES and STEPS:

    SITE = {"id": "[category] text", ...}    the categories; the site is ForestSite as built from this checkout
    BOARDS = {"id": fn(difficulty, view)}    boards answered here instead of by the site (rows no test run made)
    SPOTS = {"s-...": .foseg text}           run spots answered here (a community spot has its owner and its route on the site)
    ONLINE = {"s-...": name or (name, by)}   of SPOTS: these are in the list of Practice > ONLINE, after what the site itself lists

While it plays, a step may change what the game is answered: `r.site.spots[id]` = another text, `r.site.times[id]` = the
top times of a spot (`forest-board 1` text; None: the answer is 404), `r.site.runs[number]` = the file of a run on them, `r.site.down` = True (every answer is 503), `r.site.slow` = seconds
each answer about a spot or a run takes. A spot's start alone (`foseg?state=`, what WATCH fetches): `r.site.start_wait` = seconds
nothing of it comes, `r.site.start_over` = seconds it takes to arrive, a piece each second.

`Prepared` does the whole set-up around the game, which must be closed at both ends:
  - the site on a free port with an empty data folder, no way out to the internet; a small server before it that
    hands out BOARDS and passes everything else on (its address is the one the game gets);
  - the plugin's config: that address, no website token, no speedrun.com key, a window that can take any size
    (`Settings`, which every round uses, puts the file found back);
  - what the round leaves in the overlay's folder: files that are new go to the round's own folder, files that
    changed or went are written back; the runs waiting to be sent are out of the way meanwhile (`Queue`);
  - the local address out of the kept runners' file (scripts/runner-file.py).
"""
import importlib.util
import json
import re
import shutil
import subprocess
import sys
import tempfile
import threading
import time
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlparse

import e2e

HERE = Path(__file__).resolve().parent
NAME_KEPT, NAME_REPLACED = ".round-kept", ".round-replaced"       # after the config file's own name
COPY_UP_TO = 2 * 1024 * 1024    # a larger file (a replay, a savestate) is only watched for a change
GAME_CONFIG = {("Site", "Token"): "", ("Site", "TokenSite"): "", ("Site", "SpeedrunKey"): "", ("Site", "LinkedName"): "",
               ("Display", "BorderlessWindowed"): "false", ("Network", "RefreshAutomatically"): "true",
               ("Network", "CheckAtStartup"): "false"}      # a round with a site asks GitHub nothing; round 42 has a server of its own


def smoke():
    spec = importlib.util.spec_from_file_location("site_smoke", HERE / "site-smoke.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def with_values(text, values):
    """A BepInEx config text with `values` {(section, key): value} in it, everything else as it was."""
    left, out, section = dict(values), [], ""

    def rest():
        for key in [k for k in left if k[0] == section]:
            out.append("%s = %s" % (key[1], left.pop(key)))
    for line in text.splitlines():
        head = re.match(r"\s*\[(.+)\]\s*$", line)
        if head:
            rest()
            section = head.group(1)
        key = (section, line.split("=", 1)[0].strip())
        if "=" in line and not line.lstrip().startswith("#") and key in left:
            line = "%s = %s" % (key[1], left.pop(key))
        out.append(line)
    rest()
    for section in sorted({k[0] for k in left}):
        out.append("[%s]" % section)
        rest()
    return "\n".join(out) + "\n"


class Before(BaseHTTPRequestHandler):
    """Before the site: BOARDS and SPOTS from here, the rest passed on."""
    protocol_version = "HTTP/1.1"
    site, boards, spots, online, asked, owner = "", {}, {}, {}, None, None

    def forward(self, body):
        """(status, body, headers) as the site itself answers; None when it is being closed."""
        req = urllib.request.Request(self.site + self.path, data=body, method=self.command)
        for k, v in self.headers.items():
            if k.lower() not in ("host", "content-length", "connection", "expect"):
                req.add_header(k, v)
        try:
            got = OPENER.open(req, timeout=60)
        except urllib.error.HTTPError as e:
            got = e
        except OSError:
            return None
        return got.getcode(), got.read(), [(k, v) for k, v in got.headers.items()
                                           if k.lower() not in ("transfer-encoding", "content-length", "connection", "date", "server")]

    def go(self):
        size = int(self.headers.get("Content-Length") or 0)
        body = self.rfile.read(size) if size else None
        url = urlparse(self.path)
        q, part = parse_qs(url.query), url.path.split("/")
        text = [("Content-Type", "text/plain; charset=utf-8")]
        if self.owner.slow and re.match(r"/api/(spots|runs)/", url.path):
            time.sleep(self.owner.slow)
        start = re.fullmatch(r"/api/spots/[^/]+/foseg", url.path) and "state" in q
        if start and self.owner.start_wait:
            time.sleep(self.owner.start_wait)
        if self.owner.down:
            answer = 503, b"down for the round", text
        elif self.command == "GET" and re.fullmatch(r"/api/categories/[^/]+/board\.txt", url.path) and part[3] in self.boards:
            answer = 200, self.boards[part[3]](q.get("difficulty", [""])[0], q.get("view", ["top"])[0]).encode(), text
        elif self.command == "GET" and re.fullmatch(r"/api/spots/[^/]+/foseg", url.path) and part[3] in self.spots:
            answer = 200, self.spots[part[3]].encode(), text
        elif self.command == "GET" and re.fullmatch(r"/api/spots/[^/]+/[^/]+/board\.txt", url.path) and part[3] in self.owner.times:
            top = self.owner.times[part[3]]
            answer = (404, b"no such board", text) if top is None else (200, top.encode(), text)
        elif self.command == "GET" and re.fullmatch(r"/api/runs/\d+/file", url.path) and int(part[3]) in self.owner.runs:
            answer = 200, self.owner.runs[int(part[3])], [("Content-Type", "application/octet-stream")]
        else:
            answer = self.forward(body)
            if answer and answer[0] == 200 and self.command == "GET" and url.path == "/api/spots.txt" and self.online:
                rows = ""
                for sid, name in self.online.items():
                    name, by = name if isinstance(name, tuple) else (name, "Tester")
                    rows += "spot|%s|1|12.5|%s|%s\nowner|%s|r-00000000000000aa\nversion|%s|1\n" % (sid, by, name, sid, sid)
                answer = 200, answer[1] + rows.encode(), text
        if not answer:
            self.close_connection = True
            return
        code, data, heads = answer
        if self.asked is not None:
            self.asked.append("%s %s %d" % (self.command, url.path, code))
        self.send_response(code)
        for k, v in heads:
            self.send_header(k, v)
        if code != 304:
            self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        if code != 304 and self.command != "HEAD":
            try:
                self.send(data, self.owner.start_over if start else 0)
            except OSError:   # the game gave the answer up
                self.close_connection = True

    def send(self, data, seconds):
        """The body at once, or in a piece each second."""
        size = -(-len(data) // max(1, int(seconds))) or 1
        for at in range(0, len(data), size):
            if at:
                time.sleep(1)
            self.wfile.write(data[at:at + size])
            self.wfile.flush()

    do_GET = do_POST = do_PUT = do_HEAD = do_DELETE = do_PATCH = go

    def log_message(self, *a):
        pass


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a):
        return None


OPENER = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect)


class Site:
    """ForestSite with its categories. `url` is the game's; `asked` each request as "GET /path 200"."""

    def __init__(self, categories, boards=None, build=True, spots=None, online=None):
        self.s, self.asked = smoke(), []
        self.spots, self.times, self.runs, self.slow, self.down = dict(spots or {}), {}, {}, 0, False
        self.start_wait = self.start_over = 0
        if build:
            r = subprocess.run(["dotnet", "build", str(Path(self.s.SITE) / "ForestSite.csproj"), "-c", "Release", "-v", "q", "--nologo"],
                               capture_output=True, text=True, encoding="utf-8", errors="replace")
            print(r.stdout + r.stderr, flush=True)
            if r.returncode != 0:
                raise e2e.Abort("the local site did not build: see the log")
        self.data = tempfile.mkdtemp(prefix="forest-round-site-")
        self.out = open(Path(self.data) / "site.log", "w", encoding="utf-8")
        port = self.s.free_port()
        self.base = "http://127.0.0.1:%d" % port
        env = self.s.site_env
        dead = "http://127.0.0.1:9"   # nothing it does by itself leaves this computer
        self.s.site_env = lambda d: dict(env(d), HTTPS_PROXY=dead, HTTP_PROXY=dead, NO_PROXY="127.0.0.1,localhost")
        self.process, self.server = self.s.start_site(port, self.data, self.out), None
        try:
            why = self.s.wait_up(self.base, self.process)
            if why:
                raise e2e.Abort("the local site: " + why)
            for cid, text in categories.items():
                self.category(cid, text)
            handler = type("BeforeThis", (Before,), {"site": self.base, "boards": dict(boards or {}), "spots": self.spots, "online": dict(online or {}),
                                                      "asked": self.asked, "owner": self})
            self.server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
            self.server.daemon_threads = True
            threading.Thread(target=self.server.serve_forever, daemon=True).start()
        except BaseException:
            self.stop()
            raise
        self.url = "http://127.0.0.1:%d" % self.server.server_address[1]

    def category(self, cid, text):
        code, said = self.http("PUT", "/api/admin/categories/" + cid, "[category]\nid = %s\n%s\n" % (cid, text.strip()), admin=True)
        if code != 200:
            raise e2e.Abort("the local site refused the category %s: %d %s" % (cid, code, said[:200]))

    def http(self, method, path, body=None, admin=False):
        """(status, text) from the site itself; admin = as its owner."""
        return self.s.http(self.base, method, path, body, ctype="text/plain", admin=self.s.ADMIN if admin else None)

    def json(self, path, admin=False):
        code, text = self.http("GET", path, admin=admin)
        if code != 200:
            raise e2e.Fail("the local site answered %d to %s" % (code, path))
        return json.loads(text)

    def stop(self):
        if self.server:
            self.server.shutdown()
            self.server.server_close()
        self.process.terminate()
        try:
            self.process.wait(10)
        except subprocess.TimeoutExpired:
            self.process.kill()
            self.process.wait(10)
        self.out.close()
        shutil.rmtree(self.data, ignore_errors=True)


class Folder:
    """The overlay's folder as found: compared and put back at the end. The bridge's own files don't count."""

    def __init__(self, root, copies):
        self.root, self.copies = root, copies
        self.found = {p: self.stamp(p) for p in self.files()}
        for p in self.found:
            if p.stat().st_size <= COPY_UP_TO:
                to = copies / p.relative_to(root)
                to.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(p, to)

    def files(self):
        return [p for p in self.root.rglob("*") if p.is_file() and e2e.BRIDGE not in p.parents]

    @staticmethod
    def stamp(p):
        s = p.stat()
        return s.st_size, s.st_mtime_ns

    def put_back(self, left):
        """New files to `left`; the others as they were. Returns what could not be."""
        problems, new, back = [], 0, 0
        for p in self.files():
            if p not in self.found:
                to = left / p.relative_to(self.root)
                to.parent.mkdir(parents=True, exist_ok=True)
                shutil.move(str(p), str(to))
                new += 1
        for p, stamp in self.found.items():
            if p.exists() and self.stamp(p) == stamp:
                continue
            copy = self.copies / p.relative_to(self.root)
            if not copy.exists():
                problems.append("%s changed and was too large to copy before" % p.relative_to(self.root))
                continue
            p.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(copy, p)
            back += 1
        print("overlay folder: %d new file(s) moved to %s, %d put back" % (new, left, back), flush=True)
        return problems


class Queue:
    """What waits to be sent to the website (the overlay's uploads folder, runs and attempts: the plugin sends whatever lies
    there to the address it has). The tester's own stands beside the config while a round has its own site. `Settings.back` puts
    it back before the real address, only with the game closed, so neither goes to the wrong site, whatever ended the round."""

    def __init__(self):
        self.uploads, self.kept = e2e.CONFIG / "uploads", e2e.CFG.with_name(e2e.CFG.name + NAME_KEPT + "-uploads")

    def away(self):
        return self.kept.is_dir()

    def aside(self):
        if self.uploads.is_dir():
            self.uploads.rename(self.kept)
        else:
            self.kept.mkdir()

    def back(self):
        """The folder that now holds what the round had not sent, None when it left nothing."""
        cut = None
        if not self.away():
            return cut
        if self.uploads.is_dir():
            if any(p.is_file() for p in self.uploads.rglob("*")):
                n = 1
                while cut is None or cut.exists():
                    cut, n = e2e.CFG.with_name("%s.round-not-sent-%d" % (e2e.CFG.name, n)), n + 1
                self.uploads.rename(cut)
            else:
                shutil.rmtree(self.uploads)
        self.kept.rename(self.uploads)
        return cut


class Settings:
    """The plugin's config file and its HUD profiles (at a start the profile in use is put over the config, so an option
    changed in a round comes back with it), copied before a round's first change and written back when the game is closed.
    A copy a killed round left is the older truth: it goes back first. No value is ever printed."""

    def __init__(self, closed, say):
        self.kept, self.say = e2e.CFG.with_name(e2e.CFG.name + NAME_KEPT), say
        self.hud, self.kept_hud = e2e.CONFIG / "hud", e2e.CFG.with_name(e2e.CFG.name + NAME_KEPT + "-hud")
        self.queue = Queue()
        if self.queue.away() and closed and not self.kept.exists():
            self.back(True)
        if self.kept.exists() and closed:
            self.back(True)
            say("a round before this one was cut off: its settings file is back as it was (what it replaced: %s)" % (e2e.CFG.name + NAME_REPLACED))
        if self.kept.exists():
            say("a round before this one was cut off: the settings file it kept goes back once a round starts with the game closed")
        elif e2e.CFG.exists():
            shutil.rmtree(self.kept_hud, ignore_errors=True)
            if self.hud.is_dir():
                shutil.copytree(self.hud, self.kept_hud)
            self.kept.write_bytes(e2e.CFG.read_bytes())   # last: with it the copy is whole

    @staticmethod
    def _files(folder):
        return {p.relative_to(folder): p.read_bytes() for p in folder.rglob("*") if p.is_file()}

    def back(self, closed):
        """The problems. With the game open the file would be written over, so the copy waits when a value differs."""
        if self.queue.away():
            if not closed:
                return ["the round's website is still the game's address and the game is open: the settings and the runs waiting " +
                        "to be sent go back when the next round starts with it closed"]
            cut = self.queue.back()   # first: with the settings back the address is the real site's again
            if cut:
                self.say("runs a round had not sent to its own website are in %s, out of the queue" % cut.name)
        if not self.kept.exists():
            return []
        found, now = self.kept.read_bytes(), e2e.CFG.read_bytes() if e2e.CFG.exists() else b""
        same = not e2e.config_changes(found.decode("utf-8-sig"), now.decode("utf-8-sig"))
        hud = self.kept_hud.is_dir() and (not self.hud.is_dir() or self._files(self.kept_hud) != self._files(self.hud))
        if not closed and (hud or not same):
            return ["the settings are not as found and the game is open: they go back when the next round starts with it closed"]
        if closed and found != now:
            if not same:
                e2e.CFG.with_name(e2e.CFG.name + NAME_REPLACED).write_bytes(now)
            e2e.CFG.write_bytes(found)
        if hud:
            aside = e2e.CFG.with_name(e2e.CFG.name + NAME_REPLACED + "-hud")
            shutil.rmtree(aside, ignore_errors=True)
            if self.hud.is_dir():
                shutil.move(str(self.hud), str(aside))
            shutil.copytree(self.kept_hud, self.hud)
        self.kept.unlink()
        shutil.rmtree(self.kept_hud, ignore_errors=True)
        return []


class Prepared:
    """Everything around the game for a round with a SITE; `close()` with the game closed returns the problems."""

    def __init__(self, mod, folder):
        self.folder = folder
        self.site = Site(mod.SITE, getattr(mod, "BOARDS", None), spots=getattr(mod, "SPOTS", None), online=getattr(mod, "ONLINE", None))
        try:
            Queue().aside()   # Settings.back puts it back
            self.files = Folder(e2e.CONFIG, folder / "found")
            raw = e2e.CFG.read_bytes()   # Settings holds the copy
            values = dict(GAME_CONFIG)
            values[("Site", "Url")] = self.site.url
            e2e.CFG.write_text(with_values(raw.decode("utf-8-sig"), values), encoding="utf-8")
        except BaseException:
            self.site.stop()
            raise

    def close(self):
        problems = []
        for what, do in (("the overlay's folder", self._files), ("the kept runners", self._runner), ("the local site", self._site)):
            try:
                problems += do() or []
            except Exception as e:   # said; the next one is put back all the same
                problems.append("%s: %s: %s" % (what, type(e).__name__, e))
        return problems

    def _files(self):
        problems = self.files.put_back(self.folder / "left")
        if not problems:
            shutil.rmtree(self.folder / "found", ignore_errors=True)
        return problems

    def _runner(self):
        r = subprocess.run([sys.executable, str(HERE / "runner-file.py"), "remove", self.site.url], capture_output=True, text=True)
        print("runner-file: %s" % (r.stdout + r.stderr).strip(), flush=True)   # 1 = it held no such line

    def _site(self):
        print("asked of the site:\n  " + "\n  ".join(self.site.asked[-400:]), flush=True)
        self.site.stop()
