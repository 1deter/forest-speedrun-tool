"""hold.py <file> <stopfile>: keeps the file open with no sharing until the stop file is there (at most 10 min)"""
import ctypes,sys,os,time
k=ctypes.windll.kernel32; k.CreateFileW.restype=ctypes.c_void_p
h=k.CreateFileW(sys.argv[1],0x80000000,0,None,3,0,None); print("held" if h!=ctypes.c_void_p(-1).value else "FAILED",flush=True)
t=time.time()
while time.time()-t<600 and not os.path.exists(sys.argv[2]): time.sleep(.2)
print("let go",flush=True)
