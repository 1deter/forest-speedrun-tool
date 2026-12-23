using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PauseMenuTests
    {
        private static readonly string[] Names = { "Button - Continue", "Button - Options", "Button - Exit To Main Menu", "Button - Exit To Windows" };
        private static readonly float[] Ys = { -21f, -73f, -145f, -456f };

        [Fact]
        public void EntryGoesUnderOptionsAndTheLowerOnesMoveButTheBottom()
        {
            float ey; string why; List<float> n = new List<float>();
            int moved = PauseMenuLayout.Plan(Names, Ys, out ey, n, out why);
            Assert.Equal(1, moved);
            Assert.Equal(-125f, ey);
            Assert.Equal(new[] { -21f, -73f, -197f, -456f }, n.ToArray());
        }

        [Fact]
        public void AMenuWithTheEntryIsLeftAlone()
        {
            List<string> names = new List<string>(Names); names.Add(PauseMenuLayout.EntryName);
            List<float> ys = new List<float>(Ys); ys.Add(-125f);
            float ey; string why; List<float> n = new List<float>();
            Assert.Equal(-1, PauseMenuLayout.Plan(names, ys, out ey, n, out why));
            Assert.Equal("already there", why);
        }

        [Fact]
        public void NoOptionsNoEntry()
        {
            float ey; string why; List<float> n = new List<float>();
            Assert.Equal(-1, PauseMenuLayout.Plan(new[] { "Button - Continue" }, new[] { -21f }, out ey, n, out why));
            Assert.Contains("Options", why);
        }

        [Fact]
        public void ColliderCoversALongWord()
        {
            Assert.Equal(300f, PauseMenuLayout.ColliderWidth(200f));
            Assert.Equal(400f, PauseMenuLayout.ColliderWidth(392f));
        }

        [Fact]
        public void EscGoesBackOneLevel()
        {
            PauseBack b = new PauseBack();
            Assert.Equal(PauseBackStep.Pass, b.Press(false));
            b.Open();
            Assert.Equal(PauseBackStep.LeaveTextBox, b.Press(true));
            Assert.True(b.OverlayOpen);
            Assert.Equal(PauseBackStep.CloseOverlay, b.Press(false));
            Assert.Equal(PauseBackStep.Pass, b.Press(false));
        }

        // T-0809: a mode taking the screen from the overlay opened at the pause
        // menu's entry makes the close end the pause, as F2's does.
        [Fact]
        public void A_mode_taking_the_screen_closes_the_pause_menu_too()
        {
            PauseBack b = new PauseBack();
            b.ToGame();                       // overlay shut: nothing
            Assert.False(b.PausedByUs);
            b.Open();                         // the entry's click: BACK goes back to the list
            Assert.False(b.PausedByUs);
            b.ToGame();
            Assert.True(b.PausedByUs);
            b.Closed();                       // the window closed from itself
            Assert.True(b.TakePausedByUs());  // so the pause ends with it
            Assert.False(b.TakePausedByUs());
        }

        [Fact]
        public void SearchBoxSequence_FirstEscLeavesTheBox_NextGoesBack()
        {
            PauseBack b = new PauseBack();
            b.Open();
            // The caller must let go of the focus on LeaveTextBox; until it has, Esc keeps asking.
            Assert.Equal(PauseBackStep.LeaveTextBox, b.Press(true));
            Assert.Equal(PauseBackStep.CloseOverlay, b.Press(false));
            Assert.False(b.OverlayOpen);
        }

        [Fact]
        public void MenuClosingWithTheOverlayOpenBringsTheListBack()
        {
            PauseBack b = new PauseBack();
            Assert.False(b.MenuClosed());
            b.Open();
            Assert.Equal(!PauseBack.ReopenInOverlay, b.MenuClosed());
            Assert.Equal(PauseBack.ReopenInOverlay, b.ReopenPending);
        }

        [Fact]
        public void ReopenSequence_MenuClosedInTheOverlay_NextOpenIsInTheOverlay()
        {
            Assert.True(PauseBack.ReopenInOverlay);
            PauseBack b = new PauseBack();
            b.Open();
            Assert.False(b.MenuClosed());          // the list is not brought back
            Assert.True(b.ReopenPending);
            Assert.False(b.OverlayOpen);
            Assert.True(b.MenuOpened());           // the next open goes straight in
            Assert.True(b.OverlayOpen);
            Assert.False(b.MenuOpened());          // once per reopen
            // Esc still backs out one level from there.
            Assert.Equal(PauseBackStep.CloseOverlay, b.Press(false));
            Assert.False(b.MenuClosed());
            Assert.False(b.MenuOpened());          // closed by Esc: the next open is the list
        }

        // SAVE HERE in the overlay opened at the pause menu's entry closes the pause: the list is
        // out, by us. An F2 then must know that, or its BACK leaves the pause menu empty.
        [Fact]
        public void F2_in_place_of_a_pending_reopen_says_the_list_is_out_by_us()
        {
            PauseBack b = new PauseBack();
            Assert.False(b.OpenPaused());          // a plain F2: the list is looked at
            b.TakePausedByUs();
            b.Closed();
            b.Open();
            b.MenuClosed();
            Assert.True(b.ReopenPending);
            Assert.True(b.OpenPaused());
            Assert.False(b.ReopenPending);
            Assert.True(b.PausedByUs);
        }

        [Fact]
        public void ReopenSequence_ClosedOtherwiseOrNeverOpen_DoesNotReopen()
        {
            PauseBack b = new PauseBack();
            Assert.False(b.MenuOpened());
            b.Open();
            b.MenuClosed();
            b.Closed();                            // F2 / a new scene
            Assert.False(b.MenuOpened());
        }
    }
}
