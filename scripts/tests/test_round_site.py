"""Tests for scripts/round_site.py without the site itself (the site needs a build): the config text, the overlay's
folder as found, the boards handed out before the site.

    python scripts/tests/test_round_site.py
"""
import contextlib
import io
import os
import sys
import shutil
import tempfile
import threading
import types
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from unittest import mock

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import round_site as R  # noqa: E402


class Config(unittest.TestCase):
    def test_only_the_named_values_change(self):
        text = "[Site]\n# Token = a comment\nToken = secret\nUrl = https://live\n\n[Runs]\nToken = other\n"
        got = R.with_values(text, {("Site", "Token"): "", ("Site", "Url"): "http://127.0.0.1:1", ("Runs", "New"): "1", ("Net", "A"): "b"})
        self.assertEqual(got, "[Site]\n# Token = a comment\nToken = \nUrl = http://127.0.0.1:1\n\n[Runs]\nToken = other\nNew = 1\n[Net]\nA = b\n")


class OverlayFolder(unittest.TestCase):
    def test_it_comes_back_as_found(self):
        with tempfile.TemporaryDirectory() as tmp, mock.patch.object(R.e2e, "BRIDGE", Path(tmp) / "own" / "bridge"):
            own = Path(tmp) / "own"
            (own / "bridge").mkdir(parents=True)
            for name in ("same", "changed", "gone"):
                (own / name).write_text(name)
            f = R.Folder(own, Path(tmp) / "copies")
            (own / "changed").write_text("by the round")
            (own / "gone").unlink()
            (own / "new").write_text("by the round")
            (own / "bridge" / "out").write_text("the bridge's")
            with contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(f.put_back(Path(tmp) / "left"), [])
            self.assertEqual({p.name: p.read_text() for p in own.iterdir() if p.is_file()}, {n: n for n in ("same", "changed", "gone")})
            self.assertEqual((Path(tmp) / "left" / "new").read_text(), "by the round")


class WaitingRuns(unittest.TestCase):
    """What waits to be sent: neither the tester's to the round's site nor the round's to the real one, however a round ends."""

    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.own, self.cfg, self.folder = self.root / "own", self.root / "plugin.cfg", self.root / "round"
        self.uploads = self.own / "uploads"
        self.write("mine", b"m" * (R.COPY_UP_TO + 1))
        self.cfg.write_text("[Site]\nUrl = https://live\nToken = t\n", encoding="utf-8")
        for name, value in (("CONFIG", self.own), ("CFG", self.cfg), ("BRIDGE", self.own / "bridge")):
            patch = mock.patch.object(R.e2e, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        site = mock.patch.object(R, "Site", lambda *a, **k: types.SimpleNamespace(url="http://127.0.0.1:1", asked=[], stop=lambda: None))
        site.start()
        self.addCleanup(site.stop)
        quiet = contextlib.redirect_stdout(io.StringIO())
        quiet.__enter__()
        self.addCleanup(quiet.__exit__, None, None, None)
        self.said = []

    def write(self, who, data=b"run"):
        """A run and an open attempt of `who`'s in the queue."""
        for name in ("pending/%s.forun", "attempts/open/%s.att"):
            p = self.uploads / (name % who)
            p.parent.mkdir(parents=True, exist_ok=True)
            p.write_bytes(data)

    def queued(self):
        return sorted(p.stem for p in self.uploads.rglob("*") if p.is_file())

    def begin(self):
        """A round with its own site that has queued something."""
        settings = R.Settings(True, self.said.append)
        ready = R.Prepared(types.SimpleNamespace(SITE={}), self.folder)
        self.assertIn("127.0.0.1:1", self.cfg.read_text())
        self.assertEqual(self.queued(), [])   # nothing of the tester's can go to the round's site
        self.write("test")
        return settings, ready

    def found(self):
        """All as before the round, and at no moment the real address with a test run in the queue."""
        self.assertIn("https://live", self.cfg.read_text())
        self.assertEqual(self.queued(), ["mine", "mine"])
        self.assertFalse(R.Queue().away())

    def not_sent(self):
        return sorted(p.stem for d in self.root.glob("plugin.cfg.round-not-sent-*") for p in d.rglob("*") if p.is_file())

    def test_it_ends(self):
        settings, ready = self.begin()
        self.assertEqual(ready._files(), [])
        self.assertEqual(settings.back(True), [])
        self.found()
        self.assertEqual(self.not_sent(), [])
        self.assertEqual((self.folder / "left" / "uploads" / "pending" / "test.forun").read_bytes(), b"run")

    def test_it_is_killed_twice(self):
        for n in (1, 2):
            self.begin()
            order = []
            queue, write = R.Queue.back, Path.write_bytes

            def back(q):
                self.assertIn("127.0.0.1:1", self.cfg.read_text())   # the queue first, then the address
                order.append("queue")
                return queue(q)
            with mock.patch.object(R.Queue, "back", back), \
                    mock.patch.object(Path, "write_bytes", lambda p, d: (order.append("address") if p == self.cfg else None, write(p, d))[1]):
                R.Settings(True, self.said.append)
            self.assertEqual(order, ["queue", "address"])
            self.found()
            self.assertEqual(self.not_sent(), ["test"] * 2 * n)
        self.assertTrue([t for t in self.said if "out of the queue" in t])

    def test_the_folder_is_not_put_back(self):
        """A failing put_back is said, and the settings go back all the same: so must the queue."""
        settings, ready = self.begin()
        with mock.patch.object(ready.files, "put_back", side_effect=OSError("in use")), \
                mock.patch.object(ready, "_runner", lambda: []):
            self.assertEqual(len(ready.close()), 1)
        self.assertEqual(settings.back(True), [])
        self.found()
        self.assertEqual(self.not_sent(), ["test", "test"])

    def test_the_game_is_still_open(self):
        settings, ready = self.begin()
        ready._files()
        self.assertEqual(len(settings.back(False)), 1)
        self.assertIn("127.0.0.1:1", self.cfg.read_text())
        self.assertNotIn("mine", self.queued())
        self.write("later")
        other = R.Settings(False, self.said.append)   # a round on the open game, which ends with it closed
        self.assertEqual(self.queued(), ["later", "later"])
        self.assertEqual(other.back(True), [])
        self.found()
        self.assertEqual(self.not_sent(), ["later", "later"])

    def test_it_is_cut_off_while_the_queue_goes_back(self):
        self.begin()
        self.uploads.rename(self.root / "plugin.cfg.round-not-sent-1")
        R.Settings(True, self.said.append)
        self.found()

    def test_nothing_was_waiting(self):
        shutil.rmtree(self.uploads)
        self.begin()
        R.Settings(True, self.said.append)
        self.assertEqual(self.queued(), [])
        self.assertEqual(self.not_sent(), ["test", "test"])


class Boards(unittest.TestCase):
    def test_a_board_from_the_round_everything_else_from_the_site(self):
        class Behind(BaseHTTPRequestHandler):
            def do_GET(self):
                ok = self.path.startswith("/there") or self.path == "/api/spots.txt"
                body = b"forest-spots 1\n" if self.path == "/api/spots.txt" else b"site" if ok else b"none"
                self.send_response(200 if ok else 404)
                self.send_header("Content-Length", str(len(body)))
                self.end_headers()
                self.wfile.write(body)

            def log_message(self, *a):
                pass
        servers = []

        def serve(handler):
            s = ThreadingHTTPServer(("127.0.0.1", 0), handler)
            s.daemon_threads = True
            threading.Thread(target=s.serve_forever, daemon=True).start()
            servers.append(s)
            return "http://127.0.0.1:%d" % s.server_address[1]
        asked, owner = [], types.SimpleNamespace(slow=0, down=False, times={}, runs={}, start_wait=0, start_over=0)
        url = serve(type("Front", (R.Before,), {"site": serve(Behind), "boards": BOARDS, "spots": {"s-1": "ForestOverlay segment 1"}, "online": {"s-1": "zz one"}, "asked": asked, "owner": owner}))

        def get(path):
            try:
                with R.OPENER.open(url + path, timeout=10) as r:
                    return r.getcode(), r.read()
            except R.urllib.error.HTTPError as e:
                return e.code, e.read()
        try:
            self.assertEqual(get("/there"), (200, b"site"))
            self.assertEqual(get("/not"), (404, b"none"))
            self.assertIn(b"zz normal", get(BOARD_PATH)[1])
            self.assertEqual(get("/api/spots/s-1/foseg?state=ab"), (200, b"ForestOverlay segment 1"))
            owner.start_over = 3     # a start in three pieces, whole; the spot itself at once
            with mock.patch.object(R.time, "sleep") as slept:
                self.assertEqual(get("/api/spots/s-1/foseg?state=ab"), (200, b"ForestOverlay segment 1"))
                self.assertEqual(slept.call_count, 2)
                owner.start_wait = 9
                self.assertEqual(get("/api/spots/s-1/foseg"), (200, b"ForestOverlay segment 1"))
                self.assertEqual(slept.call_count, 2)
                get("/api/spots/s-1/foseg?state=ab")
                slept.assert_any_call(9)
            self.assertEqual(get("/api/spots/s-2/foseg"), (404, b"none"))
            self.assertEqual(get("/api/spots.txt")[1].splitlines()[:2], [b"forest-spots 1", b"spot|s-1|1|12.5|Tester|zz one"])
        finally:
            for s in servers:
                s.shutdown()
                s.server_close()
        self.assertEqual(asked[:2], ["GET /there 200", "GET /not 404"])


BOARDS = {"zz": lambda difficulty, view: "zz " + difficulty}
BOARD_PATH = "/api/categories/zz/board.txt?difficulty=normal&view=top"

if __name__ == "__main__":
    unittest.main()
