using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Borderless windowed as a third value of the game's own display mode
    // row (T-0587; decisions.md *Borderless windowed*).
    //
    // IL (Assembly-CSharp, 2026-12-12; game-notes *The Options display
    // mode row*): MenuOptions.Fullscreen is the row's UIPopupList.
    //   * Awake wires Fullscreen.onChange -> OnChange -> CopySettingsFromGUI
    //     unless IgnoreEvents; its tail does
    //     fs = OnOff(Fullscreen) (= items.IndexOf(value) == 0) and
    //     Screen.SetResolution(w, h, fs) when anything differs.
    //   * OnChangePreset (inside Begin / EndIgnoreEvents) sets the row back
    //     from Screen.fullScreen: GetPopupItem(Fullscreen, fs ? 0 : 1).
    //   * The < > arrows (ToggleUIPopupListSelection) cycle every item.
    // So an item added at index 2 reads as windowed to the game (its
    // SetResolution leaves fullscreen when needed); a prefix on
    // CopySettingsFromGUI tells the module which of the three was picked
    // (a prefix: CopySettingsFromGUI calls OnChangePreset itself, so the
    // OnChangePreset postfix ran first and swallowed the pick - in-game
    // check 2026-12-12),
    // and one on OnChangePreset shows the third again while borderless is
    // in force. The row's own item texts are scene data (not in the IL):
    // the third is cased like them (Data/DisplayModes.BorderlessItem).
    // ------------------------------------------------------------------
    public static class DisplayModeOption
    {
        private static Harmony _harmony;
        private static ManualLogSource _log;
        private static FieldInfo _fullscreen, _items;
        private static PropertyInfo _value;
        private static MethodInfo _begin, _end;
        private static bool _saidAdded;
        // The row's index as last seen (set by the game or shown by us): CopySettingsFromGUI
        // runs for any option's change, so only a change of this row is the runner's pick.
        private static int _seen = -1;
        // The menus built so far (the title's, the pause menu's), for Show. Weakly: a kept menu would hold
        // its unloaded world (gotcha 6, T-0056); dead ones go at the next menu built.
        private static readonly List<WeakReference> _menus = new List<WeakReference>();

        /// The mode the runner picked in the row (the module's handler).
        public static Action<DisplayMode> Picked;

        /// True while borderless is in force (the row shows its third item).
        public static Func<bool> Borderless;

        /// "on" / why not (the bridge reads it).
        public static string Status = "not installed";

        public static void Install(ManualLogSource log, string harmonyId)
        {
            if (_harmony != null) return;
            _log = log;
            try
            {
                Type menu = GameBridge.FindGameType("MenuOptions");
                Type popup = GameBridge.FindGameType("UIPopupList");
                const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                MethodInfo awake = menu == null ? null : menu.GetMethod("Awake", Inst, null, Type.EmptyTypes, null);
                MethodInfo copy = menu == null ? null : menu.GetMethod("CopySettingsFromGUI", Inst, null, Type.EmptyTypes, null);
                MethodInfo preset = menu == null ? null : menu.GetMethod("OnChangePreset", Inst, null, Type.EmptyTypes, null);
                _fullscreen = menu == null ? null : menu.GetField("Fullscreen", Inst);
                _begin = menu == null ? null : menu.GetMethod("BeginIgnoreEvents", Inst, null, Type.EmptyTypes, null);
                _end = menu == null ? null : menu.GetMethod("EndIgnoreEvents", Inst, null, Type.EmptyTypes, null);
                _items = popup == null ? null : popup.GetField("items", Inst);
                _value = popup == null ? null : popup.GetProperty("value", Inst);
                if (awake == null || copy == null || preset == null || _fullscreen == null || _items == null || _value == null)
                {
                    Status = "the game's display mode row not found - borderless windowed is not offered";
                    log.LogWarning("Display mode: " + Status + ".");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".displaymode");
                _harmony.Patch(awake, postfix: Hook("AwakePostfix"));
                _harmony.Patch(copy, prefix: Hook("CopyPrefix"));
                _harmony.Patch(preset, postfix: Hook("PresetPostfix"));
                Status = "on";
            }
            catch (Exception ex) { Status = "could not patch: " + ex.Message; log.LogWarning("Display mode: could not patch the game's display row: " + ex.Message); }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }

        /// The mode changed outside the Options (Alt+Enter): every built menu's row says `mode`. The game sets
        /// the row only when a menu is built or a preset is picked, so it went on saying the old one, and
        /// picking the mode it said did nothing.
        public static void Show(DisplayMode mode)
        {
            DropDead();
            for (int i = 0; i < _menus.Count; i++)
            {
                object menu = _menus[i].Target;
                try
                {
                    object row = _fullscreen.GetValue(menu);
                    List<string> items = Items(row);
                    if (items != null && items.Count >= 3) SetRow(menu, row, items, (int)mode);
                }
                catch (Exception ex) { _log.LogWarning("Display mode: could not set the game's display row: " + ex.Message); }
            }
        }

        // Menus whose scene is gone: collected, or destroyed and not collected yet.
        private static void DropDead()
        {
            for (int i = _menus.Count - 1; i >= 0; i--)
                if ((_menus[i].Target as UnityEngine.Object) == null) _menus.RemoveAt(i);
        }

        // The row shows item `index`, as no pick: the game ignores the change, and so does CopyPrefix.
        private static void SetRow(object menu, object row, List<string> items, int index)
        {
            _seen = index;
            if (_begin != null) _begin.Invoke(menu, null);
            try { _value.SetValue(row, items[index], null); }
            finally { if (_end != null) _end.Invoke(menu, null); }
        }

        private static HarmonyMethod Hook(string name)
        {
            return new HarmonyMethod(typeof(DisplayModeOption).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        private static List<string> Items(object row)
        {
            return row == null ? null : _items.GetValue(row) as List<string>;
        }

        // The menu is built: the row gets its third item (once per menu object).
        private static void AwakePostfix(object __instance)
        {
            try
            {
                object row = _fullscreen.GetValue(__instance);
                List<string> items = Items(row);
                DropDead();
                _menus.Add(new WeakReference(__instance));   // Awake runs once per menu
                _seen = -1;   // a new menu: its row is not set from the screen until OnChangePreset
                if (items == null || items.Count != 2) return;   // not the two the IL reads, or already added
                items.Add(DisplayModes.BorderlessItem(items[0], items[1]));
                if (!_saidAdded)
                {
                    _saidAdded = true;
                    _log.LogInfo("Display mode: added '" + items[2] + "' to the game's display row ('" + items[0] + "' / '" + items[1] + "').");
                }
            }
            catch (Exception ex) { _log.LogWarning("Display mode: could not add borderless windowed to the game's display row: " + ex.Message); }
        }

        // A change in the Options is about to be applied: which of the three the row holds,
        // read before the game's own OnChangePreset (called from inside) and its postfix run.
        private static void CopyPrefix(object __instance)
        {
            try
            {
                object row = _fullscreen.GetValue(__instance);
                List<string> items = Items(row);
                if (items == null || items.Count < 3) return;
                int index = items.IndexOf(_value.GetValue(row, null) as string);
                if (index < 0 || _seen < 0 || index == _seen) return;   // before the game set the row, nothing was picked
                _seen = index;
                if (Picked != null) Picked(DisplayModes.FromIndex(index));
            }
            catch (Exception ex) { _log.LogWarning("Display mode: could not read the game's display row: " + ex.Message); }
        }

        // The game set the row back from Screen.fullScreen (0 / 1): the third again while borderless.
        private static void PresetPostfix(object __instance)
        {
            try
            {
                object row = _fullscreen.GetValue(__instance);
                List<string> items = Items(row);
                if (items == null || items.Count < 3) return;
                _seen = items.IndexOf(_value.GetValue(row, null) as string);   // the game's own 0 / 1
                if (Borderless == null || !Borderless()) return;   // also while the module is still leaving fullscreen
                SetRow(__instance, row, items, (int)DisplayMode.Borderless);
            }
            catch (Exception ex) { _log.LogWarning("Display mode: could not show borderless windowed in the game's display row: " + ex.Message); }
        }
    }
}
