using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // What the Practice tab's ONLINE page shows of one shared spot beside
    // its name: its splits and its top times (T-0762 stage 3; mock
    // docs/mocks/T-0712-practice.html rev 9, `online`). Two reads, once
    // when the spot is picked and again when the last answer is old:
    //
    //   GET /api/spots/{id}/foseg            the spot's route - its checkpoint names and
    //                                        the route fingerprint the board is kept by
    //   GET /api/spots/{id}/{route}/board.txt   each runner's best on that route
    //
    // Both are the reads Add and Compare to already make (Data/SiteSpots,
    // Data/SiteBoard); nothing is written. One spot is read at a time; the
    // others wait their turn. With the automatic refresh off (Settings >
    // Network) nothing is asked until CHECK NOW.
    // ------------------------------------------------------------------
    public sealed partial class CommunityModule
    {
        public enum DetailState { NotAsked, Waiting, Asking, Ready, Failed }

        public sealed class WebDetail
        {
            public string Id = "";
            public DetailState State = DetailState.NotAsked;
            /// Why it failed, or what is partly missing ("" when all is well).
            public string Message = "";
            /// The spot's own file (its checkpoint names); null until read.
            public Segment Seg;
            /// Each runner's best on the spot's route, the site's order; null when the board was not read.
            public List<BoardEntry> Board;
            /// Moves with every change of the above: the page rebuilds its rows when it does.
            public int Version;
            public float At;
        }

        private readonly Dictionary<string, WebDetail> _details = new Dictionary<string, WebDetail>();
        private bool _detailBusy;

        /// The detail of the shared spot `id`, started when none is held (or the held one is old, and the
        /// automatic refresh is on). Cheap to call every frame: a lookup, no allocation once it exists.
        public WebDetail WebDetailFor(string id)
        {
            WebDetail d;
            if (!_details.TryGetValue(id, out d))
            {
                d = new WebDetail();
                d.Id = id;
                _details[id] = d;
            }
            bool auto = Ctx.Network.Refresh.Value;
            if (d.State == DetailState.NotAsked && auto) d.State = DetailState.Waiting;
            else if ((d.State == DetailState.Ready || d.State == DetailState.Failed) && auto && Time.unscaledTime > d.At + (d.State == DetailState.Failed ? WebRetryAfter : WebRecheckAfter))
                d.State = DetailState.Waiting;
            if (d.State == DetailState.Waiting && !_detailBusy && Online) StartDetail(d);
            return d;
        }

        /// CHECK NOW with the automatic refresh off: the list and the picked spot's reads, asked for now.
        public void CheckDetailNow(string id)
        {
            Ctx.Log.LogInfo("Community: Check now.");
            WebRefresh();
            WebDetail d;
            if (id != null && _details.TryGetValue(id, out d) && d.State != DetailState.Asking) d.State = DetailState.Waiting;
        }

        private void StartDetail(WebDetail d)
        {
            string site = WebBase;
            if (string.IsNullOrEmpty(site))
            {
                SetDetail(d, DetailState.Failed, "No website address set (Settings).");
                return;
            }
            _detailBusy = true;
            d.State = DetailState.Asking;
            d.Message = "";
            d.Version++;
            Ctx.Runner.StartCoroutine(DetailRoutine(d, site));
        }

        private void SetDetail(WebDetail d, DetailState state, string message)
        {
            d.State = state;
            d.Message = message;
            d.At = Time.unscaledTime;
            d.Version++;
        }

        private IEnumerator DetailRoutine(WebDetail d, string site)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SiteSpots.FileUrl(site, d.Id), null, null, null, 20f,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));

            string perr = null;
            SegmentBundle bundle = code == 200 && body != null ? SegmentBundle.Parse(body, out perr, null) : null;
            if (bundle == null || !string.Equals(bundle.Segment.Id, d.Id, System.StringComparison.OrdinalIgnoreCase))
            {
                string why = code == 0 ? (error ?? "no answer") : code == 200 ? (perr ?? "not a spot file") : "answer " + code;
                _detailBusy = false;
                SetDetail(d, DetailState.Failed, "Could not read the spot (" + why + ").");
                Ctx.Log.LogWarning("Website spots: detail '" + d.Id + "': " + why + ".");
                yield break;
            }
            d.Seg = bundle.Segment;

            code = 0; body = null; error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SiteBoard.Url(site, d.Id, bundle.Segment.RouteFingerprint(), RunnerId()), null, null, null, 20f,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            _detailBusy = false;

            List<BoardEntry> board = code == 200 ? SiteBoard.Parse(body) : null;
            if (board == null)
            {
                string why = code == 0 ? (error ?? "no answer") : "answer " + code;
                d.Board = null;
                SetDetail(d, DetailState.Failed, "Could not read the top times (" + why + ").");
                Ctx.Log.LogWarning("Website spots: board of '" + d.Id + "': " + why + ".");
                yield break;
            }
            d.Board = board;
            SetDetail(d, DetailState.Ready, "");
            Ctx.Log.LogInfo("Website spots: '" + d.Id + "' read - " + board.Count + " runner(s) on its board.");
        }
    }
}
