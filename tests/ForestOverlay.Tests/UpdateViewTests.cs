using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class UpdateViewTests
    {
        private static UpdateLine Of(UpdatePhase p, bool newer = false, bool installer = true, bool startupOff = false, bool gaveUp = false, bool retries = true)
        {
            return UpdateView.Of(p, newer, installer, startupOff, gaveUp, retries);
        }

        [Fact]
        public void AReasonOfOneLinePutsTheToolRowAsFarDownAsTheMock()
        {
            // T-0712-updates.html: the Tool row's text at 306.5 with "No connection", at 274.5 without; the line of
            // the game's 12-unit text is 14 units high (read on the PC, 2026-12-31: 21.6 px with 2 units under it)
            float adds = (UpdateView.ReasonTop + 14f + UpdateView.ReasonBelow) * MenuFrame.PxPerUnit;
            Assert.InRange(adds, 306.5f - 274.5f - 1f, 306.5f - 274.5f + 1.5f);
        }

        [Fact]
        public void UpToDateOffersTheCheck()
        {
            UpdateLine l = Of(UpdatePhase.UpToDate);
            Assert.Equal(UpdateView.UpToDate, l.Tag);
            Assert.Equal(UpdateAction.Check, l.Action);
            Assert.False(l.ShowLatest);
        }

        [Fact]
        public void AnUpdateIsTheHeadlineWithItsAction()
        {
            UpdateLine l = Of(UpdatePhase.Available, newer: true);
            Assert.True(l.ShowLatest);
            Assert.Equal(UpdateView.Available, l.Tag);
            Assert.Equal(UpdateAction.Update, l.Action);
            Assert.False(l.ReasonFromMessage);
        }

        [Fact]
        public void RetriesGivenUpSayWhyAndOfferTryAgain()
        {
            UpdateLine l = Of(UpdatePhase.Available, newer: true, gaveUp: true);
            Assert.Equal(UpdateAction.TryAgain, l.Action);
            Assert.True(l.ReasonFromMessage);
        }

        [Fact]
        public void DownloadingIsABar()
        {
            Assert.Equal(UpdateAction.Bar, Of(UpdatePhase.Downloading, newer: true).Action);
            Assert.Equal(UpdateView.Downloading, Of(UpdatePhase.Downloading, newer: true).Tag);
        }

        [Fact]
        public void DownloadedRestartsOnlyWithTheInstaller()
        {
            UpdateLine with = Of(UpdatePhase.Staged, newer: true);
            Assert.Equal(UpdateAction.Restart, with.Action);
            Assert.Equal(UpdateView.Downloaded, with.Tag);
            UpdateLine without = Of(UpdatePhase.Staged, newer: true, installer: false);
            Assert.Equal(UpdateAction.None, without.Action);
            Assert.True(without.ReasonFromMessage);   // the by-hand steps
        }

        [Fact]
        public void AFailedDownloadIsRedNotInstalled()
        {
            UpdateLine l = Of(UpdatePhase.Failed, newer: true);
            Assert.Equal(UpdateView.NotInstalled, l.Tag);
            Assert.True(l.TagRed);
            Assert.Equal(UpdateAction.TryAgain, l.Action);
            Assert.True(l.ReasonFromMessage);
        }

        [Fact]
        public void AFailedCheckIsNotChecked()
        {
            UpdateLine l = Of(UpdatePhase.Failed);
            Assert.Equal(UpdateView.NotChecked, l.Tag);
            Assert.False(l.TagRed);
            Assert.Equal(UpdateAction.Check, l.Action);
            Assert.False(l.ShowLatest);
        }

        [Fact]
        public void StartupOffSaysSo()
        {
            Assert.Equal(UpdateView.StartupOff, Of(UpdatePhase.Idle, startupOff: true).Reason);
            Assert.Null(Of(UpdatePhase.Idle).Reason);
        }

        [Fact]
        public void PublishingWaitsThenOffersTheCheck()
        {
            Assert.Equal(UpdateView.Waiting, Of(UpdatePhase.Publishing, newer: true).Tag);
            Assert.Equal(UpdateAction.None, Of(UpdatePhase.Publishing, newer: true).Action);
            Assert.Equal(UpdateAction.Check, Of(UpdatePhase.Publishing, newer: true, retries: false).Action);
            Assert.Equal(UpdateAction.TryAgain, Of(UpdatePhase.Retry, newer: true).Action);
            Assert.Equal(UpdateView.StillPublishing, Of(UpdatePhase.Publishing, newer: true).Reason);
            Assert.Equal(UpdateView.StillPublishing, Of(UpdatePhase.Retry, newer: true).Reason);
        }

        [Fact]
        public void EveryActionHasText()
        {
            Assert.Equal("CHECK FOR UPDATES", UpdateView.ActionText(UpdateAction.Check));
            Assert.Equal("RESTART TO INSTALL", UpdateView.ActionText(UpdateAction.Restart));
            Assert.Equal("", UpdateView.ActionText(UpdateAction.Bar));
        }

        [Fact]
        public void ReasonDropsTheRepeatedVersion()
        {
            Assert.Equal("The download does not match the release",
                UpdateView.Reason("v0.24.470 not installed: the download does not match the release", "0.24.470"));
            Assert.Equal(UpdateView.NoConnection, UpdateView.Reason("network error: Cannot resolve destination host", null));
            Assert.Equal(UpdateView.NoConnection, UpdateView.Reason("timed out", null));
            Assert.Equal("No release published yet", UpdateView.Reason("no release published yet", null));
            Assert.Equal("Close the game, delete x", UpdateView.Reason("v1.0.0 downloaded - close the game, delete x", "1.0.0"));
            Assert.Equal("", UpdateView.Reason(null, "1.0.0"));
        }

        [Fact]
        public void NoLinesSaysSo()
        {
            Assert.True(UpdateView.SaysNoNotes("0.24.468", 0));    // read: none for this version
            Assert.False(UpdateView.SaysNoNotes("0.24.468", 3));
            Assert.False(UpdateView.SaysNoNotes(null, 0));         // not read yet (checking, not checked, failed): the left column says why
        }

        [Fact]
        public void NotesApplyToThisVersionOrNewer()
        {
            Assert.True(UpdateView.NotesApply("0.24.470", "0.24.468"));
            Assert.True(UpdateView.NotesApply("0.24.468", "0.24.468"));
            Assert.False(UpdateView.NotesApply("0.24.467", "0.24.468"));
            Assert.False(UpdateView.NotesApply(null, "0.24.468"));
        }
    }
}
