"""Tests for scripts/runner-file.py (T-2200): addresses are listed, a local
line is taken out, and no other part of a line is ever printed.

    python scripts/tests/test_runner_file.py
"""
import importlib.util
import os
import stat
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

HERE = os.path.dirname(os.path.abspath(__file__))
SCRIPT = os.path.join(HERE, "..", "runner-file.py")
_spec = importlib.util.spec_from_file_location("runner_file", SCRIPT)
R = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(R)

# Made up, as everything here.
LIVE, TEST = "ft_madeupLIVE", "ft_madeupTEST"
HEAD = "# ForestOverlay: who this PC's runner is on the website. Keep it private.\n"
LIVE_LINE = "runner|https://forest.deter.cloud|r-00000000000000aa|%s|madeupname\n" % LIVE
TEST_LINE = "runner|http://127.0.0.1:8791|r-00000000000000bb|%s|\n" % TEST
SECRETS = (LIVE, TEST, "madeup", "r-0000", "00aa", "00bb")


class RunnerFile(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.path = os.path.join(self.tmp.name, "runner.txt")

    def write(self, text):
        data = text if isinstance(text, bytes) else text.encode("utf-8")
        with open(self.path, "wb") as f:
            f.write(data)
        return data

    def bytes(self):
        with open(self.path, "rb") as f:
            return f.read()

    def call(self, *args):
        out = []
        code = R.run(list(args) + ["--folder", self.tmp.name], out.append)
        text = "\n".join(out)
        for s in SECRETS:
            self.assertNotIn(s, text)
        return code, text

    def test_lists_addresses_only(self):
        self.write(HEAD + LIVE_LINE + TEST_LINE + "runner|http://localhost:5090/|r-00000000000000aa||x\n")
        self.assertEqual((0, "https://forest.deter.cloud  token set\nhttp://127.0.0.1:8791  token set\n"
                             "http://localhost:5090  token empty"), self.call("list"))

    def test_a_line_it_cannot_read_is_only_a_number(self):
        for line in ("runner;https://forest.deter.cloud;r-00000000000000aa;%s;x",       # wrong separators
                     "runner https://forest.deter.cloud r-00000000000000aa %s x",
                     "runner\thttps://forest.deter.cloud\tr-00000000000000aa\t%s\tx",
                     "runner|https://forest.deter.cloud|r-00000000000000aa|%s",         # cut short
                     "runner|https://forest.deter.cloud|r-00000000000000aa|%s|x|y",
                     "runner|%s|r-00000000000000aa|https://forest.deter.cloud|x",       # columns swapped
                     "runner|https://forest.deter.cloud|%s|r-00000000000000aa|x",
                     "runner|https://%s@forest.deter.cloud|r-00000000000000aa|x|x",     # a secret in the address
                     "runner|https://forest.deter.cloud/?t=%s|r-00000000000000aa|x|x",
                     "runner|https://forest.deter.cloud/%s|r-00000000000000aa|x|x",
                     "runner|https://%s|r-00000000000000aa|x|x",
                     "%s", " runner|https://forest.deter.cloud|r-00000000000000aa|%s|x"):
            self.write(HEAD + line % LIVE + "\n" + TEST_LINE)
            self.assertEqual((0, "line 2: not understood\nhttp://127.0.0.1:8791  token set"), self.call("list"), line)

    def test_spaces_and_line_ends(self):
        self.write("\ufeff" + HEAD + "\r\n   \r\n" + "runner| https://Forest.deter.cloud/ |r-00000000000000aa| %s | a b\r\n" % LIVE
                   + "runner|http://localhost:1|r-00000000000000aa|  |\r\n")
        self.assertEqual((0, "https://forest.deter.cloud  token set\nhttp://localhost:1  token empty"), self.call("list"))
        self.write(LIVE_LINE.encode("utf-16"))
        self.assertIn("line 1: not understood", self.call("list")[1])
        self.write(b"runner|https://forest.deter.cloud|r-00000000000000aa|\xff\xfe" + LIVE.encode() + b"|x")
        self.assertEqual((0, "line 1: not understood"), self.call("list"))

    def test_an_address_it_does_not_know_is_not_shown(self):
        self.write("runner|https://madeup.example|r-00000000000000aa|%s|x\n" % LIVE + TEST_LINE)
        self.assertEqual((0, "line 1: another address  token set\nhttp://127.0.0.1:8791  token set"), self.call("list"))

    def test_a_folder_that_is_none(self):
        out = []
        self.assertEqual(1, R.run(["list", "--folder", os.path.join(self.tmp.name, LIVE)], out.append))
        self.assertEqual(["refused: --folder is no folder here: name the one that holds the file"], out)

    def test_empty_and_missing(self):
        self.assertEqual((0, "no file: no runner is kept"), self.call("list"))
        self.assertEqual(1, self.call("remove", "http://127.0.0.1:8791")[0])
        self.assertFalse(os.path.exists(self.path))
        for text in ("", HEAD):
            self.write(text)
            self.assertEqual((0, "no runner is kept"), self.call("list"))
            self.assertEqual(1, self.call("remove", "http://127.0.0.1:8791")[0])
            self.assertEqual(text.encode(), self.bytes())

    def test_remove_keeps_every_other_byte(self):
        odd = b"\xff odd \r\n\n  runner|http://127.0.0.1:8791|cut " + TEST.encode() + b"\r\n"
        first, last = b"\xef\xbb\xbf" + HEAD.encode(), LIVE_LINE.replace("\n", "\r\n").encode() + b"no end \x0b\x0c\x85 here"
        for asked in ("http://127.0.0.1:8791", "127.0.0.1:8791", "HTTP://127.0.0.1:8791/"):
            self.write(first + odd + TEST_LINE.encode() + last)
            self.assertEqual((0, "removed 1 line, the rest is as it was"), self.call("remove", asked))
            self.assertEqual(first + odd + last, self.bytes())
        self.assertEqual(["runner.txt"], os.listdir(self.tmp.name))

    def test_remove_wants_the_same_port_and_scheme(self):
        data = self.write(LIVE_LINE + TEST_LINE)
        for asked in ("http://127.0.0.1", "http://127.0.0.1:879", "https://127.0.0.1:8791", "http://localhost:8791"):
            self.assertEqual((1, "no line has that address, nothing changed"), self.call("remove", asked))
        self.assertEqual(data, self.bytes())

    def test_remove_refuses_anything_not_local(self):
        data = self.write(LIVE_LINE + TEST_LINE)
        for asked in ("https://forest.deter.cloud", "forest.deter.cloud", "", " ", LIVE, "http://127.0.0.1.deter.cloud",
                      "http://localhost.deter.cloud", "http://127.0.0.1@forest.deter.cloud", "http://127.0.0.2:8791", "*",
                      "http://127.0.0.1:8791|" + LIVE):
            code, text = self.call("remove", asked)
            self.assertEqual(1, code)
            self.assertTrue(text.startswith("refused: only a local address"), text)
        self.assertEqual(data, self.bytes())

    def test_one_address_on_both_schemes_is_asked_for(self):
        data = self.write(TEST_LINE + TEST_LINE.replace("http:", "https:"))
        self.assertIn("name it with http", self.call("remove", "127.0.0.1:8791")[1])
        self.assertEqual(data, self.bytes())
        self.assertEqual(0, self.call("remove", "https://127.0.0.1:8791")[0])
        self.assertEqual(TEST_LINE.encode(), self.bytes())

    def test_wrong_use_never_repeats_the_words(self):
        self.write(LIVE_LINE)
        for args in ((), (LIVE,), ("list", LIVE), ("remove",), ("remove", "a", LIVE), ("--" + LIVE,), ("show",)):
            self.assertEqual((2, R.USAGE), self.call(*args))

    def test_a_write_the_game_left_half_done_is_left_alone(self):
        data = self.write(TEST_LINE)
        for end in (".bak", ".tmp"):
            with open(self.path + end, "w") as f:
                f.write(LIVE_LINE)
            for args in (("list",), ("remove", "http://127.0.0.1:8791")):
                self.assertIn("start the game once", self.call(*args)[1])
            self.assertTrue(os.path.exists(self.path + end))
            os.remove(self.path + end)
        self.assertEqual(data, self.bytes())

    def test_a_failed_write_changes_nothing(self):
        data = self.write(LIVE_LINE + TEST_LINE)
        with mock.patch.object(R.os, "replace", side_effect=PermissionError(13, LIVE)):
            self.assertEqual((1, "failed: PermissionError, nothing changed"), self.call("remove", "http://127.0.0.1:8791"))
        os.chmod(self.path, stat.S_IREAD)
        self.assertIn("read-only", self.call("remove", "http://127.0.0.1:8791")[1])
        os.chmod(self.path, stat.S_IREAD | stat.S_IWRITE)
        self.assertEqual(data, self.bytes())
        self.assertEqual(["runner.txt"], os.listdir(self.tmp.name))

    def test_as_a_program_in_appdata(self):
        os.mkdir(os.path.join(self.tmp.name, "ForestOverlay"))
        with open(os.path.join(self.tmp.name, "ForestOverlay", "runner.txt"), "w", newline="") as f:
            f.write(HEAD + LIVE_LINE)
        env = dict(os.environ, APPDATA=self.tmp.name)
        r = subprocess.run([sys.executable, SCRIPT, "list"], capture_output=True, text=True, env=env)
        self.assertEqual((0, "https://forest.deter.cloud  token set\n", ""), (r.returncode, r.stdout, r.stderr))
        del env["APPDATA"]
        r = subprocess.run([sys.executable, SCRIPT, "list"], capture_output=True, text=True, env=env)
        self.assertEqual((1, ""), (r.returncode, r.stderr))
        self.assertIn("--folder", r.stdout)


if __name__ == "__main__":
    unittest.main()
