"""zomb.py <pid>: does the ended process' object still exist, and which process holds a handle to it (names only)"""
import ctypes as C,sys,struct,subprocess
from ctypes import wintypes as w
k=C.WinDLL("kernel32",use_last_error=True); n=C.WinDLL("ntdll"); k.OpenProcess.restype=C.c_void_p; k.GetCurrentProcess.restype=C.c_void_p
pid=int(sys.argv[1]); h=k.OpenProcess(0x1000,False,pid); print("open",h,C.get_last_error() if not h else "")
if not h: sys.exit()
e=w.DWORD(); k.GetExitCodeProcess(C.c_void_p(h),C.byref(e)); print("exit code",e.value)
sz=1<<24
while 1:
    b=C.create_string_buffer(sz); r=w.ULONG(); s=n.NtQuerySystemInformation(64,b,sz,C.byref(r))&0xffffffff
    if s!=0xC0000004: break
    sz=r.value+(1<<20)
N=struct.unpack_from("<Q",b.raw,0)[0]; me=k.GetCurrentProcessId(); raw=b.raw; L=[struct.unpack_from("<QQQIHHII",raw,16+40*i) for i in range(N)]
ty=[x[5] for x in L if x[1]==me and x[2]==h][0]; names={}
for l in subprocess.run(["tasklist","/FO","CSV","/NH"],capture_output=True,text=True).stdout.splitlines():
    p=l.split('","'); names[int(p[1])]=p[0].strip('"')
k.DuplicateHandle.argtypes=[C.c_void_p,C.c_void_p,C.c_void_p,C.POINTER(C.c_void_p),w.DWORD,w.BOOL,w.DWORD]; no=set(); H={}
for x in L:
    if x[5]!=ty or x[1]==me or x[1] in no: continue
    if x[1] not in H: H[x[1]]=k.OpenProcess(0x40,False,x[1])
    if not H[x[1]]: no.add(x[1]); continue
    d=C.c_void_p()
    if k.DuplicateHandle(H[x[1]],x[2],k.GetCurrentProcess(),C.byref(d),0x1000,False,0):
        p=k.GetProcessId(d); k.CloseHandle(d)
        if p==pid: print("HELD by",x[1],names.get(x[1]),hex(x[3]))
print("not readable:",sorted({str(names.get(p)) for p in no}))
