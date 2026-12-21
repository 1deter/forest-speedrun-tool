using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class KeptRunnerTests
    {
        private const string Live = "https://forest.deter.cloud", Local = "http://127.0.0.1:5090";

        private static KeptRunner One(string url, string id, string token, string linked = "")
        {
            return new KeptRunner { Url = url, RunnerId = id, Token = token, LinkedName = linked };
        }

        [Fact]
        public void KeepsOneRunnerPerSite_NewestWins()
        {
            string t = KeptRunner.With("", One(Live + "/", "r-00000000000000aa", "ft_a", "deter"));
            t = KeptRunner.With(t, One(Local, "r-00000000000000bb", "ft_b"));
            KeptRunner live = KeptRunner.Find(t, Live);
            Assert.Equal(("r-00000000000000aa", "ft_a", "deter"), (live.RunnerId, live.Token, live.LinkedName));
            Assert.Equal("ft_b", KeptRunner.Find(t, Local + "/").Token);

            t = KeptRunner.With(t, One(Live, "r-00000000000000cc", "ft_c"));
            Assert.Equal("ft_c", KeptRunner.Find(t, Live).Token);
            Assert.DoesNotContain("ft_a", t);

            t = KeptRunner.Without(t, Live);
            Assert.Null(KeptRunner.Find(t, Live));
            Assert.Equal("ft_b", KeptRunner.Find(t, Local).Token);
        }

        [Fact]
        public void ReadsWindowsLineEndings_AndTheSameTextIsTheSameFile()
        {
            string t = KeptRunner.With("", One(Live, "r-00000000000000aa", "ft_a", "a|b\n"));
            Assert.Equal("a b", KeptRunner.Find(t.Replace("\n", "\r\n"), Live).LinkedName);
            Assert.Equal(t, KeptRunner.With(t, KeptRunner.Find(t, Live)));
        }

        [Fact]
        public void Next_FollowsTheConfig_OnlyForTheSiteThatGaveTheToken()
        {
            const string A = "r-00000000000000aa", B = "r-00000000000000bb";
            string t = KeptRunner.Next(null, Live, Live + "/", "ft_a", A, "", false);
            Assert.Equal((A, "ft_a"), (KeptRunner.Find(t, Live).RunnerId, KeptRunner.Find(t, Live).Token));
            Assert.Same(t, KeptRunner.Next(t, Live, Live, "ft_a", A, "", false));
            Assert.Equal("deter", KeptRunner.Find(KeptRunner.Next(t, Live, Live, "ft_a", A, "deter", false), Live).LinkedName);

            // Url on a local site with the live token: nothing kept there, its refusal drops nothing.
            Assert.Same(t, KeptRunner.Next(t, Local, Live, "ft_a", A, "", false));
            Assert.Same(t, KeptRunner.Next(t, Local, Live, "ft_a", A, "", true));
            // Back on live: that refusal was the local site's, so the module passes none and the line stays.
            Assert.Same(t, KeptRunner.Next(t, Live, Live, "ft_a", A, "", false));
            // Registered locally, then Url back to live: the live runner's line stays.
            string both = KeptRunner.Next(t, Local, Local, "ft_b", B, "", false);
            Assert.Same(both, KeptRunner.Next(both, Live, Local, "ft_b", B, "", false));
            Assert.Same(both, KeptRunner.Next(both, Live, Local, "ft_b", B, "", true));
            Assert.Equal("ft_a", KeptRunner.Find(both, Live).Token);

            // Its own site refused it: gone, but never a newer token's line.
            Assert.Null(KeptRunner.Find(KeptRunner.Next(both, Live, Live, "ft_a", A, "", true), Live));
            Assert.Same(both, KeptRunner.Next(both, Live, Live, "ft_old", A, "", true));
            // No token, no usable id: nothing.
            Assert.Same(both, KeptRunner.Next(both, Live, Live, "", A, "", false));
            Assert.Same(both, KeptRunner.Next(both, Live, Live, "ft_a", null, "", false));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("garbage")]
        [InlineData("runner|https://forest.deter.cloud|r-00000000000000aa||")]              // no token
        [InlineData("runner|https://forest.deter.cloud|r-00000000000000AA|ft_a|")]          // not an id the site takes
        [InlineData("runner|https://forest.deter.cloud|r-00000000000000aa|ft_a")]           // cut short
        public void ABrokenFileKeepsNobody(string text)
        {
            Assert.Null(KeptRunner.Find(text, Live));
        }
    }
}
