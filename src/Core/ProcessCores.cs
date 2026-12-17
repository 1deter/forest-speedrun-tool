using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The game's processor affinity through Win32 (T-0797, the runner's
    // opt-in core limit; decisions.md *Answers 2026-12-17*). Unity 5.6
    // starts one job worker per logical processor less one, and waking
    // 15 of them costs the main thread kernel time; held to 4 physical
    // cores the author's 7800X3D ran 30-40% more frames (game-notes *Fewer
    // cores, faster frames*). Only the OS's scheduling changes - nothing in
    // the game is touched. The mask the process had when it was first
    // limited is kept and put back when the limit goes. A missing kernel32
    // (not Windows) or a list that cannot be read leaves the game as it is,
    // with the reason in the log and a short one in Note.
    // ------------------------------------------------------------------
    public static class ProcessCores
    {
        private const int RelationProcessorCore = 0;

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetProcessAffinityMask(IntPtr process, out UIntPtr processMask, out UIntPtr systemMask);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessAffinityMask(IntPtr process, UIntPtr mask);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetLogicalProcessorInformation(IntPtr buffer, ref uint length);

        private static ulong[] _cores;
        private static string _readWhy;   // set once Read has failed: the same reason every time
        private static ulong _original;   // 0 = not limited by us

        /// The runner's words for the last Limit that did not limit ("" after one that did).
        public static string Note { get; private set; }

        /// The physical cores the process may use (0 = could not read them).
        public static int Usable { get; private set; }
        /// True while the limit is set.
        public static bool Limited { get { return _original != 0; } }

        /// Reads the cores once. "" = read, else why not.
        public static string Read()
        {
            if (_readWhy != null) return _readWhy;
            if (_cores != null) return "";
            _readWhy = "the processor list could not be read";
            try
            {
                uint len = 0;
                GetLogicalProcessorInformation(IntPtr.Zero, ref len);
                if (len == 0) return "the processor list could not be read";
                IntPtr buf = Marshal.AllocHGlobal((int)len);
                try
                {
                    if (!GetLogicalProcessorInformation(buf, ref len)) return "the processor list could not be read";
                    // SYSTEM_LOGICAL_PROCESSOR_INFORMATION: ULONG_PTR mask, an enum, a 16-byte union.
                    int size = IntPtr.Size == 8 ? 32 : 24;
                    List<ulong> cores = new List<ulong>();
                    for (int off = 0; off + size <= (int)len; off += size)
                    {
                        if (Marshal.ReadInt32(buf, off + IntPtr.Size) != RelationProcessorCore) continue;
                        ulong m = IntPtr.Size == 8 ? (ulong)Marshal.ReadInt64(buf, off) : (uint)Marshal.ReadInt32(buf, off);
                        if (m != 0) cores.Add(m);
                    }
                    _cores = cores.ToArray();
                }
                finally { Marshal.FreeHGlobal(buf); }
                ulong allowed;
                if (!Allowed(out allowed)) { _cores = null; return _readWhy = "the game's affinity could not be read"; }
                Usable = CoreMask.Usable(_cores, allowed);
                _readWhy = null;
                return "";
            }
            catch (Exception e) { _cores = null; return _readWhy = e.GetType().Name; }
        }

        private static bool Allowed(out ulong mask)
        {
            UIntPtr p, s;
            mask = 0;
            if (!GetProcessAffinityMask(GetCurrentProcess(), out p, out s)) return false;
            mask = p.ToUInt64();
            return mask != 0;
        }

        /// Holds the game to CoreMask.Cores cores. Returns the line for the log
        /// (the caller adds the prefix), "" when it is already held.
        public static string Limit()
        {
            if (_original != 0) return "";
            Note = "Not limited: Windows refused.";
            string why = Read();
            if (why.Length > 0) return "not limited: " + why + ".";
            try
            {
                ulong allowed;
                if (!Allowed(out allowed)) return "not limited: the game's affinity could not be read.";
                ulong mask = CoreMask.Pick(_cores, allowed, CoreMask.Cores);
                if (mask == 0)
                {
                    Note = "Not limited: only " + Usable + " cores.";
                    return "not limited: this processor has " + Usable + " core(s), nothing to take away.";
                }
                if (!SetProcessAffinityMask(GetCurrentProcess(), new UIntPtr(mask)))
                    return "not limited: Windows refused (error " + Marshal.GetLastWin32Error() + ").";
                _original = allowed;
                Note = "";
                return "the game uses " + CoreMask.Cores + " of " + Usable + " cores (affinity 0x" + mask.ToString("X") +
                       ", was 0x" + allowed.ToString("X") + ").";
            }
            catch (Exception e) { return "not limited: " + e.GetType().Name + "."; }
        }

        /// Puts back the mask the game had. Returns the log line, "" when it was not limited.
        public static string Unlimit()
        {
            if (_original == 0) return "";
            ulong was = _original;
            _original = 0;
            try
            {
                if (!SetProcessAffinityMask(GetCurrentProcess(), new UIntPtr(was)))
                    return "the core limit could not be lifted (error " + Marshal.GetLastWin32Error() + ").";
                return "the game uses all its cores again (affinity 0x" + was.ToString("X") + ").";
            }
            catch (Exception e) { return "the core limit could not be lifted: " + e.GetType().Name + "."; }
        }
    }
}
