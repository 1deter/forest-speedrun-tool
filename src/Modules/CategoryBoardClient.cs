using System;
using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    /// One board the Runs tab reads: a category + difficulty + view, its
    /// latest answer and what the tab says while there is none.
    public sealed class BoardState
    {
        public string Key = "", CategoryId = "", Difficulty = "", View = CategoryBoard.Top;
        /// The latest answer (null until the first one).
        public CategoryBoardData Data;
        /// Counts up with every new answer: rebuild what is cached from Data.
        public int Version;
        /// A request is in flight.
        public bool Asking;
        /// Automatic refresh is off and nothing was asked yet: offer Check now.
        public bool NotAsked;
        /// The Mine view with website uploads off: one line says so, no request (the runner id is sent only while they are on).
        public bool NeedsUploads;
        /// No website address is set (Settings).
        public bool NoSite;
        /// Why the last request failed ("" = it did not).
        public string Error = "";
        /// When Data was read (a failed check leaves it).
        public float FetchedAt = -999f;
        internal string Etag;
        internal float RetryAt;
        internal bool Uploads;     // whether the runner id was sent (part of the key)
    }

    // ------------------------------------------------------------------
    // The Runs tab's board data (T-0545 slice 2; Data/CategoryBoard,
    // docs/run-file-boards.md): GET /api/categories/<id>/board.txt for a
    // category + difficulty (RunsBoard.BoardDifficulty) + view
    // (top / recent / mine), cached per combination with its ETag (a 304
    // costs no body).
    //
    // On the plugin's existing network path (Ctx.Network, the site's own
    // address - never api.github.com): the request is Unity's own
    // asynchronous web request, never blocking the frame; it is made on
    // first sight of a board, again after MaxAge when Settings > Network
    // refreshes automatically, and by CheckNow. With automatic refresh off
    // nothing is asked until CheckNow (NotAsked). The runner's id goes
    // along only while uploads are on (`you` line, Mine view); Mine with
    // uploads off makes no request (NeedsUploads). Not a module: the Runs
    // tab owns one.
    // ------------------------------------------------------------------
    public sealed class CategoryBoardClient
    {
        /// Re-read a shown board after this many seconds (automatic refresh on).
        public const float MaxAge = 120f;
        private const float RetryAfter = 30f;

        private readonly ModuleContext _ctx;
        private readonly Func<string> _siteUrl;
        private readonly Func<string> _runnerId;
        private readonly Func<bool> _uploadsOn;
        private readonly Dictionary<string, BoardState> _boards = new Dictionary<string, BoardState>();

        public CategoryBoardClient(ModuleContext ctx, Func<string> siteUrl, Func<string> runnerId, Func<bool> uploadsOn)
        {
            _ctx = ctx;
            _siteUrl = siteUrl;
            _runnerId = runnerId;
            _uploadsOn = uploadsOn;
        }

        /// The board for the tab's pick: `difficulty` as RunsBoard.BoardDifficulty
        /// gives it, `view` a CategoryBoard view. Never null. Call it every
        /// frame the tab shows it - it starts the request when one is due.
        public BoardState Get(string categoryId, string difficulty, string view)
        {
            view = CategoryBoard.ViewOf(view);
            bool uploads = _uploadsOn != null && _uploadsOn();
            string key = (categoryId ?? "") + "|" + (difficulty ?? "") + "|" + view + "|" + (uploads ? "u" : "-");
            BoardState b;
            if (!_boards.TryGetValue(key, out b))
            {
                b = new BoardState { Key = key, CategoryId = categoryId ?? "", Difficulty = difficulty ?? "", View = view, Uploads = uploads };
                _boards[key] = b;
            }
            string site = _siteUrl != null ? _siteUrl() : null;
            b.NoSite = string.IsNullOrEmpty(site);
            b.NeedsUploads = view == CategoryBoard.Mine && !uploads;
            if (b.NoSite || b.NeedsUploads || b.Asking || string.IsNullOrEmpty(b.CategoryId)) return b;

            float now = Time.unscaledTime;
            bool never = b.FetchedAt < 0f && b.RetryAt <= 0f;
            if (b.Error.Length > 0 && now < b.RetryAt) return b;
            if (!_ctx.Network.Refresh.Value)
            {
                b.NotAsked = b.Data == null && b.Error.Length == 0;
                return b;
            }
            if (never || b.Error.Length > 0 || now >= b.FetchedAt + MaxAge) Fetch(b, site);
            return b;
        }

        /// The Check now click (automatic refresh off): ask again, whatever is cached.
        public void CheckNow(BoardState b)
        {
            if (b == null || b.Asking || b.NoSite || b.NeedsUploads || string.IsNullOrEmpty(b.CategoryId)) return;
            string site = _siteUrl != null ? _siteUrl() : null;
            if (string.IsNullOrEmpty(site)) return;
            _ctx.Log.LogInfo("Runs board: Check now - " + Describe(b) + ".");
            Fetch(b, site);
        }

        /// Forgets every cached board (the next Get asks again).
        public void Clear() { _boards.Clear(); }

        private static string Describe(BoardState b)
        {
            return b.CategoryId + ", " + (b.Difficulty.Length > 0 ? b.Difficulty : "every difficulty") + ", " + b.View;
        }

        private void Fetch(BoardState b, string site)
        {
            b.Asking = true;
            b.NotAsked = false;
            string runner = b.Uploads && _runnerId != null ? _runnerId() : "";
            string url = CategoryBoard.Url(site, b.CategoryId, b.Difficulty, b.View, runner, true);   // speedrun.com's rows too (T-0639)
            _ctx.Runner.StartCoroutine(Routine(b, url));
        }

        private IEnumerator Routine(BoardState b, string url)
        {
            long code = 0;
            string body = null, error = null, etag = null;
            yield return _ctx.Runner.StartCoroutine(WebRequest.Send("GET", url, null, null, null, 20f,
                b.Etag != null && b.Data != null ? new[] { "If-None-Match", b.Etag } : null, "ETag",
                delegate(long c, string t, string e, string h) { code = c; body = t; error = e; etag = h; }));
            b.Asking = false;
            float now = Time.unscaledTime;

            if (code == 304 && b.Data != null)
            {
                b.Error = "";
                b.FetchedAt = now;
                yield break;
            }
            CategoryBoardData data = code == 200 ? CategoryBoard.Parse(body) : null;
            if (data == null)
            {
                b.Error = code == 0 ? "no answer from the website"
                        : code == 200 ? "the website's answer was not a board"
                        : "the website answered " + code;
                b.RetryAt = now + RetryAfter;
                _ctx.Log.LogWarning("Runs board: " + Describe(b) + " not read - " + b.Error + (code == 0 && error != null ? " (" + error + ")" : "") + ".");
                yield break;
            }
            b.Error = "";
            b.Data = data;
            b.Version++;
            b.Etag = string.IsNullOrEmpty(etag) ? null : etag;
            b.FetchedAt = now;
            _ctx.Log.LogInfo("Runs board: " + Describe(b) + " - " + data.Runs.Count + " run(s), " + data.Runners + " runner(s) on the board.");
        }
    }
}
