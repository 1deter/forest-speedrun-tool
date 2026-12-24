using ForestOverlay.Data;
using UnityEngine;
namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // A feature of the overlay.
    //
    // Adding one means: write a class here, override what you need,
    // and add a single line to ModuleHost.BuildDefaultModules. Nothing
    // else in the codebase has to know it exists.
    //
    // An abstract class rather than an interface because net35 has no
    // default interface members, and most modules only care about one or
    // two of these hooks.
    // ------------------------------------------------------------------
    // ModuleKind and the profiles: Core/ModuleProfile.cs (T-0471).
    public abstract class OverlayModule
    {
        protected ModuleContext Ctx;

        /// Stable identifier. Used in logs and for hotkey descriptions.
        public abstract string Id { get; }

        /// The file this module belongs in. Every module declares it.
        public abstract ModuleKind Kind { get; }

        public abstract string DisplayName { get; }

        /// True if this module owns its OWN floating window. Reserved for
        /// things that genuinely need the space (the type explorer); most
        /// features should be a tab instead.
        public virtual bool HasPanel { get { return false; } }

        /// True if this module contributes a tab to the main window.
        ///
        /// Tabs exist because a hotkey per panel does not scale: past a
        /// handful of features the user is memorising keys to find things,
        /// which is worse than one window they can navigate.
        public virtual bool HasTab { get { return false; } }

        /// The overlay feature this module is (T-0786): with it ticked off, the host drops its tab,
        /// HUD pieces, screen drawing and keys. None = always there.
        public virtual ForestOverlay.Data.Feature Feature { get { return ForestOverlay.Data.Feature.None; } }

        /// The feature its tab belongs to when only the tab is the feature's (the Runs tab is Timing;
        /// its replays are Views). Defaults to Feature.
        public virtual ForestOverlay.Data.Feature TabFeature { get { return Feature; } }

        /// A second feature that also keeps the tab (None: no other). The Runs tab is Timing's and Views'
        /// (its replays), so it goes only when both are off.
        public virtual ForestOverlay.Data.Feature TabAlsoFeature { get { return ForestOverlay.Data.Feature.None; } }

        /// A feature was ticked off (T-0786): stop what of it is running, as its keys and HUD are gone.
        public virtual void FeatureTurnedOff(ForestOverlay.Data.Feature f) { }

        public virtual string TabTitle { get { return DisplayName; } }

        /// Lower sorts first in the tab strip.
        public virtual int TabOrder { get { return 100; } }

        /// Draw the tab body. `area` is already a local coordinate space -
        /// the host has opened a GUI group - so draw from 0,0.
        public virtual void DrawTab(Rect area) { }

        /// The fullscreen menu: this tab has a level Esc / B steps out of before the menu goes
        /// back (a panel over the page, a page under a list). Checked every frame while it is the open tab.
        public virtual bool MenuLevelOpen { get { return false; } }

        /// Steps out of that level (called when MenuLevelOpen was true and Esc / B was pressed).
        public virtual void LeaveMenuLevel() { }

        /// The fullscreen menu: the open tab's own keys, read in the OnGUI that declares the menu's
        /// GUI.Window as well as inside it - IMGUI hands a key to a window's function only while that
        /// window has the focus, which it can lose until a click (T-0696). A key the tab takes is Used.
        public virtual void MenuKeysOutsideWindow() { }

        /// The fullscreen menu: a gamepad's Up / Down / A on the open tab (T-0700); B is the window's, like Esc.
        public virtual void MenuPad(PadKey k) { }

        /// True when this module writes game state and so must not be used
        /// in a submitted run. Surfaced to the user by the HUD.
        public virtual bool IsPracticeOnly { get { return false; } }

        /// True if this panel wants the player held still while it is
        /// open. Defaults to "any panel", because clicking around a window
        /// while the camera drifts is unusable - the lock also stops
        /// camera look, since SimpleMouseRotator.Update reads
        /// FirstPersonCharacter.Locked.
        ///
        /// This does write game state, so it is reported by the practice
        /// marker. The player is always held while an overlay window is open
        /// (author, 2026-12-12); only a panel that overrides this lets go.
        public virtual bool WantsPlayerLock { get { return HasPanel; } }

        /// True while this module needs the player held still whether or
        /// not any window is open - freecam, which steers a detached view
        /// with keys the body would otherwise also act on. The host holds
        /// the lock and blocks game input for as long as any module says
        /// so. Unlike WantsPlayerLock it ignores the "hold player while a
        /// panel is open" setting: that is about windows, this is not.
        public virtual bool HoldsPlayer { get { return false; } }

        /// An in-world mode is on (the zone editor, a replay, freecam; T-0783): the HUD
        /// column hides but its FOREST OVERLAY title line, which stays top left in every
        /// mode (author, 2026-12-16); the mode draws its own title and key row.
        public virtual bool ModeOn { get { return false; } }

        /// While ModeOn, the HUD's pieces hide but the title line and the run code
        /// (the timer panel, placed values; T-0810, mock T-0712-modes). The replay
        /// says false: it shows the timer and the inputs by its own switches.
        public virtual bool ModeHidesHud { get { return true; } }

        /// The player is held in place (the lock) but the game's input is
        /// left alone: a module that waits for the runner's own first input
        /// (the restart hold, T-0497) reads the game's keys, which the Menu
        /// key map the host sets for HoldsPlayer would switch off.
        public virtual bool HoldsPlayerKeepInput { get { return false; } }

        /// The mouse is free for this module's on-screen controls with no
        /// window open (the replay bar, T-0369). Only counts while the
        /// module is live; the pointer is the window's, as with a panel.
        public virtual bool WantsMouse { get { return false; } }

        /// The game's own menus read no input, with no window open (Game/MenuShield): the freecam
        /// flying at the title screen, whose locked pointer sits on a title button (I-0492).
        public virtual bool ShieldsGameMenus { get { return false; } }

        public bool PanelOpen;

        /// Set by ModuleHost at registration so a module can open or close
        /// its own panel from a hotkey without reaching for a global.
        public ModuleHost Host;

        /// The module's place in the host's list (set at registration).
        public int Index = -1;

        protected void TogglePanel()
        {
            if (Host != null) Host.TogglePanel(this);
        }

        /// Opens the main window focused on this module's tab. Used by the
        /// optional per-feature hotkeys, which are unbound by default -
        /// one key for the window is enough for most people.
        protected void OpenMyTab()
        {
            if (Host == null) return;

            Modules.MainWindowModule main = Host.Find<Modules.MainWindowModule>();
            if (main != null) main.OpenAt(this);
        }

        /// True while the main window is open on this module's tab - for a
        /// Tick that only needs to rebuild what the tab shows. PanelOpen is
        /// about a module's OWN window and is never set for a tab.
        protected bool TabShowing
        {
            get
            {
                if (Host == null) return false;
                Modules.MainWindowModule main = Host.Find<Modules.MainWindowModule>();
                return main != null && main.IsShowing(this);
            }
        }

        public virtual void Initialise(ModuleContext ctx) { Ctx = ctx; }

        /// Called once per frame from Update. Do reflection and string
        /// building here, never in DrawHud/DrawPanel.
        public virtual void Tick() { }

        /// Called on the throttled HUD refresh (10 Hz), not per frame.
        public virtual void ContributeHud(HudBuilder hud) { }

        /// Declare hotkeys. Called once at startup.
        public virtual void RegisterHotkeys(HotkeyMap map) { }

        public virtual void DrawPanel(int windowId) { }

        /// Draws on the game screen itself (the splits panel), every
        /// OnGUI pass while the overlay UI is shown - under the windows.
        /// Plain GUI calls only (no GUILayout), and never allocate here.
        public virtual void DrawScreen() { }

        /// Which HUD piece DrawScreen draws, for the gate over loading
        /// screens and the title screen (Data/HudGate, T-0779): the timer
        /// says Timer, everything else is Other and hides there.
        public virtual ForestOverlay.Data.HudPiece ScreenPiece { get { return ForestOverlay.Data.HudPiece.Other; } }

        /// Like DrawScreen, but also while F5 hides the overlay: only for
        /// what a recording must show (run mode's code).
        public virtual void DrawScreenAlways() { }

        /// Why this module's HUD value `label` (HudLines' Label) shows
        /// nothing right now though ticked, or null (T-0322: Flight / Boost
        /// while the trajectory preview is off). Read in OnGUI by the HUD
        /// value lists: a cached GUIContent, never built here.
        public virtual GUIContent HudLineIdle(string label) { return null; }

        public virtual void OnPanelToggled(bool open) { }

        /// A notice's key is opening this tab at a setting (T-0784): `page` (-1 = none) and the
        /// row to light (Ctx.Lit). Called before the tab opens; a tab with no pages ignores it.
        public virtual void ShowTarget(int page, string row) { }

        /// The pages the command line's `open` offers after the tab's own name ("settings keys", T-2192),
        /// in small letters, null in the place of one that is not there now; null for a tab with none.
        public virtual string[] PageNames() { return null; }

        /// Goes to PageNames()[page]. Called before the tab opens.
        public virtual void ShowPage(int page) { }

        /// The fullscreen menu's footer for this tab, on BACK's line at the right
        /// (the Runs tab's two switches). `area` is the line's rectangle in menu units.
        public virtual void DrawMenuFooter(Rect area) { }

        /// Units this tab insets its own content from its area's left edge (the old window's
        /// padding); the fullscreen menu shifts the area left by it so every tab starts on the
        /// one 72-unit edge.
        public virtual float MenuInset { get { return 0f; } }

        /// Units the fullscreen menu pushes this tab's area down from the content top (a tab with
        /// no sub-page row starts its body at the mocks' 200 px, T-0881; MenuFrame.BodyPlain).
        public virtual float MenuBodyTop { get { return 0f; } }

        public virtual void Shutdown() { }

        /// The host switched this module off after it threw (no Shutdown
        /// follows): let go of what it holds in the game (T-1179: the time
        /// scale of the first-move hold).
        public virtual void Failed() { }
    }
}
