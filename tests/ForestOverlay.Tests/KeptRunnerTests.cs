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
