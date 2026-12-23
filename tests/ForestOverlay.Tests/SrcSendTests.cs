using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The speedrun.com send (T-1010; docs/mocks/T-1010.html rev 2). The answers' shapes are
    // speedrun.com's API docs (github.com/speedruncomorg/api, version1/runs.md, games.md,
    // variables.md); www.speedrun.com is not reachable from CI, so no recorded response.
    public class SrcSendTests
    {
        [Fact]
        public void JsonLiteReadsNestedAnswersAndRefusesBadText()
        {
            object v = JsonLite.Parse("{\"data\":{\"a\":[1,\"x\\u0041\\n\",true,null,{\"b\":-2.5e1}]}, \"e\":{}}");
            List<object> a = JsonLite.Arr(v, "data", "a");
            Assert.Equal(5, a.Count);
            Assert.Equal(1.0, a[0]);
            Assert.Equal("xA\n", a[1]);
            Assert.Equal(true, a[2]);
            Assert.Null(a[3]);
            Assert.Equal(-25.0, JsonLite.At(a[4], "b"));
            Assert.NotNull(JsonLite.Obj(v, "e"));
            Assert.Null(JsonLite.At(v, "data", "missing"));
            Assert.Null(JsonLite.Parse("{\"a\":"));
            Assert.Null(JsonLite.Parse("<html>"));
            Assert.Null(JsonLite.Parse("{\"a\":1} trailing"));
            Assert.Null(JsonLite.Parse(""));
            Assert.Null(JsonLite.Parse("{\"a\":1e999}"));   // past double's range: no answer, not a throw
            Assert.Equal("\"a\\\"b\\\\c\\n\"", JsonLite.Quote("a\"b\\c\n"));
        }

        [Fact]
        public void AKeyIsLettersAndDigits()
        {
            Assert.True(SrcSend.LooksLikeKey(" abcd1234EFGH5678ijkl9012 "));
            Assert.False(SrcSend.LooksLikeKey(""));
            Assert.False(SrcSend.LooksLikeKey("short1"));
            Assert.False(SrcSend.LooksLikeKey("abcd 1234 efgh"));
            Assert.False(SrcSend.LooksLikeKey("https://youtu.be/abc"));
            Assert.Equal("Denis", SrcSend.ProfileName("{\"data\":{\"id\":\"x1\",\"names\":{\"international\":\"Denis\"}}}"));
            Assert.Null(SrcSend.ProfileName("{}"));
        }

        [Fact]
        public void AVideoLinkIsHttpWithAHost()
        {
            Assert.Equal("https://youtu.be/Qw4x9ForestAny", SrcSend.VideoLink(" youtu.be/Qw4x9ForestAny\n"));
            Assert.Equal("https://www.twitch.tv/videos/1", SrcSend.VideoLink("https://www.twitch.tv/videos/1"));
            Assert.Equal("http://x.co/a", SrcSend.VideoLink("http://x.co/a"));
            Assert.Null(SrcSend.VideoLink("any% pb finally!!"));   // the mock's NOT A LINK
            Assert.Null(SrcSend.VideoLink("ftp://x.com/a"));
            Assert.Null(SrcSend.VideoLink("javascript://x.com"));
            Assert.Null(SrcSend.VideoLink("localhost/x"));
            Assert.Null(SrcSend.VideoLink(""));
            Assert.Null(SrcSend.VideoLink("https://" + new string('a', 600) + ".com"));
            Assert.Equal("youtu.be/Qw4x9ForestAny", SrcSend.ShownLink("https://youtu.be/Qw4x9ForestAny"));
            Assert.Equal("twitch.tv/videos/1", SrcSend.ShownLink("https://www.twitch.tv/videos/1"));
        }

        [Fact]
        public void ALongLinkIsCutAtItsStart()
        {
            System.Func<string, float> w = s => s.Length;   // one unit a character
            Assert.Equal("youtu.be/abc", SrcSend.CutStart("youtu.be/abc", 20f, w));
            string cut = SrcSend.CutStart("youtube.com/watch?v=Qw4x9ForestAny", 15f, w);
            Assert.Equal("...4x9ForestAny", cut);   // 15 units, its end kept
        }

        private const string GameAnswer = "{\"data\":{\"id\":\"w6j5341j\",\"ruleset\":{\"run-times\":[\"realtime\",\"ingame\"],\"default-time\":\"ingame\"}," +
            "\"platforms\":{\"data\":[{\"id\":\"nzelkr6q\",\"name\":\"PlayStation 4\"},{\"id\":\"8gej2n93\",\"name\":\"PC\"}]}}}";
        private const string VarsAnswer = "{\"data\":[{\"id\":\"plat\",\"is-subcategory\":false,\"values\":{\"values\":{\"v1\":{\"label\":\"x\"}}}}," +
            "{\"id\":\"diff\",\"is-subcategory\":true,\"values\":{\"values\":{\"hardval\":{\"label\":\"Hardmode\"},\"normval\":{\"label\":\"Normal\"}}}}]}";

        [Fact]
        public void APlanTakesRealTimePcAndTheSubcategory()
        {
            string why;
            SrcSend.Plan p = SrcSend.Resolve("xk9jypgd/hardval", GameAnswer, VarsAnswer, out why);
            Assert.Null(why);
            Assert.Equal("xk9jypgd", p.Category);
            Assert.Equal("diff", p.Variable);
            Assert.Equal("hardval", p.Value);
            Assert.Equal("8gej2n93", p.Platform);
            Assert.Equal("realtime", p.TimeKey);

            // a game with no real time: its default
            string igt = GameAnswer.Replace("\"realtime\",", "");
            Assert.Equal("ingame", SrcSend.Resolve("xk9jypgd", igt, null, out why).TimeKey);
            // a category with no subcategory needs no variables answer
            Assert.Equal("", SrcSend.Resolve("xk9jypgd", GameAnswer, null, out why).Variable);
            // a value speedrun.com no longer has, no source, no answer
            Assert.Null(SrcSend.Resolve("xk9jypgd/gone", GameAnswer, VarsAnswer, out why));
            Assert.Contains("subcategory", why);
            Assert.Null(SrcSend.Resolve("", GameAnswer, VarsAnswer, out why));
            Assert.Null(SrcSend.Resolve("xk9jypgd", "<html>", VarsAnswer, out why));
        }

        [Fact]
        public void TheBodyIsWhatPostRunsTakes()
        {
            string why;
            SrcSend.Plan p = SrcSend.Resolve("xk9jypgd/hardval", GameAnswer, VarsAnswer, out why);
            string body = SrcSend.Body(p, 668500, "2026-12-19", "https://youtu.be/Qw4x9ForestAny");
            Assert.Equal("{\"run\":{\"category\":\"xk9jypgd\",\"date\":\"2026-12-19\",\"platform\":\"8gej2n93\",\"verified\":false," +
                         "\"times\":{\"realtime\":668.5},\"video\":\"https://youtu.be/Qw4x9ForestAny\"," +
                         "\"variables\":{\"diff\":{\"type\":\"pre-defined\",\"value\":\"hardval\"}}}}", body);
            object back = JsonLite.Parse(body);
            Assert.Equal(668.5, JsonLite.At(back, "run", "times", "realtime"));
            Assert.Equal("668.123", SrcSend.Seconds(668123));
            Assert.Equal("2026-12-19", SrcSend.Day(1797638400000L + 3600000L));
        }

        [Fact]
        public void AnswersSayWhatHappened()
        {
            SrcSend.Answer ok = SrcSend.Read(201, "{\"data\":{\"id\":\"90y6pm7e\",\"weblink\":\"https://www.speedrun.com/run/90y6pm7e\"}}", null);
            Assert.Equal(SrcSend.Outcome.Sent, ok.Kind);
            Assert.Equal("90y6pm7e", ok.RunId);

            SrcSend.Answer bad = SrcSend.Read(400, "{\"status\":400,\"message\":\"The submitted run does not validate.\",\"errors\":[\"speedrun.com: the video link is already on another run.\"]}", null);
            Assert.Equal(SrcSend.Outcome.Refused, bad.Kind);
            Assert.Equal("the video link is already on another run", bad.Reason);

            SrcSend.Answer msg = SrcSend.Read(400, "{\"status\":400,\"message\":\"Nope.\"}", null);
            Assert.Equal("Nope", msg.Reason);
            SrcSend.Answer longOne = SrcSend.Read(400, "{\"errors\":[\"" + new string('x', 400) + "\"]}", null);
            Assert.True(longOne.Reason.Length <= SrcSend.MaxReason);

            Assert.Equal(SrcSend.Outcome.KeyBad, SrcSend.Read(403, "{}", null).Kind);
            Assert.Equal(SrcSend.Outcome.KeyBad, SrcSend.Read(403, "{\"status\":403,\"message\":\"Invalid API key.\"}", null).Kind);
            SrcSend.Answer banned = SrcSend.Read(403, "{\"status\":403,\"message\":\"You are banned from submitting runs to this game.\"}", null);
            Assert.Equal(SrcSend.Outcome.Refused, banned.Kind);   // a good key refused for another reason: kept, the words shown
            Assert.Equal("You are banned from submitting runs to this game", banned.Reason);
            Assert.Equal(SrcSend.KeyNotAccepted, SrcSend.Read(401, "", null).Reason);
            // a page from a proxy or Cloudflare is not speedrun.com refusing the key (T-1051)
            Assert.Equal(SrcSend.Outcome.NoAnswer, SrcSend.Read(403, "<html>Attention Required! | Cloudflare</html>", null).Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, SrcSend.Read(403, "", null).Kind);
            Assert.Equal(SrcSend.Outcome.KeyBad, SrcSend.Read(403, "{\"message\":\"Missing X-API-Key header\"}", null).Kind);
            Assert.Equal(SrcSend.Outcome.KeyBad, SrcSend.Read(403, "{\"message\":\"bad api_key\"}", null).Kind);
            Assert.Equal(SrcSend.Outcome.Refused, SrcSend.Read(403, "{\"message\":\"The keyboard variable is locked.\"}", null).Kind);
            Assert.True(SrcSend.KeyRefused(401, null));
            Assert.True(SrcSend.KeyRefused(403, "{\"status\":403}"));
            Assert.False(SrcSend.KeyRefused(403, "<html>"));
            Assert.False(SrcSend.KeyRefused(404, "{}"));
            Assert.Equal(SrcSend.Outcome.NoAnswer, SrcSend.Read(0, null, "timeout").Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, SrcSend.Read(502, "<html>", null).Kind);
            Assert.Equal(SrcSend.Outcome.Refused, SrcSend.Read(201, "{}", null).Kind);   // a 201 with no run is not a send
        }

        [Fact]
        public void AStatusIsNewVerifiedOrRejected()
        {
            string s, r;
            Assert.True(SrcSend.ReadStatus("{\"data\":{\"status\":{\"status\":\"rejected\",\"reason\":\"the video starts after the plane crash\"}}}", out s, out r));
            Assert.Equal(SrcSend.Rejected, s);
            Assert.Equal("the video starts after the plane crash", r);
            Assert.True(SrcSend.ReadStatus("{\"data\":{\"status\":{\"status\":\"new\"}}}", out s, out r));
            Assert.Equal("", r);
            Assert.False(SrcSend.ReadStatus("{}", out s, out r));
        }

        [Fact]
        public void TheSendIsOfferedOnlyWithEverythingInPlace()
        {
            Assert.True(SrcSend.Offered(true, true, "xk9jypgd/abc", true));
            Assert.False(SrcSend.Offered(false, true, "xk9jypgd/abc", true));   // the tick off
            Assert.False(SrcSend.Offered(true, false, "xk9jypgd/abc", true));   // no key
            Assert.False(SrcSend.Offered(true, true, "", true));                // not a speedrun.com category
            Assert.False(SrcSend.Offered(true, true, "xk9jypgd", false));       // not valid
            Assert.False(SrcSend.Offered(true, true, " /abc", true));             // no category before the value
            Assert.False(SrcSend.Offered(true, true, "   ", true));
        }

        [Fact]
        public void TheBoxGoesThroughTheMocksStates()
        {
            SrcBox b = new SrcBox();
            b.Reset("");
            Assert.Equal(SrcBoxState.NoLink, b.State);
            Assert.False(b.CanSend);
            Assert.False(b.Begin());

            b.Paste("any% pb finally!!");
            Assert.Equal(SrcBoxState.NotLink, b.State);
            Assert.Equal("any% pb finally!!", b.Pasted);
            Assert.False(b.CanSend);

            b.Paste("youtu.be/Qw4x9ForestAny");
            Assert.Equal(SrcBoxState.Link, b.State);
            Assert.True(b.CanSend);

            Assert.True(b.Begin());
            Assert.Equal(SrcBoxState.Sending, b.State);
            Assert.False(b.CanLeave);
            Assert.False(b.Paste("youtu.be/other"));

            b.Answered(SrcSend.Read(400, "{\"errors\":[\"the video link is already on another run\"]}", null));
            Assert.Equal(SrcBoxState.NotSent, b.State);
            Assert.Equal("https://youtu.be/Qw4x9ForestAny", b.Video);   // kept: ENTER tries again
            Assert.True(b.CanSend);

            Assert.True(b.Begin());
            b.Answered(SrcSend.Read(401, "", null));
            Assert.Equal(SrcBoxState.KeyBad, b.State);
            Assert.False(b.CanSend);   // ENTER goes to Settings instead

            b.Reset("https://youtu.be/old");   // SEND AGAIN: the old link in it
            Assert.Equal(SrcBoxState.Link, b.State);
            Assert.True(b.Begin());
            b.Answered(SrcSend.Read(201, "{\"data\":{\"id\":\"r1\"}}", null));
            Assert.Equal(SrcBoxState.Sent, b.State);
            Assert.Equal("r1", b.RunId);
            Assert.True(b.Paste("youtu.be/x"));   // the sent box's link stays editable (T-1033 mock, RIGHT AFTER A SEND)
            Assert.Equal(SrcBoxState.Link, b.State);
        }

        private static SentRun Sent(string status, string reason)
        {
            return new SentRun { AttemptId = "a1", SrcRunId = "r1", Weblink = "https://www.speedrun.com/run/r1", Status = status, Reason = reason, Video = "https://youtu.be/one" };
        }

        private static SrcSend.Answer Ans(SrcSend.Outcome kind, string reason) { return new SrcSend.Answer { Kind = kind, Reason = reason }; }

        [Fact]
        public void ASentRunIsDeletedAfterOneQuestion()
        {
            SrcBox b = new SrcBox();
            b.ResetSent(Sent(SrcSend.Waiting, ""));
            Assert.Equal(SrcBoxState.Sent, b.State);
            Assert.True(b.CanDelete);
            Assert.False(b.CanSend);         // the same link: nothing to send again
            Assert.False(b.BeginDelete());   // never without the question

            b.Paste("youtu.be/two");
            Assert.True(b.AskDelete());
            Assert.False(b.CanLeave);
            Assert.False(b.Paste("youtu.be/three"));
            Assert.True(b.StepBack());       // ESC: the box as it was, the new link too
            Assert.Equal(SrcBoxState.Link, b.State);
            Assert.Equal("https://youtu.be/two", b.Video);

            Assert.True(b.AskDelete());
            Assert.True(b.BeginDelete());
            Assert.Equal(SrcBoxState.Deleting, b.State);
            Assert.False(b.CanLeave);
            Assert.False(b.StepBack());
            b.DeleteAnswered(Ans(SrcSend.Outcome.NoAnswer, SrcEdit.NoAnswer));
            Assert.Equal(SrcBoxState.NotDeleted, b.State);
            Assert.True(b.OnSrc);
            Assert.False(b.CanPaste);        // a failed delete locks the link (mock NOT DELETED)
            Assert.True(b.CanLeave);

            Assert.True(b.BeginDelete());    // TRY AGAIN
            b.DeleteAnswered(Ans(SrcSend.Outcome.Deleted, ""));
            Assert.Equal(SrcBoxState.Deleted, b.State);
            Assert.False(b.OnSrc);
            Assert.False(b.CanDelete);
            Assert.False(b.CanSend);
            Assert.True(b.CanLeave);
        }

        [Fact]
        public void AnotherLinkSendsTheRunAgain()
        {
            SrcBox b = new SrcBox();
            b.ResetSent(Sent(SrcSend.Waiting, ""));
            b.Paste("no link");
            Assert.Equal(SrcBoxState.NotLink, b.State);
            Assert.True(b.CanDelete);
            b.Paste("youtu.be/two");
            Assert.True(b.CanSend);
            b.Paste("youtu.be/one");   // the link it has: nothing changed
            Assert.Equal(SrcBoxState.Sent, b.State);
            b.Paste("youtu.be/two");

            // the old run went, the new send had no answer: the plain send box, the link kept
            Assert.True(b.Begin());
            b.Answered(SrcSend.Read(0, null, "timeout"), true);
            Assert.Equal(SrcBoxState.NotSent, b.State);
            Assert.False(b.OnSrc);
            Assert.False(b.CanDelete);
            Assert.Equal("https://youtu.be/two", b.Video);
            Assert.Equal("the old run is deleted; no answer from speedrun.com", b.Reason);
            Assert.True(b.Begin());
            b.Answered(SrcSend.Read(201, "{\"data\":{\"id\":\"r2\"}}", null), false);
            Assert.True(b.OnSrc);
            Assert.Equal("https://youtu.be/two", b.SentVideo);
            Assert.Equal(SrcSend.Waiting, b.Status);

            // the old run could not be deleted: it stays, and can be tried again
            b.Paste("youtu.be/three");
            Assert.True(b.Begin());
            b.Answered(Ans(SrcSend.Outcome.NoAnswer, SrcEdit.NoAnswer), false);
            Assert.True(b.OnSrc);
            Assert.True(b.CanSend);
            Assert.True(b.CanDelete);
            Assert.Equal("the sent run is unchanged; no answer from speedrun.com", b.Reason);
            Assert.True(b.Begin());
            b.Answered(SrcEdit.ReadDelete(0, null), false);   // the delete itself had no answer: nothing is claimed
            Assert.Equal(SrcEdit.NoAnswer, b.Reason);
        }

        [Fact]
        public void ARejectedRunGoesAgainWithTheSameLinkAndAVerifiedOneNever()
        {
            SrcBox b = new SrcBox();
            b.ResetSent(Sent(SrcSend.Rejected, "too dark"));
            Assert.Equal("too dark", b.Verdict);
            Assert.True(b.CanSend);
            Assert.True(b.CanDelete);

            // a moderator verified it a minute ago: the answer locks the box
            b.ResetSent(Sent(SrcSend.Waiting, ""));
            b.AskDelete();
            b.BeginDelete();
            b.DeleteAnswered(Ans(SrcSend.Outcome.Verified, SrcEdit.VerifiedWords));
            Assert.True(b.Locked);
            Assert.False(b.CanDelete);
            Assert.False(b.CanSend);
            Assert.False(b.CanPaste);
            Assert.False(b.BeginDelete());   // no TRY AGAIN on it
            b.ResetSent(Sent(SrcSend.Waiting, ""));
            b.Paste("youtu.be/two");
            b.Begin();
            b.Answered(Ans(SrcSend.Outcome.Verified, SrcEdit.VerifiedWords), false);
            Assert.Equal(SrcBoxState.NotSent, b.State);
            Assert.False(b.CanSend);
        }

        [Fact]
        public void OnlyARunReadAsWaitingOrRejectedIsDeleted()
        {
            string s, r;
            Func<long, string, SrcSend.Answer> before = (code, body) => SrcEdit.Before("r1", code, body, out s, out r);
            Assert.Null(before(200, "{\"data\":{\"id\":\"r1\",\"status\":{\"status\":\"new\"}}}"));
            Assert.Null(before(200, "{\"data\":{\"id\":\"r1\",\"status\":{\"status\":\"rejected\",\"reason\":\"x\"}}}"));
            Assert.Equal(SrcSend.Outcome.Verified, before(200, "{\"data\":{\"id\":\"r1\",\"status\":{\"status\":\"verified\"}}}").Kind);
            Assert.Equal(SrcSend.Outcome.Deleted, before(404, "{\"status\":404}").Kind);
            // no clear answer, another run, an unknown state: nothing is deleted
            Assert.Equal(SrcSend.Outcome.NoAnswer, before(404, "<html>").Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, before(0, null).Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, before(500, "{}").Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, before(200, "{\"data\":{\"id\":\"r2\",\"status\":{\"status\":\"new\"}}}").Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, before(200, "{\"data\":{\"id\":\"r1\",\"status\":{\"status\":\"odd\"}}}").Kind);

            Assert.Equal(SrcSend.Outcome.Deleted, SrcEdit.ReadDelete(200, "{\"data\":{\"id\":\"r1\"}}").Kind);
            Assert.Equal(SrcSend.Outcome.Deleted, SrcEdit.ReadDelete(204, "").Kind);
            Assert.Equal(SrcSend.Outcome.Deleted, SrcEdit.ReadDelete(404, "{\"status\":404}").Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, SrcEdit.ReadDelete(200, "<html>sign in to the wifi</html>").Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, SrcEdit.ReadDelete(403, "<html>").Kind);
            Assert.Equal(SrcSend.Outcome.NoAnswer, SrcEdit.ReadDelete(0, null).Kind);
            Assert.Equal(SrcSend.Outcome.KeyBad, SrcEdit.ReadDelete(401, "").Kind);
            Assert.Equal(SrcSend.Outcome.KeyBad, SrcEdit.ReadDelete(403, "{\"message\":\"Invalid API key.\"}").Kind);
            SrcSend.Answer no = SrcEdit.ReadDelete(403, "{\"message\":\"You may not delete this run.\"}");
            Assert.Equal(SrcSend.Outcome.Refused, no.Kind);   // a good key: kept
            Assert.Equal("You may not delete this run", no.Reason);

            Assert.True(SrcEdit.GoesOn(Ans(SrcSend.Outcome.Deleted, ""), SrcSend.Waiting));
            Assert.True(SrcEdit.GoesOn(no, SrcSend.Rejected));    // a rejected leftover is on no board
            Assert.False(SrcEdit.GoesOn(no, SrcSend.Waiting));    // never two waiting runs
            Assert.False(SrcEdit.GoesOn(Ans(SrcSend.Outcome.NoAnswer, ""), SrcSend.Rejected));
        }

        [Fact]
        public void TheStandInIsOnlyEverOnThisPc()
        {
            string why;
            Assert.True(SrcSend.UseStandIn("", out why));
            Assert.Equal(SrcSend.RealApi, SrcSend.Api);
            Assert.False(SrcSend.UseStandIn("https://example.com/api", out why));   // the key would go there
            Assert.NotNull(why);
            Assert.Equal(SrcSend.RealApi, SrcSend.Api);
            Assert.False(SrcSend.UseStandIn("nonsense", out why));
            Assert.Equal(SrcSend.RealApi, SrcSend.Api);
        }

        [Fact]
        public void TheStartSaysWhatCameOfSentRuns()
        {
            Func<string, string, string, bool, SentRun> run = (a, id, st, told) =>
                new SentRun { AttemptId = a, SrcRunId = id, Status = st, Told = told, Category = "Any%", TimerMs = 668500 };
            List<SentRun> runs = new List<SentRun>
            {
                run("a1", "r1", SrcSend.Rejected, false), run("a1", "r2", SrcSend.Waiting, false),   // sent again: the last counts
                run("a2", "r3", SrcSend.Verified, true), run("a3", "r4", SrcSend.Deleted, false),
                run("a4", "r5", SrcSend.Rejected, true),
            };
            Assert.Equal("r2", Assert.Single(SrcAlerts.ToRead(runs)).SrcRunId);
            Assert.Null(SrcAlerts.Of(runs, SrcSend.Verified, null, false));
            Assert.Null(SrcAlerts.Of(runs, SrcSend.Rejected, null, false));

            runs.Add(run("a5", "r6", SrcSend.Verified, false));
            SrcAlerts.Alert ok = SrcAlerts.Of(runs, SrcSend.Verified, null, false);
            Assert.Equal("RUN VERIFIED", ok.What);
            Assert.Equal("Any% 11:08.500", ok.Why);
            runs.Add(run("a6", "r7", SrcSend.Rejected, false));
            Assert.Equal(2, SrcAlerts.ToRead(runs).Count);   // not opened yet: asked again
            runs.Add(run("a7", "r8", SrcSend.Rejected, false));
            runs[runs.Count - 1].Category = "100%";
            SrcAlerts.Alert no = SrcAlerts.Of(runs, SrcSend.Rejected, null, false);
            Assert.Equal("2 RUNS REJECTED", no.What);
            Assert.Equal("100% 11:08.500, Any% 11:08.500", no.Why);
            // no key leads to them: each with the moderator's reason; a line from before T-1034 has only that
            runs[runs.Count - 1].Reason = "too dark";
            Assert.Equal("100% 11:08.500: too dark", SrcAlerts.Of(runs, SrcSend.Rejected, x => x.SrcRunId == "r8", true).Why);
            runs[runs.Count - 2].Reason = "no sound";
            Assert.Equal("100% 11:08.500: too dark; Any% 11:08.500: no sound", SrcAlerts.Of(runs, SrcSend.Rejected, null, true).Why);
            Assert.Null(SrcAlerts.Of(runs, SrcSend.Rejected, x => false, false));
            List<SentRun> old = SentRuns.Parse(SentRuns.Header + "\na1\tr1\t\tnew\t\tv\t5\n");
            old[0].Status = SrcSend.Rejected; old[0].Reason = "too dark";
            Assert.Equal("too dark", SrcAlerts.Of(old, SrcSend.Rejected, null, true).Why);
            Assert.Equal("r8", no.Runs[1].SrcRunId);

            for (int i = 0; i < 30; i++) runs.Add(run("w" + i, "x" + i, SrcSend.Waiting, false));
            Assert.Equal(SrcAlerts.MaxReads, SrcAlerts.ToRead(runs).Count);
            Assert.Equal("x29", SrcAlerts.ToRead(runs)[19].SrcRunId);

            Assert.Equal(670100, SrcAlerts.ListedMs("{\"data\":{\"times\":{\"primary\":\"PT11M10.1S\",\"primary_t\":670.1}}}"));
            Assert.Equal(0, SrcAlerts.ListedMs("{\"data\":{}}"));
            Assert.Equal(0, SrcAlerts.ListedMs(null));
        }

        [Fact]
        public void TheLinkOfASendThatDidNotGoThroughIsStillThere()
        {
            // still on speedrun.com: the box opens with the new link, ready to go again
            List<SentRun> runs = new List<SentRun> { Sent(SrcSend.Waiting, "") };
            Assert.True(SentRuns.KeepLink(runs, "a1", "https://youtu.be/two"));
            Assert.False(SentRuns.KeepLink(runs, "a1", "https://youtu.be/two"));   // nothing to write
            Assert.False(SentRuns.KeepLink(runs, "a9", "https://youtu.be/two"));   // a first send has no line
            List<SentRun> back = SentRuns.Parse(SentRuns.Write(runs));
            Assert.Equal("https://youtu.be/one", back[0].Video);
            SrcBox b = new SrcBox();
            b.ResetSent(back[0]);
            Assert.Equal("https://youtu.be/two", b.Video);
            Assert.Equal("https://youtu.be/one", b.SentVideo);
            Assert.True(b.CanSend);
            Assert.True(SentRuns.KeepLink(back, "a1", "https://youtu.be/one"));    // its own link back: given up
            b.ResetSent(back[0]);
            Assert.Equal(SrcBoxState.Sent, b.State);

            // deleted, the send failed twice, another link the second time: the last one is kept
            back[0].Status = SrcSend.Deleted;
            Assert.True(SentRuns.KeepLink(back, "a1", "https://youtu.be/three"));
            back = SentRuns.Parse(SentRuns.Write(back));
            Assert.Null(SentRuns.Find(back, "a1"));
            Assert.Equal("https://youtu.be/three", SentRuns.LinkFor(back, "a1"));
        }

        [Fact]
        public void ADeletedRunCountsAsNotSentAndKeepsItsLink()
        {
            List<SentRun> runs = new List<SentRun>
            {
                new SentRun { AttemptId = "a1", SrcRunId = "r0", Status = SrcSend.Rejected },
                new SentRun { AttemptId = "a1", SrcRunId = "r1", Status = SrcSend.Deleted, Video = "https://youtu.be/two",
                              CategoryId = "any", Category = "Any%", TimerMs = 668500, Told = true },
            };
            List<SentRun> back = SentRuns.Parse(SentRuns.Write(runs));
            Assert.Null(SentRuns.Find(back, "a1"));   // an older send does not come back
            Assert.Equal("https://youtu.be/two", SentRuns.LinkFor(back, "a1"));
            Assert.Equal("", SentRuns.LinkFor(back, "a9"));
            Assert.Equal("any", back[1].CategoryId);
            Assert.Equal("Any%", back[1].Category);
            Assert.Equal(668500, back[1].TimerMs);
            Assert.True(back[1].Told);
            // a line from before T-1033: what ended was seen in the Runs tab, what waits was not
            back = SentRuns.Parse(SentRuns.Header + "\na1\tr1\t\trejected\tx\tv\t5\na2\tr2\t\tnew\t\tv\t5\n");
            Assert.True(back[0].Told);
            Assert.False(back[1].Told);
        }

        [Fact]
        public void TheSentRunsFileRoundTrips()
        {
            List<SentRun> runs = new List<SentRun>
            {
                new SentRun { AttemptId = "a1", SrcRunId = "r1", Weblink = "https://www.speedrun.com/run/r1", Status = SrcSend.Rejected,
                              Reason = "tab\there\nline two \\ ok", Video = "https://youtu.be/x", CheckedMs = 1797638400000L },
                new SentRun { AttemptId = "a2", SrcRunId = "r2" },
                new SentRun { AttemptId = "a1", SrcRunId = "r3", Status = SrcSend.Waiting },
            };
            List<SentRun> back = SentRuns.Parse(SentRuns.Write(runs));
            Assert.Equal(3, back.Count);
            Assert.Equal("tab\there\nline two \\ ok", back[0].Reason);
            Assert.Equal(1797638400000L, back[0].CheckedMs);
            Assert.Equal("r3", SentRuns.Find(back, "a1").SrcRunId);   // the newest send of an attempt
            Assert.Null(SentRuns.Find(back, "a9"));
            Assert.Empty(SentRuns.Parse("something else\na\tb\tc\td\te\tf\t0"));
            Assert.Equal("https://www.speedrun.com/run/r2", SrcSend.RunPage("r2", ""));
            Assert.Equal("https://www.speedrun.com/run/r2", SrcSend.RunPage("r2", "https://evil.example/run"));
        }
    }
}
