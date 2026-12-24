"""scripts/fake-src.py: the stand-in for speedrun.com's API (T-1033)."""
import http.client
import importlib.util
import json
import os
import threading
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("fake_src", os.path.join(os.path.dirname(HERE), "fake-src.py"))
F = importlib.util.module_from_spec(spec)
spec.loader.exec_module(F)

KEY = "standin1234"
RUN = {"run": {"category": "cat1", "date": "2026-12-19", "times": {"realtime": 668.5}, "video": "https://youtu.be/a"}}


class FakeSrc(unittest.TestCase):
    def setUp(self):
        self.said = []
        self.server = F.serve(0, ["cat1/hard"], self.said.append)
        threading.Thread(target=self.server.serve_forever, daemon=True).start()

    def tearDown(self):
        self.server.shutdown()
        self.server.server_close()

    def ask(self, method, path, body=None, key=None):
        c = http.client.HTTPConnection("127.0.0.1", self.server.server_address[1], timeout=5)
        try:
            c.request(method, path, json.dumps(body) if body else None, {"X-API-Key": key} if key else {})
            r = c.getresponse()
            text = r.read().decode("utf-8")
            return r.status, json.loads(text) if text.startswith("{") else text
        finally:
            c.close()

    def test_send_read_delete(self):
        self.assertEqual(self.ask("GET", "/profile", key=KEY)[0], 200)
        values = self.ask("GET", "/categories/cat1/variables")[1]["data"][0]["values"]["values"]
        self.assertIn("hard", values)
        self.assertEqual(self.ask("POST", "/runs", RUN)[0], 403)   # no key
        code, d = self.ask("POST", "/runs", RUN, KEY)
        self.assertEqual(code, 201)
        rid = d["data"]["id"]
        self.assertEqual(self.ask("GET", "/runs/" + rid)[1]["data"]["status"], {"status": "new"})
        self.assertEqual(self.ask("DELETE", "/runs/" + rid)[0], 403)
        self.assertEqual(self.ask("DELETE", "/runs/" + rid, key=KEY)[1]["data"]["id"], rid)
        self.assertEqual(self.ask("GET", "/runs/" + rid)[0], 404)
        self.assertNotEqual(self.ask("POST", "/runs", RUN, KEY)[1]["data"]["id"], rid)

    def test_verdicts_and_failures(self):
        rid = self.ask("POST", "/runs", RUN, KEY)[1]["data"]["id"]
        self.assertEqual(self.ask("GET", "/ctl/status?id=last&status=rejected&reason=too+dark")[0], 200)
        self.assertEqual(self.ask("GET", "/runs/" + rid)[1]["data"]["status"], {"status": "rejected", "reason": "too dark"})
        self.ask("GET", "/ctl/fail?what=delete&how=forbid")
        self.assertEqual(self.ask("GET", "/runs/" + rid)[0], 200)   # only the delete fails
        self.assertEqual(self.ask("DELETE", "/runs/" + rid, key=KEY)[0], 403)
        self.ask("GET", "/ctl/fail?what=delete&how=silent")
        with self.assertRaises((http.client.HTTPException, ConnectionError)):
            self.ask("DELETE", "/runs/" + rid, key=KEY)
        self.assertEqual(self.ask("GET", "/runs/" + rid)[0], 404)   # it went through all the same
        self.assertEqual(self.ask("GET", "/ctl/fail?what=x&how=y")[0], 400)

    def test_the_key_is_never_said(self):
        self.ask("POST", "/runs", RUN, KEY)
        self.assertTrue(any("(key)" in s for s in self.said))
        self.assertFalse(any(KEY in s for s in self.said))


if __name__ == "__main__":
    unittest.main()
