using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A .run text (or a .foseg of them) made small, and back byte for byte
    // (T-1230). For the way to and from the website and for the kept files
    // on disk; everything that reads or writes lines works on the text.
    //
    // WHY not gzip: Unity 5.6's Mono has no working DeflateStream (see
    // ZipWriter), so either way the coder is ours, and one that knows the
    // text is lines of `kind|field|field` packs a run to about a third of what
    // gzip makes of it. WHY nothing here names a line kind: new kinds are
    // added often, and a packed file must not care.
    //
    // How: the text is cut into atoms at | = : and line ends. Each atom is
    // guessed from the one before it in the same column (same line kind,
    // same place, same ids in front of it) and only the difference from the
    // guess is coded, with an adaptive binary range coder (LZMA's). The
    // model is one piece of code for both directions: Bit() codes the bit it
    // is given, or returns the one it reads.
    //
    // WHY it works in steps (Go): in the game this runs on the main thread, a
    // fraction of a millisecond a frame. A worker thread's collections are
    // what the native crash of a scene load needs (T-0612), so none is used.
    //
    //   "FORUNPK" 1 | text length (4 bytes) | CRC-32 of the text (4) | code
    //   "FORUNPK" 2 | text length (4) | parts (4) | for each: its bytes (4), a "FORUNPK" 1
    //
    // The second is several texts packed one by one and read as one, each
    // whole lines: a run packed while it is played has its header packed
    // last, and an upload changes the header without the rest (T-1234).
    //
    // ANY change to the model makes older files unreadable: it needs a new
    // version byte and the old model kept. RunPackTests holds a packed
    // sample that must always read back.
    // ------------------------------------------------------------------
    public sealed class RunPack
    {
        public const int HeaderBytes = 16;
        private const int PageBytes = 1 << 16;
        /// The body type of a packed upload or download.
        public const string ContentType = "application/x-forest-pack";
        /// The longest text a packed one may unfold to, on the site and here: a small
        /// body must not be able to fill the memory of whoever reads it.
        public const int MaxText = 32 * 1024 * 1024;
        /// The same for one run that is read straight into numbers and never stands as text (Data/AttemptReader,
        /// Data/RunParts): two hours are about 55 MB without a fight, one of six cannibals adds 75 an hour.
        public const int MaxRun = 128 * 1024 * 1024;

        private const string Damaged = "a damaged packed run", WrongSum = "a damaged packed run (its checksum is wrong)";
        private static readonly byte[] Magic = { (byte)'F', (byte)'O', (byte)'R', (byte)'U', (byte)'N', (byte)'P', (byte)'K', 1 };
        private const byte InParts = 2;
        private const int MostParts = 16;

        public static bool Is(byte[] data)
        {
            if (data == null || data.Length < HeaderBytes) return false;
            for (int i = 0; i < Magic.Length - 1; i++) if (data[i] != Magic[i]) return false;
            return data[7] == 1 || data[7] == InParts;
        }

        /// Texts already packed (whole lines each), as the one text they make together.
        public static byte[] Joined(params byte[][] parts)
        {
            using (MemoryStream to = new MemoryStream())
            {
                int n = HeaderBytes;
                for (int i = 0; i < parts.Length; i++) n += 4 + parts[i].Length;
                to.Capacity = n;
                Join(parts, to);
                return to.GetBuffer();   // filled to its last byte
            }
        }

        /// The same, written out piece by piece: the whole never stands in one block of memory.
        public static void Join(IList<byte[]> parts, Stream to)
        {
            byte[] head = new byte[HeaderBytes];
            Buffer.BlockCopy(Magic, 0, head, 0, Magic.Length);
            head[7] = InParts;
            Put(head, 8, (uint)TextLength(parts));
            Put(head, 12, (uint)parts.Count);
            to.Write(head, 0, HeaderBytes);
            for (int i = 0; i < parts.Count; i++)
            {
                Put(head, 0, (uint)parts[i].Length);
                to.Write(head, 0, 4);
                to.Write(parts[i], 0, parts[i].Length);
            }
        }

        private static int TextLength(IList<byte[]> parts)
        {
            long text = 0;
            for (int i = 0; i < parts.Count; i++) text += TextLength(parts[i]);
            if (text > int.MaxValue) throw new FormatException("a run of " + text + " bytes is too long to pack");
            return (int)text;
        }

        /// The packed texts one is joined of (itself alone when it is not); null for a damaged one.
        public static List<byte[]> Parts(byte[] packed)
        {
            if (!Is(packed)) return null;
            List<byte[]> parts = new List<byte[]>();
            if (packed[7] != InParts) { parts.Add(packed); return parts; }
            uint count = Get(packed, 12);
            long at = HeaderBytes, text = 0;
            for (uint i = 0; i < count; i++)
            {
                if (count > MostParts || at + 4 > packed.Length) return null;
                uint n = Get(packed, (int)at);
                if (at + 4 + n > packed.Length) return null;
                byte[] part = new byte[n];
                Buffer.BlockCopy(packed, (int)at + 4, part, 0, (int)n);
                if (!Is(part) || part[7] == InParts) return null;
                parts.Add(part);
                text += TextLength(part);
                at += 4 + n;
            }
            return at == packed.Length && text == TextLength(packed) ? parts : null;
        }

        /// How long the text in it says it is (Is() asked first).
        public static long TextLength(byte[] packed) { return Get(packed, 8); }

        /// The work of packing `text`: call Go until it says so, then read Result.
        public static RunPack Packing(byte[] text) { return new RunPack(text, text.Length, null); }

        /// The work of packing a text that is still being written: Feed it, Go while it is not Hungry, and
        /// say NoMore before the last Go.
        public static RunPack PackingAsItComes()
        {
            RunPack p = new RunPack(new byte[1 << 16], 0, null);
            p._comes = true;
            return p;
        }

        /// Whole lines, the next of the text.
        public void Feed(byte[] lines, int count)
        {
            if (_length - _gone + count > _text.Length)
            {
                // What is packed makes room.
                Sum();
                int left = _length - _gone - _at;
                byte[] to = left + count > _text.Length ? new byte[Math.Max(left + count, _text.Length * 2)] : _text;
                Buffer.BlockCopy(_text, _at, to, 0, left);
                _text = to;
                _gone += _at;
                _at = _crcAt = 0;
            }
            Buffer.BlockCopy(lines, 0, _text, _length - _gone, count);
            _length = checked(_length + count);
        }

        public void NoMore() { _comes = false; }

        /// Everything fed is packed.
        public bool Hungry { get { return _comes && _at >= _length - _gone; } }

        /// Not wanted any more: what it remembers goes to the next one.
        public void Drop()
        {
            if (_m != null) _m.GiveBack();
            _m = null;
            _done = true;
        }

        /// The work of unpacking: Error is set when it is not a whole packed text, or is longer than `max`.
        public static RunPack Unpacking(byte[] packed, int max) { return Unpacking(packed, max, null); }

        /// `into`: the text is written over this array when it has the length (and is Result), so that
        /// reading a packed run back to check it takes no memory.
        public static RunPack Unpacking(byte[] packed, int max, byte[] into)
        {
            string bad = !Is(packed) ? "not a packed run"
                       : TextLength(packed) > max ? "a packed run of " + TextLength(packed) + " bytes, over the limit of " + max : null;
            List<byte[]> parts = bad == null && packed[7] == InParts ? Parts(packed) : null;
            if (bad == null && packed[7] == InParts && parts == null) bad = Damaged;
            RunPack p = bad == null ? new RunPack(null, (int)TextLength(packed), packed) : new RunPack(new byte[0], 0, null);
            p.Error = bad;
            p._parts = parts;
            if (bad == null && into != null && into.Length == p._length) p._text = into;
            p._done = bad != null;
            return p;
        }

        /// Lines as they are unpacked: `b` from `from` up to `to`, without the line end.
        public delegate void LineOut(byte[] b, int from, int to);

        /// Unpacking that hands out the lines and keeps no text (Result stays null). A damaged one ends in
        /// an Error only after lines were handed out.
        public static RunPack Reading(byte[] packed, int max, LineOut to)
        {
            RunPack p = Unpacking(packed, max);
            p._lines = to;
            return p;
        }

        /// The same of the texts Join would write, not joined.
        public static RunPack Reading(List<byte[]> parts, LineOut to)
        {
            RunPack p = new RunPack(null, TextLength(parts), parts[0]);
            p._parts = parts;
            p._lines = to;
            return p;
        }

        public static byte[] Packed(byte[] text) { return All(Packing(text)); }

        /// The text. FormatException where Unpacking's work ends in an Error.
        public static byte[] Unpack(byte[] packed, int max) { return All(Unpacking(packed, max)); }

        private static byte[] All(RunPack p)
        {
            p.Go(0);
            if (p.Error != null) throw new FormatException(p.Error);
            return p.Result;
        }

        /// What came of it once Go is done; null with an Error.
        public byte[] Result { get; private set; }
        public string Error { get; private set; }

        /// Works for about `ms` (0 = to the end). True when done.
        public bool Go(double ms)
        {
            if (_done) return true;
            long until = ms > 0 ? Stopwatch.GetTimestamp() + (long)(ms * Stopwatch.Frequency / 1000d) : long.MaxValue;
            try
            {
                if (_parts != null) { if (!GoParts(ms, until)) return false; _done = true; return true; }
                if (_m == null) Begin();
                if (!Run(until)) return false;
                if (_writing) Flush();
                Finish();
            }
            catch (FormatException ex) { Error = ex.Message; }
            catch (IndexOutOfRangeException) { Error = Damaged; }
            _done = true;
            Memory m = _m;
            _m = null;
            if (m != null) m.GiveBack();
            return true;
        }

        /// Reads one part after the other.
        private bool GoParts(double ms, long until)
        {
            for (; _part < _parts.Count; _part++)
            {
                if (_reading == null)
                {
                    if (until != long.MaxValue && Stopwatch.GetTimestamp() >= until) return false;
                    _reading = Unpacking(_parts[_part], int.MaxValue);
                    _reading._lines = _lines;
                    _reading._enough = _enough - _at;
                }
                if (!_reading.Go(ms)) return false;
                if (_reading.Error != null) throw new FormatException(_reading.Error);
                if (_lines == null) Emit(_reading.Result);
                _reading = null;
                if (_at >= _enough) break;
            }
            if (_lines != null) return true;
            if (_text.Length != _at) Array.Resize(ref _text, _at);
            Result = _text;
            return true;
        }

        private void Begin()
        {
            _m = Memory.Take();
            if (_writing) _code = _m.Page(0);
            else for (int i = 0; i < 5; i++) _read = (_read << 8) | Next();
        }

        private void Finish()
        {
            if (_lines != null)
            {
                HandOut();
                if (_handed < _at) _lines(_text, _handed, _at);
                if (_crc != Get(_code, 12)) throw new FormatException(WrongSum);
                return;
            }
            if (_writing)
            {
                byte[] r = new byte[HeaderBytes + _pages * PageBytes + _codeLength];
                Buffer.BlockCopy(Magic, 0, r, 0, Magic.Length);
                Put(r, 8, (uint)_length);
                Put(r, 12, _crc);
                for (int i = 0; i < _pages; i++) Buffer.BlockCopy(_m.Page(i), 0, r, HeaderBytes + i * PageBytes, PageBytes);
                Buffer.BlockCopy(_code, 0, r, HeaderBytes + _pages * PageBytes, _codeLength);
                Result = r;
                return;
            }
            if (_text.Length != _at) Array.Resize(ref _text, _at);
            if (_at < _length ? _at < _enough : _crc != Get(_code, 12)) throw new FormatException(WrongSum);
            Result = _text;
        }

        /// The text's first `bytes` bytes or a little more (all of a shorter one): a header read without the rest.
        /// Not checked against the checksum, which is the whole text's.
        public static byte[] Head(byte[] packed, int bytes)
        {
            RunPack p = Unpacking(packed, int.MaxValue);
            p._enough = Math.Max(1, bytes);
            return All(p);
        }

        private static void Put(byte[] b, int at, uint v)
        {
            for (int i = 0; i < 4; i++) b[at + i] = (byte)(v >> (8 * i));
        }

        private static uint Get(byte[] b, int at)
        {
            return (uint)(b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24));
        }

        // --- the model ----------------------------------------------------

        private const int SepBar = 0, SepEquals = 1, SepColon = 2, SepLine = 3, SepEnd = 4, SepMore = 5;
        private const int Cut = 512;            // a longer atom is coded in parts, so that no step takes long
        private const int Same = 0, Number = 1, OtherNumber = 2, Word = 3;
        private const int PartOfLong = -2;
        private const int Guesses = 6, Gaps = 3, MissSteps = 12;
        private const int ByLast = 0, ByStep = 1, ByColumn = 2, ByPair = 3, ByNeighbour = 4, ByTick = 5;
        private const int HeaderTimes = 16;
        private const int CharTables = 1024;    // a spelled word's next letter, by a hash of the two before it
        // How much is remembered. A run comes nowhere near; a text made to use up the site's memory stops here,
        // and what comes after only packs less well. Part of the model: the same for packing and unpacking.
        private const int MostColumns = 2048, SharedColumns = 64, MostSlots = 100000, MostWords = 100000, MostFollows = 200000, MostKinds = 1000;
        private const int IdAtoms = 4;          // whole numbers and words this early in a line say what it is about
        private const int MaxDecimals = 6;
        private const long MaxWhole = 9999999;  // a longer whole number is an animation's hash: a word, not an amount

        private static readonly Slot Unused = new Slot();

        /// What a column last held, for one thing (an actor, a layer, an item).
        private sealed class Slot
        {
            public bool IsWord;
            public int Word = -1;
            public long Value, Step;
            public int Decimals;
            public long Time;           // the line's, when Value was set
            public long Rate;           // of change a second, from the number paired with this one
            public int RateDecimals = -1;
        }

        /// How a column behaves: its probabilities.
        private sealed class Column
        {
            public readonly uint[] Type = Half(3 * 4);
            public readonly uint[] Sep = Half(8);
            public readonly uint[] Bits = Half(MissSteps * 64);
            public readonly uint[] Top = Half(64 * 8);
            public readonly uint[] Known = Half(2);
            public readonly Slot Any = new Slot();
            public int LastType;
            public readonly int[] Miss = new int[Gaps * Guesses];   // each guess's recent misses, in 1/16 bits
            public Dictionary<int, int> Follows;         // the word that came after this one here

            /// As new.
            public void Reset()
            {
                Even(Type, 0, Type.Length);
                Even(Sep, 0, Sep.Length);
                Even(Bits, 0, Bits.Length);
                Even(Top, 0, Top.Length);
                Even(Known, 0, Known.Length);
                Copy(Unused, Any);
                LastType = 0;
                Array.Clear(Miss, 0, Miss.Length);
                if (Follows != null) Follows.Clear();
            }
        }

        /// What the model remembers of a text: by far most of the memory a run takes to pack. The last
        /// one is kept for the next run, so that packing in a game leaves (almost) no garbage behind.
        private sealed class Memory
        {
            public readonly Dictionary<ulong, Slot> Slots = new Dictionary<ulong, Slot>();
            public readonly Dictionary<ulong, Column> Columns = new Dictionary<ulong, Column>();
            public readonly List<byte[]> Words = new List<byte[]>();
            public readonly Dictionary<ulong, int> Ids = new Dictionary<ulong, int>();   // a word's number by its hash
            public readonly List<long> Ticks = new List<long>();   // the times seen so far that were later than any before
            public readonly uint[] Chars = new uint[CharTables << 8];
            public readonly bool[] CharsUsed = new bool[CharTables];
            private readonly List<byte[]> _pages = new List<byte[]>();   // the packed bytes: never moved, so no step waits for a copy
            public int Follows;     // entries in all columns' lists of that name

            private readonly List<Slot> _slots = new List<Slot>();
            private readonly List<Column> _columns = new List<Column>();
            private int _slotsUsed, _columnsUsed;

            // Two: a run being played is packed over all of it, and the one before may still be read back meanwhile.
            private static Memory _spare, _spare2;

            public static Memory Take() { return Interlocked.Exchange(ref _spare, null) ?? Interlocked.Exchange(ref _spare2, null) ?? new Memory(); }

            public byte[] Page(int i)
            {
                while (_pages.Count <= i) _pages.Add(new byte[PageBytes]);
                return _pages[i];
            }

            public void GiveBack()
            {
                Slots.Clear(); Columns.Clear(); Words.Clear(); Ids.Clear(); Ticks.Clear();
                Array.Clear(CharsUsed, 0, CharsUsed.Length);
                _slotsUsed = _columnsUsed = Follows = 0;
                Memory had = Interlocked.Exchange(ref _spare, this);
                if (had != null) Interlocked.Exchange(ref _spare2, had);
            }

            /// A new slot, starting as `like`.
            public Slot NewSlot(Slot like)
            {
                if (_slotsUsed == _slots.Count) _slots.Add(new Slot());
                Slot s = _slots[_slotsUsed++];
                Copy(like, s);
                return s;
            }

            public Column NewColumn()
            {
                if (_columnsUsed == _columns.Count) _columns.Add(new Column());
                else _columns[_columnsUsed].Reset();
                return _columns[_columnsUsed++];
            }
        }

        private LineOut _lines;                 // Reading's
        private int _handed;                    // of _text, handed out
        private int _gone;                      // of the text, handed out and dropped from _text's start
        private Memory _m;
        private byte[] _text;
        private int _at;
        private int _length;                    // of the text (so far, with _comes)
        private readonly bool _writing;
        private bool _comes;                     // PackingAsItComes': the text goes on
        private List<byte[]> _parts;            // reading a joined one: they, the one being read and its work
        private int _part;
        private RunPack _reading;
        private bool _done;
        private uint _crc;
        private int _crcAt;
        private int _enough = int.MaxValue;     // Head's: stop once this much is read

        private readonly uint[] _wordBits = Half(64), _wordTop = Half(64 * 8);
        private readonly uint[] _lengthBits = Half(64), _lengthTop = Half(64 * 8);
        // What is known of a line kind beyond its text: which numbers are another one's rate of change.
        // The packer writes it into the file at the kind's first line, so a reader needs no such list
        // and a kind missing here only packs less well.
        private static readonly string[] Pairs = { "xp 3 6 4 7 5 8", "xy 3 4", "ay 2 3", "xk 5 6 7 8 10 11 12 13", "ak 4 5 6 7 9 10 11 12" };
        private readonly Dictionary<ulong, byte[]> _valueOf = new Dictionary<ulong, byte[]>();   // by kind: [a rate's place] = its value's
        private static readonly byte[] NoPairs = new byte[Places];
        private byte[] _pairs = NoPairs;

        /// One number of the line being coded, for the rate that comes after it.
        private struct Paired { public Slot Slot; public long Change, Gap; public int Decimals; }
        private const int Places = 32, Named = 0;     // Named: the value of a `name=value:rate`
        private readonly Paired[] _paired = new Paired[Places];
        private long _time, _neighbour, _neighbourRate;
        private int _timeDecimals;                    // of the line's time, its first number with decimals; 0 = not come yet
        private int _neighbourDecimals = -1, _neighbourRateDecimals = -1;

        private readonly uint[] _decimals = Half(8);

        // The atom just coded.
        private bool _isWord;
        private int _word;
        private long _value;
        private int _dec;

        private RunPack(byte[] text, int length, byte[] code)
        {
            _writing = text != null;
            // A damaged length must not cost its memory before the code proves it: grown as it fills.
            _text = text ?? new byte[Math.Min(length, 1 << 16)];
            _length = length;
            _code = code;
            _codeAt = HeaderBytes;
        }

        private static uint[] Half(int n)
        {
            uint[] p = new uint[n];
            Even(p, 0, n);
            return p;
        }

        private static void Even(uint[] p, int from, int count)
        {
            for (int i = from; i < from + count; i++) p[i] = Even2;
        }

        private static ulong Mix(ulong h, ulong v)
        {
            h = (h ^ v) * 0x9E3779B97F4A7C15UL;
            return h ^ (h >> 29);
        }

        // Where the work stands: the line's kind and the one before, the atom's number in its line
        // (0 = the kind), the ids in front of it, the name it belongs to in this field (`name=` or
        // `name:`), its number in the field, what ended the last atom.
        private ulong _kind, _before, _about, _key;
        private int _place, _inField, _sep = SepLine;

        /// True at the end of the text, false when the time was up first.
        private bool Run(long until)
        {
            if (_length == 0 && !_comes) return true;
            for (int n = 1; ; n++)
            {
                if (_comes && _at >= _length - _gone) { Sum(); return false; }
                if ((n & 31) == 0 || _at - _crcAt >= 2048)
                {
                    Sum();
                    if (until != long.MaxValue && Stopwatch.GetTimestamp() >= until) return false;
                }
                bool first = _place == 0;
                // A named field's column is its name (af|t|3=..|7=..), not how far along the line it stands.
                ulong where = _key != 0 ? Mix(_key, 1000UL + (ulong)_inField) : _inField > 0 || _sep != SepBar ? Mix(7UL, (ulong)_inField) : (ulong)_place;
                ulong col = first ? 1UL : Mix(_kind, where);
                Column c;
                if (!_m.Columns.TryGetValue(col, out c))
                {
                    if (_m.Columns.Count >= MostColumns) col %= SharedColumns;
                    if (!_m.Columns.TryGetValue(col, out c)) _m.Columns[col] = c = _m.NewColumn();
                }
                ulong slotKey = Mix(Mix(col, first ? _before : _about), 3UL);
                Slot s;
                if (!_m.Slots.TryGetValue(slotKey, out s))
                {
                    if (_m.Slots.Count < MostSlots) _m.Slots[slotKey] = s = _m.NewSlot(c.Any);
                    else s = c.Any;
                }

                int from = _at + _gone;
                Atom(c, s);
                Copy(s, c.Any);

                ulong said = _isWord ? 0x100000000UL + (ulong)_word : (ulong)_value;
                _sep = Tree(c.Sep, 0, 3, _writing ? SepAt() : 0);
                if (_sep > SepMore) throw new FormatException(Damaged);
                if (first)
                {
                    _before = _kind; _kind = Mix(11UL, said); _before = Mix(_before, _kind); _about = 0;
                    _timeDecimals = 0; _neighbourDecimals = _neighbourRateDecimals = -1;
                    if (!_valueOf.TryGetValue(_kind, out _pairs))
                    {
                        if (_valueOf.Count < MostKinds) _valueOf[_kind] = _pairs = PairsOf(_isWord && _word >= 0 ? _m.Words[_word] : null);
                        else _pairs = NoPairs;
                    }
                }
                else if (_sep == SepBar && _inField == 0 && (_isWord || (_dec == 0 && _place <= IdAtoms))) _about = Mix(_about, Mix((ulong)_place, said));

                if (_sep == SepEnd) { if (_at + _gone != _length) throw new FormatException(Damaged); Sum(); return true; }
                if (_sep == SepMore) { if (_at + _gone - from != Cut) throw new FormatException(Damaged); continue; }   // else a damaged file could stand still
                if (_writing) _at++; else Emit(_sep == SepBar ? (byte)'|' : _sep == SepEquals ? (byte)'=' : _sep == SepColon ? (byte)':' : (byte)'\n');

                if (_at >= _enough) { Sum(); return true; }
                if (_sep == SepLine) { _place = 0; _inField = 0; _key = 0; }
                else
                {
                    _place++;
                    if (_sep == SepBar) { _inField = 0; _key = 0; }
                    else { _inField++; if (_inField == 1) _key = Mix(said, 5UL); }
                }
            }
        }

        private void Sum()
        {
            _crc = ZipWriter.Crc32(_crc, _text, _crcAt, _at);
            _crcAt = _at;
        }

        private static void Copy(Slot from, Slot to)
        {
            to.IsWord = from.IsWord; to.Word = from.Word;
            to.Value = from.Value; to.Step = from.Step; to.Decimals = from.Decimals;
            to.Time = from.Time; to.Rate = from.Rate; to.RateDecimals = from.RateDecimals;
        }

        private int SepAt()
        {
            if (_at >= _length - _gone) return SepEnd;
            byte b = _text[_at];
            return b == '|' ? SepBar : b == '=' ? SepEquals : b == ':' ? SepColon : b == '\n' ? SepLine : SepMore;
        }

        private void Atom(Column c, Slot s)
        {
            int end = _at, type = 0;
            byte[] word = null;
            int known = -1;
            long value = 0;
            int dec = 0;
            if (_writing)
            {
                while (end < _length - _gone && end - _at < Cut)
                {
                    byte b = _text[end];
                    if (b == '|' || b == '=' || b == ':' || b == '\n') break;
                    end++;
                }
                if (ReadNumber(_at, end, out value, out dec))
                    type = !s.IsWord && s.Word != -1 && s.Decimals == dec ? (s.Value == value ? Same : Number) : OtherNumber;
                else
                {
                    type = Word;
                    known = end - _at < Cut ? KnownWord(_text, _at, end - _at) : -1;
                    if (known < 0) { word = new byte[end - _at]; Buffer.BlockCopy(_text, _at, word, 0, word.Length); }
                    else if (s.IsWord && s.Word == known) type = Same;
                }
            }

            type = Tree(c.Type, c.LastType == Same ? 0 : c.LastType == Word ? 8 : 4, 2, type);
            c.LastType = type;

            if (type == Word || (type == Same && s.IsWord))
            {
                int was = s.IsWord ? s.Word : -1;
                if (type == Same) known = s.Word;
                else known = WordOf(c, was, known, word);
                s.IsWord = true;
                s.Word = known;
                _isWord = true;
                _word = known;
                if (_writing) _at = end; else if (known >= 0) Emit(_m.Words[known]);
                return;
            }

            _was = s.Value;
            _wasTime = s.Time;
            if (type != Same)
            {
                if (type == OtherNumber)
                {
                    s.Decimals = Tree(_decimals, 0, 3, dec);
                    if (s.Decimals > MaxDecimals) throw new FormatException(Damaged);
                }
                long now = Guessed(c, s, value);
                s.Step = now - s.Value;
                s.Value = now;
            }
            else s.Step = 0;
            s.IsWord = false;
            s.Word = 0;
            _isWord = false;
            _value = s.Value;
            _dec = s.Decimals;
            Remember(s);
            if (_writing) _at = end; else EmitNumber(s.Value, s.Decimals);
        }

        private long _was, _wasTime;

        /// The number, coded as its distance from the best of several guesses: the one that has been
        /// nearest in this column lately, for a gap in time of this length.
        private long Guessed(Column c, Slot s, long value)
        {
            bool isTime = _timeDecimals == 0 && s.Decimals > 0 && _inField == 0;
            long gap = _timeDecimals > 0 ? _time - s.Time : 0;
            bool rate = _inField == 2 || (_inField == 0 && _place < Places && _pairs[_place] != 0);
            for (int i = 0; i < Guesses; i++) _guess[i] = s.Value;
            _guess[ByStep] = s.Value + s.Step;
            if (!c.Any.IsWord) _guess[ByColumn] = c.Any.Value;
            if (isTime) _guess[ByTick] = NextTick(s.Value);
            else if (_timeDecimals > 0)
            {
                if (rate)
                {
                    Paired p = _paired[_inField == 2 ? Named : _pairs[_place]];
                    gap = p.Gap;
                    if (gap > 0) _guess[ByPair] = Scaled(p.Change, 1, gap, s.Decimals + _timeDecimals - p.Decimals);
                    if (_inField == 2 && _neighbourRateDecimals == s.Decimals) _guess[ByNeighbour] = _neighbourRate;
                }
                else
                {
                    if (s.RateDecimals >= 0) _guess[ByPair] = s.Value + Scaled(s.Rate, gap, 1, s.Decimals - s.RateDecimals - _timeDecimals);
                    if (_inField == 1 && _neighbourDecimals == s.Decimals) _guess[ByNeighbour] = _neighbour;
                }
            }
            int m = (gap <= 45 ? 0 : gap <= 110 ? 1 : 2) * Guesses;
            int best = 0;
            for (int i = 1; i < Guesses; i++) if (c.Miss[m + i] < c.Miss[m + best]) best = i;
            long now = _guess[best] + Signed(c, Math.Min(MissSteps - 1, (c.Miss[m + best] + 8) >> 4), _writing ? value - _guess[best] : 0);
            for (int i = 0; i < Guesses; i++) c.Miss[m + i] += (Size(now - _guess[i]) * 16 - c.Miss[m + i]) >> 2;
            return now;
        }

        private readonly long[] _guess = new long[Guesses];

        /// After a number: what the ones after it are guessed from.
        private void Remember(Slot s)
        {
            if (_inField == 0 && _timeDecimals == 0 && s.Decimals > 0)
            {
                _time = s.Value;
                _timeDecimals = s.Decimals;
                // The few "times" of a header (its duration, its splits) are not the run's clock.
                if (_m.Ticks.Count > 0 && _m.Ticks.Count < HeaderTimes && _time < _m.Ticks[_m.Ticks.Count - 1]) _m.Ticks.Clear();
                if (_m.Ticks.Count == 0 || _time > _m.Ticks[_m.Ticks.Count - 1]) _m.Ticks.Add(_time);
                return;
            }
            if (_timeDecimals == 0) return;
            s.Time = _time;
            if (_inField == 2 || (_inField == 0 && _place < Places && _pairs[_place] != 0))
            {
                Slot of = _paired[_inField == 2 ? Named : _pairs[_place]].Slot;
                if (of != null) { of.Rate = s.Value; of.RateDecimals = s.Decimals; }
                if (_inField == 2) { _neighbourRate = s.Value; _neighbourRateDecimals = s.Decimals; }
                return;
            }
            int at = _inField == 1 ? Named : _inField == 0 && _place < Places ? _place : -1;
            if (at < 0) return;
            _paired[at].Slot = s;
            _paired[at].Change = s.Value - _was;
            _paired[at].Gap = _time - _wasTime;
            _paired[at].Decimals = s.Decimals;
            if (_inField == 1) { _neighbour = s.Value; _neighbourDecimals = s.Decimals; }
        }

        /// a x b / c x 10^tens, to the nearest whole number. Whole numbers only: a float's last bit may
        /// differ between the game's Mono and the site's .NET, and then the two would guess apart.
        private static long Scaled(long a, long b, long c, int tens)
        {
            a *= b;
            for (; tens > 0; tens--) a *= 10;
            for (; tens < 0; tens++) c *= 10;
            if (c == 0) return 0;
            return (a >= 0 ? a + c / 2 : a - c / 2) / c;
        }

        /// The first time after `t` that lines have had so far.
        private long NextTick(long t)
        {
            int lo = 0, hi = _m.Ticks.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (_m.Ticks[mid] <= t) lo = mid + 1; else hi = mid;
            }
            return lo < _m.Ticks.Count ? _m.Ticks[lo] : t;
        }

        /// At a kind's first line: its pairs, from the list or from the file.
        private byte[] PairsOf(byte[] kind)
        {
            byte[] of = new byte[Places];
            string[] known = null;
            if (_writing && kind != null)
            {
                string name = Encoding.UTF8.GetString(kind, 0, kind.Length) + " ";
                for (int i = 0; i < Pairs.Length; i++) if (Pairs[i].StartsWith(name, StringComparison.Ordinal)) known = Pairs[i].Split(' ');
            }
            for (int i = 1; Bit(ref _more, known != null && i < known.Length ? 1 : 0) == 1; i += 2)
            {
                if (i > 2 * Places) throw new FormatException(Damaged);
                int value = Tree(_place5, 0, 5, known != null ? int.Parse(known[i]) : 0);
                int rate = Tree(_place5, 0, 5, known != null ? int.Parse(known[i + 1]) : 0);
                of[rate] = (byte)value;
            }
            return of;
        }

        private uint _more = Even2;
        private readonly uint[] _place5 = Half(32);

        /// A word: the one that followed `was` here before, else one seen anywhere, else spelled out.
        private int WordOf(Column c, int was, int known, byte[] word)
        {
            if (c.Follows == null) c.Follows = new Dictionary<int, int>();
            int next;
            bool has = c.Follows.TryGetValue(was, out next);
            if (has && Bit(ref c.Known[0], known == next ? 1 : 0) == 1) return next;
            if (Bit(ref c.Known[1], known >= 0 ? 1 : 0) == 1)
            {
                long back = Amount(_wordBits, 0, _wordTop, _m.Words.Count - 1 - known);
                known = _m.Words.Count - 1 - (int)back;
                if (known < 0 || known >= _m.Words.Count) throw new FormatException(Damaged);
            }
            else
            {
                int n = (int)Amount(_lengthBits, 0, _lengthTop, _writing ? word.Length : 0);
                if (n < 0 || n > Cut || n > _length - _gone - _at) throw new FormatException(Damaged);
                if (!_writing) word = new byte[n];
                int a = 0, b = 0;
                for (int i = 0; i < n; i++)
                {
                    int table = (a * 11 + b * 199) & (CharTables - 1);
                    if (!_m.CharsUsed[table]) { _m.CharsUsed[table] = true; Even(_m.Chars, table << 8, 256); }
                    int ch = Tree(_m.Chars, table << 8, 8, word[i]);
                    word[i] = (byte)ch;
                    a = b; b = ch;
                }
                if (n == Cut || _m.Words.Count >= MostWords)
                {
                    // A part of something long (a savestate's data): not worth remembering.
                    if (!_writing) Emit(word);
                    c.Follows.Remove(was);
                    return PartOfLong;
                }
                known = _m.Words.Count;
                if (_writing) _m.Ids[HashOf(word, 0, n)] = known;
                _m.Words.Add(word);
            }
            if (has) c.Follows[was] = known;
            else if (_m.Follows < MostFollows) { c.Follows[was] = known; _m.Follows++; }
            return known;
        }

        private static ulong HashOf(byte[] b, int from, int n)
        {
            ulong h = 14695981039346656037UL;
            for (int i = from; i < from + n; i++) h = (h ^ b[i]) * 1099511628211UL;
            return h;
        }

        /// The number of the word standing there, -1 for a new one (only the packer asks). Of two words
        /// with one hash the later is found and the other spelled again: longer, and still right.
        private int KnownWord(byte[] b, int from, int n)
        {
            int at;
            if (!_m.Ids.TryGetValue(HashOf(b, from, n), out at)) return -1;
            byte[] w = _m.Words[at];
            if (w.Length != n) return -1;
            for (int i = 0; i < n; i++) if (w[i] != b[from + i]) return -1;
            return at;
        }

        /// A number exactly as EmitNumber writes it back ("-0.0", "007", "1." are words).
        private bool ReadNumber(int from, int to, out long value, out int dec)
        {
            value = 0;
            dec = 0;
            int i = from;
            bool minus = i < to && _text[i] == '-';
            if (minus) i++;
            int digits = to - i;
            if (digits < 1 || digits > 16) return false;
            int start = i, dot = -1;
            for (; i < to; i++)
            {
                byte b = _text[i];
                if (b == '.') { if (dot >= 0) return false; dot = i; continue; }
                if (b < '0' || b > '9') return false;
                value = value * 10 + (b - '0');
            }
            int whole = (dot < 0 ? to : dot) - start;
            if (whole < 1 || (whole > 1 && _text[start] == '0')) return false;
            if (dot >= 0) { dec = to - dot - 1; if (dec < 1 || dec > MaxDecimals) return false; }
            else if (value > MaxWhole) return false;
            if (minus) { if (value == 0) return false; value = -value; }
            return true;
        }

        private readonly byte[] _digits = new byte[32];

        private void EmitNumber(long v, int dec)
        {
            bool minus = v < 0;
            ulong u = minus ? (ulong)(-v) : (ulong)v;
            int n = _digits.Length, count = 0;
            while (u != 0 || count <= dec)
            {
                if (count == dec && dec > 0) _digits[--n] = (byte)'.';
                _digits[--n] = (byte)('0' + (int)(u % 10));
                u /= 10;
                count++;
            }
            if (minus) _digits[--n] = (byte)'-';
            Room(_digits.Length - n);
            while (n < _digits.Length) _text[_at++] = _digits[n++];
        }

        private void Emit(byte b) { Room(1); _text[_at++] = b; }

        private void Emit(byte[] b)
        {
            Room(b.Length);
            Buffer.BlockCopy(b, 0, _text, _at, b.Length);
            _at += b.Length;
        }

        private void Room(int n)
        {
            if (n > _length - _gone - _at) throw new FormatException(Damaged);
            if (_lines != null && _at + n > _text.Length) DropLines();
            if (_at + n > _text.Length) Array.Resize(ref _text, (int)Math.Max(_at + n, Math.Min((long)_length, _text.Length * 2L)));
        }

        /// Hands out the whole lines there are.
        private void HandOut()
        {
            for (int i; _handed < _at && (i = Array.IndexOf(_text, (byte)'\n', _handed, _at - _handed)) >= 0; _handed = i + 1) _lines(_text, _handed, i);
        }

        /// Makes room: the lines handed out leave the front of the buffer.
        private void DropLines()
        {
            HandOut();
            if (_handed == 0) return;
            Sum();
            Buffer.BlockCopy(_text, _handed, _text, 0, _at - _handed);
            _gone += _handed;
            _at -= _handed;
            _crcAt -= _handed;
            _handed = 0;
        }

        // --- numbers in bits ------------------------------------------------

        private static int Size(long v)
        {
            ulong u = (ulong)(v < 0 ? -v : v);
            int n = 0;
            while (u != 0) { n++; u >>= 1; }
            return n;
        }

        private long Signed(Column c, int expected, long v)
        {
            long z = Amount(c.Bits, expected * 64, c.Top, (v << 1) ^ (v >> 63));
            return (long)((ulong)z >> 1) ^ -(z & 1);
        }

        /// A number of 0 or more: how many bits it has, its three highest after the first, the rest as they are.
        private long Amount(uint[] bits, int ctx, uint[] top, long v)
        {
            int n = Tree(bits, ctx, 6, _writing ? Size(v) : 0);
            if (n < 2) return n;
            long r = 1;
            int node = 1;
            for (int i = n - 2; i >= 0; i--)
            {
                int bit = _writing ? (int)((v >> i) & 1) : 0;
                if (node < 8) { bit = Bit(ref top[n * 8 + node], bit); node = node * 2 + bit; }
                else bit = Even(bit);
                r = r * 2 + bit;
            }
            return r;
        }

        private int Tree(uint[] p, int from, int bits, int v)
        {
            int node = 1;
            for (int i = bits - 1; i >= 0; i--) node = node * 2 + Bit(ref p[from + node], (v >> i) & 1);
            return node - (1 << bits);
        }

        // --- the range coder ------------------------------------------------

        private byte[] _code;
        private int _codeLength, _codeAt;
        private int _pages;                     // the code's full ones, before _code
        private uint _range = 0xFFFFFFFF, _read;
        private ulong _low;
        private byte _cache;
        private int _cacheSize = 1;

        private int Bit(ref uint p, int bit)
        {
            // The chance of a 0 in the upper 22 bits, how often it was asked in the lower 10: the first few
            // answers move it far, later ones little, so a column that comes up rarely learns at once.
            uint chance = p >> 10;
            uint bound = (_range >> 16) * (chance < 1024 ? 16 : chance > 4193280 ? 65520 : chance >> 6);
            uint seen = p & 1023, step = Steps[seen];
            if (seen < Settled) p++;
            if (_writing ? bit == 0 : _read < bound)
            {
                bit = 0;
                _range = bound;
                p += (((4194303 - chance) >> 3) * step >> 13) << 10;
            }
            else
            {
                bit = 1;
                if (_writing) _low += bound; else _read -= bound;
                _range -= bound;
                p -= ((chance >> 3) * step >> 13) << 10;
            }
            while (_range < (1u << 24)) { _range <<= 8; if (_writing) Shift(); else _read = (_read << 8) | Next(); }
            return bit;
        }

        private const uint Even2 = 0x80000000;
        private const int Settled = 30;
        private static readonly uint[] Steps = StepsTo(Settled);

        /// How far an answer moves a chance asked n times before, in 1/65536.
        private static uint[] StepsTo(int last)
        {
            uint[] s = new uint[last + 1];
            for (int n = 0; n <= last; n++) s[n] = (uint)(131072 / (2 * n + 3));
            return s;
        }

        /// A bit with no pattern to it.
        private int Even(int bit)
        {
            _range >>= 1;
            if (_writing) { if (bit != 0) _low += _range; }
            else if (_read >= _range) { _read -= _range; bit = 1; }
            else bit = 0;
            while (_range < (1u << 24)) { _range <<= 8; if (_writing) Shift(); else _read = (_read << 8) | Next(); }
            return bit;
        }

        /// Past the end reads as zeros a few bytes (the last bits), then the text is not whole.
        private byte Next()
        {
            if (_codeAt < _code.Length) return _code[_codeAt++];
            if (++_codeAt > _code.Length + 8) throw new FormatException("a packed run cut short");
            return 0;
        }

        private void Shift()
        {
            if (_low < 0xFF000000UL || _low > 0xFFFFFFFFUL)
            {
                byte carry = (byte)(_low >> 32);
                byte b = _cache;
                do
                {
                    if (_codeLength == PageBytes) { _code = _m.Page(++_pages); _codeLength = 0; }
                    _code[_codeLength++] = (byte)(b + carry);
                    b = 0xFF;
                } while (--_cacheSize != 0);
                _cache = (byte)(_low >> 24);
            }
            _cacheSize++;
            _low = (_low << 8) & 0xFFFFFFFFUL;
        }

        private void Flush() { for (int i = 0; i < 5; i++) Shift(); }
    }
}
