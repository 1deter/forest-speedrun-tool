using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The game's dial at the lower right (health, stamina, energy, stomach,
    // water, armour, air, the eye) at a moment of a run (T-1219;
    // docs/decisions.md *Replays: the world's changes*).
    //
    // Most of it follows from the player's values a run records anyway (IL,
    // docs/game-notes.md *The dial at the lower right*). What does not is
    // read off the dial itself as channels of its own, named here: what is
    // on, five fills, and the kinds of the ten armour pieces, three to a
    // number. A run without them has the bars, and none of the marks.
    // Game/DialReader records, Game/DialShow draws.
    // ------------------------------------------------------------------
    public static class StatDial
    {
        // The pieces. The first ones are read off the game's dial: their number is their bit in DialOn.
        public const int Shown = 0;                // the whole of it: off in the book, a cutscene, the pause menu
        public const int HealthLow = 1, StaminaLow = 2, EnergyLow = 3, StomachLow = 4, WaterLow = 5, AirLow = 6;
        public const int Starving = 7, Thirsting = 8, Air = 9, EnergyFlash = 10, Eye = 11, EyeFill1 = 12, EyeFill2 = 13, Fuel = 14;
        public const int Read = 15;                // how many of those
        public const int Health = 15, HealthTo = 16, Stamina = 17, Energy = 18, ColdArmour = 19, Armour = 20, Stomach = 21, Water = 22;
        public const int Pieces = 23;

        public const int Slots = 10, SlotsEach = 3;
        public const int WarmSuit = 16;            // worn as one: every mark is on

        public const string OnChannel = "DialOn";
        /// The fills read off the dial, and which piece each is.
        public static readonly string[] FillChannels = { "DialThirst", "DialAir", "DialEye1", "DialEye2", "DialFuel" };
        public static readonly int[] FillPieces = { Thirsting, Air, EyeFill1, EyeFill2, Fuel };
        public static readonly string[] ArmourChannels = { "DialArmorA", "DialArmorB", "DialArmorC", "DialArmorD" };

        /// A channel that only the dial understands: no value to offer a runner.
        public static bool IsOwn(string channel) { return channel.StartsWith("Dial", StringComparison.Ordinal); }

        /// Every channel of the dial's own, in the order they are recorded.
        public static string[] Channels()
        {
            string[] all = new string[1 + FillChannels.Length + ArmourChannels.Length];
            all[0] = OnChannel;
            FillChannels.CopyTo(all, 1);
            ArmourChannels.CopyTo(all, 1 + FillChannels.Length);
            return all;
        }

        /// The kinds of three armour slots as one number (a kind is 0 to 31).
        public static float Pack(int[] kinds, int channel)
        {
            int v = 0;
            for (int i = SlotsEach - 1; i >= 0; i--)
            {
                int at = channel * SlotsEach + i;
                v = (v << 5) | (at < kinds.Length ? kinds[at] & 31 : 0);
            }
            return v;
        }

        public static void Unpack(float value, int channel, int[] kinds)
        {
            int v = (int)Math.Round(value);
            for (int i = 0; i < SlotsEach; i++, v >>= 5)
            {
                int at = channel * SlotsEach + i;
                if (at < kinds.Length) kinds[at] = v & 31;
            }
        }

        /// The armour kind that mark `i` of `marks` stands for, 0 = the mark is off
        /// (PlayerStats.UpdateArmorNibbles, IL).
        public static int Mark(int[] kinds, int vis, int marks, int i)
        {
            if (marks <= 0 || kinds.Length == 0) return 0;
            if (kinds[0] == WarmSuit) return WarmSuit;
            int at = (marks - 1 - i + vis) % marks;
            if (at < 0) at += marks;
            return at < kinds.Length ? kinds[at] : 0;
        }
    }

    /// The dial of one run, asked at a time. Makes no garbage.
    public sealed class StatDialPlay
    {
        /// How full each piece is, NaN = it has no fill or the run doesn't say.
        public readonly float[] Fill = new float[StatDial.Pieces];
        /// A bit for each piece that is on.
        public int On;
        public readonly int[] Kinds = new int[StatDial.Slots];
        public int Vis;
        /// The run says which armour is worn.
        public bool HasMarks;

        private const float Glide = 0.5f;          // seconds between two readings a bar still glides across

        private readonly Attempt _run;
        private readonly int _on, _vis, _health, _healthTo;
        private readonly int[] _fills = new int[StatDial.FillChannels.Length], _armour = new int[StatDial.ArmourChannels.Length];
        private readonly int[] _bars = new int[StatDial.Pieces];
        private readonly int _fullness, _thirst, _starvation;

        private static readonly string[] BarChannels =
            { "HealthResult", "HealthTargetResult", "StaminaResult", "EnergyResult", "ColdArmorResult", "ArmorResult" };

        public StatDialPlay(Attempt run)
        {
            _run = run;
            _on = run.ChannelIndex(StatDial.OnChannel);
            _vis = run.ChannelIndex("ArmorVis");
            _health = run.ChannelIndex("Health");
            _healthTo = run.ChannelIndex("HealthTarget");
            _fullness = run.ChannelIndex("Fullness");
            _thirst = run.ChannelIndex("Thirst");
            _starvation = run.ChannelIndex("Starvation");
            HasMarks = _vis >= 0;
            for (int i = 0; i < _armour.Length; i++)
            {
                _armour[i] = run.ChannelIndex(StatDial.ArmourChannels[i]);
                if (_armour[i] < 0) HasMarks = false;
            }
            for (int i = 0; i < _fills.Length; i++) _fills[i] = run.ChannelIndex(StatDial.FillChannels[i]);
            for (int i = 0; i < _bars.Length; i++)
                _bars[i] = i >= StatDial.Health && i - StatDial.Health < BarChannels.Length ? run.ChannelIndex(BarChannels[i - StatDial.Health]) : -1;
        }

        /// False when the run has no values to show.
        public bool Any { get { return _health >= 0 && _run.States.Count > 0; } }

        /// The dial at `t`; the first reading before it.
        public bool At(float t)
        {
            if (!Any) return false;
            int lo = 0, hi = _run.States.Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (_run.States[mid].T <= t) lo = mid; else hi = mid - 1;
            }
            StateSample a = _run.States[lo], b = a;
            float part = 0f;
            if (lo + 1 < _run.States.Count && t > a.T)
            {
                b = _run.States[lo + 1];
                float gap = b.T - a.T;
                if (gap > 0f && gap <= Glide) part = (t - a.T) / gap; else b = a;
            }
            if (a.Values == null || b.Values == null) return false;

            for (int i = 0; i < Fill.Length; i++) Fill[i] = Of(a, b, part, _bars[i]);
            float food = Of(a, b, part, _fullness), dry = Of(a, b, part, _thirst), starved = Of(a, b, part, _starvation);
            Fill[StatDial.Stomach] = Ring((food - 0.2f) / 0.8f);
            Fill[StatDial.Starving] = Ring(starved);
            Fill[StatDial.Water] = 1f - dry;

            On = _on >= 0 ? (int)Math.Round(Value(a, _on)) : 1 << StatDial.Shown;
            for (int i = 0; i < _fills.Length; i++)
                // A gauge that just came on has no fill before: it doesn't glide up from there.
                Fill[StatDial.FillPieces[i]] = WasOn(b, StatDial.FillPieces[i]) ? Of(a, b, part, _fills[i]) : Value(a, _fills[i]);
            for (int i = StatDial.Read; i < StatDial.Pieces; i++) On |= 1 << i;
            if (!(Value(a, _health) < Value(a, _healthTo))) On &= ~(1 << StatDial.HealthTo);

            if (HasMarks)
            {
                Vis = (int)Math.Round(Value(a, _vis));
                for (int i = 0; i < _armour.Length; i++) StatDial.Unpack(Value(a, _armour[i]), i, Kinds);
            }
            return true;
        }

        public bool Has(int piece) { return (On & (1 << piece)) != 0; }

        private bool WasOn(StateSample s, int piece) { return _on >= 0 && ((int)Math.Round(Value(s, _on)) & (1 << piece)) != 0; }

        // The stomach's two rings run from 0.21 to 0.81 of a circle (IL).
        private static float Ring(float part)
        {
            if (float.IsNaN(part)) return part;
            return 0.21f + 0.6f * Math.Max(0f, Math.Min(1f, part));
        }

        private static float Value(StateSample s, int channel)
        {
            return channel >= 0 && channel < s.Values.Length ? s.Values[channel] : float.NaN;
        }

        private static float Of(StateSample a, StateSample b, float part, int channel)
        {
            float v = Value(a, channel);
            return part > 0f ? v + (Value(b, channel) - v) * part : v;
        }
    }
}
