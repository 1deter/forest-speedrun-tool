from ren import *
import subprocess
B="BepInEx_Manager OverlayPlugin._host._hud.Widgets"; k=1920/1300.; ns=[]; p=pos()
def shot(n): S(n,crop=(0,0,800,560),w=480,wait=.05); ns.append(n)
def fresh():
    for _ in range(4):
        if OPEN()!="True": break
        key(ESC); time.sleep(.3)
    if OPEN()!="True": key(F2)
    time.sleep(.5); click(1200*k,38*k); time.sleep(.4); click(246*k,218*k); time.sleep(.4)
fresh(); rs(B,"list open"); shot("r8-0open")
click(272,368); typ("abc"); shot("r8-1ren"); key(ENT); time.sleep(.3); rs(B,"RENAME abc ENTER"); shot("r8-2saved")
fresh(); click(80,368); time.sleep(.2); rs(B,"NEW, list open"); shot("r8-3new"); typ("abc"); rs(B,"typed"); key(ENT); time.sleep(.3); rs(B,"ENTER"); shot("r8-4newsaved")
fresh(); shot("r8-5open2"); 
subprocess.run([sys.executable,"sh.py","r8_all","3","480"]+ns)
