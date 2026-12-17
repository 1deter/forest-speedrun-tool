using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Every value the HUD can show (the column at the top left, or placed
    // on its own - Core/HudWidgets), for the Settings tab's
    // HUD section (runner request, docs/backlog.md *HUD*: "more control
    // over the top-left HUD, less clutter").
    //
    // A line is known by the module that writes it and its label (the
    // first argument of HudBuilder.Pair), so no module has to change for
    // its lines to become switchable. A line not listed here is always
    // shown. Locked lines are the honest labelling (CLAUDE.md *Project
    // intent*): the practice marker, ON NOW and run mode's code - they
    // are listed with why, never with a tick box.
    //
    // Pure: linked into the tests.
    // ------------------------------------------------------------------
    public sealed class HudLine
    {
        /// Module id that writes the line ("" for the plugin itself).
        public readonly string Module;
        /// HudBuilder.Pair label; null = every line of that module.
        public readonly string Label;
        /// Config key under [HUD] and the HUD layout's key; null for locked
        /// lines. An externally switched line has one for the layout only
        /// (placed on its own, text around it - T-0018), no [HUD] entry.
        public readonly string ConfigKey;
        public readonly string Name;
        public readonly string Description;
        public readonly bool DefaultOn;
        /// Honest labelling: always shown, no tick box.
        public readonly bool Locked;
        /// Switched by its own module's setting (the 100% tab's), not by [HUD].
        public readonly bool External;
        /// A single number that rises and falls: offers the trend colour
        /// (Data/HudTrend, T-0023), switched on per value in Edit HUD.
        public readonly bool Trend;
        /// The hotkey id whose key the description names (KeyText.Slot), or
        /// null; Unbound is the description while that action has no key.
        public readonly string KeyId;
        public readonly string Unbound;

        public HudLine(string module, string label, string configKey, string name, string description,
                       bool defaultOn, bool locked, bool external, bool trend = false)
            : this(module, label, configKey, name, description, defaultOn, locked, external, null, null, trend)
        {
        }

        public HudLine(string module, string label, string configKey, string name, string description,
                       bool defaultOn, bool locked, bool external, string keyId, string unbound, bool trend = false)
        {
            KeyId = keyId;
            Unbound = unbound;
            Module = module;
            Label = label;
            ConfigKey = configKey;
            Name = name;
            Description = description;
            DefaultOn = defaultOn;
            Locked = locked;
            External = external;
            Trend = trend;
        }

        /// Has a [HUD] config switch of its own.
        public bool Switchable { get { return !Locked && !External; } }
    }

    public static class HudLines
    {
        public const string PluginModule = "";
        public const string TitleLabel = "title";

        private static HudLine L(string module, string label, string key, string name, string description)
        {
            return new HudLine(module, label, key, name, description, true, false, false);
        }

        /// Off in the lean default (author, 2026-10-14, T-0336: "a lot more
        /// lean"): a runner ticks it in Edit HUD or Settings > HUD.
        private static HudLine Off(string module, string label, string key, string name, string description)
        {
            return new HudLine(module, label, key, name, description, false, false, false);
        }

        /// A line whose description names a hotkey's current key (T-0262).
        private static HudLine K(string module, string label, string key, string name, string description,
                                 string keyId, string unbound)
        {
            return new HudLine(module, label, key, name, description, true, false, false, keyId, unbound);
        }

        private static HudLine Always(string name, string description)
        {
            return new HudLine(PluginModule, null, null, name, description, true, true, false);
        }

        /// Settings order (roughly top to bottom on the HUD).
        private static readonly HudLine[] Listed =
        {
            L(PluginModule, TitleLabel, "ShowTitle", "Title",
              "The box's title: Forest Overlay and its version."),
            // A newer version also opens the Updates tab with a notice.
            Off("update", "Update", "ShowUpdate", "Update check",
              "Whether a newer version is out (or that the check worked)."),
            // Off in the lean default (author, 2026-12-13, T-0739: the title
            // line alone; "a bad habit of mine from Momentum Mod").
            new HudLine("runinfo", "Speed", "ShowSpeed", "Speed",
              "Horizontal speed (u/s).", false, false, false, trend: true),
            // One value per line (author, 2026-10-05: no "(tot x)" inside the speed).
            new HudLine("runinfo", "Total", "ShowTotalSpeed", "Total speed",
              "Speed including falling and jumping (u/s).", false, false, false, trend: true),
            Off("runinfo", "Vel", "ShowVelocity", "Velocity",
              "Velocity along x, y and z."),
            Off("runinfo", "Pos", "ShowPosition", "Position",
              "Where you stand (x, y, z)."),
            // The autosplitter's variable viewer values (T-0366).
            Off("runinfo", "Pass", "ShowPassengers", "Passengers found",
              "How many passengers you have found - the count the autosplitter's passenger splits use."),
            Off("runinfo", "Loads", "ShowLoads", "Loads",
              "How many game loads have run since the game started (the autosplitter's load counter)."),
            L("runinfo", "Lock", "ShowLockWarning", "Player hold warning",
              "Only while the window is open and cannot hold the player - says why."),
            Off("inventory", "Items", "ShowItems", "Items carried",
              "How many items you carry, and in how many stacks."),
            L("inventory", "Logs", "ShowLogs", "Logs",
              "Logs carried / cap, while logs in the inventory is on."),
            // The tracked items slots follow here (WithItemSlots).
            L("debugview", "Cam", "ShowFreecam", "Freecam",
              "FREECAM while the free camera is on."),
            L("debugview", "Flight", "ShowTrajectory", "Trajectory preview",
              "Where you come down (distance, time, speed) while the trajectory preview (Developer tab, Experimental) is on."),
            L("debugview", "Boost", "ShowBoostPreview", "Bomb boost preview",
              "The piled-up speed and distance in the pause menu during a knockback, while the trajectory preview is on."),
            K("dumps", "Dump", "ShowDumps", "Dump status",
              "What the " + KeyText.Slot + " dumps are doing.", "dump.write",
              "What the dumps are doing."),
            new HudLine("practice", "Spot", "ShowSpot", "Current spot",
              "The spot " + KeyText.Slot + " restarts.", false, false, false, "practice.goToSpot",
              "The spot the Practice tab's Restart restarts."),
            Off("practice", "Prac", "ShowPracticeStatus", "Practice messages",
              "The last practice action's result (teleport, restart, save)."),
            // The clock only (author, 2026-10-14, T-0336): it sits in the
            // splits panel by default and shows here when popped out.
            L("runtimer", "Run", "ShowRunTimer", "Run timer",
              "The run's clock, when the splits panel is off (it holds the clock while on)."),
            Off("runtimer", "Delta", "ShowRunDelta", "Live delta",
              "Ahead (-) or behind (+) right now. A dash off the comparison's path."),
            // Off until ticked (added after the HUD settings: the old look stays).
            new HudLine("runtimer", "LRT", "ShowLoadRemoved", "Load-removed time",
              "The run's clock with the game's loads taken out (LRT); the last run's between runs.",
              false, false, false),
            Off("runtimer", "Next", "ShowNextSplit", "Next split",
              "The next split's time in the comparison while a run is on (hidden where it has none)."),
            Off("runtimer", "Last", "ShowLastTime", "Last time",
              "The previous time on the segment."),
            // The one run count now that the code box has no run number
            // (author, 2026-12-16, T-0712 round 5, T-0779).
            Off("runtimer", "Attempts", "ShowAttempts", "Attempts",
              "How many runs of the segment you started, the finished ones in brackets when they differ."),
            Always("Run code",
              "Always shown during a run, even with every overlay hidden (run mode's anti-splice code)."),
        };

        /// The line list with the tracked items' slots after Logs (T-0752).
        public static readonly HudLine[] All = WithItemSlots(Listed);

        /// Index of the first item slot in All.
        public static readonly int ItemFirst = IndexOfKey(ItemValues.ShowKey(0));

        private static HudLine[] WithItemSlots(HudLine[] listed)
        {
            System.Collections.Generic.List<HudLine> all = new System.Collections.Generic.List<HudLine>(listed);
            int at = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].ConfigKey == "ShowLogs") at = i + 1;
            for (int s = 0; s < ItemValues.MaxSlots; s++)
                all.Insert(at + s, new HudLine("inventory", ItemValues.Label(s), ItemValues.ShowKey(s), "Item " + (s + 1),
                    "A tracked item's count (Edit HUD > Values > +).", false, false, false));
            return all.ToArray();
        }

        /// Whether line `index` is a tracked item's slot (listed under the items' own rows, not as a value).
        public static bool IsItemSlot(int index)
        {
            return index >= ItemFirst && ItemFirst >= 0 && index < ItemFirst + ItemValues.MaxSlots;
        }

        /// The default look's text before each value (author, 2026-10-14,
        /// T-0336: the default was "confusing without properly labelled
        /// values"): what a new profile and Reset profile start with. It is
        /// the runner's text like any other - Edit HUD's Text changes or
        /// clears it. A value that says what it is (a clock, a status, a
        /// name with its own words) has none.
        public static readonly string[][] DefaultText =
        {
            new[] { "ShowSpeed", "Speed " },
            new[] { "ShowTotalSpeed", "Total " },
            new[] { "ShowVelocity", "Vel " },
            new[] { "ShowPosition", "Pos " },
            new[] { "ShowPassengers", "Passengers " },
            new[] { "ShowLoads", "Loads " },
            new[] { "ShowItems", "Items " },
            new[] { "ShowLogs", "Logs " },
            new[] { "ShowSpot", "Spot " },
            new[] { "ShowRunDelta", "Delta " },
            new[] { "ShowLoadRemoved", "LRT " },
            new[] { "ShowNextSplit", "Next split " },
            new[] { "ShowLastTime", "Last " },
            new[] { "ShowAttempts", "Attempts " },
        };

        /// Lines listed only in the Dev build (T-0557): the trajectory preview
        /// and the dumps are Dev-only since T-0472 (a Release build would list
        /// them and they would never draw); the update check and the freecam
        /// say what the Updates notice and the mode's own title already say
        /// (T-0806, mock T-0712-edithud VALUES: the runner's values only).
        private static readonly string[] DevOnlyKeys = { "ShowUpdate", "ShowFreecam", "ShowTrajectory", "ShowBoostPreview", "ShowDumps" };

        /// The dev / practice-tool lines (Freecam, Trajectory preview, Bomb boost preview, Dump status, the update
        /// check) are listed in the Dev build only while this is on. Off (author, 2026-12-17, I-0268: "match the
        /// mock": Edit HUD's Values are Speed, Live delta, Position, Game time, Run timer, Frame rate, 100% totals,
        /// Attempts): no build lists them, and with no row to untick them their saved tick is not read, as in a
        /// Release build. The code and the saved ticks stay; the held review is T-0919.
        public static readonly bool DevLinesListed = false;

        /// Values the Edit HUD mock does not list (author, 2026-12-17: "build UI to match the mocks exactly; any
        /// feature not in a mock is cut and filed for later review", T-0849 way): Total speed, Velocity, Passengers
        /// found, Loads, Items carried, Logs, Current spot, Practice messages, Load-removed time (the mock has it as a
        /// Finish / Timer LINES row, not a value). Next split and Last time stay: the HUD mock's "placed values" state
        /// names them. While `ValuesCutToMock` is on they have no row and are not read (like DevOnlyKeys); the code,
        /// the saved ticks and the lines' modules stay. The held review is T-0919.
        public static readonly bool ValuesCutToMock = true;
        private static readonly string[] CutToMockKeys =
        {
            "ShowTotalSpeed", "ShowVelocity", "ShowPassengers", "ShowLoads", "ShowItems", "ShowLogs",
            "ShowSpot", "ShowPracticeStatus", "ShowLoadRemoved",
        };

        /// Whether the "Lock: unavailable (...)" line draws (T-0891): only while the window is open, the hold is
        /// unavailable and a player exists - on the title it told nothing and sat under Edit HUD's title line.
        /// `atTitle`: the title screen has a stand-in player (its camera rig), so a found player alone
        /// does not mean in game (T-0891).
        public static bool LockLineShown(bool playerFound, bool atTitle, bool lockAvailable, bool windowOpen)
        {
            return playerFound && !atTitle && !lockAvailable && windowOpen;
        }

        /// Lines drawn but never listed as a value (T-0806): the player hold
        /// warning is a warning that comes and goes, not a value to place.
        private static readonly string[] NeverListedKeys = { "ShowLockWarning" };

        /// This build has the dev tooling (`-c Dev` defines DEV).
#if DEV
        public static readonly bool DevBuild = true;
#else
        public static readonly bool DevBuild = false;
#endif

        /// Whether line `index` is listed to the runner (Settings > HUD,
        /// Edit HUD) in a build with or without the dev tooling.
        public static bool Offered(int index, bool devBuild)
        {
            if (index < 0 || index >= All.Length) return false;
            if (IsItemSlot(index)) return false;   // a tracked item has its own rows (Edit HUD > Values)
            if (IsTitle(index)) return false;      // a fixed element: no tick hides it (T-0782)
            string key = All[index].ConfigKey;
            if (Has(NeverListedKeys, key)) return false;
            if (ValuesCutToMock && Has(CutToMockKeys, key)) return false;
            return (devBuild && DevLinesListed) || !Has(DevOnlyKeys, key);
        }

        /// Whether line `index` draws, given its saved tick (T-0806): a line with
        /// no row in this build cannot be unticked, so its saved value is not
        /// read - a Dev-only line is off in a Release build, a never-listed one
        /// (the hold warning) is its default. The saved value is kept.
        public static bool ShownWith(int index, bool saved, bool devBuild)
        {
            if (index < 0 || index >= All.Length) return saved;
            string key = All[index].ConfigKey;
            if (Has(NeverListedKeys, key)) return All[index].DefaultOn;
            if (!(devBuild && DevLinesListed) && Has(DevOnlyKeys, key)) return false;
            if (ValuesCutToMock && Has(CutToMockKeys, key)) return false;
            return saved;
        }

        private static bool Has(string[] keys, string key)
        {
            for (int k = 0; k < keys.Length; k++)
                if (string.Equals(keys[k], key, StringComparison.Ordinal)) return true;
            return false;
        }

        /// The title line's [HUD] key. The title is a fixed element (author, 2026-12-16, T-0782
        /// keep or cut): it shows which file is loaded on video, and PRACTICE in yellow is the
        /// practice marker (rule 12) - no tick hides it; a stored ShowTitle = false is kept and
        /// not read.
        public const string TitleKey = "ShowTitle";

        public static bool IsTitle(int index)
        {
            return index >= 0 && index < All.Length && string.Equals(All[index].ConfigKey, TitleKey, StringComparison.Ordinal);
        }

        /// Offered in this build.
        public static bool Offered(int index)
        {
            return Offered(index, DevBuild);
        }

        /// The line's description with the runner's key in it: `keyName` is
        /// the current key of the line's KeyId (null / "" = unbound).
        public static string Describe(HudLine line, string keyName)
        {
            return line.KeyId == null ? line.Description : KeyText.Fill(line.Description, keyName, line.Unbound);
        }

        /// Index of the line a module's Pair writes, or -1 (not listed:
        /// always shown).
        public static int Find(string module, string label)
        {
            if (module == null) return -1;
            for (int i = 0; i < All.Length; i++)
            {
                HudLine l = All[i];
                if (l.Locked || !string.Equals(l.Module, module, StringComparison.Ordinal)) continue;
                if (l.Label == null || string.Equals(l.Label, label ?? "", StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        public static int IndexOfKey(string configKey)
        {
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].ConfigKey, configKey, StringComparison.Ordinal)) return i;
            return -1;
        }

        // --- formatting -------------------------------------------------

        /// One HUD line. Normal: the label padded to a column (today's
        /// look). Compact: the label and the value with one space, and
        /// a label-less line (pinned items) without its indent.
        public static string Pair(string label, string value, bool compact)
        {
            if (label == null) label = "";
            if (value == null) value = "";
            if (!compact) return label.PadRight(7) + value;
            if (label.Length == 0) return value.Trim();
            return label + " " + value.Trim();
        }

        /// The same in both forms since T-0603 (Compact had "FO v", a name
        /// the author dropped); the tool's full name since T-0709.
        public static string Title(string version, bool compact)
        {
            return "Forest Overlay v" + version;
        }

        /// With the practice file loaded the title ends in PRACTICE (author,
        /// 2026-12-13, T-0739: rule 12's label from here on; the run file's
        /// title has none).
        public static string Title(string version, bool compact, bool practice)
        {
            string t = Title(version, compact);
            return practice ? t + " " + Watermark.Practice : t;
        }

        public static string Speed(float speed, bool compact)
        {
            return F(speed, 2);   // the number only (author, 2026-10-05: no units on a run screen)
        }

        public static string Vector(float x, float y, float z, int decimals)
        {
            return F(x, decimals) + ", " + F(y, decimals) + ", " + F(z, decimals);
        }

        public static string Items(int total, int stacks, bool compact)
        {
            string t = total.ToString(CultureInfo.InvariantCulture);
            return compact ? t : t + "   (" + stacks.ToString(CultureInfo.InvariantCulture) + " stacks)";
        }

        /// The HUD's practice flag: a Mark reason cut to the tool's short
        /// name (author, 2026-10-10: "test bridge: screenshot" -> "test
        /// bridge", "savestate restore (load)" -> "savestate restore").
        public static string ShortReason(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return "";
            int cut = reason.Length;
            int colon = reason.IndexOf(':');
            if (colon > 0) cut = colon;
            int paren = reason.IndexOf(" (", StringComparison.Ordinal);
            if (paren > 0 && paren < cut) cut = paren;
            return reason.Substring(0, cut).Trim();
        }

        /// The short flag of a session with ModAPI loaded (T-0295; the
        /// author's word, 2026-10-10).
        public const string ModApiFlag = "ModAPI";

        /// Run mode's NOT VALID line's length cap (T-0362: the game's
        /// bottom-left cells once held it; the report and the bridge read it
        /// still).
        public const int MaxLineChars = 44;

        /// The practice marker: run mode's line when there is one (it names
        /// "ModAPI Detected" itself - said once, author 2026-10-11), else the
        /// ModAPI flag first when the session has it, then the tool's short name.
        public static string Marker(bool modApi, string runText, string reason)
        {
            return Marker(modApi, "", runText, reason);
        }

        /// With the external mods seen this session (T-0308; "" none): a
        /// "Mods: A, B" line under the ModAPI flag.
        public static string Marker(bool modApi, string mods, string runText, string reason)
        {
            if (runText != null) return runText;
            string rest = ShortReason(reason);
            if (!string.IsNullOrEmpty(mods)) rest = rest.Length == 0 ? "Mods: " + mods : "Mods: " + mods + "\n" + rest;
            if (!modApi) return rest;
            return rest.Length == 0 ? ModApiFlag : ModApiFlag + "\n" + rest;
        }

        /// Run mode's HUD line (T-0323). Flags before sessionFlags came with
        /// the session (ModAPI, other mods); the newest later flag is the
        /// action the runner just caused and is named first, the short ModAPI
        /// flag after it (no longer than the old line in the 330 px column).
        public static string RunLine(string head, System.Collections.Generic.IList<string> flags, int sessionFlags)
        {
            return RunLineCore(head, flags, sessionFlags, true);
        }

        private static string RunLineCore(string head, System.Collections.Generic.IList<string> flags, int sessionFlags, bool nameModApi)
        {
            if (flags == null || flags.Count == 0) return head;
            bool modApi = flags.Contains(AttemptFormat.ModApiFlag);
            int show = flags.Count > sessionFlags ? flags.Count - 1 : 0;
            string why = HudReason(flags[show]);
            int named = 1;
            if (nameModApi && modApi && why != AttemptFormat.ModApiFlag) { why += ", " + ModApiFlag; named = 2; }
            string more = flags.Count > named ? " +" + (flags.Count - named) : "";
            return head + " - NOT VALID: " + why + more;
        }

        /// Run mode's line in the game's bottom-left messages: nothing while
        /// the run is valid (author 2026-12-09, T-0601: the "RUN MODE #n
        /// (category) vN" line was too verbose; the code box names the run),
        /// the NOT VALID line once a flag is up. "" (not null) so the
        /// practice marker's short reason stays hidden during a run.
        public static string RunMarker(int attempt, string label, string version,
            System.Collections.Generic.IList<string> flags, int sessionFlags, int max)
        {
            if (flags == null || flags.Count == 0) return "";
            return RunLineFit(attempt, label, version, flags, sessionFlags, max);
        }

        /// The same line, never longer than max characters (T-0535): the
        /// head gives way first (version, then label, then "RUN MODE" ->
        /// "RUN"), the not-valid reason last, cut with "..".
        public static string RunLineFit(int attempt, string label, string version,
            System.Collections.Generic.IList<string> flags, int sessionFlags, int max)
        {
            string n = "#" + attempt;
            string lab = string.IsNullOrEmpty(label) ? "" : " (" + label + ")";
            string ver = string.IsNullOrEmpty(version) ? "" : " v" + version;
            string[] heads = { "RUN MODE " + n + lab + ver, "RUN MODE " + n + lab, "RUN MODE " + n, "RUN " + n };
            string line = "";
            for (int i = 0; i < heads.Length; i++)
            {
                line = RunLine(heads[i], flags, sessionFlags);
                if (line.Length <= max) return line;
            }
            if (flags == null || flags.Count == 0) return line;
            line = RunLineCore("RUN " + n, flags, sessionFlags, false);
            return line.Length <= max ? line : line.Substring(0, max - 2) + "..";
        }


        /// A flag cut for the HUD line, which must stay one grid cell
        /// (44 characters, T-0535): "the test bridge is on" -> "test bridge".
        public static string HudReason(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return "";
            string r = ShortReason(flag);
            if (r.StartsWith("the ", StringComparison.Ordinal)) r = r.Substring(4);
            if (r.EndsWith(" is on", StringComparison.Ordinal)) r = r.Substring(0, r.Length - 6);
            const string during = " during the run";
            if (r.EndsWith(during, StringComparison.Ordinal)) r = r.Substring(0, r.Length - during.Length);
            return r;
        }

        /// The update check's message; compact drops the version an
        /// up-to-date install already shows in the title.
        public static string Update(string message, bool compact)
        {
            if (message == null) return "";
            if (compact && message.StartsWith("up to date", StringComparison.Ordinal)) return "up to date";
            return message;
        }

        // The format strings themselves, made once ("F" + n was two
        // strings per number, ten times a second per HUD value).
        private static readonly string[] Formats = { "F0", "F1", "F2", "F3", "F4", "F5", "F6" };

        private static string F(float v, int decimals)
        {
            string format = decimals >= 0 && decimals < Formats.Length ? Formats[decimals]
                          : "F" + decimals.ToString(CultureInfo.InvariantCulture);
            return v.ToString(format, CultureInfo.InvariantCulture);
        }

        // --- size and place ---------------------------------------------

        /// Text sizes offered, in px; 0 = the game skin's own (today's look).
        public static readonly int[] TextSizes = { 0, 10, 11, 12, 14, 16, 18, 20, 24 };

        /// The size the skin's default renders at, for scaling the box.
        public const int DefaultTextPx = 13;
        public const float DefaultWidth = 330f;
        public const float DefaultLineHeight = 18f;

        /// Edit HUD's three words S / M / L for the column (T-0846, mock T-0712-edithud
        /// VALUES): M is the skin's own size (0, 13 px).
        public static readonly int[] ChoiceSizes = { 11, 0, 16 };

        /// The word lit for a saved size: 0 S, 1 M, 2 L, the nearest one.
        public static int SizeChoice(int px)
        {
            if (px <= 0) return 1;
            if (px <= 12) return 0;
            return px <= 14 ? 1 : 2;
        }

        public static int NearestSize(int px)
        {
            if (px <= 0) return 0;
            int best = 1;
            for (int i = 1; i < TextSizes.Length; i++)
                if (Math.Abs(TextSizes[i] - px) < Math.Abs(TextSizes[best] - px)) best = i;
            return best;
        }

        // The column's title line: Data/Watermark (T-0602, T-0709).

        public static float LineHeight(int textPx)
        {
            return textPx <= 0 ? DefaultLineHeight : (float)Math.Round(DefaultLineHeight * textPx / DefaultTextPx);
        }

        /// The box widens / narrows with the text, never past the screen.
        public static float Width(int textPx, float screenWidth)
        {
            float w = textPx <= 0 ? DefaultWidth : (float)Math.Round(DefaultWidth * textPx / DefaultTextPx);
            float max = Math.Max(160f, screenWidth - 20f);
            return Math.Min(w, max);
        }

        /// Keeps the box on screen. Applied to live drag input as well as
        /// to the saved value, so no position can read as something else
        /// (gotcha 61).
        public static float Clamp(float v, float size, float screen)
        {
            float max = Math.Max(0f, screen - size);
            if (float.IsNaN(v) || v < 0f) return 0f;
            return v > max ? max : v;
        }

        public static string SizeText(int px)
        {
            return px <= 0 ? "default" : px.ToString(CultureInfo.InvariantCulture) + " px";
        }
    }
}
