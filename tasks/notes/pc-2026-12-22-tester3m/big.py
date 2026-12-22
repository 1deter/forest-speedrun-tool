"""big.py: my window to a 1920x1080 client at the back, no activation; the shared values put back"""
import start3 as s,subprocess,sys,ctypes,ctypes.wintypes as wt,time
pid=int(open("../out/pid.txt").read())
for h,t in s.wins(pid):
    r=wt.RECT(0,0,1920,1080); st=s.u.GetWindowLongW(h,-16); s.u.AdjustWindowRect(ctypes.byref(r),st,False)
    s.u.SetWindowPos(h,1,40,40,r.right-r.left,r.bottom-r.top,0x10); time.sleep(1); c=wt.RECT(); s.u.GetClientRect(h,ctypes.byref(c)); print("client",c.right,c.bottom)
print(s.reg())
