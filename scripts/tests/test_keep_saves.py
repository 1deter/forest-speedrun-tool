"""scripts/keep-saves.py: the save folder kept and put back, never nested (T-2201)."""
import contextlib
import importlib.util
import io
import os
import shutil
import tempfile
import unittest
import unittest.mock
from pathlib import Path

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("keep_saves", HERE.parent / "keep-saves.py")
K = importlib.util.module_from_spec(spec)
spec.loader.exec_module(K)


class KeepSaves(unittest.TestCase):
    def setUp(self):
        self.root = Path(tempfile.mkdtemp()).resolve()
        self.addCleanup(shutil.rmtree, str(self.root), True)
        self.saves, self.to = self.root / "SKS" / "TheForest", self.root / "start"
        self.put(self.saves / "0/SinglePlayer/Slot1/info", "one")
        self.put(self.saves / "0/SinglePlayer/Slot5/info", "five")

    def put(self, path, text, at=None):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text)
        if at:
            os.utime(str(path), (at, at))

    def run_it(self, *args):
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            code = K.main([str(a) for a in args], saves=self.saves)
        return code, out.getvalue()

    def tree(self, folder):
        return {p.relative_to(folder).as_posix(): p.read_text() for p in folder.rglob("*") if p.is_file()}

    def test_there_and_back(self):
        was = self.tree(self.saves)
        self.assertEqual(self.run_it("keep", self.to)[0], 0)
        self.put(self.saves / "0/SinglePlayer/Slot1/info", "played")
        self.put(self.saves / "0/SinglePlayer/Slot3/info", "new")
        (self.saves / "0/SinglePlayer/Slot5/info").unlink()
        code, said = self.run_it("back", self.to)
        self.assertEqual(code, 0, said)
        self.assertEqual(self.tree(self.saves), was)
        self.assertFalse((self.saves / "0/SinglePlayer/Slot3").exists())
        later = [self.tree(p) for p in self.to.glob("before-back-*")]
        self.assertEqual(later, [{"0/SinglePlayer/Slot3/info": "new", "0/SinglePlayer/Slot1/info": "played"}], "what the test made is not lost")
        self.assertEqual(self.run_it("back", self.to)[0], 0)
        self.assertEqual(len(list(self.to.glob("before-back-*"))), 1, "nothing changed, nothing set aside")

    def test_a_second_keep_into_the_same_folder_is_refused(self):
        """What `cp -rp` nested on 30 December."""
        self.run_it("keep", self.to)
        had = self.tree(self.to)
        self.put(self.saves / "0/SinglePlayer/Slot1/info", "later")
        code, said = self.run_it("keep", self.to)
        self.assertEqual((code, "REFUSED" in said), (1, True))
        self.assertEqual(self.tree(self.to), had)
        self.to.joinpath("empty").mkdir()
        self.assertEqual(self.run_it("keep", self.to / "empty")[0], 1)
        self.assertEqual(self.run_it("keep", self.saves / "kept")[0], 1, "not into the save folder itself")

    def test_a_nested_backup_is_not_put_back(self):
        shutil.copytree(str(self.saves), str(self.to))
        shutil.copytree(str(self.saves), str(self.to / "TheForest"))
        was = self.tree(self.saves)
        self.assertEqual(self.run_it("back", self.to)[0], 1)
        self.assertEqual(self.tree(self.saves), was)

    def test_a_nested_copy_is_neither_kept_nor_touched(self):
        self.put(self.saves / "TheForest/0/SinglePlayer/Slot1/info", "one")
        self.assertEqual(self.run_it("keep", self.to)[0], 0)
        self.assertFalse(K.nests(self.to, "TheForest"))
        self.put(self.saves / "0/SinglePlayer/Slot1/info", "played")
        self.assertEqual(self.run_it("back", self.to)[0], 0)
        self.assertEqual((self.saves / "TheForest/0/SinglePlayer/Slot1/info").read_text(), "one")

    def test_a_damaged_backup_changes_nothing(self):
        self.run_it("keep", self.to)
        self.put(self.to / "saves/0/SinglePlayer/Slot5/info", "broken")
        self.put(self.saves / "0/SinglePlayer/Slot1/info", "played")
        was = self.tree(self.saves)
        self.assertEqual(self.run_it("back", self.to)[0], 1)
        self.assertEqual(self.tree(self.saves), was)

    def test_only_a_copy(self):
        inner = self.saves / "TheForest/0/SinglePlayer"
        self.put(inner / "Slot1/info", "one")
        self.put(inner / "Slot5/info", "five")
        self.put(self.saves / "TheForest/TheForest/0/SinglePlayer/Slot1/info", "one")
        was = self.tree(self.saves)
        code, said = self.run_it("nested")
        self.assertEqual((code, "ONLY A COPY" in said), (0, True), said)
        self.assertEqual(self.tree(self.saves), was)

    def test_not_only_a_copy(self):
        inner = self.saves / "TheForest/0/SinglePlayer"
        self.put(self.saves / "0/SinglePlayer/Slot1/info", "old", 1000000000)
        self.put(inner / "Slot1/info", "newer", 1000000500)
        self.put(inner / "Slot5/info", "was five", 1000000000)
        self.put(inner / "Slot2/info", "two")
        code, said = self.run_it("nested")
        self.assertEqual(code, 1)
        for words in ("NEWER INSIDE 0/SinglePlayer/Slot1/info", "older inside 0/SinglePlayer/Slot5/info", "ONLY INSIDE  0/SinglePlayer/Slot2/info", "NOT PROVED"):
            self.assertIn(words, said)

    def test_a_save_folder_that_is_gone_comes_back(self):
        was = self.tree(self.saves)
        self.run_it("keep", self.to)
        shutil.rmtree(str(self.saves))
        code, said = self.run_it("back", self.to)
        self.assertEqual(code, 0, said)
        self.assertEqual(self.tree(self.saves), was)

    @unittest.skipUnless(hasattr(os, "symlink") and os.name != "nt", "links need rights on Windows")
    def test_a_link_is_refused(self):
        other = self.root / "elsewhere"
        self.put(other / "info", "linked")
        os.symlink(str(other), str(self.saves / "0/SinglePlayer/Slot2"))
        for what in (("keep", self.to), ("nested",)):
            code, said = self.run_it(*what)
            self.assertEqual((code, "Slot2 is a link" in said), (1, True), said)
        self.assertFalse(self.to.exists())

    def test_what_cannot_be_read_is_no_copy(self):
        self.put(self.saves / "TheForest/0/SinglePlayer/Slot1/info", "one")
        real = os.scandir

        def scandir(path="."):
            if str(path).endswith(os.path.join("TheForest", "0")):
                raise PermissionError(13, "no", str(path))
            return real(path)
        with unittest.mock.patch("os.scandir", scandir):
            for what in (("keep", self.to), ("nested",)):
                code, said = self.run_it(*what)
                self.assertEqual((code, "BROKE OFF" in said, "ONLY A COPY" in said), (1, True, False), said)

    def test_a_file_in_use_half_way(self):
        was = self.tree(self.saves)
        self.run_it("keep", self.to)
        for n in (1, 5):
            self.put(self.saves / ("0/SinglePlayer/Slot%d/info" % n), "played")
        real, done = shutil.copy2, []

        def copy2(a, b):
            if str(b).startswith(str(self.saves)) and done.append(b) is None and len(done) == 2:
                raise PermissionError(13, "in use", str(b))
            return real(a, b)
        with unittest.mock.patch.object(K.shutil, "copy2", copy2):
            code, said = self.run_it("back", self.to)
        self.assertEqual((code, "run `back` again" in said), (1, True), said)
        code, said = self.run_it("back", self.to)
        self.assertEqual((code, said.count("before-back-")), (0, 2), "both folders of later saves are named")
        self.assertEqual(self.tree(self.saves), was)

    def test_a_kept_folder_counts_as_outside(self):
        self.put(self.saves / "TheForest/0/SinglePlayer/Slot1/info", "one")
        self.run_it("keep", self.to)
        self.put(self.saves / "0/SinglePlayer/Slot1/info", "played")
        self.assertEqual(self.run_it("nested")[0], 1)
        self.assertEqual(self.run_it("nested", "--kept", self.to)[0], 0)


if __name__ == "__main__":
    unittest.main()
