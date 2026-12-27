"""Which install of The Forest this checkout drives (T-0641: several games at once).

One checkout drives one game. A second checkout (a worktree) aimed at a second copy of the game holds a
git-ignored file `.forest-root` in its top folder, written by scripts/game-copy.py:

    C:\\ForestCopies\\2
    slot=4

Line 1 is the game folder; `slot=N` is the save slot the e2e suite loads there (default 1), so two games
never write the same one. The file beats FOREST_ROOT: that is a User variable, the same in every session.
With no file every tool works on the author's install, as before. tools/BridgeMcp (GameInstall.cs),
bridge.sh and deploy.ps1 read the same file.
"""
import os
import re
from urllib.parse import urlparse

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
FILE = ".forest-root"
DEFAULT = r"G:\SteamLibrary\steamapps\common\The Forest"
COPY_MARKER = "forest-test-copy.txt"  # in a copy's game folder: holds its number


def user_env(name):
    """An environment variable, else its User-scope value: tool shells do not inherit those."""
    v = os.environ.get(name)
    if v:
        return v
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as k:
            return winreg.QueryValueEx(k, name)[0] or None
    except (ImportError, OSError):
        return None


def read_file(checkout=ROOT):
    """(game folder, slot) of the checkout's .forest-root; (None, None) without one."""
    try:
        with open(os.path.join(checkout, FILE), encoding="utf-8-sig") as f:
            lines = [l.strip() for l in f if l.strip()]
    except OSError:
        return None, None
    slot = next((int(m.group(1)) for m in (re.match(r"slot\s*=\s*(\d+)$", l) for l in lines) if m), None)
    return (lines[0] if lines else None), slot


def game_root(checkout=ROOT):
    return read_file(checkout)[0] or user_env("FOREST_ROOT") or DEFAULT


def slot(checkout=ROOT):
    return read_file(checkout)[1] or 1


def copy_number(root):
    """The copy's number (2, 3, ...), or None for the author's install."""
    try:
        with open(os.path.join(root, COPY_MARKER), encoding="utf-8-sig") as f:
            m = re.match(r"\s*(\d+)", f.read())
    except OSError:
        return None
    return int(m.group(1)) if m else None


def wrong_install(root, main=False):
    """Why a test may not run in `root`, this checkout's game, or None (T-2137: on 2026-12-27 `game-copy.py use` was refused,
    nobody saw it, and the round played in the author's install). The author's install is played only when named."""
    number = copy_number(root)
    if number is None and not main:
        return ("this checkout drives the main install (%s), not a test copy. For a copy: `python scripts/game-copy.py use "
                "<its folder> --slot N`, run by itself, and read what it answers. Meant the main install: add --main" % root)
    if number is not None and main:
        return "--main, but this checkout drives the test copy %d (%s): leave --main out, or `python scripts/game-copy.py off`" % (number, root)
    return None


def settings_faults(text, bridge=True):
    """What in the plugin's settings file a test may not start the game with: a list of "Key is on" (never another
    value, one may be a token). `text` None = no file. A missing key counts as the plugin's own default."""
    if text is None:
        return ["there is no settings file, so the test bridge is off"] if bridge else []
    values, section = {}, ""
    for line in text.lstrip("\ufeff").splitlines():
        t = line.strip()
        if t.startswith("[") and t.endswith("]"):
            section = t[1:-1].strip()
        elif "=" in t and not t.startswith("#"):
            k, v = t.split("=", 1)
            values[section, k.strip()] = v.strip()

    def on(section, key):
        return values.get((section, key), "false").lower() == "true"
    try:
        local = urlparse(values.get(("Site", "Url"), "")).hostname in ("127.0.0.1", "localhost")
    except ValueError:
        local = False
    faults = ["[Site] %s is on" % k for k in ("SendProblems", "SpeedrunSend") if on("Site", k)]
    if not local:
        faults += ["[Site] %s is on and Url is not a local website" % k for k in ("SendRuns", "SendRunAttempts") if on("Site", k)]
    if bridge and not on("Diagnostics", "TestBridge"):
        faults.append("[Diagnostics] TestBridge is off")
    return faults


def unfit_settings(root, bridge=True):
    """Why no script may start the game in `root` with the settings it has, or None (T-2137)."""
    path = os.path.join(root, "BepInEx", "config", "com.deter.forestoverlay.cfg")
    try:
        with open(path, encoding="utf-8-sig") as f:
            text = f.read()
    except FileNotFoundError:
        text = None
    except (OSError, UnicodeDecodeError) as e:
        return "the settings file could not be read (%s: %s)" % (path, type(e).__name__)
    faults = settings_faults(text, bridge)
    return "these are not test settings (%s): %s" % (path, "; ".join(faults)) if faults else None


def lock_name(root):
    """The game lock of this install: `game`, or `game-2` ... for a copy (loop.py)."""
    n = copy_number(root)
    return "game-%d" % n if n else "game"


def same_folder(a, b):
    """Whether two folder paths are one folder, links and case aside."""
    def full(p):
        return os.path.normcase(os.path.realpath(p)).rstrip("\\/")
    return full(a) == full(b)


def game_pids(root):
    """The running TheForest.exe processes started from this game folder (Windows only)."""
    import ctypes
    from ctypes import wintypes
    k = ctypes.WinDLL("kernel32", use_last_error=True)
    k.OpenProcess.restype = wintypes.HANDLE
    k.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
    k.CloseHandle.argtypes = [wintypes.HANDLE]
    k.QueryFullProcessImageNameW.argtypes = [wintypes.HANDLE, wintypes.DWORD, wintypes.LPWSTR,
                                             ctypes.POINTER(wintypes.DWORD)]
    pids = (wintypes.DWORD * 8192)()
    used = wintypes.DWORD()
    ctypes.WinDLL("psapi").EnumProcesses(ctypes.byref(pids), ctypes.sizeof(pids), ctypes.byref(used))
    found = []
    for pid in pids[:used.value // ctypes.sizeof(wintypes.DWORD)]:
        h = k.OpenProcess(0x1000, False, pid)  # PROCESS_QUERY_LIMITED_INFORMATION
        if not h:
            continue
        try:
            buf = ctypes.create_unicode_buffer(1024)
            size = wintypes.DWORD(1024)
            if k.QueryFullProcessImageNameW(h, 0, buf, ctypes.byref(size)):
                folder, exe = os.path.split(buf.value)
                if exe.lower() == "theforest.exe" and same_folder(folder, root):
                    found.append(pid)
        finally:
            k.CloseHandle(h)
    return found
