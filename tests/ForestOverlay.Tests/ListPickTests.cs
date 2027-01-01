using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0774: one list form everywhere - the open list's state (Data/ListPick).
    public class ListPickTests
    {
        private static DropdownItem[] Opts(params string[] texts)
        {
            DropdownItem[] items = new DropdownItem[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                items[i] = texts[i].StartsWith("#") ? DropdownItem.Group(texts[i].Substring(1)) : DropdownItem.Option(texts[i]);
            return items;
        }

        private static ListPick Open(DropdownItem[] items, int selected)
        {
            ListPick p = new ListPick();
            p.SetItems(items);
            p.Open(selected);
            return p;
        }

        private static void Type(ListPick p, string s) { foreach (char c in s) p.Key(ListKey.Char, c); }

        // T-0997: a NoFilter list is a plain pick list: letters do not narrow it, Enter still takes the lit row.
        [Fact]
        public void ANoFilterListIgnoresTypedLetters()
        {
            ListPick p = new ListPick();
            p.NoFilter = true;
            p.SetItems(Opts("Tint 1", "Tint 2", "Tint 3", "Tint 4"));
            p.Open(-1);
            Type(p, "ssdsa");
            Assert.False(p.Typed);
            Assert.Equal(4, p.Count);
            p.Key(ListKey.Down, '\0');
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(1, p.TakeChosen());
        }

        // T-0863: a Tight list (the game's items) drops spread matches once one holds the letters together.
        [Fact]
        public void ATightListLeavesOutSpreadMatchesWhenOneIsTogether()
        {
            DropdownItem[] items = Opts("Marigold", "Modern axe", "Camcorder", "Modern bow");
            ListPick loose = Open(items, -1);
            Type(loose, "mod");
            Assert.Equal(4, loose.Count);   // the decided filter: letters in order anywhere

            ListPick p = new ListPick();
            p.Tight = true;
            p.SetItems(items);
            p.Open(-1);
            Type(p, "mod");
            Assert.Equal(2, p.Count);
            Assert.Equal(1, p.ItemAt(0));
            Assert.Equal(3, p.ItemAt(1));
            // nothing together: the spread matches stay
            p.Key(ListKey.Clear, '\0');
            p.Key(ListKey.Back, '\0');   // Ctrl+A then Backspace clears (T-0998)
            Type(p, "mrd");
            Assert.Equal(2, p.Count);   // Marigold, Camcorder
        }

        // PR 69 tester: the Item caps picker listed MODERN BOW FLASHLIGHT before MODERN BOW (the
        // catalogue's order); a Tight list breaks a tie by the shorter name, then A-Z, as Values does.
        [Fact]
        public void ATightListPutsTheShorterNameFirstOnATie()
        {
            DropdownItem[] items = Opts("Modern bow flashlight", "Modern axe", "Modern bow");
            ListPick p = new ListPick();
            p.Tight = true;
            p.SetItems(items);
            p.Open(-1);
            Type(p, "mod");
            Assert.Equal(3, p.Count);
            Assert.Equal(1, p.ItemAt(0));   // Modern axe
            Assert.Equal(2, p.ItemAt(1));   // Modern bow
            Assert.Equal(0, p.ItemAt(2));   // Modern bow flashlight

            ListPick loose = Open(items, -1);   // other lists keep their own order on a tie
            Type(loose, "mod");
            Assert.Equal(0, loose.ItemAt(0));
        }

        [Fact]
        public void ThePickIsNotOffered()
        {
            ListPick p = Open(Opts("Default", "Reload save", "Restart spot", "Revive at spot"), 1);
            Assert.Equal(3, p.Count);
            Assert.Equal(0, p.ItemAt(0));
            Assert.Equal(2, p.ItemAt(1));
            Assert.Equal(3, p.ItemAt(2));
            Assert.Equal(0, p.Cursor);   // the first choice is lit
        }

        [Fact]
        public void TakenChoicesAreNotOfferedNorTheirEmptyHeading()
        {
            bool[] taken = { false, true, false, false, false };
            ListPick p = new ListPick();
            p.SetItems(Opts("#Caves", "Cave 1", "#Food", "Berries", "Meat"));
            p.SetTaken(taken);
            p.Open(-1);
            Assert.Equal(3, p.Count);   // CAVES had only CAVE 1: its heading goes
            Assert.Equal(2, p.ItemAt(0));
            Assert.True(p.IsHeader(0));
            Assert.Equal(1, p.Cursor);   // the first choice, not the heading
            taken[3] = true;
            p.Changed();
            Assert.Equal(2, p.Count);
            Assert.Equal(4, p.ItemAt(1));
        }

        [Fact]
        public void TypingFiltersBestFirstWithLitLettersAndNoHeadings()
        {
            ListPick p = Open(Opts("#Items", "Rope", "Rebreather", "Red paint", "Flare gun"), -1);
            Type(p, "re");
            Assert.Equal("RE", p.QueryUpper);
            Assert.Equal(4, p.Count);   // R then E in order, anywhere: all four
            Assert.False(p.IsHeader(0));
            int first = p.ItemAt(0);
            Assert.True(first == 2 || first == 3);   // a word start with the letters together wins
            Assert.Contains("<color=#e3c300>RE</color>", p.LitText(first));
            Assert.False(p.Plain(first));
            Assert.Equal(0, p.Cursor);
        }

        [Fact]
        public void TypingNothingThatMatchesLeavesOneSlotForNoMatch()
        {
            ListPick p = Open(Opts("Best", "Last", "Average"), 0);
            Type(p, "zz");
            Assert.Equal(0, p.Count);
            Assert.Equal(1, p.Slots);
            Assert.Equal(-1, p.ItemAt(0));
            p.Key(ListKey.Back, '\0');
            p.Key(ListKey.Back, '\0');
            Assert.False(p.Typed);
            Assert.Equal(2, p.Count);
        }

        [Fact]
        public void ArrowsMoveTheLitRowEnterChoosesIt()
        {
            ListPick p = Open(Opts("Best", "Last", "Average", "Best segments"), 0);
            p.Key(ListKey.Down, '\0');
            p.Key(ListKey.Down, '\0');
            p.Key(ListKey.Down, '\0');   // stays on the last
            Assert.Equal(2, p.Cursor);
            p.Key(ListKey.Up, '\0');
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(2, p.TakeChosen());
            Assert.Equal(-1, p.TakeChosen());   // read once
        }

        [Fact]
        public void ClickOnAHeadingChoosesNothing()
        {
            ListPick p = Open(Opts("#A", "a1", "#B", "b1"), -1);
            Assert.Equal(-1, p.Click(0));
            Assert.Equal(1, p.Click(1));
            p.Hover(0);
            Assert.Equal(1, p.Cursor);   // a heading lights nothing: the lit row stays
            p.Hover(3);
            Assert.Equal(3, p.Cursor);
        }

        [Fact]
        public void AtMostEightRowsTheWheelOneRowTheLitRowKeptInView()
        {
            string[] t = new string[12];
            for (int i = 0; i < t.Length; i++) t[i] = "Choice " + i;
            ListPick p = Open(Opts(t), -1);
            Assert.Equal(12, p.Count);
            Assert.Equal(8, p.ShownRows);
            Assert.True(p.Scrolls);
            Assert.True(p.Wheel(3f));   // one notch
            Assert.Equal(1, p.Window.First);
            p.Wheel(300f);
            Assert.Equal(4, p.Window.First);   // no further than the last row
            p.Open(-1);
            for (int i = 0; i < 9; i++) p.Key(ListKey.Down, '\0');
            Assert.Equal(9, p.Cursor);
            Assert.Equal(2, p.Window.First);   // the lit row is the last shown
        }

        [Fact]
        public void EnterNeverPicksARowScrolledOutOfView()
        {
            string[] t = new string[20];
            for (int i = 0; i < t.Length; i++) t[i] = "Choice " + i;
            ListPick p = Open(Opts(t), -1);
            Assert.True(p.ScrollTo(5));
            Assert.Equal(5, p.Cursor);            // gone at the top: the first in view
            Assert.False(p.ScrollTo(5));
            p.ScrollTo(99);
            Assert.Equal(12, p.Window.First);     // no further than the last row
            p.Key(ListKey.Down, '\0');
            Assert.Equal(13, p.Cursor);
            p.ScrollTo(2);
            Assert.Equal(9, p.Cursor);            // gone at the bottom: the last in view
            Assert.False(p.UserLit);
            p.Wheel(3f);
            Assert.Equal(9, p.Cursor);            // still in view: it stays
            p.Hover(4);                           // the row under the pointer after the notch
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(7, p.TakeChosen());
        }

        [Fact]
        public void ScrollingAFreeTextListKeepsTheTypedLetters()
        {
            string[] t = new string[20];
            for (int i = 0; i < t.Length; i++) t[i] = "Choice " + i;
            ListPick p = new ListPick { FreeText = true };
            p.SetItems(Opts(t));
            p.Open(-1);
            Type(p, "ch");
            p.Key(ListKey.Down, '\0');
            p.ScrollTo(12);
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(-1, p.TakeChosen());
            Assert.Equal("ch", p.TakeTyped());
            p.Hover(3);                           // lit on the way to the bar, which was then taken
            p.Leave();
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(-1, p.TakeChosen());
            Assert.Equal("ch", p.TakeTyped());
        }

        [Fact]
        public void EscRestoresByOpeningAgainOnThePick()
        {
            ListPick p = Open(Opts("Best", "Last", "Average"), 1);
            Type(p, "av");
            Assert.True(p.Typed);
            p.Open(1);   // what closing and opening again does: the letters go, the pick stays
            Assert.False(p.Typed);
            Assert.Equal(1, p.Selected);
            Assert.Equal(2, p.Count);
        }

        [Fact]
        public void RowsAreCachedUntilTheLettersChange()
        {
            ListPick p = Open(Opts("Rope", "Rebreather", "Red paint"), -1);
            Type(p, "re");
            string a = p.LitText(p.ItemAt(0));
            Assert.Same(a, p.LitText(p.ItemAt(0)));   // no rebuild on a plain read
            p.Key(ListKey.Clear, '\0');
            p.Key(ListKey.Back, '\0');   // Ctrl+A then Backspace clears (T-0998)
            Assert.False(p.Typed);
            Assert.True(p.Plain(0));
        }

        [Fact]
        public void AFreeTextListsEnterKeepsTheTypedLettersEvenWhenAGroupMatches()
        {
            // mock T-0712-practice.html new2 (ENTER KEEP): "ca" beside CAVES and CHALLENGES is a new group
            ListPick p = Open(Opts("Caves", "Challenges"), -1);
            p.FreeText = true;
            Type(p, "ca ");
            Assert.Equal(0, p.Cursor);                 // the best match is lit by the list
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(-1, p.TakeChosen());
            Assert.Equal("ca", p.TakeTyped());          // kept, trimmed
            Assert.Null(p.TakeTyped());
        }

        [Fact]
        public void AFreeTextListsEnterTakesARowTheRunnerLit()
        {
            ListPick p = Open(Opts("Caves", "Challenges"), -1);
            p.FreeText = true;
            Type(p, "ca");
            p.Key(ListKey.Down, '\0');
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(1, p.TakeChosen());           // the arrows lit CHALLENGES
            Assert.Null(p.TakeTyped());
            Type(p, "v");                               // new letters: the lit row is the list's again
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(-1, p.TakeChosen());
            Assert.Equal("cav", p.TakeTyped());
            p.Hover(0);                                 // the mouse lights a row
            p.Key(ListKey.Enter, '\0');
            Assert.Equal(0, p.TakeChosen());
        }

        [Fact]
        public void TabCompletesTheLettersToTheLitMatch()
        {
            ListPick p = Open(Opts("Caves", "Challenges"), -1);
            p.FreeText = true;
            Type(p, "chl");
            p.Key(ListKey.Tab, '\0');
            Assert.Equal("Challenges", p.Query);
            Assert.Equal(1, p.ItemOfRow(p.Cursor));
            p.Key(ListKey.Enter, '\0');
            Assert.Equal("Challenges", p.TakeTyped());  // the exact name: the caller keeps that group
            ListPick q = Open(Opts("Caves"), -1);       // not a FreeText list: Tab does nothing
            Type(q, "ca");
            Assert.True(q.Key(ListKey.Tab, '\0'));
            Assert.Equal("ca", q.Query);
        }

        [Fact]
        public void AFreeTextListsLettersTakenBackToNothingClearTheValue()
        {
            ListPick p = Open(Opts("Caves", "Challenges"), 0);
            p.FreeText = true;
            p.Key(ListKey.Enter, '\0');                // nothing touched: the pick stays
            Assert.Equal(0, p.TakeChosen());
            Assert.Null(p.TakeTyped());
            p.Open(0);
            Type(p, "x");
            p.Key(ListKey.Back, '\0');
            p.Key(ListKey.Enter, '\0');
            Assert.Equal("", p.TakeTyped());            // no group
            Assert.Equal(-1, p.TakeChosen());
            p.Open(-1);
            p.Key(ListKey.Enter, '\0');
            Assert.Equal("", p.TakeTyped());            // no pick and nothing typed: still none
        }

        [Fact]
        public void AFreeTextListWithNoMatchHasOneSlotForItsHintAndKnowsThePicksName()
        {
            ListPick p = Open(Opts("Caves", "Challenges"), 0);
            p.FreeText = true;
            Type(p, "zz");
            Assert.Equal(0, p.Count);
            Assert.Equal(1, p.Slots);                   // what Enter does, not NO MATCH (Core/Dropdown draws it)
            Assert.False(p.TypedIsPick);
            p.Key(ListKey.Clear, '\0');
            p.Key(ListKey.Back, '\0');   // Ctrl+A then Backspace clears (T-0998)
            Type(p, "CAVES ");
            Assert.True(p.TypedIsPick);                 // any case, trimmed
        }

        [Fact]
        public void AListOffersNothingWithOnlyItsPickOrTakenChoices()
        {
            ListPick p = new ListPick();
            p.SetItems(Opts("Default"));
            Assert.False(p.Offers(0));                  // one profile: no chevron, no open
            Assert.True(p.Offers(-1));
            p.SetItems(Opts("#Items", "Rope", "Rock"));
            p.SetTaken(new[] { false, true, false });
            Assert.True(p.Offers(-1));
            Assert.False(p.Offers(2));                  // a heading is not a choice; ROPE is taken
            p.SetItems(new DropdownItem[0]);
            Assert.False(p.Offers(-1));
        }

        [Fact]
        public void ControlCharactersAreNotTypedButTaken()
        {
            ListPick p = Open(Opts("a", "b"), -1);
            Assert.False(p.Key(ListKey.Char, '\0'));
            Assert.False(p.Key(ListKey.None, '\0'));
            Assert.True(p.Key(ListKey.Char, ' '));   // a leading space is ignored but used
            Assert.False(p.Typed);
        }
        // Only a row the runner lit counts as lit on a FreeText list (checker, T-0774): the
        // list's own best match is drawn unbanded, as Enter keeps the letters then.
        [Fact]
        public void TheListsOwnMatchIsNotTheRunnersLitRow()
        {
            ListPick p = new ListPick();
            p.FreeText = true;
            p.SetItems(Opts("Caves", "Plane"));
            p.Open(-1);
            Type(p, "cav");
            Assert.False(p.UserLit);
            p.Key(ListKey.Down, '\0');
            Assert.True(p.UserLit);
        }

        // A cleared group is the group a spot saved with none loads into (checker, T-0774).
        [Fact]
        public void AnEmptyGroupLoadsAsTheDefaultGroup()
        {
            Segment s = new Segment();
            SegmentFormat.ApplyKey(s, "category", "");
            Assert.Equal(SegmentFormat.DefaultGroup, s.Category);
        }
        [Fact]
        public void CtrlA_SelectsTheLetters_BackspaceOrALetterTakesThem()
        {
            // T-0998 (author QA 2026-12-19 #42): Ctrl+A cleared the letters at once; it selects them
            DropdownItem[] items = Opts("English", "Deutsch", "Francais");
            ListPick p = Open(items, 0);
            Type(p, "deu");
            p.Key(ListKey.Clear, '\0');
            Assert.Equal("deu", p.Query);
            Assert.True(p.AllSelected);
            p.Key(ListKey.Back, '\0');
            Assert.Equal("", p.Query);
            Assert.False(p.AllSelected);

            Type(p, "deu");
            p.Key(ListKey.Clear, '\0');
            p.Key(ListKey.Char, 'f');
            Assert.Equal("f", p.Query);
            Assert.False(p.AllSelected);

            p.Key(ListKey.Clear, '\0');
            p.Key(ListKey.Down, '\0');   // any other key lets the selection go
            Assert.False(p.AllSelected);
            p.Key(ListKey.Back, '\0');
            Assert.Equal("", p.Query);
        }

        [Fact]
        public void CtrlA_ThenAControlCharacter_KeepsTheLetters()
        {
            ListPick p = Open(Opts("English", "Deutsch"), 0);
            Type(p, "en");
            p.Key(ListKey.Clear, '\0');
            p.Key(ListKey.Char, '\u0001');
            Assert.Equal("en", p.Query);
        }
    }

    // T-0774: the release of a swallowed press is dropped once the frame is not drawn (Data/ReleaseSwallow).
    public class ReleaseSwallowTests
    {
        [Fact]
        public void TheSwallowedPressTakesItsReleaseOnce()
        {
            ReleaseSwallow s = new ReleaseSwallow();
            s.Drawn(10);
            s.Press(true);
            s.Drawn(11);
            Assert.True(s.Release());
            Assert.False(s.Release());
        }

        [Fact]
        public void AFrameNotDrawnAtTheReleaseForgetsThePress()
        {
            ReleaseSwallow s = new ReleaseSwallow();
            s.Drawn(10);
            s.Press(true);
            s.Drawn(13);   // not drawn at 11 and 12: the release went elsewhere
            Assert.False(s.Waiting);
            Assert.False(s.Release());   // the next real click's release goes through
        }

        [Fact]
        public void AnyPressReplacesTheKeptOne()
        {
            ReleaseSwallow s = new ReleaseSwallow();
            s.Drawn(10);
            s.Press(true);
            s.Drawn(10);   // many events in one frame
            s.Press(false);
            Assert.False(s.Release());
        }

    }
}
