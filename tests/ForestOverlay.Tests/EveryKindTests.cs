using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1230: what each replay kind recorded is the same after a pack, for the text and for what is read out of it.
    public class EveryKindTests
    {
        internal static string Text(int seconds)
        {
            StringBuilder sb = new StringBuilder("anchor|x\nrecorded|2026-12-22T11:00:00.0000000Z\nduration|" + seconds + ".000\n");
            for (int i = 0; i <= seconds; i++) sb.Append("s|" + i + ".000|" + i + ".000|0.000|0.000|1.000\n");
            return sb + EveryKind.Lines(seconds, 4);
        }

        // Some kinds are written without zeros at the end: 0.500 and 0.5 are one number.
        private static string Plain(string t) { return Regex.Replace(Regex.Replace(t, @"\.0+(?!\d)", ""), @"(\.\d*[1-9])0+(?!\d)", "$1"); }

        private static string[] Sorted(string t) { return Plain(t).Split('\n').Where(l => l.Length > 0 && EveryKind.Kinds.Contains(l.Split('|')[0])).OrderBy(l => l, StringComparer.Ordinal).ToArray(); }

        [Fact]
        public void EveryKindIsReadAndWrittenAsItWas()
        {
            string text = Text(20);
            Assert.Equal("", EveryKind.Missing(text));
            string once = AttemptFormat.Write(AttemptFormat.Parse(text.Split('\n')));
            Assert.Equal("", EveryKind.Missing(once));
            Assert.Equal(Sorted(text), Sorted(once));
            Assert.Equal(once, AttemptFormat.Write(AttemptFormat.Parse(once.Split('\n'))));
        }

        [Theory]
        [InlineData("\n")]
        [InlineData("\r\n")]
        public void EveryKindComesBackFromAPackByteForByte(string nl)
        {
            byte[] text = Encoding.UTF8.GetBytes(AttemptFormat.Write(AttemptFormat.Parse(Text(60).Split('\n'))).Replace("\r\n", "\n").Replace("\n", nl));
            RunPack p = RunPack.Packing(text);
            while (!p.Go(0.2)) { }
            byte[] packed = p.Result;
            Assert.Equal(RunPack.Packed(text), packed);
            byte[] back = RunPack.Unpack(packed, RunPack.MaxText);
            Assert.Equal(text, back);
            string a = AttemptFormat.Write(AttemptFormat.Parse(Encoding.UTF8.GetString(text).Split('\n')));
            Assert.Equal(a, AttemptFormat.Write(AttemptFormat.Parse(Encoding.UTF8.GetString(back).Split('\n'))));
            Assert.Equal(a, AttemptFormat.Write(AttemptReader.Read(packed, int.MaxValue)));   // the plugin's own way of reading a run
        }
    }
}
