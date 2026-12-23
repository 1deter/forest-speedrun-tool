namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Taking a sent run off speedrun.com and sending it again with another
    // link (T-1033, T-1037; docs/mocks/T-1033.html rev 2). speedrun.com's
    // API has no edit for a runner, so an edit is a delete and a new send.
    //
    // The order, so that a run or its link is never lost (the new link is in the
    // sent-runs file before any of it, SentRuns.KeepLink):
    //   1 a send again first reads what the new send needs (SrcSend.Resolve):
    //     what can fail without deleting anything fails here;
    //   2 GET /runs/{id}: how the run stands now (the game's own read can be
    //     10 minutes old). Verified: left alone. Gone (404): nothing to
    //     delete. No clear answer: nothing is deleted;
    //   3 DELETE /runs/{id} with the key: 200 with the run;
    //   4 the sent-runs file says deleted, with the link for the next send,
    //     before POST /runs goes out: whatever happens then, the run is in the
    //     game and the box opens with its link (a POST stored without an answer
    //     still reads as not sent: I-0554).
    // Pure (no Unity), so tested; the requests are SrcSendModule.Edit's.
    // ------------------------------------------------------------------
    public static class SrcEdit
    {
        public const string NoAnswer = "no answer from speedrun.com";
        public const string VerifiedWords = "a moderator verified this run";

        /// speedrun.com's own 404 (its JSON), not a page from something in between.
        public static bool Gone(long code, string body) { return code == 404 && JsonLite.Parse(body) != null; }

        /// GET /runs/{id}'s answer before a delete. Null: the run waits or was rejected, so it may be
        /// deleted (`status`, `reason` as read). Else why not: Deleted (gone already), Verified, NoAnswer.
        public static SrcSend.Answer Before(string runId, long code, string body, out string status, out string reason)
        {
            status = reason = "";
            if (Gone(code, body)) return new SrcSend.Answer { Kind = SrcSend.Outcome.Deleted };
            string id = code == 200 ? JsonLite.Str(JsonLite.Parse(body), "data", "id") : null;
            if (string.IsNullOrEmpty(id) || id != runId || !SrcSend.ReadStatus(body, out status, out reason))
                return new SrcSend.Answer { Kind = SrcSend.Outcome.NoAnswer, Reason = NoAnswer };
            if (status == SrcSend.Verified) return new SrcSend.Answer { Kind = SrcSend.Outcome.Verified, Reason = VerifiedWords };
            return null;
        }

        /// DELETE /runs/{id}'s answer: Deleted, KeyBad, Refused with speedrun.com's words, or NoAnswer
        /// (the next try reads the run first, so one that went through after all counts as gone).
        public static SrcSend.Answer ReadDelete(long code, string body)
        {
            object v = JsonLite.Parse(body);
            if (code == 204 || (code == 200 && v != null) || Gone(code, body)) return new SrcSend.Answer { Kind = SrcSend.Outcome.Deleted };
            // a 403 that does not name the key is about this run (not this account's), not a bad key
            if (code == 401 || (code == 403 && v != null && SrcSend.WordsNameKey(SrcSend.Problems(v))))
                return new SrcSend.Answer { Kind = SrcSend.Outcome.KeyBad, Reason = SrcSend.KeyNotAccepted };
            if (v == null) return new SrcSend.Answer { Kind = SrcSend.Outcome.NoAnswer, Reason = NoAnswer, Unsure = true };
            string why = SrcSend.Problems(v);
            return new SrcSend.Answer { Kind = SrcSend.Outcome.Refused, Reason = why.Length > 0 ? why : "speedrun.com answered " + code };
        }

        /// A send again goes on when the old run is gone, and also when speedrun.com refuses to delete a
        /// rejected one: that one is on no board, and before T-1037 it was left there too.
        public static bool GoesOn(SrcSend.Answer down, string status)
        {
            return down.Kind == SrcSend.Outcome.Deleted || (down.Kind == SrcSend.Outcome.Refused && status == SrcSend.Rejected);
        }

        /// The reason of a send that failed after the old run was deleted (mock SEND AGAIN FAILED).
        public static string OldDeleted(string reason)
        {
            return After("the old run is deleted", reason);
        }

        /// The reason of a send again that failed with the sent run still there, as it was.
        public static string OldStays(string reason) { return After("the sent run is unchanged", reason); }

        private static string After(string first, string reason)
        {
            if (string.IsNullOrEmpty(reason)) return first;
            if (reason == SrcSend.NoAnswerWords) reason = NoAnswer;
            else if (reason == SrcSend.KeyNotAccepted) reason = "key not accepted";
            return first + "; " + reason;
        }
    }
}
