using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Settings tab as pages (T-0748; mock docs/mocks/T-0712-settings.html
    // rev 5a, decisions.md *Settings is pages*). Pure: what the page draw
    // code asks - which group a key sits in, its short label, which rows
    // clash, the hold numbers, the one send switch, the delete phrase.
    // ------------------------------------------------------------------

    /// The pages under the tab row; the practice file's appear only when
    /// their part is registered. KEY REMAPS holds the extra game bindings (an
    /// input to a game action) in the mock's look until T-0589 ships key-to-key remaps.
    public static class SettingsPages
    {
        /// No PERFORMANCE or LOADS page (decisions.md *No Performance page*, T-0807): their
        /// switches are on the Dev build's Developer tab.
        public const int Keys = 0, Controls = 1, General = 2, Paint = 3, Deaths = 4, Game = 5;

        public static readonly string[] Titles = { "KEYS", "KEY REMAPS", "GENERAL", "PAINT", "DEATHS", "GAME" };
        /// The page row's order (T-0759, ui-pass 5.3): KEYS, KEY REMAPS, DEATHS, the practice pages
        /// (GAME and PAINT first, as the mock T-0712-practice-settings, T-0781), GENERAL.
        public static readonly int[] Order = { Keys, Controls, Deaths, Game, Paint, General };

        /// The Views tab's registry pages (T-0956): not Settings pages, but drawn from the same
        /// declarations. RUN LINES is two columns, each its own page.
        public const int ViewsRunLines = 101, ViewsRunLinesB = 102, ViewsReplay = 103;

        /// Edit HUD's option pages (T-0957): not Settings pages, drawn in the Edit HUD column from
        /// the same declarations. EditTimer / EditResults / EditInputs are the element pages;
        /// EditColumn is the Values page's THE COLUMN, EditValue the picked value's page (a tracked
        /// item's extras are rows of it); the Practice edit rows follow.
        public const int EditTimer = 201, EditResults = 202, EditInputs = 203, EditColumn = 204, EditValue = 205;

        /// The Practice tab's EDIT frame (T-0957): its left column (the spot) and its right (what is timed).
        public const int PracticeEditLeft = 207, PracticeEditRight = 208;
    }

    /// Settings > KEYS: the runner's keys in groups, two columns.
    public static class KeyPage
    {
        public const int None = -1, Runs = 0, Timer = 1, Overlay = 2, Tabs = 3, PracticeRuns = 4, Paint = 5, Other = 6,
                         ZoneEditor = 7, Replay = 8, Fly = 9, Commands = 10;

        public static readonly string[] Headings =
        {
            "RUNS", "TIMER", "OVERLAY", "OVERLAY TABS", "PRACTICE AND RUNS", "PAINT", "OTHER",
            "ZONE EDITOR", "REPLAY", "FLY", "COMMANDS",
        };

        /// The width a row's label may take: the row less the reset slot, the
        /// key's own width and a gap, so a long label never runs under its key
        /// (T-0808; audit 2026-12-17 settings-09). Never below zero.
        public static float LabelRoom(float rowW, float slotW, float keyW, float gap)
        {
            float r = rowW - slotW - keyW - gap;
            return r > 0f ? r : 0f;
        }

        /// Top to bottom: the left column, then the right.
        public static readonly int[] LeftRunFile = { Runs, Timer };
        public static readonly int[] RightRunFile = { Overlay, Commands, Tabs, Other };
        /// With the practice file the practice and run keys are one group
        /// (the author's direction: runs merge into practice); the modes' keys
        /// (T-0776: PAINT, ZONE EDITOR, REPLAY, FLY) take the right column
        /// (mock T-0712-settings screen PRACTICE FILE: SCROLLED). HOLD TO
        /// RESTART OR ABORT sits right under PRACTICE AND RUNS.
        public static readonly int[] LeftPractice = { PracticeRuns, Timer, Overlay, Commands, Tabs, Other };
        public static readonly int[] RightPractice = { Paint, ZoneEditor, Replay, Fly };

        // A group's rows in the mock's order (T-0712-settings keys, audit r3 I-0264): a runner's
        // order of use; a key not named here follows them in the order it was made.
        private static readonly string[] RowOrder =
        {
            "practice.goToSpot", "run.startNewGame", "run.abort", "run.manualSplit", "run.cycleComparison",
            "run.resultsWatch", "run.resultsToggle", "run.resultsWebsite",
            "run.showTimer", "timer.free.startStop", "timer.free.reset", "timer.free.split", "timer.free.undoSplit",
            "panel.main", "ui.toggleAll", "ui.toggleInfo", "panel.search",
            // OVERLAY TABS in the tab row's order (Data/TabOrders, T-0888: they ran in reverse)
            "tab.practice", "tab.debugview", "tab.collectibles", "tab.settings", "tab.update", "tab.qa", "tab.developer",
        };

        /// Where a key's row sits in its group: its place in the mock's order, else after them.
        public static int RowRank(string id)
        {
            for (int i = 0; i < RowOrder.Length; i++) if (string.Equals(RowOrder[i], id, StringComparison.Ordinal)) return i;
            return RowOrder.Length;
        }

        /// The rows' drawing order: by RowRank, ties in the order made (stable). `ids` in the order made.
        public static int[] RowsInOrder(string[] ids)
        {
            int n = ids == null ? 0 : ids.Length;
            int[] order = new int[n], rank = new int[n];
            for (int i = 0; i < n; i++)
            {
                int r = RowRank(ids[i]), at = i;
                while (at > 0 && rank[at - 1] > r) { order[at] = order[at - 1]; rank[at] = rank[at - 1]; at--; }
                order[at] = i;
                rank[at] = r;
            }
            return order;
        }

        /// The group of a key by its hotkey id; None for the developer keys
        /// (the Developer tab's) and a key drawn beside its switch.
        public static int Of(string id, bool practice)
        {
            if (string.IsNullOrEmpty(id)) return Other;
            if (KeyGroups.IsDeveloper(id) || KeyGroups.BesideSwitch(id)) return None;
            switch (KeyModes.Of(id))
            {
                case KeyModes.Zone: return ZoneEditor;
                case KeyModes.Replay: return Replay;
                case KeyModes.Fly: return Fly;
                case KeyModes.View: return Fly;   // read while flying freecam / noclip (T-1066)
            }
            if (id.StartsWith("cmd.", StringComparison.Ordinal)) return Commands;   // the runner's own (bind, T-1442)
            if (id.StartsWith("paint.", StringComparison.Ordinal)) return practice ? Paint : Other;
            if (id.StartsWith("timer.", StringComparison.Ordinal) || id == "run.showTimer") return Timer;
            if (id.StartsWith("run.", StringComparison.Ordinal) || id.StartsWith("practice.", StringComparison.Ordinal)
                || id.StartsWith("rec.", StringComparison.Ordinal) || id == "debug.freecam"
                || id == "debug.noclip" || id == "debug.fullbright")
                return practice ? PracticeRuns : Runs;
            if (id.StartsWith("tab.", StringComparison.Ordinal)) return Tabs;
            if (id.StartsWith("panel.", StringComparison.Ordinal) || id.StartsWith("ui.", StringComparison.Ordinal)) return Overlay;
            return Other;
        }

        /// A key cut from the 1.0 UI with its feature (author, 2026-12-16, T-0782 keep or cut): free
        /// recordings' Record / done. No key by default; its row shows only while a key is bound
        /// (a runner who bound it sees it and can clear it).
        public static bool IsCut(string id) { return string.Equals(id, "rec.toggle", StringComparison.Ordinal); }

        /// The row's group with the key's bind known: a cut key with no key has no row.
        public static int Of(string id, bool practice, bool bound)
        {
            if (!bound && IsCut(id)) return None;
            return Of(id, practice);
        }

        private static readonly string[] LabelIds =
        {
            "run.startNewGame", "run.abort", "run.manualSplit", "run.cycleComparison", "run.closeResults",
            "run.replayCamera", "run.restartCheckpoint", "run.showTimer",
            "timer.free.startStop", "timer.free.reset", "timer.free.split", "timer.free.undoSplit",
            "practice.goToSpot", "practice.saveSpot", "rec.toggle", "debug.freecam", "debug.noclip", "debug.fullbright",
            "paint.paint", "paint.erase", "paint.undo",
            "panel.main", "ui.toggleAll", "ui.toggleInfo", "panel.search",
            "zone.place", "zone.undo", "zone.turnLeft", "zone.turnRight", "zone.next", "zone.prev", "zone.grid", "zone.remove", "zone.done",
            "replay.pause", "replay.back", "replay.forward", "replay.back5", "replay.forward5", "replay.frameBack", "replay.frameForward",
            "replay.slower", "replay.faster", "replay.view", "replay.splits", "replay.inputs", "replay.actions", "replay.cursor",
            "fly.forward", "fly.back", "fly.left", "fly.right", "fly.down", "fly.up", "fly.fast", "fly.slow",
            "view.hide", "view.undo", "view.next", "view.panel",
            "live.stop", "live.click", "live.done", "live.reply",
        };
        private static readonly string[] LabelTexts =
        {
            "Start / restart the run", "Abort run", "Manual split / finish", "Next comparison", "Close the results",
            "Replay camera", "Restart from checkpoint", "Show / hide",
            "Start / stop", "Reset", "Split", "Undo split",
            "Restart", "Save spot here", "Record / done", "Freecam", "Noclip", "Fullbright",
            "Paint", "Erase", "Undo",
            "Open Forest Overlay", "Hide / show the HUD", "Hide / show the values", "Command line",
            "Place", "Undo click", "Turn grid left", "Turn grid right", "Next zone", "Previous zone", "Grid size", "Remove zone", "Done",
            "Pause", "Back 1 s", "Forward 1 s", "Back 5 s", "Forward 5 s", "Back a frame", "Forward a frame",
            "Slower", "Faster", "Next view", "Splits", "Inputs", "Actions", "Cursor",
            "Forward", "Back", "Left", "Right", "Down", "Up", "Fast", "Slow",
            "Hide shape", "Undo hide", "Next shape behind", "Filter panel",
            "Live: stop", "Live: click steps", "Live: answer", "Live: reply",   // the Dev build's live-session keys (T-0888): short as the rest
        };

        /// The row's words: short, a key's description otherwise; an
        /// "Open X tab" key is the tab's name under OVERLAY TABS.
        public static string Label(string id, string description)
        {
            for (int i = 0; i < LabelIds.Length; i++)
                if (string.Equals(id, LabelIds[i], StringComparison.Ordinal)) return LabelTexts[i];
            string d = description ?? "";
            if (id != null && id.StartsWith("tab.", StringComparison.Ordinal)
                && d.StartsWith("Open ", StringComparison.Ordinal) && d.EndsWith(" tab", StringComparison.Ordinal) && d.Length > 9)
                return d.Substring(5, d.Length - 9);
            return d;
        }
    }

    /// Two rows on one key both turn red (it still binds, as before).
    public static class KeyClash
    {
        /// `keys[i]` is row i's key code, 0 = none; true where another row has the same key.
        public static bool[] Flags(int[] keys)
        {
            bool[] f = new bool[keys == null ? 0 : keys.Length];
            for (int i = 0; i < f.Length; i++)
            {
                if (keys[i] == 0) continue;
                for (int j = 0; j < f.Length; j++)
                    if (j != i && keys[j] == keys[i]) { f[i] = true; break; }
            }
            return f;
        }
    }

    /// The two numbers of HOLD TO RESTART OR ABORT: a slider with the
    /// number beside it, which is clicked and typed; any value is kept.
    public static class HoldNumbers
    {
        /// The slider's reach; a typed number goes past it up to the Max.
        public const float HoldSlider = 2f, AfterSlider = 120f;
        public const float HoldMax = 5f, AfterMax = 3600f;   // HoldMax: HotkeyMap.HoldNow's own cap
        /// The slider's step.
        public const float HoldStep = 0.05f, AfterStep = 1f;

        /// A typed number: dot or comma, no unit; false for no number or a
        /// negative one; clamped to `max`.
        public static bool TryParse(string text, float max, out float value)
        {
            value = 0f;
            if (text == null) return false;
            string t = text.Trim().Replace(',', '.');
            if (t.EndsWith("s", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 1).Trim();
            float v;
            if (!float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return false;
            if (float.IsNaN(v) || float.IsInfinity(v) || v < 0f) return false;
            value = v > max ? max : v;
            return true;
        }

        /// Typed text the row cannot keep: red while it is typed (I-0137). Nothing typed is not red.
        public static bool Bad(string typed)
        {
            float v;
            return !string.IsNullOrEmpty(typed) && !TryParse(typed, float.MaxValue, out v);
        }

        /// "0.5", "30", "1.25": no unit mark.
        public static string Format(float v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// A slider value on its step.
        public static float Snap(float v, float step)
        {
            if (step <= 0f) return v;
            float s = (float)Math.Round(v / step) * step;
            return (float)Math.Round(s, 2);
        }

        /// Where the thumb sits, 0..1 (a value past the slider's reach sits at its end).
        public static float Fraction(float v, float reach)
        {
            if (reach <= 0f) return 0f;
            float f = v / reach;
            return f < 0f ? 0f : f > 1f ? 1f : f;
        }
    }

    /// Settings > GENERAL's My runs: one switch for finished runs and run
    /// attempts (author, 2026-12-13, I-0065 option a).
    public static class SendSwitch
    {
        /// The switch from the two old settings: on only when both were on
        /// (the one-time question's yes); one alone turns both off, since
        /// nothing is sent that the runner did not tick.
        public static bool Merged(bool runs, bool attempts) { return runs && attempts; }

        /// The two old settings disagree: they are set to Merged once.
        public static bool NeedsMerge(bool runs, bool attempts) { return runs != attempts; }
    }

    /// Settings > GAME's typed numbers (T-0781): the logs the inventory holds and an item's
    /// cap. A number out of its range is not kept (it shows red while typed).
    public static class GameNumbers
    {
        public const int LogsMin = 1, LogsMax = 99;

        /// A whole number from `min` to `max`, no sign, no unit; false otherwise.
        public static bool TryParse(string text, int min, int max, out int value)
        {
            value = 0;
            if (text == null) return false;
            string t = text.Trim();
            if (t.Length == 0 || t.Length > 6) return false;
            int v = 0;
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                if (c < '0' || c > '9') return false;
                v = v * 10 + (c - '0');
            }
            if (v < min || v > max) return false;
            value = v;
            return true;
        }

        /// Typed text that is not (yet) a number the row keeps: red. Empty is not red (nothing typed).
        public static bool Bad(string typed, int min, int max)
        {
            int v;
            return !string.IsNullOrEmpty(typed) && !TryParse(typed, min, max, out v);
        }
    }

    /// Delete my runs: the button works once the phrase is typed.
    public static class DeletePhrase
    {
        public const string Text = "delete runs";   // nothing says my (T-0773)

        public static bool Matches(string typed)
        {
            return typed != null && string.Equals(typed.Trim(), Text, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// Settings > DEATHS (T-0759, mock docs/mocks/T-0712-deaths.html rev 5):
    /// the On death answer per file and which rows apply to it.
    public static class DeathRows
    {
        /// The run file answers DEFAULT / RESTART; the practice file adds the spot answers (DeathChoice order).
        public static int AnswerIndex(DeathChoice c, bool practice)
        {
            if (practice) return (int)c;
            return c == DeathChoice.GameDeath ? 0 : 1;
        }

        public static DeathChoice ChoiceAt(int answer, bool practice)
        {
            if (answer <= 0) return DeathChoice.GameDeath;
            if (!practice) return DeathChoice.ReloadSave;
            return answer >= 3 ? DeathChoice.ReviveAtSpot : (DeathChoice)answer;
        }

        /// Cave capture, boss fight and how a reload goes act only when the
        /// answer reloads the save (the run file's RESTART is that reload);
        /// a spot answer greys them (the mock's choice, though it falls back
        /// to a reload with no spot).
        public static bool ReloadRowsApply(DeathChoice c, bool practice)
        {
            return practice ? c == DeathChoice.ReloadSave : c != DeathChoice.GameDeath;
        }

        /// A reload's status that is a failure, said in a notice.
        public static bool IsFailure(string status)
        {
            return status != null && (status.StartsWith("reload failed", StringComparison.Ordinal)
                                      || status.StartsWith("reload gave up", StringComparison.Ordinal)
                                      || status.StartsWith("reload unavailable", StringComparison.Ordinal));
        }
    }
}
