using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1232: a run read straight into numbers is the run AttemptFormat.Parse makes of the same text,
    // packed or not, whatever is in it.
    public class AttemptReaderTests
    {
        private static void Same(string text)
        {
            Attempt want = AttemptFormat.Parse(text.Split('\n'));
            byte[] plain = Encoding.UTF8.GetBytes(text);
            foreach (byte[] data in new[] { plain, RunPack.Packed(plain) })
            {
                AttemptReader r = new AttemptReader(data, int.MaxValue);
                while (!r.Go(0.05)) { }
                if (want == null) { Assert.Null(r.Result); Assert.NotNull(r.Error); continue; }
                Assert.Null(r.Error);
                Assert.Equal(AttemptFormat.Write(want), AttemptFormat.Write(r.Result));
                Assert.Equal(want.States.Count, r.Result.States.Count);
                for (int i = 0; i < want.States.Count; i++) Assert.Equal(want.States[i].Values, r.Result.States[i].Values);
                for (int i = 0; i < want.Samples.Count; i++) Assert.True(want.Samples[i].P.x.Equals(r.Result.Samples[i].P.x) && want.Samples[i].Speed.Equals(r.Result.Samples[i].Speed) && want.Samples[i].T.Equals(r.Result.Samples[i].T));
            }
        }

        private const string Head = "anchor|cave \u00e97\nrecorded|2026-12-22T11:00:00.0000000Z\nduration|9.000\nroute|ab12\nsplits|4.500\nchannels|Health|Stamina\ns|0.000|1.000|2.000|3.000|0.000\n";
        private const string Body = "anim|2|Speed|Turn\nxs|0|2|Speed|Turn\nx|0|1.288|mutant_male|0|2;1.10;a=b;0:0\n";

        [Fact]
        public void EveryKindOfLine()
        {
            Same(Head + Body +
                 "v|0.200|100.000|99.500\ni|0.000|Stick:5|Rock:-1\ne|1.000|kill|1.0|2.0|3.0|Male\nl|0.033|12.50|-3.10|1.60\n" +
                 "b|1.000|built|LogCabin|1|2|3|4|5|6|7|8|9|10|11|12\nak|0.100|0|1087174470|0.558|0.6275|1.000|0.000\nak|0.100|1|-\n" +
                 "ak|0.200|0|1087174470|0.570|0.6275|1.000|0.000|-178524345|0.085|0.6275|0.000|0.000\naf|0.100|0=1.000:0.000|1=-0.250:3.125\nay|0.100|165.3|-17.7\nah|0.100|7|9\n" +
                 "xp|0|1.288|618.405|85.252|657.211|0.00|0.00|0.00\nxk|0|1.288|0|1087174470|0.558|0.6275|1.000|0.000\nxk|0|1.300|1|-\nxf|0|1.340|0=2.14:41.24|1=30.7:-2439.0\nxy|0|2.055|164.7|-17.7\n" +
                 "xe|0|1.288|hp|100\nxl|0|3.511|2;1.10;a=c;0:1\nxe|0|8.000|gone\nw|2.000|panel|1.000|2.000|3.000|41|p\nperf|1|9000\n");
        }

        [Fact]
        public void OddLinesReadAsTheyDid()
        {
            string[] lines =
            {
                "s|1|2|3|4", "s|1|2|3|4|5|6|7", " s|1.5|2|3|4|5 \r", "s|1e1|2|3|4|5", "s||||| ", "s|-|1|2|3|4", "s| 1|2|3|4|5", "s|+1|2|3|4|5", "s|1.|.5|3|4|5", "s|12345678901234|1|1|1|1", "s|0.1234567|1|1|1|1",
                "S|1|2|3|4|5", "ss|1|2", "s", "|", "||", "#s|1|2|3|4|5", "", " ", "\t", "\uFEFFs|2|2|3|4|5", "v|1.0", "v|1.0|", "v|a|b", "v", "l|1|2|3", "l|1|2|3|4|x",
                "ak|1.0|0", "ak|1.0|0|", "ak|1.0|5|-", "ak|1.0|-1|-", "ak|1.0|x|-", "ak|1.0|0|77", "ak|1.0|0|77|1|2|3|4|5", "ak|1.0|0|77|1|2|3|4|88|1|2|3|4", "ak|1.0|0|99999999999|1|2|3|4", "ak|1.0|0|-2147483648|1|2|3|4", "ak|1.0|0|77|1|2|3|4|88|1|2|3|4|5",
                "af|1.0", "af|1.0|0=1", "af|1.0|0=1:2|9=1:2", "af|1.0|0=1:2|x=1:2|1=3:4", "af|1.0|=1:2", "af|1.0|0=1:2:3", "af|1.0|0=a:b", "af|1.0|", "ay|1.0|20", "ay|1.0|20|3|4", "ay|1.0",
                "xp|0|1|2|3|4|5|6|7", "xp|0|1|2|3|4|5|6", "xp|9|1|2|3|4|5|6|7", "xp|-1|1|2|3|4|5|6|7", "xp|x|1|2|3|4|5|6|7", "xp|0|1|2|3|4|5|6|7|8", "xk|0|1.0|0|-", "xk|0|1.0|0", "xk|0|1.0|7|-", "xf|0|1.0|0=1:2", "xf|0|1.0|0=1", "xf|0|1.0", "xy|0|1.0|5", "xy|0|1.0|5|6", "xy|0|1.0",
                "x|1|2.0|mutant_female|0|", "x|7|2.0|far|0|", "xs|1|1|A", "xq|0|1", "\u00e9|1", "s\u00a0|1|2|3|4|5",
            };
            StringBuilder all = new StringBuilder(Head + Body);
            foreach (string line in lines)
            {
                Same(Head + Body + line + "\n");
                Same(Head + line + "\n" + Body);
                if (line.Length == 0 || line[0] != 0xFEFF) Same(line);   // (there it is the file's mark)
                all.Append(line).Append('\n');
            }
            Same(all.ToString());
            Same(all.ToString().Replace("\n", "\r\n"));
            Same("");
        }

        [Fact]
        public void AFilesMarkIsNoPartOfItsFirstLine()
        {
            byte[] text = Encoding.UTF8.GetBytes("\uFEFF" + Head);
            Assert.Equal("cave \u00e97", AttemptReader.Read(text, int.MaxValue).AnchorLabel);
            Assert.Equal("cave \u00e97", AttemptReader.Read(RunPack.Packed(text), int.MaxValue).AnchorLabel);
        }

        [Fact]
        public void AnyMixOfFieldsReadsTheSame()
        {
            Random r = new Random(17);
            string[] kinds = { "s", "v", "l", "ak", "af", "ay", "xp", "xk", "xf", "xy", "i", "xe" };
            string[] fields = { "0", "1", "-1", "0.5", "-0.250", "1087174470", "-", "", "0=1.5:2", "1=0.5:-1", "2=1:1", "0=1", "a", "1.", "-0.000", "7.1234567", "x:3" };
            StringBuilder sb = new StringBuilder(Head + Body);
            for (int n = 0; n < 6000; n++)
            {
                sb.Append(kinds[r.Next(kinds.Length)]);
                for (int c = r.Next(0, 13); c > 0; c--) sb.Append('|').Append(fields[r.Next(fields.Length)]);
                sb.Append('\n');
            }
            Same(sb.ToString());
        }

        [Fact]
        public void ALongPackedRunNeverStandsWholeInMemory()
        {
            StringBuilder sb = new StringBuilder(Head);
            for (int i = 1; i < 60000; i++) sb.Append(string.Format(CultureInfo.InvariantCulture, "s|{0:F3}|{1:F3}|104.250|-848.000|3.600\n", i / 30.0, 300 + i * 0.12));
            byte[] text = Encoding.UTF8.GetBytes(sb.ToString()), packed = RunPack.Packed(text);
            AttemptReader.Read(packed, int.MaxValue);                              // the packer's own memory stands
            long before = GC.GetAllocatedBytesForCurrentThread();
            Attempt a = AttemptReader.Read(packed, int.MaxValue);
            long took = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(60000, a.Samples.Count);
            // The samples' list as it doubles is 20 bytes x 131,072; the text alone would be this much again.
            Assert.True(took < 20 * 131072 + text.Length / 2, took + " bytes for a text of " + text.Length);
        }

        [Fact]
        public void ADamagedOneGivesNoRun()
        {
            byte[] packed = RunPack.Packed(Encoding.UTF8.GetBytes(Head + Body + "s|1.000|1.000|2.000|3.000|0.000\n"));
            packed[packed.Length / 2] ^= 4;
            Assert.Throws<FormatException>(delegate { AttemptReader.Read(packed, int.MaxValue); });
            Assert.Throws<FormatException>(delegate { AttemptReader.Read(RunPack.Packed(new byte[5000]), 4999); });
        }

        // I-1260: a plain file cut anywhere after its first sample used to read as a finished run with the
        // header's full time. A file written now says it ends with an end line; without it, it is no run.
        [Fact]
        public void APlainFileCutShortIsNoRun()
        {
            Attempt a = AttemptFormat.Parse((Head + "s|4.000|1.000|2.000|3.000|1.000\ns|9.000|1.000|2.000|3.000|1.000\nl|0.033|12.50|-3.10|1.60\nperf|1|9000\n").Split('\n'));
            string text = AttemptFormat.Write(a);
            Assert.EndsWith("\nend\n", text);
            byte[] whole = Encoding.UTF8.GetBytes(text);
            Attempt back = AttemptReader.Read(whole, int.MaxValue);
            Assert.True(back.Completed);
            Assert.Equal(9f, back.Duration);
            Assert.NotNull(AttemptReader.Read(RunPack.Packed(whole), int.MaxValue));
            Assert.NotNull(AttemptFormat.Parse(text.Split('\n')));
            int first = text.IndexOf("\ns|", StringComparison.Ordinal) + 30;   // inside the first sample's line or after it
            for (int cut = first; cut < whole.Length - 1; cut++)
            {
                byte[] part = new byte[cut];
                Array.Copy(whole, part, cut);
                FormatException ex = Assert.Throws<FormatException>(delegate { AttemptReader.Read(part, int.MaxValue); });
                Assert.True(ex.Message == AttemptFormat.CutShort || ex.Message == "not a run file", cut + ": " + ex.Message);
                Assert.Null(AttemptFormat.Parse(Encoding.UTF8.GetString(part).Split('\n')));
            }
            // a file from before the end line (no "ends" in its header) reads as it always did, cut or not
            Assert.NotNull(AttemptReader.Read(Encoding.UTF8.GetBytes(Head + "s|4.000|1.000|2.000|3.000|1.000\n"), int.MaxValue));
            // a dropped recording keeps the times without the promise of an end line, and still reads
            Assert.NotNull(AttemptFormat.Parse(RecordingDrop.Strip(back).Split('\n')));
        }
    }
}
