"""The site's installer (site/ForestSite/wwwroot/install.ps1), run for real on a
throwaway game folder with its downloads served from the local build (T-1280).

Windows runs it in Windows PowerShell 5.1, what runners paste it into; elsewhere
in pwsh. Needs a Release build; CI has both, so there a missing one fails.
"""
import glob
import hashlib
import os
import shutil
import subprocess
import tempfile
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCRIPT = os.path.join(ROOT, "site", "ForestSite", "wwwroot", "install.ps1")
PLUGIN = os.path.join(ROOT, "bin", "Release", "net35", "ForestOverlay.dll")
PRACTICE = os.path.join(ROOT, "bin", "Release", "net35", "ForestOverlay.Practice.dll")
UPDATER = os.path.join(ROOT, "patcher", "bin", "Release", "net35", "ForestOverlay.Updater.dll")
SHELL = shutil.which("powershell") or shutil.which("pwsh")
PLACED = "BepInEx/patchers/ForestOverlay.Updater.dll"


def bepinex():
    """A real BepInEx 5.4 BepInEx.dll from the NuGet cache (the build restored it)."""
    cache = os.environ.get("NUGET_PACKAGES") or os.path.join(os.path.expanduser("~"), ".nuget", "packages")
    found = glob.glob(os.path.join(cache, "bepinex.baselib", "5.4.*", "lib", "net35", "BepInEx.dll"))
    return found[0] if found else None


MISSING = [n for n, ok in (("PowerShell", SHELL), ("a Release build", os.path.exists(PLUGIN) and os.path.exists(UPDATER)),
                           ("BepInEx in the NuGet cache", bepinex())) if not ok]


def read(path):
    with open(path, "rb") as f:
        return f.read()


class InstallerTests(unittest.TestCase):
    def setUp(self):
        if MISSING:
            if os.environ.get("GITHUB_ACTIONS"):
                self.fail("missing in CI: " + ", ".join(MISSING))
            self.skipTest("needs " + ", ".join(MISSING))
        self.tmp = tempfile.mkdtemp(prefix="installer-test-")
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.game = os.path.join(self.tmp, "The Forest")
        self.put("TheForest.exe", b"game")
        self.put("winhttp.dll", b"doorstop")
        self.put("BepInEx/core/BepInEx.dll", read(bepinex()))
        # What ModAPI leaves in a game folder, and the runner's own files.
        self.put("TheForest_Data/Managed/Assembly-CSharp.dll", b"ModAPI's rebuild")
        self.put("TheForest_Data/Managed/BaseModLib.dll", b"ModAPI")
        self.put("Mods/UltimateCheatmenu.mod", b"mod")
        self.put("BepInEx/config/deter.forestoverlay.cfg", b"settings")
        self.put("BepInEx/patchers/Other.dll", b"another patcher")
        self.put("BepInEx/plugins/Other.dll", b"another plugin")

    def put(self, name, data):
        path = os.path.join(self.game, *name.split("/"))
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as f:
            f.write(data)

    def files(self):
        out = {}
        for folder, _, names in os.walk(self.game):
            for n in names:
                p = os.path.join(folder, n)
                out[os.path.relpath(p, self.game).replace(os.sep, "/")] = hashlib.sha256(read(p)).hexdigest()
        return out

    def install(self, plugin=PLUGIN):
        """Runs the installer; its text. A function wins over the cmdlet of its name."""
        run = os.path.join(self.tmp, "run.ps1")
        with open(run, "w", encoding="utf-8") as f:
            f.write("function Read-Host { '' }\n"
                    "function Invoke-WebRequest($Uri, $OutFile, [switch]$UseBasicParsing) {\n"
                    "  if ($Uri -notlike '*/ForestOverlay.dll') { throw \"unexpected download $Uri\" }\n"
                    "  Copy-Item -LiteralPath $env:TEST_PLUGIN -Destination $OutFile\n"
                    "}\n"
                    "Get-Content -Raw -LiteralPath $env:TEST_SCRIPT | Invoke-Expression\n")
        env = dict(os.environ, FOREST_DIR=self.game, TEST_PLUGIN=plugin, TEST_SCRIPT=SCRIPT)
        r = subprocess.run([SHELL, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", run],
                           env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=120)
        text = r.stdout.decode("utf-8", "replace")
        self.assertIn("Done. Start The Forest", text)
        return text

    def test_places_the_patcher_the_plugin_would_write_and_touches_nothing_else(self):
        before = self.files()
        text = self.install()
        self.assertNotIn("not placed", text)
        after = self.files()
        self.assertEqual(hashlib.sha256(read(UPDATER)).hexdigest(), after.pop(PLACED))
        self.assertEqual(hashlib.sha256(read(PLUGIN)).hexdigest(), after.pop("BepInEx/plugins/ForestOverlay.dll"))
        self.assertEqual(before, after)

    def test_an_older_download_left_waiting_does_not_go_over_the_new_copy(self):
        self.put("BepInEx/plugins/ForestOverlay.dll.pending", b"an older update")
        self.put("BepInEx/plugins/ForestOverlay.Practice.dll.pending", b"an older update")
        self.install()
        after = self.files()
        self.assertNotIn("BepInEx/plugins/ForestOverlay.dll.pending", after)
        self.assertNotIn("BepInEx/plugins/ForestOverlay.Practice.dll.pending", after)

    def test_first_install_makes_the_patchers_folder(self):
        shutil.rmtree(os.path.join(self.game, "BepInEx", "patchers"))
        self.install()
        self.assertIn(PLACED, self.files())

    def test_an_older_patcher_is_replaced(self):
        self.put(PLACED, b"an older one")
        self.install()
        self.assertEqual(hashlib.sha256(read(UPDATER)).hexdigest(), self.files()[PLACED])

    def test_a_plugin_without_the_patcher_still_installs_and_keeps_the_old_one(self):
        self.put(PLACED, b"an older one")
        text = self.install(plugin=PRACTICE)   # a DLL that carries no patcher
        self.assertIn("The updater file was not placed", text)
        after = self.files()
        self.assertEqual(hashlib.sha256(b"an older one").hexdigest(), after[PLACED])
        self.assertIn("BepInEx/plugins/ForestOverlay.dll", after)


if __name__ == "__main__":
    unittest.main()
