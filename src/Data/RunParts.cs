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
        public string Head = "";
        public byte[] Recording;
        public string Tail = "";

        /// Of the whole run, in bytes.
        public long TextLength { get { return Encoding.UTF8.GetByteCount(Head) + RunPack.TextLength(Recording) + Encoding.UTF8.GetByteCount(Tail); } }

        /// Unpacks the two small ones; null when it is not a run in parts.
        public static RunParts Read(byte[] packed)
        {
            List<byte[]> parts = RunPack.Parts(packed);
            if (parts == null || parts.Count < 2 || parts.Count > 3) return null;
            RunParts r = new RunParts();
            r.Recording = parts[1];
            for (int i = 0; i < parts.Count; i++)
            {
                if (i == 1) continue;
                string text = Encoding.UTF8.GetString(RunPack.Unpack(parts[i], RunPack.MaxText));
                if (i == 0) r.Head = text; else r.Tail += text;
            }
            return r;
        }

        public byte[] Packed() { return Packed(RunPack.Packed(Encoding.UTF8.GetBytes(Head))); }

        /// `head`: Head, packed by the caller (one with a start state in it is long).
        public byte[] Packed(byte[] head)
        {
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
