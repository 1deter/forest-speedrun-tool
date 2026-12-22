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
            Assert.False(b.Paste("youtu.be/x"));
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
