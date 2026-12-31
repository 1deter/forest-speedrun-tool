"""Real OS input into The Forest (Windows SendInput), for checks the bridge's
injection cannot reach: UnityEngine.Input.GetKey / GetAxisRaw("Mouse X") and
Rewired's own reads see these, the bridge's press / axis do not (T-0302).

Brings the game window to the front first (author 2026-10-16: tests are
automatic, nobody clicks the game), then sends only while it has focus;
refuses otherwise, so it never types into another window.

  python scripts/sendinput.py move  <delay_s> <steps> <dx> <dy> <interval_s>
  python scripts/sendinput.py wheel <delay_s> <steps> <delta> <interval_s>   (120 = one notch up)
  python scripts/sendinput.py key   <delay_s> <scancode hex> <hold_s> [repeats] [gap_s]   (W = 11; the arrows and their
                                              like with E0 before: Down = E050, Up = E048)
  python scripts/sendinput.py typed <delay_s> <scancode hex> <hold_s>   (held with a keyboard's own repeats, for text)
  python scripts/sendinput.py click <delay_s> <x> <y> [left|right] [hold_s]
  python scripts/sendinput.py hover <delay_s> <x> <y>
  python scripts/sendinput.py glide <delay_s> <x> <y> [seconds]   (from where the cursor is, slowly, no button)
  python scripts/sendinput.py drag  <delay_s> <x> <y> <to x> <to y> [seconds]   (left button held, in small steps)

click / hover / glide / drag: x, y are pixels of the game's own frame (the bridge's `shot`
image, origin top-left), mapped through the window's client area, so the
overlay's IMGUI buttons can be pressed for real (2026-11-30).

Run it in the background, then sample over the bridge while it sends."""
import ctypes
import math
import sys
import time
from ctypes import wintypes

from game_root import game_pids, game_root

GAME_TITLE = "TheForest"

user32 = ctypes.WinDLL("user32", use_last_error=True)


class MOUSEINPUT(ctypes.Structure):
    _fields_ = [("dx", wintypes.LONG), ("dy", wintypes.LONG), ("mouseData", wintypes.DWORD),
                ("dwFlags", wintypes.DWORD), ("time", wintypes.DWORD), ("dwExtraInfo", ctypes.c_size_t)]


class KEYBDINPUT(ctypes.Structure):
    _fields_ = [("wVk", wintypes.WORD), ("wScan", wintypes.WORD), ("dwFlags", wintypes.DWORD),
                ("time", wintypes.DWORD), ("dwExtraInfo", ctypes.c_size_t)]


class INPUT(ctypes.Structure):
    class _U(ctypes.Union):
        _fields_ = [("mi", MOUSEINPUT), ("ki", KEYBDINPUT), ("pad", ctypes.c_byte * 32)]
    _anonymous_ = ("u",)
    _fields_ = [("type", wintypes.DWORD), ("u", _U)]


MOUSEEVENTF_MOVE, MOUSEEVENTF_WHEEL = 0x0001, 0x0800
MOUSE_DOWN_UP = {"left": (0x0002, 0x0004), "right": (0x0008, 0x0010)}

try:   # physical pixels, so client coordinates match the game's frame
    ctypes.WinDLL("user32").SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
except (AttributeError, OSError):
    pass
KEYEVENTF_EXTENDEDKEY, KEYEVENTF_KEYUP, KEYEVENTF_SCANCODE = 0x0001, 0x0002, 0x0008


def game_focused():
    # This checkout's game: with two running, both windows have the same title (T-0641).
    hwnd = user32.GetForegroundWindow()
    buf = ctypes.create_unicode_buffer(256)
    user32.GetWindowTextW(hwnd, buf, 256)
    return buf.value == GAME_TITLE and _owner(hwnd) in game_pids(game_root())


def _owner(hwnd):
    pid = wintypes.DWORD()
    user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
    return pid.value


def _game_window():
    pids = game_pids(game_root())
    found, titled = [], []
    proto = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)

    def cb(hw, _):
        if _owner(hw) in pids and user32.IsWindowVisible(hw):
            found.append(hw)
            buf = ctypes.create_unicode_buffer(256)
            user32.GetWindowTextW(hw, buf, 256)
            if buf.value == GAME_TITLE:
                titled.append(hw)
        return True

    user32.EnumWindows(proto(cb), 0)
    return (titled or found or [0])[0]


def _switch(hwnd, alt_tap):
    kernel32 = ctypes.WinDLL("kernel32")
    user32.ShowWindow(hwnd, 9)
    t_fg = user32.GetWindowThreadProcessId(user32.GetForegroundWindow(), None)
    t_me = kernel32.GetCurrentThreadId()
    user32.AttachThreadInput(t_me, t_fg, True)
    if alt_tap:
        user32.keybd_event(0x12, 0, 0, 0)
        user32.keybd_event(0x12, 0, KEYEVENTF_KEYUP, 0)
    user32.BringWindowToTop(hwnd)
    user32.SetForegroundWindow(hwnd)
    user32.AttachThreadInput(t_me, t_fg, False)
    for _ in range(20):   # the switch lands a few frames later
        if user32.GetForegroundWindow() == hwnd:
            return True
        time.sleep(0.05)
    return False


def bring_to_front():
    # Already in front: send nothing (an Alt tap is a key the game and an
    # armed Add input read, T-0449). Else the plain switch first; a background
    # process is often refused it, so the Alt tap + AttachThreadInput is the
    # fallback, said on stdout because the game may see that Alt.
    hwnd = _game_window()
    if not hwnd:
        return False
    if user32.GetForegroundWindow() == hwnd:
        return True
    if _switch(hwnd, False):
        return True
    print("sendinput: focus switch needed an Alt tap (the game may read it as a key)")
    return _switch(hwnd, True)


def mouse(dx, dy, data, flags):
    i = INPUT(type=0)
    i.mi = MOUSEINPUT(dx, dy, ctypes.c_uint32(data).value, flags, 0, 0)
    return user32.SendInput(1, ctypes.byref(i), ctypes.sizeof(INPUT))


def key(scan, up):
    # without the E0 mark 50 is the number block's 2, which only is Down while Num Lock is off
    more = KEYEVENTF_EXTENDEDKEY if scan > 0xFF else 0
    i = INPUT(type=1)
    i.ki = KEYBDINPUT(0, scan & 0xFF, KEYEVENTF_SCANCODE | more | (KEYEVENTF_KEYUP if up else 0), 0, 0)
    return user32.SendInput(1, ctypes.byref(i), ctypes.sizeof(INPUT))


def point_at(x, y):
    """Put the cursor on frame pixel (x, y) of the game window's client area."""
    hwnd = _game_window()
    rc = wintypes.RECT()
    user32.GetClientRect(hwnd, ctypes.byref(rc))
    pt = wintypes.POINT(0, 0)
    user32.ClientToScreen(hwnd, ctypes.byref(pt))
    if not (0 <= x < rc.right and 0 <= y < rc.bottom):
        print("sendinput: (%d, %d) is outside the %dx%d client area" % (x, y, rc.right, rc.bottom))
        return False
    user32.SetCursorPos(pt.x + x, pt.y + y)
    return True


def client_point():
    """The cursor in the game window's own pixels, kept inside it."""
    hwnd, rc, pt = _game_window(), wintypes.RECT(), wintypes.POINT(0, 0)
    user32.GetClientRect(hwnd, ctypes.byref(rc))
    user32.GetCursorPos(ctypes.byref(pt))
    user32.ScreenToClient(hwnd, ctypes.byref(pt))
    return max(0, min(rc.right - 1, pt.x)), max(0, min(rc.bottom - 1, pt.y))


def main(argv):
    if len(argv) < 2 or argv[0] not in ("move", "wheel", "key", "typed", "click", "hover", "glide", "drag"):
        print(__doc__)
        return 2
    mode, a = argv[0], argv[1:]
    if not bring_to_front():
        print("sendinput: could not bring the game window to the front")
    time.sleep(float(a[0]))
    if not game_focused():
        print("sendinput: the game window ('%s') does not have focus - nothing sent" % GAME_TITLE)
        return 1
    t0, sent = time.time(), 0
    if mode == "move":
        steps, dx, dy, iv = int(a[1]), int(a[2]), int(a[3]), float(a[4])
        for _ in range(steps):
            sent += mouse(dx, dy, 0, MOUSEEVENTF_MOVE)
            time.sleep(iv)
    elif mode == "wheel":
        steps, d, iv = int(a[1]), int(a[2]), float(a[3])
        for _ in range(steps):
            sent += mouse(0, 0, d, MOUSEEVENTF_WHEEL)
            time.sleep(iv)
    elif mode in ("click", "hover"):
        if not point_at(int(a[1]), int(a[2])):
            return 1
        time.sleep(0.1)   # IMGUI sees the hover a frame before the press
        if mode == "click":
            down, up = MOUSE_DOWN_UP[a[3] if len(a) > 3 else "left"]
            sent += mouse(0, 0, 0, down)
            time.sleep(float(a[4]) if len(a) > 4 else 0.05)
            sent += mouse(0, 0, 0, up)
    elif mode == "glide":
        x, y, n = int(a[1]), int(a[2]), max(1, int((float(a[3]) if len(a) > 3 else 1.0) * 60))
        was = client_point()
        for i in range(1, n + 1):
            k = (1 - math.cos(math.pi * i / n)) / 2
            if not game_focused() or not point_at(round(was[0] + (x - was[0]) * k), round(was[1] + (y - was[1]) * k)):
                return 1
            time.sleep(1 / 60.0)
        sent = n
    elif mode == "drag":
        x, y, to_x, to_y = (int(v) for v in a[1:5])
        if not point_at(x, y):
            return 1
        time.sleep(0.1)
        sent += mouse(0, 0, 0, MOUSE_DOWN_UP["left"][0])
        try:
            time.sleep(0.05)
            for i in range(1, 21):
                point_at(round(x + (to_x - x) * i / 20), round(y + (to_y - y) * i / 20))
                time.sleep((float(a[5]) if len(a) > 5 else 0.5) / 20)
        finally:
            sent += mouse(0, 0, 0, MOUSE_DOWN_UP["left"][1])   # never left held
    elif mode == "typed":
        scan, end = int(a[1], 16), time.time() + float(a[2])
        sent += key(scan, False)
        time.sleep(min(0.5, float(a[2])))
        while time.time() < end:
            sent += key(scan, False)   # a keyboard repeats a held key itself, SendInput does not
            time.sleep(0.033)
        sent += key(scan, True)
    else:
        scan, hold = int(a[1], 16), float(a[2])
        reps = int(a[3]) if len(a) > 3 else 1
        gap = float(a[4]) if len(a) > 4 else 0.5
        for _ in range(reps):
            sent += key(scan, False)
            time.sleep(hold)
            sent += key(scan, True)
            time.sleep(gap)
    print("sendinput: %s, %d events in %.2f s" % (mode, sent, time.time() - t0))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
