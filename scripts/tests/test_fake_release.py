"""Tests for tools/GcHammer/fake-release.py (T-0864): the paths the update
check asks answer like GitHub's release, everything else 404, every request
logged.

    python scripts/tests/test_fake_release.py
"""
import importlib.util
import json
import os
import tempfile
import threading
import unittest
import urllib.request
from http.server import ThreadingHTTPServer

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location(
    "fake_release", os.path.join(HERE, "..", "..", "tools", "GcHammer", "fake-release.py"))
F = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(F)


class FakeReleaseTests(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.log = os.path.join(self.dir, "log.jsonl")
        self.server = ThreadingHTTPServer(("127.0.0.1", 0), F.make_handler("http://x", "0.24.475", self.log))
        self.base = "http://127.0.0.1:%d" % self.server.server_address[1]
        threading.Thread(target=self.server.serve_forever, daemon=True).start()
        self.opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))

    def tearDown(self):
        self.server.shutdown()
        self.server.server_close()

    def get(self, path):
        try:
            with self.opener.open(self.base + path) as r:
                return r.status, r.read()
        except urllib.error.HTTPError as e:
            return e.code, e.read()

    def test_latest_is_the_installed_version(self):
        code, body = self.get("/releases/latest")
        self.assertEqual(200, code)
        rel = json.loads(body)
        self.assertEqual("v0.24.475", rel["tag_name"])
        names = [a["name"] for a in rel["assets"]]
        self.assertIn("ForestOverlay.dll", names)
        self.assertTrue(all(a["state"] == "uploaded" for a in rel["assets"]))

    def test_newest_is_an_array_of_one(self):
        code, body = self.get("/releases?per_page=1")
        self.assertEqual(200, code)
        arr = json.loads(body)
        self.assertEqual(1, len(arr))
        self.assertEqual("v0.24.475", arr[0]["tag_name"])

    def test_downloads_404_and_every_request_logged(self):
        self.assertEqual(404, self.get("/releases/download/v0.24.475/SHA256SUMS.txt")[0])
        self.get("/releases/latest")
        with open(self.log, encoding="utf-8") as f:
            lines = [json.loads(l) for l in f]
        self.assertEqual(["/releases/download/v0.24.475/SHA256SUMS.txt", "/releases/latest"],
                         [l["path"] for l in lines])
        self.assertEqual([404, 200], [l["code"] for l in lines])


if __name__ == "__main__":
    unittest.main()
