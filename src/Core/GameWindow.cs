using System;
using System.Runtime.InteropServices;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The game's own window through Win32 (T-0587, borderless windowed):
    // find it, read and set its style, fill its monitor. Unity 5.6 has no
    // API for any of it. Everything here is allocation-free (structs by
    // ref), so it can run from a tick. A missing user32 (not Windows) or a
    // window that is not found makes Ok false, once, and nothing else.
    // ------------------------------------------------------------------
    public static class GameWindow
    {
        private const int GwlStyle = -16;
        private const uint MonitorDefaultToNearest = 2;
        private const uint SwpNoZOrder = 0x0004, SwpNoOwnerZOrder = 0x0200, SwpFrameChanged = 0x0020, SwpShowWindow = 0x0040;

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { public int Size; public Rect Monitor; public Rect Work; public uint Flags; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();
        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int index, int value);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);
        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);
        [DllImport("user32.dll")]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int w, int h, uint flags);

        private static IntPtr _hwnd;
        private static bool _failed;

        /// Why the window can not be reached (null while it can).
        public static string Failure { get; private set; }

        /// Finds the game's window (Unity's window class, in this process). False with
        /// Failure set when it is not there or user32 is missing.
        public static bool Find()
        {
            if (_hwnd != IntPtr.Zero) return true;
            if (_failed) return false;
            try
            {
                uint me = GetCurrentProcessId();
                IntPtr w = IntPtr.Zero;
                while ((w = FindWindowEx(IntPtr.Zero, w, "UnityWndClass", null)) != IntPtr.Zero)
                {
                    uint pid;
                    GetWindowThreadProcessId(w, out pid);
                    if (pid == me) { _hwnd = w; return true; }
                }
                Failure = "the game's window was not found";
                return false;   // not latched: the window can appear later
            }
            catch (Exception ex)   // DllNotFound / EntryPointNotFound: not Windows
            {
                _failed = true;
                Failure = "the window can not be changed here (" + ex.GetType().Name + ")";
                return false;
            }
        }

        public static uint Style()
        {
            return Find() ? unchecked((uint)GetWindowLong(_hwnd, GwlStyle)) : 0u;
        }

        public static void SetStyle(uint style)
        {
            if (!Find()) return;
            SetWindowLong(_hwnd, GwlStyle, unchecked((int)style));
        }

        /// True while the window is minimised.
        public static bool Minimised()
        {
            return Find() && IsIconic(_hwnd);
        }

        /// The monitor the window is mostly on.
        public static bool Monitor(out Rect rect)
        {
            rect = new Rect();
            if (!Find()) return false;
            IntPtr mon = MonitorFromWindow(_hwnd, MonitorDefaultToNearest);
            if (mon == IntPtr.Zero) return false;
            MonitorInfo info = new MonitorInfo();
            info.Size = Marshal.SizeOf(typeof(MonitorInfo));
            if (!GetMonitorInfo(mon, ref info)) return false;
            rect = info.Monitor;
            return true;
        }

        /// True when the window covers exactly its monitor.
        public static bool FillsMonitor()
        {
            Rect mon, win;
            if (!Monitor(out mon) || !GetWindowRect(_hwnd, out win)) return false;
            return win.Left == mon.Left && win.Top == mon.Top && win.Right == mon.Right && win.Bottom == mon.Bottom;
        }

        /// Moves the window over its whole monitor and makes a style change take effect.
        public static bool Fill()
        {
            Rect mon;
            if (!Monitor(out mon)) return false;
            return SetWindowPos(_hwnd, IntPtr.Zero, mon.Left, mon.Top, mon.Right - mon.Left, mon.Bottom - mon.Top,
                SwpNoZOrder | SwpNoOwnerZOrder | SwpFrameChanged | SwpShowWindow);
        }

        /// Makes a style change take effect without moving the window.
        public static void Refresh()
        {
            Rect win;
            if (!Find() || !GetWindowRect(_hwnd, out win)) return;
            SetWindowPos(_hwnd, IntPtr.Zero, win.Left, win.Top, win.Right - win.Left, win.Bottom - win.Top,
                SwpNoZOrder | SwpNoOwnerZOrder | SwpFrameChanged | SwpShowWindow);
        }
    }
}
