using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Practice's Share row: the upload button says when there is nothing to send (T-0728).
    public class SpotUploadButtonTests
    {
        [Fact]
        public void NoSavedRun_ButtonSaysSoAndIsGreyed()
        {
            Assert.Equal("No saved runs to upload", SpotUploadStatus.UploadSavedLabel(0));
            Assert.False(SpotUploadStatus.CanUploadSaved(true, true, 0));
        }

        [Fact]
        public void SavedRuns_ButtonUnchanged()
        {
            Assert.Equal("Upload this spot's saved runs", SpotUploadStatus.UploadSavedLabel(3));
            Assert.True(SpotUploadStatus.CanUploadSaved(true, true, 3));
        }

        [Fact]
        public void UnsavedOrUntimedSpot_StaysGreyed()
        {
            Assert.False(SpotUploadStatus.CanUploadSaved(false, true, 3));
            Assert.False(SpotUploadStatus.CanUploadSaved(true, false, 3));
        }
    }
}
