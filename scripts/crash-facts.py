"""Says in a few lines what each crash dump of The Forest shows (T-0787).

    python scripts/crash-facts.py <crash folder or crash.dmp, any number> [--game <folder of TheForest.exe>] [--out facts.md]

symbolize-crash.py scans the stack raw, and mono.dll's frames are bare
offsets there. This walks the stack properly instead, with the unwind tables
Windows needs in every 64-bit module (.pdata), so each frame is real, and it
says about a mono.dll function what the file itself tells: its start and size,
an exported name, the texts its code uses (Boehm's and mono's own messages),
and any such text an assertion left on the stack. Per dump: when, what was
read or written where, the walk of the faulting thread, the threads that were
inside mono.dll or a plugin, and the end of the session's kept logs.

A frame in JIT code ("(jit)") has no name in a dump; it is passed by its rbp
frame. "walk stops" = the next frame can't be told, what follows would be a
guess. Needs `pip install minidump` (capstone too, if there: it adds the
faulting instruction). Dev-time only. No dump goes into git, this text may.
"""
import bisect, datetime, glob, importlib.util, logging, os, re, struct, sys

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("symcrash", os.path.join(HERE, "symbolize-crash.py"))
symcrash = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(symcrash)

REGS = ["rax", "rcx", "rdx", "rbx", "rsp", "rbp", "rsi", "rdi", "r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15"]
CODES = {0xC0000005: "access violation", 0xC00000FD: "stack overflow", 0x80000003: "breakpoint", 0xC0000374: "heap corruption"}
FRAMES = 60


class Image:
    """One module's file: sections, function table, exports."""

    def __init__(self, path):
        with open(path, "rb") as f:
            self.d = f.read()
        d = self.d
        pe, opt, self.secs = symcrash.pe_sections(d)
        self.stamp = struct.unpack_from("<I", d, pe + 8)[0]
        if struct.unpack_from("<H", d, opt)[0] != 0x20B:
            raise ValueError("not a 64-bit module")
        rva, size = struct.unpack_from("<II", d, opt + 112 + 3 * 8)
        self.funcs = []
        for i in range(size // 12):
            row = struct.unpack("<III", self.at(rva + i * 12, 12))
            if row[0]:
                self.funcs.append(row)
        self.funcs.sort()
        self.starts = [f[0] for f in self.funcs]
        self.exports = {}
        rva, size = struct.unpack_from("<II", d, opt + 112)
        if rva:
            n, funcs, names, ords = struct.unpack("<IIII", self.at(rva + 24, 16))
            for i in range(n):
                nm = self.text(struct.unpack("<I", self.at(names + i * 4, 4))[0], 1)
                k = struct.unpack("<H", self.at(ords + i * 2, 2))[0]
                self.exports[struct.unpack("<I", self.at(funcs + k * 4, 4))[0]] = nm

    def at(self, rva, n):
        for va, vs, ra in self.secs:
            if va <= rva < va + vs:
                return self.d[rva - va + ra:rva - va + ra + n]
        return b""

    def text(self, rva, least=6):
        """The printable text at rva, or None."""
        b = self.at(rva, 200).split(b"\0")[0]
        return b.decode("latin1") if least <= len(b) < 200 and re.match(rb"^[\t\n\r -~]+$", b) else None

    def entry(self, rva):
        i = bisect.bisect_right(self.starts, rva) - 1
        return self.funcs[i] if i >= 0 and rva < self.funcs[i][1] else None

    def primary(self, f):
        """The function a chained piece belongs to."""
        for _ in range(32):
            h = self.at(f[2], 4)
            if len(h) < 4 or not (h[0] >> 3) & 4:
                return f
            up = struct.unpack("<III", self.at(f[2] + 4 + ((h[2] + 1) & ~1) * 2, 12))
            f = up
        return f

    def texts(self, f, most=4):
        """What the function's `lea reg, [rip+x]` point at, when that is text."""
        code, out = self.at(f[0], f[1] - f[0]), []
        for m in re.finditer(rb"[\x48\x4c]\x8d[\x05\x0d\x15\x1d\x25\x2d\x35\x3d]", code):
            if m.end() + 4 > len(code):
                break
            t = self.text(f[0] + m.end() + 4 + struct.unpack_from("<i", code, m.end())[0])
            if t and t not in out:
                out.append(t)
        return [t.strip()[:90] for t in out[:most]]


def unwind(img, rva, regs, read):
    """One module frame up: regs changed in place, the return address in regs["rip"]. False = can't."""
    f = img.entry(rva)
    if f is not None:
        first = True
        for _ in range(32):
            h = img.at(f[2], 4)
            if len(h) < 4 or h[0] & 7 not in (1, 2):
                return False
            flags, prolog, n, fr = h[0] >> 3, h[1], h[2], h[3]
            codes = struct.unpack("<%dH" % n, img.at(f[2] + 4, n * 2))
            done = rva - f[0] if first else 1 << 30
            # The frame register counts once the prologue has set it.
            if fr & 15:
                setat = [c & 255 for c in codes if (c >> 8) & 15 == 3]
                if not setat or done >= setat[0]:
                    regs["rsp"] = regs[REGS[fr & 15]] - (fr >> 4) * 16
            i = 0
            while i < n:
                at, op, info = codes[i] & 255, (codes[i] >> 8) & 15, codes[i] >> 12
                size = {0: 1, 1: 2 if info == 0 else 3, 2: 1, 3: 1, 4: 2, 5: 3, 6: 2, 7: 3, 8: 2, 9: 3, 10: 1}.get(op)
                if size is None:
                    return False
                arg = codes[i + 1] if size == 2 else (codes[i + 1] | codes[i + 2] << 16) if size == 3 else 0
                i += size
                if done < at:
                    continue
                if op == 0:
                    v = read(regs["rsp"])
                    if v is None:
                        return False
                    regs[REGS[info]] = v
                    regs["rsp"] += 8
                elif op == 1:
                    regs["rsp"] += arg * 8 if info == 0 else arg
                elif op == 2:
                    regs["rsp"] += info * 8 + 8
                elif op in (4, 5):
                    v = read(regs["rsp"] + (arg * 8 if op == 4 else arg))
                    if v is None:
                        return False
                    regs[REGS[info]] = v
                elif op == 10:   # an interrupt frame: rip, cs, flags, rsp
                    base = regs["rsp"] + (8 if info else 0)
                    regs["rip"], regs["rsp"] = read(base), read(base + 24)
                    return regs["rip"] is not None and regs["rsp"] is not None
            if not flags & 4:
                break
            f = struct.unpack("<III", img.at(f[2] + 4 + ((n + 1) & ~1) * 2, 12))
            first = False
    v = read(regs["rsp"])   # a function without an entry is a leaf: only its return address
    if v is None:
        return False
    regs["rip"], regs["rsp"] = v, regs["rsp"] + 8
    return True


class Dump:
    def __init__(self, path, game):
        from minidump.minidumpfile import MinidumpFile
        logging.disable(logging.CRITICAL)   # it prints a traceback for a dump without the process block, and goes on
        self.path, self.game = path, game
        self.m = MinidumpFile.parse(path)
        with open(path, "rb") as f:
            self.raw = f.read()
        self.mods = sorted((mo.baseaddress, mo.baseaddress + mo.size, mo.name, mo.timestamp) for mo in self.m.modules.modules)
        self.images, self.notes, self.syms = {}, [], None

    def module(self, a):
        for m in self.mods:
            if m[0] <= a < m[1]:
                return m
        return None

    def image(self, mod):
        """The module's file, when it is still the one the dump was made with."""
        if mod[2] not in self.images:
            img, base = None, mod[2].replace("\\", "/").split("/")[-1]
            tries = [mod[2]] + ([os.path.join(self.game, base)] + glob.glob(os.path.join(self.game, "*_Data", "Mono", base)) if self.game else [])
            why = "file not found"
            for p in tries:
                if not os.path.isfile(p):
                    continue
                try:
                    got = Image(p)
                except (ValueError, struct.error) as ex:
                    why = "not read (%s)" % ex
                    continue
                if got.stamp == mod[3]:
                    img = got
                    break
                why = "another version on disk now"
            if img is None:
                self.notes.append("%s: %s, the walk can't pass it" % (base, why))
            self.images[mod[2]] = img
        return self.images[mod[2]]

    def exe_name(self, img, rva):
        if self.syms is None:
            exe = [m[2] for m in self.mods if m[2].lower().endswith("theforest.exe")]
            try:
                path = exe[0] if os.path.isfile(exe[0]) else os.path.join(self.game or "", "TheForest.exe")
                self.syms = symcrash.read_publics(symcrash.fetch_pdb(*symcrash.pdb_record(path)))
            except Exception as ex:   # no network, no PDB: offsets only
                self.notes.append("no names for TheForest.exe: %s" % ex)
                self.syms = []
            self.keys = [s[0] for s in self.syms]
        f = img.entry(rva) if img else None
        start = img.primary(f)[0] if f else rva
        i = bisect.bisect_right(self.keys, start if f else rva) - 1
        if i < 0:
            return None
        nm = self.syms[i][1]
        m = re.match(r"^\?(\w+)@(\w+)@@", nm)
        return "%s::%s" % (m.group(2), m.group(1)) if m else re.sub(r"^\?+(\w+)@@.*", r"\1", nm)

    def name(self, a, texts=True):
        mod = self.module(a)
        if mod is None:
            return "(jit) %x" % a
        base, rva = mod[2].replace("\\", "/").split("/")[-1], a - mod[0]
        img = self.image(mod)
        s = "%s+0x%x" % (base, rva)
        if base.lower() == "theforest.exe":
            nm = self.exe_name(img, rva)
            return s + (" " + nm if nm else "")
        f = img.entry(rva) if img else None
        if f is None:
            return s
        f = img.primary(f)
        s += " in the function at 0x%x" % f[0]
        if f[0] in img.exports:
            s += " = " + img.exports[f[0]]
        if texts and base.lower() == "mono.dll":
            t = img.texts(f)
            if t:
                s += ", its texts: " + " | ".join(t)
        return s

    def stack(self, thread):
        loc = thread.Stack
        lo, size, at = loc.StartOfMemoryRange, loc.MemoryLocation.DataSize, loc.MemoryLocation.Rva
        data = self.raw[at:at + size]

        def read(a):
            return struct.unpack_from("<Q", data, a - lo)[0] if a is not None and lo <= a <= lo + size - 8 else None
        return lo, lo + size, read

    def context(self, loc):
        ctx = self.raw[loc.Rva:loc.Rva + loc.DataSize]
        regs = dict(zip(REGS, struct.unpack_from("<16Q", ctx, 0x78)))
        regs["rip"] = struct.unpack_from("<Q", ctx, 0xF8)[0]
        return regs

    def walk(self, thread, regs):
        """Yields (address, note) per frame."""
        lo, hi, read = self.stack(thread)
        regs, out = dict(regs), []
        for _ in range(3000):   # the mark walk recurses deep
            rip, sp = regs["rip"], regs["rsp"]
            out.append(rip)
            mod = self.module(rip)
            if mod is not None:
                img = self.image(mod)
                if img is None or not unwind(img, rip - mod[0], regs, read):
                    return out, "walk stops"
            else:
                bp = regs["rbp"]
                saved, ret = read(bp), read(bp + 8)
                if ret is None or bp < sp:
                    # A call through a bad pointer: the return address is on top.
                    top = read(sp)
                    if len(out) == 1 and top and self.module(top):
                        regs["rip"], regs["rsp"] = top, sp + 8
                        continue
                    return out, "walk stops in JIT code"
                regs["rip"], regs["rsp"], regs["rbp"] = ret, bp + 16, saved
            if not regs["rip"] or regs["rsp"] <= sp:
                return out, "end"
        return out, "cut"


def folded(frames):
    """Repeats of a recursion as one line: (address, times)."""
    out = []
    for a in frames:
        for back in (1, 2, 3, 4):
            if len(out) >= back and out[-back][0] == a:
                out[-back][1] += 1
                break
        else:
            out.append([a, 1])
    return out


def tail(path, n):
    with open(path, encoding="utf-8", errors="replace") as f:
        return [re.sub(r"[A-Za-z]:\\Users\\[^\\\s]+", "~", l.rstrip())[:220] for l in f.read().splitlines()[-n:]]


def report(path, game, say):
    folder = os.path.dirname(os.path.abspath(path))
    game = game or (os.path.dirname(folder) if os.path.isfile(os.path.join(os.path.dirname(folder), "TheForest.exe")) else None)
    d = Dump(path, game)
    say("## " + os.path.basename(folder))
    say("- Crashed: %s UTC" % datetime.datetime.fromtimestamp(struct.unpack_from("<I", d.raw, 20)[0], datetime.timezone.utc).strftime("%Y-%m-%d %H:%M:%S"))
    e = d.m.exception.exception_records[0]
    r = e.ExceptionRecord
    code = getattr(r, "ExceptionCode_raw", None) or getattr(r.ExceptionCode, "value", r.ExceptionCode)
    info = list(getattr(r, "ExceptionInformation", None) or [])
    what = CODES.get(code, hex(code) if isinstance(code, int) else str(code))
    if code == 0xC0000005 and len(info) >= 2 and (r.NumberParameters or 0) >= 2:
        what += ", %s of 0x%x" % ({0: "read", 1: "write", 8: "execute"}.get(info[0], "access"), info[1])
    elif code == 0xC0000005:
        what += " raised on purpose by code (no address with it): an assertion or a fatal error, see the texts"
    regs = d.context(e.ThreadContext)
    say("- %s at %s" % (what, d.name(r.ExceptionAddress)))
    mod = d.module(r.ExceptionAddress)
    img = d.image(mod) if mod else None
    if img:
        try:
            import capstone
            ins = next(capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64).disasm(img.at(r.ExceptionAddress - mod[0], 16), 0), None)
            if ins:
                say("- The instruction: `%s %s`" % (ins.mnemonic, ins.op_str))
        except ImportError:
            pass
    say("- Registers: " + " ".join("%s=%x" % (n, regs[n]) for n in REGS))
    threads = {t.ThreadId: t for t in d.m.threads.threads}
    frames, end = d.walk(threads[e.ThreadId], regs)
    say("- The walk (%d frames, %s):" % (len(frames), end))
    seen = set()
    for a, n in folded(frames)[:FRAMES]:
        say("  - %s%s" % (d.name(a, a not in seen), " x%d" % n if n > 1 else ""))
        seen.add(a)
    lo, hi, read = d.stack(threads[e.ThreadId])
    notes = []
    for a in range(regs["rsp"] & ~7, min(hi - 7, (regs["rsp"] & ~7) + 0x2000), 8):
        v = read(a)
        mod = d.module(v) if v else None
        if mod and mod[2].lower().endswith("mono.dll") and d.image(mod) and not d.image(mod).entry(v - mod[0]):
            t = d.image(mod).text(v - mod[0])
            if t and t not in notes:
                notes.append(t)
    say("- mono.dll's texts on the stack: " + (" | ".join(repr(t[:150]) for t in notes[:12]) or "none"))
    others, waiting = [], 0
    for t in d.m.threads.threads:
        if t.ThreadId == e.ThreadId:
            continue
        fr, end = d.walk(t, d.context(t.ThreadContext))
        inside = [a for a in fr if d.module(a) is None or re.search(r"mono\.dll$|Forest|BepInEx", d.module(a)[2].replace("\\", "/").split("/")[-1], re.I) and not d.module(a)[2].lower().endswith("theforest.exe")]
        if inside:
            others.append((t.ThreadId, fr, end))
        else:
            waiting += 1
    say("- Other threads: %d without mono.dll or JIT code; %d with it:" % (waiting, len(others)))
    same = {}
    for tid, fr, end in others:
        same.setdefault(tuple(a for a, _ in folded(fr)[:9]), []).append(tid)
    for key, tids in same.items():
        say("  - %d thread(s): %s" % (len(tids), " < ".join(d.name(a, False) for a in key)))
    for n in d.notes:
        say("- Note: " + n)
    logs = [p for p in sorted(glob.glob(os.path.join(folder, "*.log"))) if os.path.basename(p) != "error.log"]
    for p in logs:
        n = 25 if "nity" not in os.path.basename(p) else 12
        say("- The last lines of %s:" % os.path.basename(p))
        for l in tail(p, n):
            say("  > " + l)
        with open(p, encoding="utf-8", errors="replace") as f:
            hits = [l.strip()[:200] for l in f if "(off the main thread)" in l or "Stall:" in l]
        say("  - Lines with `(off the main thread)` or `Stall:`: %d%s" % (len(hits), "".join("\n    > " + h for h in hits[-5:])))
    if not logs:
        say("- No kept log beside the dump (start the game once with the tool: it copies the session's log there).")
    say("")


def main():
    args, game, out = sys.argv[1:], None, None
    for flag in ("--game", "--out"):
        if flag in args:
            i = args.index(flag)
            if i + 1 >= len(args):
                sys.exit(__doc__)
            if flag == "--game":
                game = args[i + 1]
            else:
                out = args[i + 1]
            del args[i:i + 2]
    dumps = []
    for a in args:
        dumps += [os.path.join(a, "crash.dmp")] if os.path.isfile(os.path.join(a, "crash.dmp")) else \
            sorted(glob.glob(os.path.join(a, "*", "crash.dmp"))) if os.path.isdir(a) else [a]
    if not dumps:
        sys.exit(__doc__)
    lines = []
    for p in dumps:
        try:
            report(p, game, lines.append)
        except Exception as ex:   # one unreadable dump doesn't hide the others
            lines.append("- NOT READ further: %s: %s: %s\n" % (p, type(ex).__name__, ex))
    text = "\n".join(lines)
    if out:
        with open(out, "w", encoding="utf-8", newline="\n") as f:
            f.write(text + "\n")
        print("written:", out)
    else:
        sys.stdout.buffer.write((text + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
