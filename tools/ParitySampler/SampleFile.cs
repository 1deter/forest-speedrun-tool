using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ParitySampler
{
    /// One JSONL file per sample (= one game load). Lines written while no
    /// sample is open (the title, a load in progress) wait in memory and
    /// follow the next header. Flushed line by line: a crash keeps the data.
    internal sealed class SampleFile
    {
        private const int PendingMax = 2000;
        private StreamWriter _w;
        private readonly List<string> _pending = new List<string>();

        public string Path { get; private set; }
        public bool IsOpen { get { return _w != null; } }
        public int Lines { get; private set; }

        public void Open(string path, string header)
        {
            Close();
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            _w = new StreamWriter(path, false, new UTF8Encoding(false));
            _w.AutoFlush = true;
            Path = path;
            Lines = 0;
            Write(header);
            for (int i = 0; i < _pending.Count; i++) Write(_pending[i]);
            _pending.Clear();
        }

        public void Line(string json)
        {
            if (_w != null) { Write(json); return; }
            if (_pending.Count < PendingMax) _pending.Add(json);
        }

        public void Close()
        {
            if (_w == null) return;
            try { _w.Close(); } catch (Exception) { }
            _w = null;
        }

        private void Write(string json)
        {
            _w.Write(json);
            _w.Write('\n');
            Lines++;
        }
    }
}
