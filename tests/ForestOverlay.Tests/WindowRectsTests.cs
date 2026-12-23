using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class WindowRectsTests
    {
        private static readonly WinRect Normal = new WinRect(100f, 70f, 760f, 620f);
        private static readonly WinRect Dialog = new WinRect(300f, 200f, 440f, 150f);
        private static readonly WinRect EditR = new WinRect(16f, 60f, 430f, 560f);

        [Fact]
        public void Edit_hud_never_darkens_the_game()
        {
            Assert.False(WindowRects.Backing(true, WindowMode.Edit));
            Assert.True(WindowRects.Backing(true, WindowMode.Normal));
            Assert.True(WindowRects.Backing(true, WindowMode.Ask));
            Assert.False(WindowRects.Backing(false, WindowMode.Normal));
        }

        // Walks the way DrawPanel does: switch, then place what has no rect yet.
        private static WinRect Step(WindowRects w, WinRect cur, bool editing, bool asking, WinRect place)
        {
            WinRect next;
            if (w.Switch(WindowRects.Pick(editing, asking), cur, out next)) cur = next;
            if (w.NeedsPlacing) { cur = place; w.Placed(); }
            return cur;
        }

        [Fact]
        public void EditingWinsOverTheQuestion()
        {
            Assert.Equal(WindowMode.Edit, WindowRects.Pick(true, true));
            Assert.Equal(WindowMode.Ask, WindowRects.Pick(false, true));
            Assert.Equal(WindowMode.Normal, WindowRects.Pick(false, false));
        }

        [Fact]
        public void AskThenAnswerGivesTheNormalWindowBack()
        {
            WindowRects w = new WindowRects();
            WinRect r = Step(w, Normal, false, true, Dialog);
            Assert.Equal(Dialog.W, r.W);
            r = Step(w, r, false, false, default(WinRect));
            Assert.Equal(Normal, r);
        }

        [Fact]
        public void AskEditEndEditAnswer()
        {
            WindowRects w = new WindowRects();
            WinRect r = Step(w, Normal, false, true, Dialog);
            r.X = 350f;                                   // dragged
            r = Step(w, r, true, true, EditR);
            Assert.Equal(EditR, r);
            r = Step(w, r, false, true, Dialog);          // edit ends, still unanswered
            Assert.Equal(350f, r.X);
            Assert.Equal(Dialog.W, r.W);
            r = Step(w, r, false, false, default(WinRect));
            Assert.Equal(Normal, r);
        }

        [Fact]
        public void EditQuestionAppearsEndEditAnswer()
        {
            WindowRects w = new WindowRects();
            WinRect r = Step(w, Normal, true, false, EditR);
            Assert.Equal(EditR, r);
            r = Step(w, r, true, true, EditR);            // the question turns up mid-edit
            Assert.Equal(EditR, r);
            r = Step(w, r, false, true, Dialog);          // edit ends: the dialog, centred
            Assert.Equal(Dialog, r);
            r = Step(w, r, false, false, default(WinRect));
            Assert.Equal(Normal, r);                      // not the 430-wide edit rect
        }

        [Fact]
        public void EditRectIsPlacedAgainEachTime()
        {
            WindowRects w = new WindowRects();
            WinRect r = Step(w, Normal, true, false, EditR);
            r = Step(w, r, false, false, default(WinRect));
            WinRect moved = new WinRect(500f, 60f, 430f, 560f);
            r = Step(w, r, true, false, moved);
            Assert.Equal(moved, r);
        }

        [Fact]
        public void TheQuestionIsCentredOnANewScreenAndKeepsItsPlaceWhenARowGoes()
        {
            WinRect dragged = new WinRect(350f, 210f, 440f, 150f);
            Assert.Equal(new WinRect(350f, 210f, 440f, 120f), WindowRects.Question(dragged, false, false, 1024f, 300f, 440f, 120f, 900f));
            Assert.Equal(new WinRect(292f, 300f, 440f, 150f), WindowRects.Question(dragged, false, true, 1024f, 300f, 440f, 150f, 0f));
            Assert.Equal(new WinRect(292f, 300f, 440f, 150f), WindowRects.Question(new WinRect(0f, 0f, 0f, 0f), true, false, 1024f, 300f, 440f, 150f, 0f));
        }

        [Fact]
        public void ADraggedQuestionStaysWhenASaveLoads()
        {
            WinRect put = new WinRect(379f, 300f, 540f, 150f), dragged = new WinRect(200f, 340f, 540f, 150f);
            Assert.True(WindowRects.Undragged(put, 379f, 300f));
            Assert.False(WindowRects.Undragged(dragged, 379f, 300f));
            Assert.Equal(dragged, WindowRects.Question(dragged, false, WindowRects.Undragged(dragged, 379f, 300f), 1228f, 300f, 540f, 150f, 0f));
        }

        // T-0938: the first-start box at the title, in 1080 p pixels (the menu ends at 509)
        [Theory]
        [InlineData(1920f, 580f)]    // 16:9: centred, as the mock
        [InlineData(2560f, 900f)]    // wider: centred
        [InlineData(1728f, 533f)]    // 16:10: 484 centred, so just clear of the menu
        [InlineData(1440f, 533f)]    // 4:3: still on screen
        [InlineData(1200f, 428.75f)]    // too narrow to clear it: as far right as the screen lets it
        public void TheQuestionMovesRightOnlyWhereItCoversTheTitleMenu(float screenW, float x)
        {
            float u = EditHudLayout.Unit1080, h = 1080f / u;
            WinRect r = WindowRects.Question(default(WinRect), true, false, screenW / u, 300f, AskBoxLayout.Width, 150f, AskBoxLayout.TitleMenuRight(h));
            Assert.InRange(r.X * u, x - 0.1f, x + 0.1f);
            Assert.True(r.X + r.W <= screenW / u);
        }
    }
}
