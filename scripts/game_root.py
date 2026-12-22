"""Which install of The Forest this checkout drives (T-0641: several games at once).

One checkout drives one game. A second checkout (a worktree) aimed at a second copy of the game holds a
git-ignored file `.forest-root` in its top folder, written by scripts/game-copy.py:

    C:\\ForestCopies\\2

The file beats FOREST_ROOT: that is a User variable, the same in every session.
With no file every tool works on the author's install, as before. tools/BridgeMcp (GameInstall.cs),
bridge.sh and deploy.ps1 read the same file.
"""
import os
import re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
FILE = ".forest-root"
DEFAULT = r"G:\SteamLibrary\steamapps\common\The Forest"
COPY_MARKER = "forest-test-copy.txt"  # in a copy's game folder: its number, then `product=<its name>`
PRODUCT = "TheForest"  # Unity's product name: names the save folder, the options' registry key, the window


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
    """The game folder the checkout's .forest-root names, or None."""
    try:
        with open(os.path.join(checkout, FILE), encoding="utf-8-sig") as f:
            return next((l.strip() for l in f if l.strip()), None)
    except OSError:
        return None


def game_root(checkout=ROOT):
    return read_file(checkout) or user_env("FOREST_ROOT") or DEFAULT


def own_product(root):
    """The product name a copy was given (game-copy.py), or None: it still shares the author's saves."""
    try:
        with open(os.path.join(root, COPY_MARKER), encoding="utf-8-sig") as f:
            m = re.search(r"^product=(\S+)$", f.read(), re.M)
    except OSError:
        return None
    return m.group(1) if m else None


def product(root):
    return own_product(root) or PRODUCT


def saves_dir(root):
    """Where this install keeps its saves: LocalLow/SKS/<product name>."""
    return os.path.join(os.path.expanduser("~"), "AppData", "LocalLow", "SKS", product(root))


def copy_number(root):
    """The copy's number (2, 3, ...), or None for the author's install."""
    try:
        with open(os.path.join(root, COPY_MARKER), encoding="utf-8-sig") as f:
            m = re.match(r"\s*(\d+)", f.read())
    except OSError:
        return None
    return int(m.group(1)) if m else None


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
