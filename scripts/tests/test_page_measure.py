"""What scripts/page_measure.py finds in a frame, and that the mocks' own frames are clean.

    python scripts/tests/test_page_measure.py
"""
import importlib.util
import sys
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import page_measure as M
import e2e  # noqa: F401 (the round's own import)

MOCKS = HERE.parent.parent / "tests" / "rounds" / "mocks"


def row(text, x, y, w, h=24, size=16, kind="text", field=None, clip=(0, 0, 1920, 1080), how="--l", alpha=1):
    return "\t".join(str(v) for v in [kind, *(field or (x, y, w, h)), x, y, w, h, *clip, size, how, 1, 1, 1, alpha, text])


def frame(*rows, w=1920, h=1080):
    return M.Frame("\n".join(["screen\t%d\t%d\tclip" % (w, h), *rows, ""]))


class Measure(unittest.TestCase):
    def test_cut(self):
        self.assertEqual(M.cut(frame(row("whole", 10, 10, 50))), [])
        self.assertEqual(M.cut(frame(row("in a field", 10, 10, 90, field=(10, 10, 60, 24), how="-cl"))), ["in a field (30 px)"])
        self.assertEqual(M.cut(frame(row("runs out of a field that lets it", 10, 10, 90, field=(10, 10, 60, 24)))), [])
        self.assertEqual(M.cut(frame(row("off the page's side", 10, 10, 90, clip=(0, 0, 80, 500)))), ["off the page's side (20 px)"])
        self.assertEqual(M.cut(frame(row("off the screen", 1900, 10, 90))), ["off the screen (70 px)"])
        self.assertEqual(M.cut(frame(row("a row half scrolled out", 10, 10, 90, clip=(0, 20, 500, 500)))), [])

    def test_over_each_other(self):
        a = row("one", 10, 10, 50)
        self.assertEqual(M.overlaps(frame(a, row("two", 40, 12, 50))), ["one / two"])
        self.assertEqual(M.overlaps(frame(a, row("next line", 10, 30, 50), row("beside", 60, 10, 50))), [])
        self.assertEqual(M.overlaps(frame(a, a.replace("1\tone", "0.01\ttwo"), a)), [], "unseen, and the same text drawn twice")
        self.assertEqual(M.overlaps(frame(a, row("scrolled away", 10, 10, 50, clip=(500, 500, 50, 50)))), [])

    def test_an_outlined_word_is_one_text(self):
        word = row("CLICK", 10, 10, 50)
        ring = [row("CLICK", 10 + x, 10 + y, 50).replace("\t1\t1\t1\t1\t", "\t0\t0\t0\t1\t") for x in (-1, 1) for y in (-1, 1)]
        shown = frame(*ring, word, row("PLACE", 80, 10, 50))
        self.assertEqual([r.text for r, _ in shown.texts()], ["CLICK", "PLACE"])

    def test_what_is_drawn_over_a_text_hides_it(self):
        band = [row("", 0, 10, 400, 21, kind="fill"), row("FEATURES", 10, 8, 90)]
        under = frame(row("Show the timer", 10, 8, 120), *band)
        self.assertEqual(([r.text for r, _ in under.texts()], M.overlaps(under)), (["Show the timer", "FEATURES"], []), "2 px stand above the band")
        ground = row("", 0, 0, 400, 10, kind="fill")
        self.assertEqual([r.text for r, _ in frame(row("Show the timer", 10, 8, 120, 20), ground, *band).texts()], ["FEATURES"])
        self.assertEqual(M.overlaps(frame(*band, row("Show the timer", 10, 8, 120))), ["FEATURES / Show the timer"], "drawn after it")
        see_through = row("", 0, 10, 400, 21, kind="fill", alpha=0.5)
        self.assertEqual(len(M.overlaps(frame(row("Show the timer", 10, 8, 120), see_through, band[1]))), 1)
        hud = [row("0:12.3", 10, 8, 60), row("", 0, 20, 300, 1, kind="fill")]
        menu = frame(*hud, row("", 0, 0, 1920, 1080, kind="cover"), row("FOREST OVERLAY", 10, 8, 120))
        self.assertEqual(([r.text for r, _ in menu.texts()], M.overlaps(menu), M.struck(menu)), (["FOREST OVERLAY"], [], []))

    def test_struck_small_crooked_lines(self):
        label = row("label", 10, 10, 50)
        self.assertEqual(M.struck(frame(label, row("", 40, 21, 200, 1, kind="fill"))), ["label"])
        self.assertEqual(M.struck(frame(label, row("", 10, 33, 200, 1, kind="fill"), row("", 0, 0, 200, 40, kind="fill"))), [])
        rule, box = row("", 40, 0, 1, 200, kind="fill"), row("", 0, 0, 200, 200, kind="fill")
        self.assertEqual((M.struck(frame(rule, box, label)), M.struck(frame(box, rule, label))), ([], ["label"]), "a line under a box is hidden, one on it is not")
        self.assertEqual(M.struck(frame(rule, row("", 0, 0, 200, 200, kind="fill", alpha=0.5), label)), ["label"], "a shade hides nothing")
        self.assertEqual(M.small(frame(label, row("tiny", 10, 40, 50, size=10.5))), ["tiny (10.5 px)"])
        keys = frame(row("tiny", 10, 40, 50, size=10.5), row("ESC", 10, 80, 20, size=10.5), row("Shift + F7", 10, 120, 40, size=9))
        self.assertEqual((M.small(keys, True), M.small(keys, False)), (["ESC (10.5 px)", "Shift + F7 (9.0 px)"], ["tiny (10.5 px)"]))
        self.assertEqual(M.small(frame(row("W", 10, 40, 20, size=8, how="--mi"), row("W", 10, 80, 20, size=8, how="--m"))), ["W (8.0 px)"], "the input display's keys are no hints")
        sizes = [row(w, 10 + 20 * i, 40, 10, size=10) for i, w in enumerate("SML")]
        self.assertEqual((M.small(frame(*sizes), True), len(M.small(frame(*sizes), False))), ([], 3), "S, M, L on one line are choices")
        self.assertEqual(M.small(frame(row("M", 10, 40, 10, size=10), row("S", 10, 80, 10, size=10)), True), ["M (10.0 px)", "S (10.0 px)"])
        for key in ("Backspace", "Caps Lock", "NUM 1", "Keypad *", "Page Up", ";", "UP / DOWN", "Left Ctrl", "Left mouse", "Ctrl + 1", "Shift + -"):
            self.assertRegex(key, M.KEY)
        for word in ("LINES", "TIME", "OFF", "THIS RUN", "3", "41", "-"):
            self.assertNotRegex(word, M.KEY)
        rows = [row("r%d" % i, 10, 40 * i, 50) for i in range(4)]
        self.assertEqual(M.crooked(frame(*rows, row("x", 12, 300, 50))), ["x (+2 px of 4 others)"])
        self.assertEqual(M.column_lines(frame(row("", 700, 200, 1, 500, kind="fill"), row("", 10, 33, 200, 1, kind="fill"))), [700])

    def test_beside_the_mock(self):
        mock = frame(row("Restart", 100, 100, 80), row("F6", 680, 100, 20), row("Gone", 100, 200, 40))
        page = frame(row("RESTART", 103, 100, 80), row("F6", 670, 101, 30), row("New", 100, 300, 40))
        same, only, new = M.against(page, mock)
        self.assertEqual((only, new), (["Gone"], ["New"]))
        self.assertEqual(M.off(same), ["+3 across, +0 down: Restart"], "a value of another width keeps its right edge")

    def test_a_frame_that_failed(self):
        self.assertEqual(M.Frame("screen\t10\t10\tclip\nerror\tno font\n").errors, ["no font"])
        self.assertRaises(ValueError, M.Frame, "")

    def test_the_mocks_are_clean(self):
        for path in sorted(MOCKS.glob("*.tsv")):
            with self.subTest(path.name):
                f = M.read(path)
                self.assertGreater(len(f.texts()), 1 if path.name.startswith("hud-") else 5 if path.name.startswith("line-") else 10)
                self.assertEqual([M.cut(f), M.overlaps(f), M.struck(f), M.small(f)], [[], [], [], []])


class SliderTracks(unittest.TestCase):
    """Round 41 finds a slider by its drawn track: the whole bar, or the shorter one of T-2570."""

    def setUp(self):
        spec = importlib.util.spec_from_file_location("round41", MOCKS.parent / "41_game_options.py")
        self.round = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(self.round)

    def test_long_and_short_at_every_size(self):
        for h in (768, 1080, 1440):
            k = h / 1080
            for width in (130, 160, 188):
                for at in (0, 0.5, 1):
                    f = frame(row("", 304 * k, 500 * k, width * k, max(k, 1), kind="fill"), row("", (304 + width * at - 1) * k, 494.5 * k, 2 * k, 11 * k, kind="fill"),
                              row("", 304 * k, 300 * k, 130 * k, max(k, 1), kind="fill"),     # a line alone: an underline, a page's hairline
                              row("", 420 * k, 200 * k, 60 * k, 2 * k, kind="fill"), h=h, w=h * 16 // 9)
                    self.assertEqual([[round(v) for v in t[:3]] for t in self.round.tracks(f)], [[round(304 * k), round(500 * k), round(width * k)]], (h, width, at))


class Rows(unittest.TestCase):
    """Where tests/rounds/controls.py clicks in a row of several controls."""
    @classmethod
    def setUpClass(cls):
        spec = importlib.util.spec_from_file_location("controls", str(MOCKS.parent / "controls.py"))
        cls.c = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(cls.c)

    def test_words_of_a_row(self):
        f = frame(row("Order", 100, 100, 60), row("UP", 400, 101, 20), row("DOWN", 440, 101, 40), row("DOWN", 440, 200, 40), row("PAINT", 10, 10, 50), row("Paint", 100, 150, 50), row("F7", 460, 152, 20))
        self.assertEqual(self.c.word("DOWN", "Order")(f), (460, 113))
        self.assertIsNone(self.c.word("DOWN")(f), "it stands twice")
        self.assertIsNone(self.c.word("LEFT", "Order")(f))
        line = lambda x, y: row("", x, y, 400, 1, kind="fill")
        two = frame(row("Name", 100, 100, 60), row("mine", 420, 101, 40), row("Clock", 600, 100, 60), row("INPUT", 900, 101, 40), line(90, 140), line(590, 140), line(90, 180))
        self.assertEqual(self.c.beside("Name")(two), (440, 113), "a first row has no line of its own; the other column's text is not its value")
        self.assertEqual(self.c.beside("Clock")(two), (920, 113))
        self.assertIsNone(self.c.beside("Erase")(two))
        self.assertIsNone(self.c.beside("Order")(f), "no line, so its end is not known")

    def test_boxes_of_a_row(self):
        box = lambda x, y, side, kind="fill": row("", x, y, side, side, kind=kind)
        paint = [row("Colour", 100, 100, 60)] + [box(300 + 30 * i, 100, 24) for i in range(8)]
        self.assertEqual(self.c.swatch("Colour", 8, 2)(frame(*paint)), (372, 112))
        self.assertIsNone(self.c.swatch("Colour", 8, 2)(frame(*paint[:-1])))
        under = [row("Ahead", 100, 100, 60)] + [box(100 + 30 * i, 130, 18) for i in range(9)]
        self.assertEqual(self.c.swatch("Ahead", 5, 3, under=True)(frame(*under)), (199, 139))
        tick = frame(row("Next seconds only", 100, 100, 90), row("5", 460, 100, 10), box(500, 103, 18, "frame"))
        self.assertEqual(self.c.tick_of("Next seconds only")(tick), (509, 112))


if __name__ == "__main__":
    unittest.main()
