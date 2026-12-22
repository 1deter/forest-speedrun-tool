using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class HudGateTests
    {
        // loading is Game/GameLoading.Now: true on a loading screen AND on
        // the whole title screen (Scene.FinishGameLoad is false there), so
        // the title scene is told apart by atTitle.
        [Theory]
        [InlineData(false, false, false, HudScreen.Play)]
        [InlineData(true, false, false, HudScreen.Load)]
        [InlineData(true, true, false, HudScreen.Title)]
        [InlineData(false, true, false, HudScreen.Title)]
        [InlineData(false, false, true, HudScreen.Cover)]
        [InlineData(true, false, true, HudScreen.Cover)]
        [InlineData(true, true, true, HudScreen.Cover)]
        public void TheScreenUnderTheOverlay(bool loading, bool atTitle, bool cover, HudScreen screen)
        {
            Assert.Equal(screen, HudGate.ScreenOf(loading, atTitle, cover));
        }

        // "In a run" is an attempt open (I-0185): run mode on and an attempt
        // started and not ended. Between attempts - before the first F7, after
        // a reset, a death, an abort or a finish (the finish closes the
        // attempt: RunMode.Reset via EndAttempt) - it is false, so a load or
        // the title screen show nothing, as outside run mode.
        [Theory]
        [InlineData(false, false, false)]   // run mode off
        [InlineData(true, false, false)]    // run mode on, between attempts (or after a finish)
        [InlineData(true, true, true)]      // an attempt open
        [InlineData(false, true, false)]    // never both, but off wins
        public void InARunMeansAnAttemptOpen(bool runActive, bool attemptOpen, bool inAttempt)
        {
            Assert.Equal(inAttempt, HudGate.InAttempt(runActive, attemptOpen));
        }

        // A finished attempt: run mode stays on, the attempt is closed, so a
        // load or the title screen after it shows none of the HUD (checker minor 3).
        [Theory]
        [InlineData(HudScreen.Load)]
        [InlineData(HudScreen.Title)]
        public void AfterAFinishALoadOrTheTitleShowsNothing(HudScreen screen)
        {
            bool inAttempt = HudGate.InAttempt(true, false);
            foreach (HudPiece p in new[] { HudPiece.Title, HudPiece.RunCode, HudPiece.Timer, HudPiece.Other })
                Assert.False(HudGate.Shows(screen, inAttempt, false, p));
            Assert.True(HudGate.TitleLine(HudGate.WorldHidden(screen, false), true));   // the version line alone
        }

        // Every screen x attempt open or not x element kind (T-0779, the closing
        // review of the UI pass, rounds 7-9).
        [Theory]
        // In play everything shows, in an attempt or not.
        [InlineData(HudScreen.Play, false, HudPiece.Title, true)]
        [InlineData(HudScreen.Play, false, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Play, false, HudPiece.Timer, true)]
        [InlineData(HudScreen.Play, false, HudPiece.Other, true)]
        [InlineData(HudScreen.Play, true, HudPiece.Title, true)]
        [InlineData(HudScreen.Play, true, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Play, true, HudPiece.Timer, true)]
        [InlineData(HudScreen.Play, true, HudPiece.Other, true)]
        // A loading screen in an attempt: the title, the code and the timer; outside one nothing (as before).
        [InlineData(HudScreen.Load, false, HudPiece.Title, false)]
        [InlineData(HudScreen.Load, false, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Load, false, HudPiece.Timer, false)]
        [InlineData(HudScreen.Load, false, HudPiece.Other, false)]
        [InlineData(HudScreen.Load, true, HudPiece.Title, true)]
        [InlineData(HudScreen.Load, true, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Load, true, HudPiece.Timer, true)]
        [InlineData(HudScreen.Load, true, HudPiece.Other, false)]
        // The title screen: nothing, unless an attempt is still open - then the code and the timer.
        [InlineData(HudScreen.Title, false, HudPiece.Title, false)]
        [InlineData(HudScreen.Title, false, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Title, false, HudPiece.Timer, false)]
        [InlineData(HudScreen.Title, false, HudPiece.Other, false)]
        [InlineData(HudScreen.Title, true, HudPiece.Title, false)]
        [InlineData(HudScreen.Title, true, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Title, true, HudPiece.Timer, true)]
        [InlineData(HudScreen.Title, true, HudPiece.Other, false)]
        // The new-game start's black cover hides every piece, as before.
        [InlineData(HudScreen.Cover, false, HudPiece.Title, false)]
        [InlineData(HudScreen.Cover, false, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Cover, false, HudPiece.Timer, false)]
        [InlineData(HudScreen.Cover, false, HudPiece.Other, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.Title, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.Timer, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.Other, false)]
        public void WhatEachScreenShows(HudScreen screen, bool inAttempt, HudPiece piece, bool shows)
        {
            Assert.Equal(shows, HudGate.Shows(screen, inAttempt, false, piece));
        }

        [Theory]
        [InlineData(HudScreen.Play)]
        [InlineData(HudScreen.Load)]
        [InlineData(HudScreen.Title)]
        [InlineData(HudScreen.Cover)]
        public void TheHudEditorShowsTheHudItEdits(HudScreen screen)
        {
            Assert.False(HudGate.WorldHidden(screen, true));
            foreach (HudPiece p in new[] { HudPiece.Title, HudPiece.RunCode, HudPiece.Timer, HudPiece.Other })
            {
                Assert.True(HudGate.Shows(screen, false, true, p));
                Assert.True(HudGate.Shows(screen, true, true, p));
            }
        }

        // T-0810 (mock T-0712-modes): the zone editor and freecam hide the HUD's
        // pieces but the title line (its PRACTICE marker, rule 12) and the run code.
        [Fact]
        public void AModeHidesAllButTheTitleAndTheCode()
        {
            Assert.True(HudGate.Shows(HudScreen.Play, false, false, true, HudPiece.Title));
            Assert.True(HudGate.Shows(HudScreen.Play, true, false, true, HudPiece.RunCode));
            Assert.False(HudGate.Shows(HudScreen.Play, true, false, true, HudPiece.Timer));
            Assert.False(HudGate.Shows(HudScreen.Play, false, false, true, HudPiece.Other));
            Assert.True(HudGate.Shows(HudScreen.Play, true, false, false, HudPiece.Timer));
            // the screen's own gate still applies under a mode
            Assert.False(HudGate.Shows(HudScreen.Cover, true, false, true, HudPiece.Title));
        }

        [Theory]
        [InlineData(HudScreen.Play, false)]
        [InlineData(HudScreen.Load, true)]
        [InlineData(HudScreen.Title, true)]
        [InlineData(HudScreen.Cover, true)]
        public void TheWorldIsHiddenAwayFromPlay(HudScreen screen, bool hidden)
        {
            Assert.Equal(hidden, HudGate.WorldHidden(screen, false));
            // WorldHidden is the Other pieces' gate, outside an attempt and in one.
            Assert.Equal(!hidden, HudGate.Shows(screen, false, false, HudPiece.Other));
            Assert.Equal(!hidden, HudGate.Shows(screen, true, false, HudPiece.Other));
        }

        [Fact]
        public void TheTitleLineOnlyStandsInForAHiddenHud()
        {
            Assert.True(HudGate.TitleLine(true, true));
            Assert.False(HudGate.TitleLine(false, true));    // the world, or the HUD editor: the HUD's own title line
            Assert.False(HudGate.TitleLine(true, false));    // the overlay is switched off
        }
    
        [Fact]
        public void The_loading_screen_is_up_while_the_game_loads_away_from_the_title()
        {
            Assert.True(HudGate.LoadScreenUp(true, false, false));   // a load: a restart waits for it (T-1139)
            Assert.True(HudGate.LoadScreenUp(true, false, true));
            Assert.False(HudGate.LoadScreenUp(true, true, false));   // the idle title reads loading too
            Assert.True(HudGate.LoadScreenUp(true, true, true));     // a load from the title, its scene still the title's
            Assert.False(HudGate.LoadScreenUp(false, false, false)); // play
            Assert.False(HudGate.LoadScreenUp(false, true, false));
        }

        [Fact]
        public void The_layout_pass_runs_for_a_window_or_the_cover_only()
        {
            Assert.False(HudGate.NeedsLayout(true, false, false));   // nothing of ours up: the perf fix holds
            Assert.True(HudGate.NeedsLayout(true, true, false));     // a window or a notice
            Assert.True(HudGate.NeedsLayout(true, false, true));     // the start's cover (T-0949: else drawn under the game's fade)
            Assert.True(HudGate.NeedsLayout(false, false, false));   // the perf fix off
        }
    }
}
