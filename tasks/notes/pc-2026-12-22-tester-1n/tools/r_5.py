from ren import *
B="BepInEx_Manager OverlayPlugin._host._hud.Widgets"; k=1920/1300.; ns=[]
def shot(n): S(n,crop=(0,0,800,700),w=600,wait=.1); ns.append(n)
def fresh():
    for _ in range(4):
        if OPEN()!="True" : break
        key(ESC); time.sleep(.35)
    key(F2) if OPEN()!="True" else None; time.sleep(.6); click(1200*k,38*k); time.sleep(.5); click(246*k,218*k); time.sleep(.5)
fresh(); rs(B,"a: foot clicked"); key(ESC); time.sleep(.3); rs(B,"a: ESC"); shot("r5a"); click(272,368); time.sleep(.2); rs(B,"a: RENAME"); typ("abc"); time.sleep(.2); rs(B,"a: typed"); shot("r5b"); key(ESC)
fresh(); click(272,368); time.sleep(.2); typ("abc"); rs(B,"b again: list open, RENAME, typed"); shot("r5c"); key(ESC); time.sleep(.3)
# d: list opened by a click on its own row, then RENAME
click(330,330); time.sleep(.3); rs(B,"d: row clicked"); shot("r5d"); click(272,368); time.sleep(.2); typ("abc"); rs(B,"d: RENAME, typed"); shot("r5e"); key(ESC)
import subprocess; subprocess.run([sys.executable,"sh.py","r5_all","3","480"]+ns)
