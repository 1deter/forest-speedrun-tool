namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Borderless windowed (T-0587; decisions.md *Borderless windowed*):
    // the pure half - the window style bits, the game's display mode row
    // and what the module does next.
    //
    // Unity 5.6 has no borderless mode (no FullScreenMode before 2018.1),
    // so the windowed game's Win32 style loses its title bar and border
    // and the window is moved over its monitor - what the Fullscreenizer
    // app runners used does. The game's Options DISPLAY row
    // (MenuOptions.Fullscreen, IL 2026-12-12) maps by index: 0 is
    // fullscreen, any other windowed; a third item (2) is borderless.
    // ------------------------------------------------------------------
    public enum DisplayMode { Fullscreen = 0, Windowed = 1, Borderless = 2 }

    /// What the module does with the window this check.
    public enum DisplayStep
    {
        None,
        /// The game is fullscreen: make it windowed first (the style is applied once it is).
        LeaveFullscreen,
        /// The windowed game has its frame back or is off its monitor: strip and fill again.
        Apply,
        /// Fullscreen came back after borderless was in force (Alt+Enter): borderless steps aside until the game is a window again (ComesBack).
        GiveUp,
    }

    public static class DisplayModes
    {
        // Win32 window styles (winuser.h).
        public const uint Caption = 0x00C00000;      // WS_CAPTION (border + title bar)
        public const uint ThickFrame = 0x00040000;   // WS_THICKFRAME
        public const uint SysMenu = 0x00080000;      // WS_SYSMENU
        public const uint MinimizeBox = 0x00020000;  // WS_MINIMIZEBOX
        public const uint MaximizeBox = 0x00010000;  // WS_MAXIMIZEBOX

        /// Everything that draws a frame or a title bar.
        public const uint Frame = Caption | ThickFrame | SysMenu | MinimizeBox | MaximizeBox;

        /// The style with no frame; every other bit (visible, clip...) kept.
        public static uint Borderless(uint style) { return style & ~Frame; }

        /// True while the window has a title bar or a sizing border.
        public static bool HasFrame(uint style) { return (style & (Caption | ThickFrame)) != 0; }

        /// The style to put back when borderless ends: the one taken off, or Unity's
        /// windowed default (title, system menu, minimise) when none was saved.
        public static uint Restored(uint now, uint saved)
        {
            if (saved != 0 && HasFrame(saved)) return saved;
            return now | Caption | SysMenu | MinimizeBox;
        }

        /// The game's display row (index of its value in the popup's items) as a mode,
        /// the way the game reads it: 0 fullscreen, the added third item borderless,
        /// anything else windowed.
        public static DisplayMode FromIndex(int index)
        {
            if (index == 0) return DisplayMode.Fullscreen;
            if (index == (int)DisplayMode.Borderless) return DisplayMode.Borderless;
            return DisplayMode.Windowed;
        }

        /// The third item's text, cased like the row's own two (the popup shows its items
        /// as they are, or through the game's translation by key - an unknown key shows as
        /// itself).
        public static string BorderlessItem(string fullscreenItem, string windowedItem)
        {
            if (IsUpper(fullscreenItem) && IsUpper(windowedItem)) return "BORDERLESS WINDOWED";
            if (IsLower(fullscreenItem) && IsLower(windowedItem)) return "borderless windowed";
            return "Borderless Windowed";
        }

        /// The next step. want: borderless is chosen; fullScreen: Unity's own flag;
        /// settling: a change was just asked for (Unity applies a resolution at the end
        /// of the frame, so the window is left alone a moment); wasWindowed: the game
        /// has been windowed since borderless was chosen; hasFrame / fillsMonitor: the
        /// window as it is now; minimised: the window is minimised (it fills nothing and is
        /// left alone - moving it would bring the game back up).
        public static DisplayStep Next(bool want, bool fullScreen, bool settling, bool wasWindowed, bool hasFrame, bool fillsMonitor, bool minimised)
        {
            if (!want || settling || minimised) return DisplayStep.None;
            if (fullScreen) return wasWindowed ? DisplayStep.GiveUp : DisplayStep.LeaveFullscreen;
            if (hasFrame || !fillsMonitor) return DisplayStep.Apply;
            return DisplayStep.None;
        }

        /// Whether borderless comes back (T-0587, Alt+Enter twice): full screen took its place without a pick in the
        /// game's Options (`aside`), and the game is a window again. Only a window with a frame counts: full screen
        /// left by Alt+Tab has none, and a minimised one is left alone.
        public static bool ComesBack(bool aside, bool fullScreen, bool minimised, bool hasFrame)
        {
            return aside && !fullScreen && !minimised && hasFrame;
        }

        /// Re-applies in a row (each check that found the window still not borderless) before
        /// the module stops trying until the window changes: something keeps undoing it.
        public const int MaxApplies = 3;

        /// Whether to apply now: streak is how many applies in a row came before this one.
        public static bool ApplyAgain(int streak) { return streak < MaxApplies; }

        private static bool IsUpper(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return s == s.ToUpperInvariant() && s != s.ToLowerInvariant();
        }

        private static bool IsLower(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return s == s.ToLowerInvariant() && s != s.ToUpperInvariant();
        }
    }
}
