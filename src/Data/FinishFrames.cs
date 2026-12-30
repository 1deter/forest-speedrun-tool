using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// One frame: its length, the engine's phases of it (Data/FrameTimeline) and what of it was the overlay's own, ms.
    public struct FrameShare
    {
        public int Number, CleanUps;
        public float Ms, Scripts, Physics, Drawing, Waiting;
        public float Update, Gui, Card;
        public float Ours { get { return Update + Gui; } }
    }

    // ------------------------------------------------------------------
    // The frame of a finish beside the frames around it (T-2650): the ones
    // just before it, at the same place, are the game's own measure. Pure;
    // a full ring forgets the oldest frame. Nothing is allocated but the line.
    // ------------------------------------------------------------------
    public sealed class FinishFrames
    {
        public const float BeforeMs = 1000f;
        private readonly FrameShare[] _ring;
        private int _count, _next;

        public FinishFrames(int kept) { _ring = new FrameShare[kept]; }

        public void Add(FrameShare f)
        {
            _ring[_next] = f;
            _next = (_next + 1) % _ring.Length;
            if (_count < _ring.Length) _count++;
        }

        // 0 = the oldest kept.
        private FrameShare At(int i) { return _ring[(_next - _count + i + _ring.Length) % _ring.Length]; }

        /// "55.0 ms (...); the 1 s before it: ...; after it: ..." for the finish in frame `finish`.
        public string Describe(int finish)
        {
            int at = -1;
            for (int i = 0; i < _count; i++) if (At(i).Number == finish) at = i;
            if (at < 0) return "not measured";
            StringBuilder sb = new StringBuilder();
            One(sb, At(at));

            int n = 0, longest = -1;
            float sum = 0f, ours = 0f;
            for (int i = at - 1; i >= 0 && sum < BeforeMs; i--)
            {
                FrameShare f = At(i);
                n++;
                sum += f.Ms;
                ours += f.Ours;
                if (longest < 0 || f.Ms > At(longest).Ms) longest = i;
            }
            sb.Append("; before it: ");
            if (n == 0) sb.Append("no frame");
            else
            {
                sb.Append(n.ToString(CultureInfo.InvariantCulture)).Append(" frame(s) in ").Append(Ms(sum)).Append(" ms, ")
                  .Append(Ms(sum / n)).Append(" ms each (ours ").Append(Ms(ours / n)).Append("), the longest ");
                One(sb, At(longest));
            }

            longest = -1;
            for (int i = at + 1; i < _count; i++) if (longest < 0 || At(i).Ms > At(longest).Ms) longest = i;
            sb.Append("; after it: ");
            if (longest < 0) sb.Append("no frame");
            else
            {
                sb.Append((_count - at - 1).ToString(CultureInfo.InvariantCulture)).Append(" frame(s), the longest ");
                One(sb, At(longest));
            }
            return sb.ToString();
        }

        private static void One(StringBuilder sb, FrameShare f)
        {
            sb.Append(Ms(f.Ms)).Append(" ms (frame ").Append(f.Number.ToString(CultureInfo.InvariantCulture))
              .Append(": scripts ").Append(Ms(f.Scripts)).Append(", physics ").Append(Ms(f.Physics))
              .Append(", drawing ").Append(Ms(f.Drawing)).Append(", waiting ").Append(Ms(f.Waiting))
              .Append("; ours ").Append(Ms(f.Ours)).Append(": update ").Append(Ms(f.Update)).Append(", drawing ").Append(Ms(f.Gui));
            if (f.Card > 0f) sb.Append(" with the finish card ").Append(Ms(f.Card));
            if (f.CleanUps > 0) sb.Append("; ").Append(f.CleanUps.ToString(CultureInfo.InvariantCulture)).Append(" memory clean-up(s)");
            sb.Append(')');
        }

        private static string Ms(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
    }
}
