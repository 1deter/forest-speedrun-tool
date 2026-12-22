using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A run packed in three parts (T-1234): the header, the recording and
    // what follows it (the performance summary). The recording is by far
    // the most and is packed while the run is played (Data/LiveRunPack);
    // the other two are a few KB, made when it is over, and an upload can
    // change them - the runner's id, no summary - without touching the rest.
    // The upload of one run is the same three with the .foseg's own lines in
    // front of the header.
    // ------------------------------------------------------------------
    public sealed class RunParts
    {
        private string _head = "";
        public string Head { get { return _head; } set { if (value != _head) PackedHead = null; _head = value; } }
        public byte[] PackedHead;       // null = not done, or Head changed since
        public byte[] Recording;
        public string Tail = "";

        /// Of the whole run, in bytes.
        public long TextLength { get { return Encoding.UTF8.GetByteCount(Head) + RunPack.TextLength(Recording) + Encoding.UTF8.GetByteCount(Tail); } }

        /// A run in parts, its two small ones unpacked; null when it is not one.
        public static RunParts Read(byte[] packed)
        {
            RunParts r = Open(packed);
            if (r != null) r.HeadIs(RunPack.Unpack(r.PackedHead, RunPack.MaxText));
            return r;
        }

        /// The same with the header still packed (Head is "" until HeadIs): with a start state in it, it is long.
        public static RunParts Open(byte[] packed)
        {
            List<byte[]> parts = RunPack.Parts(packed);
            if (parts == null || parts.Count < 2 || parts.Count > 3) return null;
            RunParts r = new RunParts();
            r.PackedHead = parts[0];
            r.Recording = parts[1];
            if (parts.Count > 2) r.Tail = Encoding.UTF8.GetString(RunPack.Unpack(parts[2], RunPack.MaxText));
            return r;
        }

        /// PackedHead's text, unpacked by the caller.
        public void HeadIs(byte[] text) { _head = Encoding.UTF8.GetString(text); }

        public byte[] Packed()
        {
            byte[] head = PackedHead ?? RunPack.Packed(Encoding.UTF8.GetBytes(Head));
            if (Tail.Length == 0) return RunPack.Joined(head, Recording);
            return RunPack.Joined(head, Recording, RunPack.Packed(Encoding.UTF8.GetBytes(Tail)));
        }

        /// The upload of this run: `bundle` says of which segment (its Attempts are set here).
        public RunParts In(SegmentBundle bundle)
        {
            bundle.Attempts.Clear();
            bundle.Attempts.Add(Head);
            RunParts r = new RunParts();
            r.Head = bundle.Write();    // its last section is the attempt, so the recording's lines go on there
            r.Recording = Recording;
            r.Tail = Tail;
            return r;
        }
    }
}
