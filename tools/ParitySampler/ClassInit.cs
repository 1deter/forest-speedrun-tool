using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // Has a type's static constructor run? Without running it.
    //
    // A reflection read of a static field runs the type's .cctor first
    // (Mono: mono_field_get_value_object -> mono_runtime_class_init when the
    // vtable is not yet initialized) - an observer effect. Mono keeps the
    // answer in MonoVTable's `initialized` bit. Unity 5.6.5's mono.dll
    // exports mono_domain_get, mono_class_from_mono_type and
    // mono_class_vtable (read from its export table, T-0533); a
    // RuntimeTypeHandle's Value is the MonoType*. mono_class_vtable creates
    // the vtable if the game never touched the type (static storage only -
    // the self-test below proves it runs no .cctor), it does not init it.
    //
    // The bit's offset is not in any header we can include, so it is found
    // live, every launch: a probe type of our own whose .cctor sets a flag;
    // the vtable's bytes 0..63 are read before and after touching it, and
    // the one bit that went 0 -> 1 while the flag went false -> true is the
    // `initialized` bit. Any other outcome (no bit, several bits, the
    // flag already set, an export missing) leaves Ok false and every type
    // with a .cctor is then reported as a gap, never read.
    // ------------------------------------------------------------------
    internal static class ClassInit
    {
        [DllImport("mono.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr mono_domain_get();

        [DllImport("mono.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr mono_class_from_mono_type(IntPtr type);

        [DllImport("mono.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr mono_class_vtable(IntPtr domain, IntPtr klass);

        private const int Window = 64;

        public static bool Ok { get; private set; }
        public static int Offset { get; private set; }
        public static int Mask { get; private set; }
        public static string Report { get; private set; }

        /// Runs once, before anything is read. Report says what was seen.
        public static void SelfTest()
        {
            Ok = false;
            Offset = -1;
            Mask = 0;
            try
            {
                IntPtr vt = VTable(typeof(CctorProbe));
                if (vt == IntPtr.Zero) { Report = "mono_class_vtable gave null for the probe"; return; }
                bool ranBefore = CctorProbeFlag.Ran;
                byte[] before = Snapshot(vt);
                int touched = TouchProbe();
                bool ranAfter = CctorProbeFlag.Ran;
                byte[] after = Snapshot(VTable(typeof(CctorProbe)));

                int flips = 0, off = -1, mask = 0, other = 0;
                for (int i = 0; i < Window; i++)
                {
                    int changed = before[i] ^ after[i];
                    if (changed == 0) continue;
                    int up = changed & after[i];
                    if (up != 0 && (up & (up - 1)) == 0 && up == changed) { flips++; off = i; mask = up; }
                    else other++;
                }
                Report = "probe cctor ran before=" + ranBefore + " after=" + ranAfter + " (value " + touched +
                         "), vtable bytes 0-63: " + flips + " single 0->1 bit(s), " + other + " other change(s)" +
                         (flips == 1 ? ", initialized = byte " + off + " mask 0x" + mask.ToString("x2") : "");
                if (ranBefore || !ranAfter || flips != 1 || other != 0) return;

                // A second probe that is never touched must read 0 at that bit.
                IntPtr vt2 = VTable(typeof(CctorProbeUntouched));
                if (vt2 == IntPtr.Zero || (Marshal.ReadByte(vt2, off) & mask) != 0 || CctorProbeFlag.Ran2)
                {
                    Report += "; the untouched probe disagrees";
                    return;
                }
                Offset = off;
                Mask = mask;
                Ok = true;
                Report += "; untouched probe reads 0 - check on";
            }
            catch (Exception ex)
            {
                Report = "self-test failed: " + ex.GetType().Name + ": " + ex.Message;
            }
        }

        /// Does a static read of a type with no .cctor of its own run its base
        /// class's not-yet-run .cctor? Found by BaseProbe each launch; null =
        /// unknown (the check is off, or the probe failed) - Statics then gates
        /// on the whole base chain.
        public static bool? DerivedReadInitsBase { get; private set; }
        public static string BaseReport { get; private set; }

        /// Runs once after SelfTest (the checker's fault on Statics.SafeToRead,
        /// T-0533 round 2). Probe A reads a derived-only static by reflection
        /// (the sampler's own read path) and by a typed ldsfld (the JIT path)
        /// and watches the base's .cctor flag and vtable bit; probe B reads
        /// another such pair through Statics.Read, which must gate it and
        /// leave the base untouched whenever probe A saw the base run.
        public static void BaseProbe()
        {
            DerivedReadInitsBase = null;
            if (!Ok) { BaseReport = "skipped: the .cctor check is off"; return; }
            try
            {
                const BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;
                bool noOwn = typeof(CctorProbeDerivedA).TypeInitializer == null && typeof(CctorProbeDerivedB).TypeInitializer == null &&
                             typeof(CctorProbeDerivedC).TypeInitializer == null;
                bool aFlag0 = CctorProbeFlag.BaseA;
                bool? aBit0 = Ran(typeof(CctorProbeBaseA));
                object v = typeof(CctorProbeDerivedA).GetField("DerivedValue", S).GetValue(null);
                bool aFlag1 = CctorProbeFlag.BaseA;
                bool? aBit1 = Ran(typeof(CctorProbeBaseA));

                bool cFlag0 = CctorProbeFlag.BaseC;
                int jv = TouchDerivedC();
                bool cFlag1 = CctorProbeFlag.BaseC;

                BaseReport = "derived types without own .cctor: " + noOwn +
                             "; reflection read of a derived static (value " + v + "): base .cctor ran before=" + aFlag0 +
                             " after=" + aFlag1 + " (vtable bit " + aBit0 + " -> " + aBit1 + ")" +
                             "; typed ldsfld read (value " + jv + "): base ran before=" + cFlag0 + " after=" + cFlag1;
                if (!noOwn || aFlag0 || aBit0 != false || cFlag0) { BaseReport += "; probe not clean - base chain gated"; return; }
                DerivedReadInitsBase = aFlag1 || aBit1 == true || cFlag1;

                bool gated;
                bool bFlag0 = CctorProbeFlag.BaseB;
                Statics.Read(typeof(CctorProbeDerivedB).GetField("DerivedValue", S), out gated);
                bool bFlag1 = CctorProbeFlag.BaseB;
                BaseReport += "; derived read inits base = " + DerivedReadInitsBase + "; through Statics.Read: gated=" + gated +
                              ", base ran before=" + bFlag0 + " after=" + bFlag1;
            }
            catch (Exception ex)
            {
                DerivedReadInitsBase = null;
                BaseReport = "base probe failed: " + ex.GetType().Name + ": " + ex.Message;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int TouchDerivedC()
        {
            return CctorProbeDerivedC.DerivedValue;
        }

        /// True / false when the check is on; null when it is off or the type
        /// has no vtable (a load failure) - the caller then does not read.
        public static bool? Ran(Type t)
        {
            if (!Ok) return null;
            try
            {
                IntPtr vt = VTable(t);
                if (vt == IntPtr.Zero) return null;
                return (Marshal.ReadByte(vt, Offset) & Mask) != 0;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static IntPtr VTable(Type t)
        {
            IntPtr monoType = t.TypeHandle.Value;
            if (monoType == IntPtr.Zero) return IntPtr.Zero;
            IntPtr klass = mono_class_from_mono_type(monoType);
            if (klass == IntPtr.Zero) return IntPtr.Zero;
            return mono_class_vtable(mono_domain_get(), klass);
        }

        private static byte[] Snapshot(IntPtr vt)
        {
            byte[] b = new byte[Window];
            for (int i = 0; i < Window; i++) b[i] = Marshal.ReadByte(vt, i);
            return b;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int TouchProbe()
        {
            return CctorProbe.Value;
        }
    }

    // No .cctor (no initializers): reading it inits nothing of interest.
    internal static class CctorProbeFlag
    {
        internal static bool Ran;
        internal static bool Ran2;
        internal static bool BaseA, BaseB, BaseC;
    }

    // An explicit static constructor: precise init (no beforefieldinit).
    internal static class CctorProbe
    {
        internal static int Value;

        static CctorProbe()
        {
            CctorProbeFlag.Ran = true;
            Value = 7;
        }
    }

    internal static class CctorProbeUntouched
    {
        internal static int Value;

        static CctorProbeUntouched()
        {
            CctorProbeFlag.Ran2 = true;
            Value = 9;
        }
    }

    // The base-class probe pairs (ClassInit.BaseProbe): a base with an
    // explicit .cctor, a derived class with a static field and none of its
    // own (no initializer, no static constructor: the compiler emits no .cctor).
#pragma warning disable 0649 // the derived fields are read, never written (that is the probe)
    internal class CctorProbeBaseA
    {
        internal static int BaseValue;
        static CctorProbeBaseA() { CctorProbeFlag.BaseA = true; BaseValue = 3; }
    }

    internal class CctorProbeDerivedA : CctorProbeBaseA
    {
        internal static int DerivedValue;
    }

    internal class CctorProbeBaseB
    {
        internal static int BaseValue;
        static CctorProbeBaseB() { CctorProbeFlag.BaseB = true; BaseValue = 4; }
    }

    internal class CctorProbeDerivedB : CctorProbeBaseB
    {
        internal static int DerivedValue;
    }

    internal class CctorProbeBaseC
    {
        internal static int BaseValue;
        static CctorProbeBaseC() { CctorProbeFlag.BaseC = true; BaseValue = 5; }
    }

    internal class CctorProbeDerivedC : CctorProbeBaseC
    {
        internal static int DerivedValue;
    }
#pragma warning restore 0649
}
