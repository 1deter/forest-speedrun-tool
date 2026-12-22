exec(open("r8.py").read().split("fresh(); rs(B")[0])
FC="BepInEx_Manager OverlayPlugin._host._modules[debugview]._freeCam.Active"
def ext(l): print("   ",l,"open",OPEN(),"freecam",G(FC),"rect/pos",P(),"n",G(B+"._profiles.Count")[:60])
fresh(); click(168,400); time.sleep(.2); rs(B,"DUPLICATE, list open"); typ("abc"); rs(B,"abc"); shot("r9-0")
def ekey(c): front(); I.key(int(c,16)|0,False,True) if 0 else None
key("CB") if 0 else None
typ("p"); rs(B,"p (free cam key)"); ext("p")
key("35"); rs(B,"/ (search key)"); ext("/"); shot("r9-1")
import subprocess as sp
for a in ("4B","48"): sp.run([sys.executable,W+r"\scripts\sendinput.py","key","0","E0"+a,".05","1",".05"],capture_output=True) ; time.sleep(.2); rs(B,"arrow "+a)
shot("r9-2"); key(ESC); time.sleep(.3); rs(B,"ESC once"); ext("ESC"); shot("r9-3")
fresh(); shot("r9-4")
click(356,400 if 0 else 400); time.sleep(.3); rs(B,"RESET first click"); shot("r9-5"); 
subprocess.run([sys.executable,"sh.py","r9_all","3","480"]+ns); print("\n".join(log(p,"xception|rror")))
