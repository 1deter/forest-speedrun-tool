"""Start The Forest with extra command-line arguments and press the Unity
launcher's Play button - what the bridge MCP server's `game launch` does
(tools/BridgeMcp/Launcher.cs), plus arguments it cannot pass.

    python scripts/launch-with-args.py -force-gfx-direct

`-force-gfx-direct` turns multithreaded rendering off: the D3D11 submission
then runs on the main thread, so the Frame line (Game/FrameTimer) times the
render thread's work inside each camera (T-0199, docs/game-notes.md *The
main camera's draw calls*). Close the game first (`game close`); after it,
the bridge answers as usual. Not started on settings that send or have no
bridge (T-2137). The game root: scripts/game_root.py.
"""
import ctypes
import ctypes.wintypes as wt
import os
import subprocess
import sys
import time

from game_root import game_root, unfit_settings

ROOT = game_root()
ENUM = ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)
WM_COMMAND = 0x0111


def text(h, fn):
    b = ctypes.create_unicode_buffer(128)
    fn(h, b, 128)
    return b.value


def click_play(pid):
    """Posts BN_CLICKED for the launcher's Play button; True when sent."""
    u = ctypes.windll.user32
    found = []

    def top(h, _):
        owner = wt.DWORD()
        u.GetWindowThreadProcessId(h, ctypes.byref(owner))
        if owner.value != pid or not u.IsWindowVisible(h):
            return True

        def child(c, _):
            if text(c, u.GetClassNameW).lower() == "button" and \
                    text(c, u.GetWindowTextW).replace("&", "").strip().startswith("Play"):
                found.append((h, c, u.GetDlgCtrlID(c)))
            return True
        u.EnumChildWindows(h, ENUM(child), 0)
        return True
    u.EnumWindows(ENUM(top), 0)
    if not found:
        return False
    h, c, cid = found[0]
    u.PostMessageW(h, WM_COMMAND, cid & 0xFFFF, c)
    return True


def main(args=None, root=ROOT):
    """Starts the game in `root` (scripts/coop-pair.py names one); 0 when Play was pressed."""
    args = sys.argv[1:] if args is None else list(args)
    exe = os.path.join(root, "TheForest.exe")
    if not os.path.isfile(exe):
        print("no " + exe)
        return 1
    why = unfit_settings(root)
    if why:
        print("not started: " + why)
        return 1
    p = subprocess.Popen([exe] + args, cwd=root)
    deadline = time.time() + 120
    while time.time() < deadline:
        time.sleep(0.4)
        if p.poll() is not None:
            print("TheForest.exe exited (code %s)" % p.returncode)
            return 1
        if click_play(p.pid):
            print("pressed Play (pid %d, args %s)" % (p.pid, " ".join(args) or "none"))
            return 0
    print("no launcher Play button within 120 s")
    return 1


if __name__ == "__main__":
    sys.exit(main())
