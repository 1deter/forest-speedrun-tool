using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Runs tab's category list and page, their pure part (T-0594;
    // docs/mocks/T-0594.html rev 8, decisions.md *The quick run start* and
    // *The category list, additions*): which group a category is listed
    // under, whether and why Play cannot start it yet, the rules written
    // out as lines, the list's text for a row and where the arrow keys go.
    // ------------------------------------------------------------------
    public static class CategoryList
    {
        public const string FullGame = "FULL GAME", Miscellaneous = "MISCELLANEOUS";
        public static readonly string[] Groups = { FullGame, Miscellaneous };

        /// What a category that cannot be run says where PLAY would be. Short, upper case.
        public const string NotYet = "NOT IN THE TOOL YET";
        public const string NeedsUpdate = "UPDATE THE TOOL TO RUN IT";

        /// 0 = FULL GAME (the run ends at the end panel, on either ending or one of the two: 100%),
        /// 1 = MISCELLANEOUS (it ends on another event).
        /// The site's file has no group yet (docs/mocks/T-0594.html lists Inbounds% as
        /// miscellaneous: that one needs a `group` line, an open follow-up).
        public static int GroupOf(RunCategory c)
        {
            return c == null || c.EndEvent == RunCategory.DefaultEndEvent ||
                   c.EndEvent == EndgameEvents.EndButtonCrash || c.EndEvent == EndgameEvents.EndButtonShutdown ? 0 : 1;
        }

        /// "" = Play can start it; else why not, short (shown where PLAY would be and on the list).
        /// A run-spot category starts when it names its spot and the save's hash (T-0638),
        /// a co-op one when it starts as a new game.
        public static string NotRunnable(RunCategory c)
        {
            if (c == null) return NotYet;
            if (c.Refused.Count > 0) return NeedsUpdate;
            if (c.Multiplayer == "yes" && !c.StartsAsNewGame) return NotYet;   // a co-op run starts in the game's own lobby (T-2806)
            if (!c.StartsAsNewGame && !SpotStart.HasRunSpot(c)) return NotYet;   // T-0638: a run spot with its save's hash starts
            return "";
        }

        /// The button's word: HOST for a co-op category, else PLAY.
        public static string PlayWord(RunCategory c) { return c != null && c.Multiplayer == "yes" ? "HOST" : "PLAY"; }

        /// Whether the button carries the ENTER cap: Enter plays, but never ends an open attempt, so
        /// RESTART RUN has none (T-1050), nor has a reason in the button's place.
        public static bool EnterPlays(string notRunnable, bool attemptOpen) { return string.IsNullOrEmpty(notRunnable) && !attemptOpen; }

        /// The rules panel's lines, one rule a line: the moderators' own `rule` lines when the
        /// category has them, else written out from what the category is (never referring to another).
        public static List<string> Rules(RunCategory c)
        {
            List<string> r = new List<string>();
            if (c == null) return r;
            if (c.Rules.Count > 0)
            {
                // A ticked move is a rule too; "-" where the moderators' own lines have it.
                bool dash = false;
                for (int i = 0; i < c.Rules.Count; i++)
                {
                    string line = c.Rules[i].Trim();
                    if (line.Length == 0) continue;
                    r.Add(line);
                    if (line[0] == '-') dash = true;
                }
                List<string> moves = c.MoveRules();
                for (int i = 0; i < moves.Count; i++) r.Add(dash ? "-" + moves[i] : moves[i]);
                return r;
            }
            bool coop = c.Multiplayer == "yes";
            r.Add(c.StartsAtControl ? (coop ? "Each player's clock starts when they get control." : "The clock starts at control.")
                                    : (coop ? "Each player starts on their own first input." : "The clock starts on the first input."));
            if (coop) r.Add("The team's time is the longest.");
            r.Add(EndLine(c));
            if (c.NeedsHundredPercent) r.Add("Every required item must be held at the end, and the to-do list done.");
            string setup = SetupLine(c);
            if (setup.Length > 0) r.Add(setup);
            if (c.Banned.Count > 0) r.Add("Banned: " + string.Join("; ", c.Banned.ToArray()) + ".");
            List<string> ticked = c.MoveRules();
            for (int i = 0; i < ticked.Count; i++) r.Add(ticked[i] + ".");
            return r;
        }

        private static string EndLine(RunCategory c)
        {
            if (c.Multiplayer == "yes" && c.EndEvent == RunCategory.DefaultEndEvent)
                return "Ends when your screen shows every player at the end panel (2/2).";
            if (c.EndEvent == RunCategory.DefaultEndEvent)
                return "Ends when the E prompt disappears at the end panel, as the cutscene starts.";
            return "Ends on the game event " + c.EndEvent + ".";
        }

        private static string SetupLine(RunCategory c)
        {
            List<string> p = new List<string>();
            if (c.Difficulty != "any") p.Add("on " + c.DifficultyText);
            if (c.Creative == "yes") p.Add("in Creative");
            if (c.Creative == "no") p.Add("in survival");
            if (c.Multiplayer == "no") p.Add("single player");
            return p.Count == 0 ? "" : "Played " + string.Join(", ", p.ToArray()) + ".";
        }

        /// The runner's best as the list shows it: "27:41.300", or "" when no run (the caller says NO RUN YET).
        public static string BestText(float seconds)
        {
            if (float.IsNaN(seconds) || seconds <= 0f) return "";
            return RunsBoard.Time((double)seconds);
        }

        /// "#16" beside MY BEST; "" when the rank is unknown (not on the board, or uploads off).
        public static string RankText(int rank) { return rank > 0 ? "#" + rank : ""; }

        /// Up / Down in the list: the row `dir` steps from `focus` (-1: none yet, Down takes the first,
        /// Up the last), stopping at the ends.
        public static int MoveFocus(int focus, int dir, int count)
        {
            if (count <= 0) return -1;
            if (focus < 0) return dir >= 0 ? 0 : count - 1;
            int f = focus + (dir >= 0 ? 1 : -1);
            return f < 0 ? 0 : f >= count ? count - 1 : f;
        }

        /// Height of the list's content in px: every row, a head per non-empty group, a gap between groups.
        public static float ContentHeight(int rows, int heads, float rowH, float gap)
        {
            return (rows + heads) * rowH + Math.Max(0, heads - 1) * gap;
        }

        /// Scroll units (one row each) that cover the content, so the last row can reach the bottom.
        public static int ScrollUnits(float content, float rowH)
        {
            return (int)Math.Ceiling(content / rowH - 0.0001f);
        }

        /// The first scroll unit that shows a row spanning top..top+rowH in a view `viewH` tall.
        public static int FirstToShow(int first, float top, float rowH, float viewH)
        {
            if (top < first * rowH) return (int)Math.Floor(top / rowH);
            if (top + rowH > first * rowH + viewH) return (int)Math.Ceiling((top + rowH - viewH) / rowH - 0.0001f);
            return first;
        }
    }

    // ------------------------------------------------------------------
    // Where the Runs tab is: the list or a category's page, the rules panel
    // over it. One Esc / B steps one level back (rules, then the page).
    // Pure.
    // ------------------------------------------------------------------
    public sealed class RunsPageNav
    {
        public bool OnList = true;
        public bool RulesOpen;
        /// PLAY's warning box (T-0740): the run would not be valid.
        public bool WarnOpen;
        /// The list row the keys are on (-1 none).
        public int Focus = -1;

        // One row of the list is lit, and it is the one Enter / A opens and the arrows go on from (T-2894): the
        // row stepped to, alone, until the mouse moves; then the row under the pointer, else the focus again.
        private readonly FocusLight _light = new FocusLight();
        private int _steps, _hover = -1;
        private bool _keys;

        /// The lit row (-1 none).
        public int Lit { get { return _hover < 0 || (_keys && Focus >= 0) ? Focus : _hover; } }

        /// Once a repaint of the list: the row under the pointer (-1 none), the mouse in screen pixels, `now` in seconds.
        public void Point(int row, float mouseX, float mouseY, float now)
        {
            _hover = row;
            // the steps are counted, so a step that stays on its row (the list's end) is one too; a jump right
            // after any step is taken for the game's own (FocusLight's pad), arrow keys too
            _keys = _light.Step(_steps, mouseX, mouseY, true, now) != FocusLight.Pointer;
        }

        /// The arrow keys or a pad moved, from the lit row.
        public void Step(int dir, int count)
        {
            Focus = CategoryList.MoveFocus(Lit, dir, count);
            _steps++;
            _keys = true;
        }

        /// Back on the list, on the row the page was opened from: lit as a step is, wherever the mouse went meanwhile.
        public void ToList(int pickedRow)
        {
            OnList = true;
            RulesOpen = false;
            Focus = pickedRow;
            _steps++;
            _keys = true;
        }

        /// The tab was opened: on the remembered category's page, or the list when none.
        public void Opened(bool hasCategory) { OnList = !hasCategory; RulesOpen = false; WarnOpen = false; Focus = -1; _hover = -1; }

        public void OpenPage() { OnList = false; RulesOpen = false; WarnOpen = false; Focus = -1; _hover = -1; }

        /// A box over the page (RULES, PLAY's warning): the page takes no click.
        public bool BoxOpen { get { return RulesOpen || WarnOpen; } }

        /// Something for Esc to step out of in this tab.
        public bool LevelOpen { get { return BoxOpen || !OnList; } }

        /// One step back. False when there was nothing to leave (the menu's own back then).
        /// `pickedRow` is the list row the page was opened from: the keys land on it again.
        public bool Back(int pickedRow)
        {
            if (WarnOpen) { WarnOpen = false; return true; }
            if (RulesOpen) { RulesOpen = false; return true; }
            if (!OnList) { ToList(pickedRow); return true; }
            return false;
        }

        private int _backFrame = int.MinValue / 2;

        /// Back for one Esc: a second step asked within EscFrames of the last one is taken for the
        /// same press reaching LeaveMenuLevel twice (the pause menu's Esc read through
        /// PauseMenuEntry -> AskLeaveFocus, and the window's own EscLeavesBox / TakesEscStep), and is
        /// dropped; which two fired is for the in-game check to confirm - Esc
        /// on RULES left the category too (T-1014, author QA 2026-12-19 #46).
        public bool BackOnce(int pickedRow, int frame)
        {
            if (frame - _backFrame <= EscFrames && frame >= _backFrame) return false;
            if (!Back(pickedRow)) return false;
            _backFrame = frame;
            return true;
        }

        /// Frames one Esc press can be seen in by the two paths.
        public const int EscFrames = 2;
    }
}
