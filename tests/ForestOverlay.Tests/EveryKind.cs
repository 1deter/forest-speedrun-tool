using System;
using System.Globalization;
using System.Text;
using ForestOverlay.Data;

namespace ForestOverlay.Tests
{
    // One run's recorded lines of every replay kind (what a pack must bring
    // back, T-1230), as the recorder writes them: shared with the site's tests.
    // A new kind of line gets its rows here.
    public static class EveryKind
    {
        /// The first field of every line below.
        public static readonly string[] Kinds =
        {
            "anim", "ak", "af", "ay", "ah", "hp", "hs", "xs", "x", "xp", "xk", "xf", "xy", "xe", "xl", "xfull", "w",
            "o", "op", "oe", "ob", "yn", "y", "yp", "ye", "c", "cn", "cb", "cl", "cd", "cf", "ce", "wc", "ww",
            "bl", "sx", "la", "lp", "lk", "ls", "os", "wm", "wp", "wk", "we", "nm", "nl", "nt", "ng", "nv", "np", "nk", "nw", "nf", "ne", "ns", "nx", "qm", "q", "qi", "qp", "qf", "qe", "m", "gm", "gn", "g", "gp", "hu", "hc", "ha", "hm", "hv", "uc", "ul", "uw", "us", "u", "up", "mv", "ml", "mk", "mp", "me",
        };

        private static string F(double v) { return ((float)v).ToString("F3", CultureInfo.InvariantCulture); }
        private static string F2(double v) { return ((float)v).ToString("F2", CultureInfo.InvariantCulture); }
        private static string F1(double v) { return ((float)v).ToString("F1", CultureInfo.InvariantCulture); }
        private static string S(double v) { return ((float)Math.Round(v, 1)).ToString("F1", CultureInfo.InvariantCulture); }

        private static string Q(Random r)
        {
            double a = r.NextDouble() * 2 - 1, b = Math.Sqrt(1 - a * a);
            return F(0) + "{0}" + F(a) + "{0}" + F(0) + "{0}" + F(b);
        }

        /// Lines for a run of `seconds`, each ended with \n.
        public static string Lines(int seconds, int seed)
        {
            Random r = new Random(seed);
            StringBuilder sb = new StringBuilder();
            sb.Append("anim|2|Speed|Angle\n");
            for (int i = 0; i < seconds * 4; i++)
            {
                double t = i / 4.0;
                sb.Append("ak|" + F(t) + "|" + i % 2 + "|" + (i % 7 < 4 ? 1087174470 : -178524345) + "|" + F(r.NextDouble()) + "|1.0000|1.000|0.000\n");
                sb.Append("af|" + F(t) + "|0=" + F(r.NextDouble()) + ":" + F(r.NextDouble() * 9 - 4) + "\n");
                sb.Append("ay|" + F(t) + "|" + F1(r.NextDouble() * 360) + "|" + F1(r.NextDouble() * 90 - 45) + "\n");
            }
            sb.Append("ah|0.000|81|-1\n");
            sb.Append("hp|0|lighter:Flame/Light (1)\nhp|1|flashlight=beam\n");
            for (int i = 0; i < seconds * 3; i++) sb.Append("hs|" + F(i / 3.0 + 0.001) + "|0=" + i % 2 + ":" + F2(r.NextDouble()) + "|1=" + (i + 1) % 2 + "\n");

            sb.Append("xs|0|2|Speed|Direction\nx|0|0.000|mutant_male|0|1.00;3f\nxl|0|1.000|1.00;4f\nxe|0|" + F(seconds) + "|hp|60\nxfull|" + F(seconds) + "\nw|" + F(1.5) + "|panel|1.000|2.000|3.000|4|p\n");
            for (int i = 0; i < seconds * 8; i++)
            {
                double t = i / 8.0;
                sb.Append("xp|0|" + F(t) + "|" + F(300 + i * 0.1) + "|104.250|" + F(-848 + Math.Sin(i * 0.1)) + "|0.80|0.00|" + F2(Math.Cos(i * 0.1)) + "\n");
                sb.Append("xk|0|" + F(t) + "|" + i % 2 + "|-178524345|" + F(r.NextDouble()) + "|0.6275|1.000|0.000\n");
                sb.Append("xf|0|" + F(t) + "|0=0.52:" + F2(r.NextDouble() * 4 + 1) + "|1=" + F1(41 + r.NextDouble() * 100) + ":-243.9\n");
                sb.Append("xy|0|" + F(t) + "|" + F1(r.NextDouble() * 360) + "|12.5\n");
            }

            sb.Append("o|0|0.500|bomb\no|1|0.750|molotov: lit = 1\n");
            for (int i = 0; i < seconds * 10; i++)
                sb.Append("op|" + i % 2 + "|" + F(0.75 + i / 10.0) + "|" + F(300 + i * 0.6) + "|" + F(110 - i * i * 0.005) + "|-848.000|" + string.Format(Q(r), "|") + "\n");
            sb.Append("oe|0|" + F(seconds + 1) + "|blew\nob|" + F(seconds + 1) + "|bomb|312.000|99.500|-848.000|0\n");

            sb.Append("yn|event:/player/footsteps_grass|0\nyn|event:/ambient/fire loop=1|1\n");
            StringBuilder ways = new StringBuilder();
            for (int i = 0; i < seconds * 5; i++)
            {
                bool runs = i % 9 == 0;
                sb.Append("y|" + F(i / 5.0) + "|" + (runs ? 1 : 0) + "|" + S(300 + i * 0.3) + "|" + S(104.25) + "|" + S(-848 - r.NextDouble() * 5) + "\n");
                if (!runs) continue;
                sb.Append("yp|" + i + "|" + F(i / 5.0 + 0.2) + "|" + S(301 + i * 0.3) + "|104.2|-0.4\n");
                sb.Append("ye|" + i + "|" + F(i / 5.0 + 0.9) + "\n");
            }

            sb.Append("c|0|0.000|deer\ncn|0|char_Hips");
            for (int b = 1; b < 40; b++) sb.Append(",char_Spine/char_LeftArm_" + b.ToString(CultureInfo.InvariantCulture));   // over 512 letters in one field
            sb.Append("\n");
            for (int i = 0; i < seconds * 4; i++)
            {
                sb.Append("cb|0|" + F(i / 4.0));
                for (int b = i % 3; b < 40; b += 3)
                    sb.Append("|" + b + "=" + string.Format(Q(r), ":") + (i < 3 ? ":" + F(300 + b) + ":" + F(104) + ":" + F(-848.5 - b) : ""));
                sb.Append("\n");
            }
            sb.Append("cl|0|0.000|1.00;2f:3=4\ncd|0|1.000|0.250|0.000|-0.500|1.000\ncf|0|1.000|0|1|EnemyFireBody|0.000|0.250|0.000|0.000|0.707|0.000|0.707\ncf|0|2.500|0\nce|0|" + F(seconds) + "\n");

            foreach (string name in new[] { "clock", "sun", "fog", "dim", "overcast", "opacity", "alpha", "cover", "wind", "sway1", "sway2", "sway3", "time", "level" })
                for (int i = 0; i < seconds * 2; i++) sb.Append("wc|" + name + "|" + F(i / 2.0) + "|" + F(name == "time" ? 123456 + i / 2.0 : r.NextDouble() * 300 - 20) + "\n");
            sb.Append("ww|Raining|Light|0.000\nww|None|Sunny|" + F(seconds / 2.0) + "\n");

            for (int i = 0; i < seconds * 2; i++) sb.Append("bl|" + F(i / 2.0) + "|" + F(r.NextDouble() - 0.5) + "|0.000|-0.125\n");
            for (int i = 0; i < seconds * 2; i++) sb.Append("sx|" + F(i / 2.0) + "|" + i % 4 + "|0." + (1 + i % 9) + "00|0.250|0.000|0.000|0.000|0.000|0.000|0." + (1 + i % 9) + "00\n");
            sb.Append("la|0|shirt_mat\nla|1|mud\nlp|0|Tops/shirt\nlk|0.000|0=1,0,1\nlk|2.500|0=-\nls|1.500|0|0.10|0.20|0.30|0.40|0.50|0.60|0.70\n");
            sb.Append("hc|0.000|axe\nhu|1.000|axe|feather|1,2,3,0,0,0,1,1,1,1\nhc|2.000|axe\n");
            sb.Append("ha|1|196/|1087174470|0.25|1.50000\nhm|1|-1708|0.1|0.2|-0.3|00000001ffff0000\nhv|1.3|Films/tape 1\nhv|2|\n");
            sb.Append("uc|26|/AlwaysOnHud#0/Buildings#0/DryingRack#0\nul|05 Got Item\nuw|0|0|abcdef01\nus|0|Meat 50%|bar|0.75|120|24|10|-3.5|0|1|0.5|ffee0080\nu|1.000|0|0\nu|2.000|0|\nup|1.000|0|-0.2500|0.1250|2.000\n");
            sb.Append("os|0|0.500|2|3\n");
            sb.Append("wm|cut|bush|1|2.000|1.000|2.000|3.000\nwm|burn|bush|fire,0,8,1|2.000|1.000|2.000|3.000\nwm|flame|Fire|lit|2.000|1.000|2.500|3.000\n");
            sb.Append("nm|0|default|376|0.300|4.500|0.300\nnl|0|MainLog|21|1|1\nnt|0|Cross_Built|1|0.500|1.000|2.000|3.000|0.000|0.000|0.000|1.000\nng|0|0|1.000|2.000|3.000|20+70\nnv|0|0.600|1\nnp|0|0|0|0|0\n");
            for (int i = 0; i < seconds * 2; i++) sb.Append("nk|0|" + F(i / 2.0 + 0.5) + (i % 5 == 4 ? "|-1" : "|0|" + F(r.NextDouble()) + "|0.250|0.000|3|0.000|0.000|0.000|1") + "\n");
            sb.Append("ns|0|0|0|0.500|1.000|2.000|3.000|3|0.000|0.000|0.000|1\nns|1|0|0|1.500|1.500|2.000|3.250|3|0.000|0.707|0.000|0.5+0.6+0.7\nnx|0|1.250\n");
            sb.Append("nw|0|0.500|1.000|2.000|3.500|0.000|0.000|0.000|1.000\nnf|0|1\nne|0|" + F(seconds) + "\n");
            sb.Append("wp|0|move|cave|door|Hinge|0.000|1.000|2.000|3.000|0.000|0.000|0.000|1.000\nwk|0|0.500|1.000|2.000|3.500|0.000|0.000|0.000|1.000\nwe|0|" + F(seconds) + "\n");
            sb.Append("qm|0|BillBoardSave|0|0,0,0,0,0,1,1,0,0,-1,0,0,0.5,0.5,ffffffff;1,0,0,0,0,1,1,0,0,-1,1,0,0.5,0.5,ffffffff;0,1,0,0,0,1,1,0,0,-1,0,1,0.5,0.5,ff00ff80|0,1,2\n");
            sb.Append("q|0|1.000|Take|stick|0|1.000|2.000|3.000|0.000|2.000|5.000|0.01|0.500|0.500|0.000\nqi|0|0|0.000|-0.700|0.000|0.000|0.000|0.000|1.000|1.200|1.200|1.200\nqp|0|1.500|1.000|2.100|3.000\nqf|0|1.200|1.400|0.500\nqe|0|2.000\n");
            sb.Append("mv|1\nml|0|Home_Outer,-0.02685,-0.02685,0.05370,0.05370,ffffff32;Home_Inner,-0.02685,-0.02685,0.05370,0.05370,ffd02a66\nmk|0|1.000|0|1.00|2.00|3.00\nmp|0|1.500|1.00|7.25|3.00\nme|0|2.000\n");
            sb.Append("m|1.000|v|Book\nm|2.000|v|Pause\n");
            sb.Append("gm|0|stick_mat\ngm|1|shine\ngn|0|1f|stick\ng|1.000|0|0,1\ng|2.000|0|\ngp|1.500|0|1.000|2.000|3.000|0.000|0.000|0.000|1.000|1.000|1.000|1.000\n");
            return sb.ToString();
        }

        /// What a run's lists are written as, without header and tail.
        public static string LinesOf(Attempt a)
        {
            RunText to = new RunText(1024);
            new AttemptLines(a).All(to);
            return to.ToString();
        }

        /// The kinds of a text's lines that are missing from it.
        public static string Missing(string text)
        {
            string miss = "";
            foreach (string k in Kinds) if (("\n" + text).IndexOf("\n" + k + "|", StringComparison.Ordinal) < 0) miss += k + " ";
            return miss;
        }
    }
}
