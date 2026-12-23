using System;
using System.IO;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One file followed into another: what was appended to `source` since
    // the last Copy goes to the end of `target` (Core/LogKeeper).
    //
    // Both files are opened once and stay open (T-1710). WHY: opened and
    // closed at every look, a virus scanner that reads a changed file as it
    // is opened would do so each time, on the main thread (suspected of the
    // 10 ms every 2 s of T-0966, not measured). A look
    // that finds nothing new asks for the length and no more. The target
    // is shared, so a report or an editor reads it meanwhile, and what was
    // copied is handed to the system at once: a crash loses none of it.
    // ------------------------------------------------------------------
    public sealed class LogFollower
    {
        private readonly string _source, _target;
        private readonly byte[] _buffer = new byte[64 * 1024];
        private FileStream _src, _dst;
        private long _copied;

        public LogFollower(string source, string target)
        {
            _source = source;
            _target = target;
        }

        /// Copies what is new; the bytes copied. Throws what the files throw.
        public long Copy()
        {
            if (_src == null)
            {
                if (!File.Exists(_source)) return 0;
                _src = new FileStream(_source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            }
            long length = _src.Length;
            if (length == _copied) return 0;
            if (_dst == null)
            {
                _dst = new FileStream(_target, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                _dst.Seek(0, SeekOrigin.End);
            }
            if (length < _copied)
            {
                // Should not happen within a session; start over rather
                // than leave a gap.
                _copied = 0;
                _dst.SetLength(0);
                _dst.Seek(0, SeekOrigin.Begin);
            }
            _src.Seek(_copied, SeekOrigin.Begin);
            long before = _copied;
            int n;
            while ((n = _src.Read(_buffer, 0, _buffer.Length)) > 0)
            {
                _dst.Write(_buffer, 0, n);
                _copied += n;
            }
            _dst.Flush();
            return _copied - before;
        }

        public void Close()
        {
            if (_src != null) _src.Close();
            if (_dst != null) _dst.Close();
            _src = _dst = null;
        }
    }
}
