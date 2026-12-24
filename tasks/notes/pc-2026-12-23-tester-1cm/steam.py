"""steam.py <shot> [x,y ...]: clicks in Steam's window only (its own pixels), then a shot of that window; refuses if another window is in front"""
import sys,time,ctypes,win,os
sys.path.insert(0,r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\eloquent-fermi-adac9b\scripts"); import sendinput as I
from PIL import ImageGrab
u=ctypes.windll.user32
def st():
    i=win.info(u.GetForegroundWindow())
    if i[1]!="Steam": raise SystemExit("front is not Steam: %s"%i[1])
    return i
for a in sys.argv[2:]:
    if a.startswith("w:"): time.sleep(float(a[2:])); continue
    if a.startswith("url:"): os.startfile(a[4:]); time.sleep(2.5); continue
    i=st(); x,y=map(int,a.split(",")); u.SetCursorPos(i[2]+x,i[3]+y); time.sleep(.1); I.mouse(0,0,0,2); time.sleep(.05); I.mouse(0,0,0,4); time.sleep(.8)
i=st(); ImageGrab.grab(i[2:6]).save(r"..\shots\%s.jpg"%sys.argv[1]); print(i)
