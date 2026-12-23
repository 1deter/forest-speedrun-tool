"""key.py <scancode hex> [hold]: one real key into copy 3's game, then the window that was in front is put back"""
import ctypes,subprocess,sys,time
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\gallant-cray-39322a"; u=ctypes.windll.user32
def key(scan,hold="0.08"):
    fg=u.GetForegroundWindow(); r=subprocess.run([sys.executable,W+r"\scripts\sendinput.py","key","0.1",scan,hold],cwd=W,capture_output=True,text=True)
    time.sleep(.15); k=ctypes.windll.kernel32; a,b=u.GetWindowThreadProcessId(u.GetForegroundWindow(),None),k.GetCurrentThreadId()
    u.AttachThreadInput(b,a,True); u.SetForegroundWindow(fg); u.AttachThreadInput(b,a,False)
    return (r.stdout+r.stderr).strip()[-300:]
if __name__=="__main__": print(key(*sys.argv[1:]))
