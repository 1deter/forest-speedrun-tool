"""A timeline profile of the running game: the main thread's stack every few
ms, every thread's CPU time, and the BepInEx log lines as they arrive, so a
load (or a stretch of play) can be cut into phases afterwards (T-0534).

    python scripts/profile-timeline.py record <out.json> [seconds] [--after "<log text>"]
                                       [--until "<log text>"] [--interval-ms 10] [--tail 3]
    python scripts/profile-timeline.py report <out.json> [--from "<log text>"] [--to "<log text>"]
                                       [--cuts "<text>" "<text>" ...] [--top 14]

record: suspends TheForest.exe's main thread every --interval-ms, reads its
instruction pointer and the top 64 KB of its stack, resumes it; twice a
second reads GetThreadTimes of every thread (named by its start address);
keeps every new line of LogOutput.log with the time it was seen. --after
waits for a log line first, --until stops --tail seconds after one.
report: per phase (the whole recording, --from / --to, or the pieces between
--cuts lines) the wall time, the main thread's share in Mono JIT code /
mono.dll (by export or PDB name) / the player (PDB names) / waiting (a
system DLL), the top functions and Unity call chains, and each thread's CPU
seconds. Mono JIT frames have no names from outside the process: read them
by the Unity functions under them (MonoBehaviour::CallAwake ...).

How far to trust a name: the call chains come from scanning the raw stack
for return addresses, so a stale value from an earlier call can show up in
a chain; the PDB has public symbols only, so a static function carries the
name of the public one before it (the leaf and its nearest callers are the
reliable part). Unity's threads all start at Thread::RunThreadWrapper.
BepInEx flushes the log about every 2 s: a log line's arrival time is that
coarse - cut phases by what the samples show, not by log times.

The game folder is FOREST_ROOT (or the Steam default). Dev-time only,
windows only; the game is never changed (sample-stacks.py's method).
"""
import bisect, collections, ctypes, ctypes.wintypes as wt, importlib.util, json, os, re, struct, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("symcrash", os.path.join(HERE, "symbolize-crash.py"))
symcrash = importlib.util.module_from_spec(spec)
spec.loader.exec_module(symcrash)

GAME = os.environ.get("FOREST_ROOT") or r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"
LOG = os.path.join(GAME, "BepInEx", "LogOutput.log")
k32 = ctypes.WinDLL("kernel32", use_last_error=True)
psapi = ctypes.WinDLL("psapi", use_last_error=True)
ntdll = ctypes.WinDLL("ntdll")
k32.CreateToolhelp32Snapshot.restype = wt.HANDLE
k32.OpenProcess.restype = wt.HANDLE
k32.OpenThread.restype = wt.HANDLE


class THREADENTRY32(ctypes.Structure):
    _fields_ = [("dwSize", wt.DWORD), ("cntUsage", wt.DWORD), ("th32ThreadID", wt.DWORD),
                ("th32OwnerProcessID", wt.DWORD), ("tpBasePri", wt.LONG), ("tpDeltaPri", wt.LONG), ("dwFlags", wt.DWORD)]


class PROCESSENTRY32W(ctypes.Structure):
    _fields_ = [("dwSize", wt.DWORD), ("cntUsage", wt.DWORD), ("th32ProcessID", wt.DWORD),
                ("th32DefaultHeapID", ctypes.c_void_p), ("th32ModuleID", wt.DWORD), ("cntThreads", wt.DWORD),
                ("th32ParentProcessID", wt.DWORD), ("pcPriClassBase", wt.LONG), ("dwFlags", wt.DWORD),
                ("szExeFile", wt.WCHAR * 260)]


class MODULEINFO(ctypes.Structure):
    _fields_ = [("lpBaseOfDll", ctypes.c_void_p), ("SizeOfImage", wt.DWORD), ("EntryPoint", ctypes.c_void_p)]


def find_pid():
    snap = k32.CreateToolhelp32Snapshot(0x2, 0)
    pe = PROCESSENTRY32W(); pe.dwSize = ctypes.sizeof(pe)
    ok = k32.Process32FirstW(snap, ctypes.byref(pe))
    pid = None
    while ok:
        if pe.szExeFile.lower() == "theforest.exe": pid = pe.th32ProcessID
        ok = k32.Process32NextW(snap, ctypes.byref(pe))
    k32.CloseHandle(snap)
    if pid is None: sys.exit("TheForest.exe is not running")
    return pid


def thread_ids(pid):
    snap = k32.CreateToolhelp32Snapshot(0x4, 0)
    te = THREADENTRY32(); te.dwSize = ctypes.sizeof(te)
    ok = k32.Thread32First(snap, ctypes.byref(te))
    out = []
    while ok:
        if te.th32OwnerProcessID == pid: out.append(te.th32ThreadID)
        ok = k32.Thread32Next(snap, ctypes.byref(te))
    k32.CloseHandle(snap)
    return out      # the first listed is the main thread


def modules(hproc):
    arr = (ctypes.c_void_p * 2048)(); need = wt.DWORD()
    psapi.EnumProcessModulesEx(hproc, arr, ctypes.sizeof(arr), ctypes.byref(need), 0x3)
    out = []
    for i in range(need.value // ctypes.sizeof(ctypes.c_void_p)):
        name = ctypes.create_unicode_buffer(260)
        psapi.GetModuleBaseNameW(hproc, ctypes.c_void_p(arr[i]), name, 260)
        path = ctypes.create_unicode_buffer(520)
        psapi.GetModuleFileNameExW(hproc, ctypes.c_void_p(arr[i]), path, 520)
        mi = MODULEINFO()
        psapi.GetModuleInformation(hproc, ctypes.c_void_p(arr[i]), ctypes.byref(mi), ctypes.sizeof(mi))
        out.append((mi.lpBaseOfDll, mi.lpBaseOfDll + mi.SizeOfImage, name.value, path.value))
    return out


def exports(path):
    d = open(path, "rb").read()
    pe, opt, secs = symcrash.pe_sections(d)
    rva, _ = struct.unpack_from("<II", d, opt + 112)

    def off(r):
        for va, vs, ra in secs:
            if va <= r < va + vs: return r - va + ra
    o = off(rva)
    nnames, afuncs, anames, aords = struct.unpack_from("<IIII", d, o + 24)
    out = []
    for i in range(nnames):
        nrva = struct.unpack_from("<I", d, off(anames) + 4 * i)[0]
        ordi = struct.unpack_from("<H", d, off(aords) + 2 * i)[0]
        frva = struct.unpack_from("<I", d, off(afuncs) + 4 * ordi)[0]
        no = off(nrva)
        out.append((frva, d[no:d.index(b"\0", no)].decode("latin1")))
    out.sort()
    return out


class Symbols:
    """Address -> name: the player by its PDB, mono.dll by its PDB when
    Unity's server has it (else its exports, marked ~), others by module."""

    def __init__(self, hproc):
        self.mods = sorted(modules(hproc))
        self.lows = [m[0] for m in self.mods]
        self.tables = {}
        for lo, hi, name, path in self.mods:
            n = name.lower()
            if n == "theforest.exe":
                pdbname, key = symcrash.pdb_record(path)
                syms = symcrash.read_publics(symcrash.fetch_pdb(pdbname, key))
                self.tables[n] = ([s[0] for s in syms], syms, "")
                self.exe = (lo, hi)
            elif n == "mono.dll":
                try:
                    pdbname, key = symcrash.pdb_record(path)
                    syms = symcrash.read_publics(symcrash.fetch_pdb(pdbname, key))
                    self.tables[n] = ([s[0] for s in syms], syms, "mono!")
                except Exception as ex:          # no PDB on the server: the exports
                    syms = exports(path)
                    self.tables[n] = ([s[0] for s in syms], syms, "mono~")
                    print("mono.dll: no PDB (%s) - nearest export names, marked ~" % ex)

    def label(self, a):
        i = bisect.bisect_right(self.lows, a) - 1
        if i >= 0:
            lo, hi, name, _ = self.mods[i]
            if a < hi:
                t = self.tables.get(name.lower())
                if t is None: return name.lower()
                j = bisect.bisect_right(t[0], a - lo) - 1
                return t[2] + t[1][j][1] if j >= 0 else name.lower()
        return "(jit)"

    def in_exe(self, a):
        return self.exe[0] <= a < self.exe[1]


def record(out, secs, after, until, interval, tail):
    pid = find_pid()
    hproc = k32.OpenProcess(0x0410, False, pid)
    if not hproc: sys.exit("cannot open the game process")
    sym = Symbols(hproc)
    tids = thread_ids(pid)
    main_tid = tids[0]
    hmain = k32.OpenThread(0x0002 | 0x0008 | 0x0040, False, main_tid)
    ctx_buf = ctypes.create_string_buffer(1232 + 16)
    ctx_addr = (ctypes.addressof(ctx_buf) + 15) & ~15
    stack = ctypes.create_string_buffer(0x10000)
    got = ctypes.c_size_t()

    log_pos = os.path.getsize(LOG) if os.path.exists(LOG) else 0
    log_rest = b""
    log_lines = []

    def read_log(t):
        nonlocal log_pos, log_rest
        try:
            size = os.path.getsize(LOG)
            if size <= log_pos: return False
            with open(LOG, "rb") as f:
                f.seek(log_pos); data = f.read(size - log_pos)
            log_pos = size
        except OSError:
            return False
        parts = (log_rest + data).split(b"\n")
        log_rest = parts.pop()
        hit = False
        for p in parts:
            line = p.decode("utf-8", "replace").rstrip("\r")
            if line: log_lines.append([round(t, 4), line])
        return True

    t0 = time.perf_counter()
    if after:
        print("waiting for:", after)
        while True:
            n0 = len(log_lines)
            read_log(0.0)
            if any(after in l[1] for l in log_lines[n0:]): break
            time.sleep(0.02)
        t0 = time.perf_counter()
        log_lines = [[0.0, l[1]] for l in log_lines[-1:]]
    print("recording main thread %d, %d threads" % (main_tid, len(tids)))

    thandles = {}
    tstart = {}
    tcpu = collections.defaultdict(list)

    def open_threads():
        for tid in thread_ids(pid):
            if tid in thandles: continue
            h = k32.OpenThread(0x0040 | 0x0800, False, tid)    # QUERY_INFORMATION | QUERY_LIMITED
            if not h: continue
            thandles[tid] = h
            addr = ctypes.c_void_p()
            if ntdll.NtQueryInformationThread(wt.HANDLE(h), 9, ctypes.byref(addr), ctypes.sizeof(addr), None) == 0 and addr.value:
                tstart[tid] = sym.label(addr.value)
            else:
                tstart[tid] = "?"

    def read_cpu(t):
        c, e, k, u = wt.FILETIME(), wt.FILETIME(), wt.FILETIME(), wt.FILETIME()
        for tid, h in list(thandles.items()):
            if k32.GetThreadTimes(wt.HANDLE(h), ctypes.byref(c), ctypes.byref(e), ctypes.byref(k), ctypes.byref(u)):
                kk = (k.dwHighDateTime << 32 | k.dwLowDateTime) / 1e7
                uu = (u.dwHighDateTime << 32 | u.dwLowDateTime) / 1e7
                tcpu[tid].append([round(t, 3), round(kk + uu, 4)])

    samples = []           # [t, top label index, chain index]
    labels, label_ix = [], {}
    chains, chain_ix = [], {}

    def ix(table, index, key):
        i = index.get(key)
        if i is None:
            i = index[key] = len(table); table.append(key)
        return i

    open_threads(); read_cpu(0.0)
    next_cpu, next_threads = 0.5, 2.0
    stop_at = None
    seen_until = 0
    while True:
        t = time.perf_counter() - t0
        if t >= secs or (stop_at is not None and t >= stop_at): break
        if k32.SuspendThread(hmain) == 0xFFFFFFFF: break
        ok = False
        try:
            struct.pack_into("<I", (ctypes.c_char * 1232).from_address(ctx_addr), 0x30, 0x100003)
            if k32.GetThreadContext(hmain, ctypes.c_void_p(ctx_addr)):
                raw = ctypes.string_at(ctx_addr, 1232)
                rsp, rip = struct.unpack_from("<Q", raw, 0x98)[0], struct.unpack_from("<Q", raw, 0xF8)[0]
                got.value = 0
                k32.ReadProcessMemory(hproc, ctypes.c_void_p(rsp), stack, len(stack), ctypes.byref(got))
                if got.value == 0:      # the stack's end is nearer than 64 KB: read to the page run's end
                    k32.ReadProcessMemory(hproc, ctypes.c_void_p(rsp), stack, 0x1000 - (rsp & 0xFFF), ctypes.byref(got))
                ok = True
        finally:
            k32.ResumeThread(hmain)
        if ok:
            chain = []
            data = stack.raw[:got.value]
            for v in struct.unpack_from("<%dQ" % (len(data) // 8), data):
                if sym.in_exe(v):
                    lab = sym.label(v)
                    if not chain or chain[-1] != lab: chain.append(lab)
                    if len(chain) == 10: break
            samples.append([round(t, 4), ix(labels, label_ix, sym.label(rip)), ix(chains, chain_ix, " <- ".join(chain))])
        if read_log(t) and until and stop_at is None:
            if any(until in l[1] for l in log_lines[seen_until:]): stop_at = t + tail
            seen_until = len(log_lines)
        if t >= next_cpu:
            read_cpu(t); next_cpu = t + 0.5
        if t >= next_threads:
            open_threads(); next_threads = t + 2.0
        time.sleep(interval / 1000.0)
    t = time.perf_counter() - t0
    open_threads(); read_cpu(t); read_log(t)
    with open(out, "w", encoding="utf-8") as f:
        json.dump({"seconds": t, "main": main_tid, "labels": labels, "chains": chains, "samples": samples,
                   "log": log_lines, "threads": {str(k): {"start": tstart.get(k, "?"), "cpu": v} for k, v in tcpu.items()}}, f)
    print("%d samples over %.1f s, %d log lines, %d threads -> %s" % (len(samples), t, len(log_lines), len(tcpu), out))


def plain(name):
    """A readable name from an MSVC-decorated one (class::method only)."""
    pre = ""
    if name.startswith("mono!") or name.startswith("mono~"): pre, name = name[:5], name[5:]
    m = re.match(r"\?\?([01])([^@?]+)@@", name)
    if m: return pre + m.group(2) + ("::ctor" if m.group(1) == "0" else "::dtor")
    m = re.match(r"\?\?_[A-Z]([^@?]+)@@", name)
    if m: return pre + m.group(1) + "::deleting-dtor"
    m = re.match(r"\?\?\$?([^@?]+)@.*?@([A-Za-z_][^@]*)@@", name)
    if m and not name.startswith("??$"): return pre + m.group(2) + "::" + m.group(1)
    m = re.match(r"\?\??\$?([A-Za-z_~][^@?]*)@(?:([A-Za-z_][^@?]*)@)?(?:([A-Za-z_][^@?]*)@)?@", name)
    if m:
        parts = [x for x in (m.group(3), m.group(2), m.group(1)) if x]
        return pre + "::".join(parts)
    m = re.match(r"\?\??\$?([A-Za-z_~][^@?]*)@", name)
    if m: return pre + m.group(1) + "<>"
    return pre + name


SYSTEM = ("ntdll.dll", "kernel32.dll", "kernelbase.dll", "win32u.dll", "user32.dll")


def kind(label):
    if label == "(jit)": return "Mono JIT code (scripts)"
    if label.startswith("mono"): return "mono.dll (runtime, GC, JIT compiler)"
    if label in SYSTEM: return "waiting / system call"
    if label.endswith(".dll") or label.endswith(".drv"): return "other DLLs (driver, audio, Steam ...)"
    return "Unity player"


def cpu_between(series, a, b):
    def at(t):
        prev = series[0]
        for p in series:
            if p[0] > t: break
            prev = p
        return prev[1]
    return at(b) - at(a)


def phase(d, name, a, b, top, depth=6):
    ss = [s for s in d["samples"] if a <= s[0] < b]
    n = len(ss)
    print("\n" + "=" * 78)
    print("%s: %.2f s (%.2f -> %.2f), %d samples" % (name, b - a, a, b, n))
    if n == 0: return
    kinds = collections.Counter(kind(d["labels"][s[1]]) for s in ss)
    for k, v in kinds.most_common(): print("  %5.1f%%  %6.2f s  %s" % (100.0 * v / n, (b - a) * v / n, k))
    print("  -- where the main thread was")
    tops = collections.Counter(plain(d["labels"][s[1]]) for s in ss)
    for k, v in tops.most_common(top): print("  %5.1f%%  %6.2f s  %s" % (100.0 * v / n, (b - a) * v / n, k))
    print("  -- Unity functions on its stack (nearest first)")
    ch = collections.Counter(" <- ".join(plain(x) for x in d["chains"][s[2]].split(" <- ")[:depth]) for s in ss)
    for k, v in ch.most_common(top): print("  %5.1f%%  %6.2f s  %s" % (100.0 * v / n, (b - a) * v / n, k))
    print("  -- CPU seconds per thread (of %.2f s wall)" % (b - a))
    rows = []
    for tid, th in d["threads"].items():
        if len(th["cpu"]) < 2: continue
        c = cpu_between(th["cpu"], a, b)
        if c >= 0.02: rows.append((c, tid, th["start"]))
    rows.sort(reverse=True)
    busy = sum(c for c, tid, start in rows if int(tid) != d["main"])
    for c, tid, start in rows[:top]:
        print("  %6.2f s  %s" % (c, "MAIN THREAD" if int(tid) == d["main"] else plain(start) + " #" + tid))
    print("  %6.2f s  every other thread together (%d with >= 0.02 s)" % (busy, len(rows) - 1))


def report(path, frm, to, cuts, top):
    d = json.load(open(path, encoding="utf-8"))

    def when(text, default):
        if text is None: return default
        for t, line in d["log"]:
            if text in line: return t
        sys.exit("no log line with: " + text)
    a, b = when(frm, 0.0), when(to, d["seconds"])
    if cuts:
        marks = [(when(c, None), c) for c in cuts]
        marks.sort()
        edges = [(a, "start")] + marks + [(b, "end")]
        for i in range(len(edges) - 1):
            if edges[i + 1][0] > edges[i][0]:
                phase(d, "'%s' -> '%s'" % (edges[i][1][:40], edges[i + 1][1][:40]), edges[i][0], edges[i + 1][0], top)
    phase(d, "whole range", a, b, top)


def main():
    args = sys.argv[1:]
    if len(args) < 2 or args[0] not in ("record", "report"): sys.exit(__doc__)

    def opt(name, default=None):
        return args[args.index(name) + 1] if name in args else default
    if args[0] == "record":
        secs = float(args[2]) if len(args) > 2 and not args[2].startswith("--") else 60.0
        record(args[1], secs, opt("--after"), opt("--until"), float(opt("--interval-ms", "10")), float(opt("--tail", "3")))
    else:
        cuts = []
        if "--cuts" in args:
            for a in args[args.index("--cuts") + 1:]:
                if a.startswith("--"): break
                cuts.append(a)
        report(args[1], opt("--from"), opt("--to"), cuts, int(opt("--top", "14")))


if __name__ == "__main__":
    main()
