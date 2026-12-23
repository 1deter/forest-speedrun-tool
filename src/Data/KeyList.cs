using System;
using System.Collections;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What a run being recorded grows by: a list that never moves what it
    // holds.
    //
    // A List<T> doubles: at every power of two it asks for a block twice the
    // size, copies, and leaves the old one as garbage. In a fight that was
    // more than half of what a recording asks for (45 KB/s, of which 18 KB/s
    // is the recording), and the blocks grew to 96 KB and more, which the
    // game's heap often has no gap for: it collects, and the game stands
    // still for 0.1 to 0.3 s. Here the keys stand in blocks of 32, all small
    // and all kept (T-1357).
    //
    // For keys, which are only ever added at the end. Pure: linked into the
    // tests and the site.
    // ------------------------------------------------------------------
    public sealed class KeyList<T> : IList<T>
    {
        private const int Bits = 5, Block = 1 << Bits, Mask = Block - 1;

        private T[][] _blocks = new T[4][];
        private int _count;
        private readonly int _first;

        public KeyList() : this(Block) { }

        /// `first`: a list that mostly stays short begins with that many (a power of two) and
        /// doubles up to one block.
        public KeyList(int first) { _first = first; }

        public int Count { get { return _count; } }
        public bool IsReadOnly { get { return false; } }

        public T this[int i]
        {
            get
            {
                if ((uint)i >= (uint)_count) throw new ArgumentOutOfRangeException("i");
                return _blocks[i >> Bits][i & Mask];
            }
            set
            {
                if ((uint)i >= (uint)_count) throw new ArgumentOutOfRangeException("i");
                _blocks[i >> Bits][i & Mask] = value;
            }
        }

        public void Add(T item)
        {
            int b = _count >> Bits;
            if (b == _blocks.Length) Array.Resize(ref _blocks, b * 2);
            int at = _count & Mask;
            if (_blocks[b] == null) _blocks[b] = new T[b == 0 ? _first : Block];
            else if (at == _blocks[b].Length) Array.Resize(ref _blocks[b], at * 2);
            _blocks[b][at] = item;
            _count++;
        }

        public void AddRange(IEnumerable<T> items)
        {
            foreach (T item in items) Add(item);
        }

        /// The blocks go too: a list that is emptied is not filled again to the same size.
        public void Clear()
        {
            _blocks = new T[4][];
            _count = 0;
        }

        public int IndexOf(T item)
        {
            EqualityComparer<T> same = EqualityComparer<T>.Default;
            for (int i = 0; i < _count; i++) if (same.Equals(this[i], item)) return i;
            return -1;
        }

        public bool Contains(T item) { return IndexOf(item) >= 0; }

        public void CopyTo(T[] array, int at)
        {
            for (int i = 0; i < _count; i++) array[at + i] = this[i];
        }

        void IList<T>.Insert(int i, T item) { throw new NotSupportedException(); }
        void IList<T>.RemoveAt(int i) { throw new NotSupportedException(); }
        bool ICollection<T>.Remove(T item) { throw new NotSupportedException(); }

        /// A struct: foreach makes no garbage.
        public Enumerator GetEnumerator() { return new Enumerator(this); }
        IEnumerator<T> IEnumerable<T>.GetEnumerator() { return new Enumerator(this); }
        IEnumerator IEnumerable.GetEnumerator() { return new Enumerator(this); }

        public struct Enumerator : IEnumerator<T>
        {
            private readonly KeyList<T> _list;
            private int _i;

            internal Enumerator(KeyList<T> list) { _list = list; _i = -1; }

            public T Current { get { return _list[_i]; } }
            object IEnumerator.Current { get { return Current; } }
            public bool MoveNext() { return ++_i < _list._count; }
            public void Reset() { _i = -1; }
            public void Dispose() { }
        }
    }
}
