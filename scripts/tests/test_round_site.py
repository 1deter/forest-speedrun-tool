"""Tests for scripts/round_site.py without the site itself (the site needs a build): the config text, the overlay's
folder as found, the boards handed out before the site.

    python scripts/tests/test_round_site.py
"""
import contextlib
import io
import os
import sys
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
    """Runs waiting to be sent: neither the tester's to the round's site nor the round's to the real one."""

    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.own, self.cfg = Path(tmp.name) / "own", Path(tmp.name) / "plugin.cfg"
        self.pending = self.own / "uploads" / "pending"
        self.pending.mkdir(parents=True)
        (self.pending / "mine.forun").write_bytes(b"m" * (R.COPY_UP_TO + 1))
        self.cfg.write_text("[Site]\nUrl = https://live\nToken = t\n", encoding="utf-8")
        for name, value in (("CONFIG", self.own), ("CFG", self.cfg), ("BRIDGE", self.own / "bridge")):
            patch = mock.patch.object(R.e2e, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        site = mock.patch.object(R, "Site", lambda *a, **k: types.SimpleNamespace(url="http://127.0.0.1:1", asked=[], stop=lambda: None))
        site.start()
        self.addCleanup(site.stop)
        self.said = []
        self.folder = Path(tmp.name) / "round"

    def start(self):
        with contextlib.redirect_stdout(io.StringIO()):
            settings = R.Settings(True, self.said.append)
            ready = R.Prepared(types.SimpleNamespace(SITE={}), self.folder)
        self.assertIn("127.0.0.1:1", self.cfg.read_text())
        self.assertFalse(self.pending.exists())   # nothing of his can go to the round's site
        self.pending.mkdir()
        (self.pending / "test.forun").write_text("the round's")
        return settings, ready

    def names(self, folder):
        return sorted(p.name for p in folder.iterdir()) if folder.is_dir() else []

    def test_a_round_that_ends(self):
        settings, ready = self.start()
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ready._files(), [])
        settings.back(True)
        self.assertEqual(self.names(self.pending), ["mine.forun"])
        self.assertEqual(self.names(self.own / "uploads"), ["pending"])
        self.assertEqual((self.folder / "left" / "uploads" / "pending" / "test.forun").read_text(), "the round's")

    def test_a_round_cut_off(self):
        """The next start: the round's run is out of the queue at the moment the real address comes back."""
        self.start()
        seen, back = [], R.Settings.back
        with mock.patch.object(R.Settings, "back", lambda s, closed: seen.append(self.names(self.pending)) or back(s, closed)):
            R.Settings(True, self.said.append)
        self.assertEqual(seen, [["mine.forun"]])
        self.assertIn("https://live", self.cfg.read_text())
        self.assertEqual(self.names(self.own / "uploads" / "pending-round-cut-off"), ["test.forun"])
        self.assertTrue([t for t in self.said if "never sent" in t])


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
        asked = []
        url = serve(type("Front", (R.Before,), {"site": serve(Behind), "boards": BOARDS, "spots": {"s-1": "ForestOverlay segment 1"}, "online": {"s-1": "zz one"}, "asked": asked, "owner": types.SimpleNamespace(slow=0, down=False, times={}, runs={})}))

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
