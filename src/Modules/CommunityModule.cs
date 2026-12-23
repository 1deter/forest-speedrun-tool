using System.IO;
using ForestOverlay.Core;
using ForestOverlay.Data;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The website's spots (CommunityModule.Website.cs): runners' shared
    // spots a runner can add to their list. The repo-curated community
    // packs this module once downloaded are gone (author, 2026-12-08,
    // T-0563); an install's old segments/community.txt is no longer read
    // (SegmentLibrary.RetiredCommunityFile).
    // ------------------------------------------------------------------
    public sealed partial class CommunityModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }

        public override string Id { get { return "community"; } }
        public override string DisplayName { get { return "Website spots"; } }

        private string _segmentsDir;
        private RunUploadModule _upload;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _segmentsDir = Path.Combine(ctx.ConfigDirectory, "segments");
            _upload = Host.Find<RunUploadModule>();
            if (_upload != null)
            {
                _uploadsSeen = _upload.SentCount;
                _upload.SpotGone += WebGone;
            }
            LoadEdits();
        }

        /// The Practice tab's Import view came into view (T-0254): the
        /// website's spots are asked for again when their last answer is
        /// old enough (Settings > Network's refresh switch, T-0326; off,
        /// the view offers CheckAllNow instead).
        public void ImportViewOpened()
        {
            if (!Ctx.Network.Refresh.Value) return;
            WebOpened();
        }

        /// The Import view's Check now (automatic refresh off, T-0326).
        public void CheckAllNow()
        {
            Ctx.Log.LogInfo("Community: Check now.");
            WebRefresh();
        }
    }
}
