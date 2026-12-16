using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // A key bind that may carry a held key (T-0777): the config text, the name, the match, the capture.
    public class KeyChordTests
    {
        private const int F2 = 283, Backslash = 92, Slash = 47, A = 97, R = 114, Mouse3 = 326;

        [Theory]
        [InlineData("F2", "", "F2")]                                  // a value written before T-0777: a single key
        [InlineData("None", "", "None")]
        [InlineData("", "", "")]
        [InlineData("  Backslash ", "", "Backslash")]
        [InlineData("LeftShift + Backslash", "LeftShift", "Backslash")]
        [InlineData("F1+R", "F1", "R")]                               // any key held; spaces optional
        [InlineData(" Mouse3  +  Alpha1 ", "Mouse3", "Alpha1")]
        public void TheConfigTextSplitsIntoAHeldKeyAndAKey(string text, string held, string key)
        {
            string h, k;
            Assert.True(KeyChord.Split(text, out h, out k));
            Assert.Equal(held, h);
            Assert.Equal(key, k);
        }

        [Theory]
        [InlineData("A + B + C")]
        [InlineData("+ B")]
        [InlineData("A +")]
        [InlineData("Left Shift")]
        public void TextThatIsNotOneOrTwoKeysIsRefused(string text)
        {
            string h, k;
            Assert.False(KeyChord.Split(text, out h, out k));
            Assert.Equal("", h);
            Assert.Equal("", k);
        }

        [Fact]
        public void NullReadsAsUnbound()
        {
            string h, k;
            Assert.True(KeyChord.Split(null, out h, out k));
            Assert.Equal("", k);
        }

        [Theory]
        [InlineData("", "F2", "F2")]
        [InlineData("None", "F2", "F2")]
        [InlineData("LeftShift", "Backslash", "LeftShift + Backslash")]
        public void JoinWritesWhatSplitReads(string held, string key, string text)
        {
            Assert.Equal(text, KeyChord.Join(held, key));
            string h, k;
            Assert.True(KeyChord.Split(text, out h, out k));
            Assert.Equal(key, k);
            Assert.Equal(held == "None" ? "" : held, h);
        }

        [Theory]
        [InlineData("", "Backslash", "\\")]
        [InlineData("LeftShift", "Backslash", "Shift + \\")]
        [InlineData("RightShift", "Backslash", "Shift + \\")]
        [InlineData("LeftControl", "F7", "Ctrl + F7")]
        [InlineData("RightAlt", "Tab", "Alt + Tab")]
        [InlineData("F1", "R", "F1 + R")]
        [InlineData("Mouse3", "KeypadMultiply", "Mouse 4 + Keypad *")]
        [InlineData("LeftShift", "None", "")]
        [InlineData("", "", "")]
        public void ABindReadsAsARunnerSaysIt(string held, string key, string name)
        {
            Assert.Equal(name, KeyChord.Name(held, key));
        }

        [Fact]
        public void AWaitingRowShowsItsHeldKeyAndDots()
        {
            Assert.Equal("Shift + ...", KeyChord.Waiting("LeftShift"));
            Assert.Equal("Q + ...", KeyChord.Waiting("Q"));
        }

        [Fact]
        public void EitherSideOfAModifierIsOneHeldKey()
        {
            Assert.Equal(KeyChord.LeftShift, KeyChord.HeldSide(KeyChord.RightShift));
            Assert.Equal(KeyChord.LeftControl, KeyChord.HeldSide(KeyChord.RightControl));
            Assert.Equal(KeyChord.LeftAlt, KeyChord.HeldSide(KeyChord.RightAlt));
            Assert.Equal(A, KeyChord.HeldSide(A));
            Assert.Equal(KeyChord.ClashCode(KeyChord.LeftShift, Backslash), KeyChord.ClashCode(KeyChord.RightShift, Backslash));
            Assert.NotEqual(KeyChord.ClashCode(0, Backslash), KeyChord.ClashCode(KeyChord.LeftShift, Backslash));
            Assert.Equal(0, KeyChord.ClashCode(KeyChord.LeftShift, 0));
            Assert.Equal(Backslash, KeyChord.ClashCode(0, Backslash));   // a single key: its code, as before

            Func<int, bool> right = c => c == KeyChord.RightShift;
            Assert.True(KeyChord.HeldDown(KeyChord.LeftShift, right));
            Assert.False(KeyChord.HeldDown(KeyChord.LeftControl, right));
            Assert.True(KeyChord.HeldDown(0, right));
        }

        [Fact]
        public void APairAndTheSingleKeyOnItsKeyClashOnlyWhenTheSame()
        {
            int[] codes =
            {
                KeyChord.ClashCode(0, Backslash),
                KeyChord.ClashCode(KeyChord.LeftShift, Backslash),
                KeyChord.ClashCode(KeyChord.RightShift, Backslash),
                KeyChord.ClashCode(0, Slash),
            };
            Assert.Equal(new[] { false, true, true, false }, KeyClash.Flags(codes));
        }

        // Binds: 0 split \, 1 undo split Shift + \, 2 search /, 3 restart F1 + R.
        private static readonly int[] Keys = { Backslash, Backslash, Slash, R };
        private static readonly int[] Helds = { 0, KeyChord.LeftShift, 0, F2 };

        private static Func<int, bool> Down(params int[] codes)
        {
            HashSet<int> set = new HashSet<int>(codes);
            return c => set.Contains(c);
        }

        [Fact]
        public void APairFiresOnlyWhileItsHeldKeyIsDown()
        {
            Assert.False(KeyChord.Fires(1, Keys, Helds, 4, Down(Backslash)));
            Assert.True(KeyChord.Fires(1, Keys, Helds, 4, Down(Backslash, KeyChord.LeftShift)));
            Assert.True(KeyChord.Fires(1, Keys, Helds, 4, Down(Backslash, KeyChord.RightShift)));
            Assert.False(KeyChord.Fires(1, Keys, Helds, 4, Down(Backslash, KeyChord.LeftControl)));
            Assert.False(KeyChord.Fires(3, Keys, Helds, 4, Down(R)));                 // any key held: F2 + R
            Assert.True(KeyChord.Fires(3, Keys, Helds, 4, Down(R, F2)));
        }

        [Fact]
        public void TheSingleKeyDoesNotFireWithAPairsHeldKey()
        {
            Assert.True(KeyChord.Fires(0, Keys, Helds, 4, Down(Backslash)));
            Assert.False(KeyChord.Fires(0, Keys, Helds, 4, Down(Backslash, KeyChord.LeftShift)));   // the pair wins
            Assert.False(KeyChord.Fires(0, Keys, Helds, 4, Down(Backslash, KeyChord.RightShift)));
            Assert.True(KeyChord.Fires(0, Keys, Helds, 4, Down(Backslash, KeyChord.LeftControl)));  // no pair on Ctrl
            Assert.True(KeyChord.Fires(2, Keys, Helds, 4, Down(Slash, KeyChord.LeftShift)));       // no pair on /
            Assert.True(KeyChord.Fires(0, Keys, Helds, 1, Down(Backslash, KeyChord.LeftShift)));   // the pair not counted
        }

        [Fact]
        public void TheFirstKeyLetGoAloneBindsSingle()
        {
            KeyCapture c = new KeyCapture();
            int held, key;
            Assert.Equal(KeyCapture.Result.Waiting, c.Down(F2, 0, out held, out key));
            Assert.Equal(F2, c.Pending);
            Assert.Equal(KeyCapture.Result.Waiting, c.Down(F2, 0, out held, out key));   // a repeat
            Assert.Equal(KeyCapture.Result.Waiting, c.Poll(true, out key));
            Assert.Equal(KeyCapture.Result.Single, c.Poll(false, out key));
            Assert.Equal(F2, key);
            Assert.Equal(0, c.Pending);
            Assert.Equal(KeyCapture.Result.Waiting, c.Poll(false, out key));
        }

        [Fact]
        public void ASecondKeyWhileTheFirstIsDownBindsThePair()
        {
            KeyCapture c = new KeyCapture();
            int held, key;
            c.Down(KeyChord.RightShift, 0, out held, out key);
            Assert.Equal(KeyCapture.Result.Waiting, c.Down(KeyChord.LeftShift, 0, out held, out key));   // the other Shift: the same
            Assert.Equal(KeyCapture.Result.Pair, c.Down(Backslash, 0, out held, out key));
            Assert.Equal(KeyChord.LeftShift, held);
            Assert.Equal(Backslash, key);
            Assert.Equal(0, c.Pending);

            c.Down(Mouse3, 0, out held, out key);   // any key can be the held one
            Assert.Equal(KeyCapture.Result.Pair, c.Down(A, 0, out held, out key));
            Assert.Equal(Mouse3, held);
            Assert.Equal(A, key);
        }

        [Fact]
        public void AModifierAlreadyDownMakesThePairAtOnce()
        {
            KeyCapture c = new KeyCapture();
            int held, key;
            Assert.Equal(KeyCapture.Result.Pair, c.Down(Backslash, KeyChord.RightControl, out held, out key));
            Assert.Equal(KeyChord.LeftControl, held);
            Assert.Equal(Backslash, key);
            Assert.Equal(KeyCapture.Result.Waiting, c.Down(KeyChord.LeftShift, KeyChord.RightShift, out held, out key));   // itself
            c.Reset();
            Assert.Equal(0, c.Pending);
        }
        // The KeyCode side of a config value (checker, T-0777): old values, a pair, text that is not a key.
        private static readonly Dictionary<string, int> Codes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            { { "None", 0 }, { "F2", F2 }, { "Backslash", Backslash }, { "LeftShift", 304 }, { "RightShift", 303 }, { "F1", 282 }, { "R", R } };
        private static int Code(string name) { int c; return Codes.TryGetValue(name, out c) ? c : -1; }

        [Theory]
        [InlineData("F2", 0, F2, true)]                       // a value written before T-0777
        [InlineData("None", 0, 0, true)]
        [InlineData("", 0, 0, true)]
        [InlineData("f2", 0, F2, true)]                       // names read whatever the case
        [InlineData("LeftShift + Backslash", 304, Backslash, true)]
        [InlineData("RightShift + Backslash", 304, Backslash, true)]  // either Shift reads as one
        [InlineData("F1 + R", 282, R, true)]
        [InlineData("Banana", 0, 0, false)]                   // not a key: the caller falls back to the default
        [InlineData("Banana + R", 0, 0, false)]
        [InlineData("F1 + Banana", 0, 0, false)]
        [InlineData("A + B + C", 0, 0, false)]
        public void AConfigValueParsesToKeyCodesOrFails(string text, int held, int key, bool ok)
        {
            int h, k;
            Assert.Equal(ok, KeyChord.Parse(text, Code, out h, out k));
            Assert.Equal(held, h);
            Assert.Equal(key, k);
        }
    }
}
