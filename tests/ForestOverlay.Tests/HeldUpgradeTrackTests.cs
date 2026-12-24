using System.Linq;
using System.Text;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // What was stuck on the runner's weapons (Data/HeldUpgradeTrack, T-1189):
    // pieces come one by one and go all at once - changes only, the hc / hu
    // lines, and what is on at a time.
    // ------------------------------------------------------------------
    public class HeldUpgradeTrackTests
    {
        private const string Axe = "80/AxeHeld/Upgrades", Club = "12/Holder#2";

        private static UpgradePiece Piece(string name, float x) { return new UpgradePiece(name, new[] { x, 0.25f, -1.5f, 0f, 0f, 0.70711f, 0.70711f, 1f, 1f, 0.5f }); }

        private static HeldUpgradeSample Sample(string holder, UpgradePiece[] pieces)
        {
            HeldUpgradeSample s = new HeldUpgradeSample();
            s.Add(holder, pieces);
            return s;
        }

        /// The axe with two feathers; a tooth and another feather at 2 s; apart at 3; a coin at 4; a bare club at 5.
        private static HeldUpgradeTrack Run()
        {
            UpgradePiece[] two = { Piece("Feather", 0.1f), Piece("Feather", 0.2f) };
            UpgradePiece[] four = { two[0], two[1], Piece("Tooth", 0.3f), Piece("Feather", 0.4f) };
            UpgradePiece[] none = new UpgradePiece[0], coin = { Piece("Coin", 0.1f) };
            HeldUpgradeTrack t = new HeldUpgradeTrack();
            for (int i = 0; i <= 180; i++)
            {
                float at = i / 30f;
                t.Add(at, at < 5f ? Sample(Axe, at < 2f ? two : at < 3f ? four : at < 4f ? none : coin) : Sample(Club, none));
            }
            return t;
        }

        private static string On(HeldUpgradeTrack t, float at)
        {
            return string.Join(",", t.Entries.Where(e => e.OnAt(at)).Select(e => e.Piece.Name).ToArray());
        }

        private static string Text(HeldUpgradeTrack t)
        {
            StringBuilder sb = new StringBuilder();
            // The track's lines stand after the arms', which need a pose.
            AnimTrack arms = new AnimTrack(1, new string[0]) { Upgrades = t };
            arms.LayerKeys.Add(new AnimLayerKey());
            sb.Append(EveryKind.LinesOf(new Attempt { Anim = arms }).Substring("anim|1\nak|0.000|0|-\n".Length));
            return sb.ToString();
        }

        private static HeldUpgradeTrack Read(string text)
        {
            HeldUpgradeTrack t = new HeldUpgradeTrack();
            foreach (string line in text.Split('\n')) if (line.Length > 0) t.Read(line.Split('|'));
            return t;
        }

        private static void Check(HeldUpgradeTrack t)
        {
            Assert.Equal("Feather,Feather", On(t, 0f));
            Assert.Equal("Feather,Feather,Tooth,Feather", On(t, 2.5f));
            Assert.Equal("", On(t, 3.5f));
            Assert.Equal("Coin", On(t, 4.5f));
            Assert.Equal(new[] { Axe, Club }, t.Holders.ToArray());
        }

        [Fact]
        public void PiecesComeAndGoAtTheirTimes()
        {
            HeldUpgradeTrack t = Run();
            Check(t);
            Assert.Equal(8, t.Entries.Count);   // bare, 2 feathers, tooth, feather, bare, coin, the club
            Assert.Equal(3, t.CountAt(1.9f));
            Assert.Equal(5, t.CountAt(2f));
            Assert.Equal(8, t.CountAt(9f));
            Assert.Equal(0, t.CountAt(-1f));
        }

        [Fact]
        public void TheLinesReadBackTheSame()
        {
            string text = Text(Run());
            HeldUpgradeTrack back = Read(text);
            Check(back);
            Assert.Equal(text, Text(back));
            Assert.Equal("hc|0.000|80/AxeHeld/Upgrades", text.Split('\n')[0]);
            Assert.Equal("hu|0.000|80/AxeHeld/Upgrades|Feather|0.1,0.25,-1.5,0,0,0.70711,0.70711,1,1,0.5|0.2,0.25,-1.5,0,0,0.70711,0.70711,1,1,0.5", text.Split('\n')[1]);
        }

        [Fact]
        public void TheSamePiecesMadeAgainWriteNothing()
        {
            HeldUpgradeTrack t = new HeldUpgradeTrack();
            t.Add(0f, Sample(Axe, new[] { Piece("Feather", 0.1f) }));
            t.Add(1f, Sample(Axe, new[] { Piece("Feather", 0.1f) }));   // a load rebuilt them
            Assert.Equal(2, t.Entries.Count);
            t.Add(2f, Sample(Axe, new[] { Piece("Feather", 0.7f) }));   // apart and on again between two readings
            Assert.Equal(4, t.Entries.Count);
            Assert.Equal("Feather", On(t, 2f));
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            HeldUpgradeTrack t = Read("hu|0|80/a|Feather|1,2,3,0,0,0,1,1,1,1\nhc|x|80/a\nhc|0|80/a\nhu|1|80/a|Feather|1,2\nhu|1|80/a|Feather|1,2,3,0,0,0,1,1,1,1|a,2,3,0,0,0,1,1,1,1\nhu|1");
            Assert.Equal("Feather", On(t, 1f));
            Assert.Equal(2, t.Entries.Count);
        }

        [Fact]
        public void ARunKeepsThem()
        {
            Attempt a = new Attempt();
            RunSample at; at.T = 0f; at.P = UnityEngine.Vector3.zero; at.Speed = 0f;
            a.Samples.Add(at);
            a.Anim = new AnimTrack(1, new string[0]);
            AnimSnapshot pose = new AnimSnapshot();   // a run without a pose writes no arms at all
            pose.Size(1, new string[0]);
            pose.Hash[0] = 111;
            a.Anim.AddLayers(0f, pose);
            a.Anim.Upgrades = Run();
            Attempt back = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n'));
            Check(back.Anim.Upgrades);
        }
    }
}
