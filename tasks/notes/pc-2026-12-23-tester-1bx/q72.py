from q70 import *
from q1a import sh_,ns,N
def snap(n): N(n); ns.append(n)
def kx(sc,hold=.05):
    front()
    for u_ in (0,2):
        i=I.INPUT(type=1); i.ki=I.KEYBDINPUT(0,sc,8|1|u_,0,0); I.user32.SendInput(1,I.ctypes.byref(i),I.ctypes.sizeof(I.INPUT)); time.sleep(hold)
    time.sleep(.2)
def E(): key(ESC); time.sleep(.4)
A=sys.argv[1] if len(sys.argv)>1 else "game"
print("== Down/Enter after Esc"); key("3C"); time.sleep(.5); t("open"); E(); st("Esc 1"); kx(0x50); kx(0x50); snap("f0"); key(ENT); time.sleep(.6); st("Down Down Enter"); snap("f1"); R(["tab close"]); time.sleep(.3)
if G(MW+".PanelOpen")=="True": key("3C")
st("closed")
print("== help"); key("3C"); time.sleep(.5); st("F2"); t("?"); time.sleep(.3); st("?"); snap("f2"); E(); st("Esc in help"); snap("f3"); E(); st("Esc"); E() if "rue" in G(MW+"._search") else None; st("after"); lg7()
print("== help from the list, after Esc 1"); key("3C"); time.sleep(.5); t("help"); E(); st("Esc 1"); key(ENT); time.sleep(.4); st("Enter: help"); kx(0x50); snap("f4"); E(); st("Esc in help"); snap("f5"); E(); st("Esc"); 
if "rue" in G(MW+"._search"): E(); st("Esc again")
lg7()
if A=="game":
    print("== pause menu"); E(); time.sleep(.6); st("paused"); snap("f6"); key("3C"); time.sleep(.6); st("F2"); t("god"); snap("f7"); E(); st("Esc 1"); E(); st("Esc 2"); snap("f8"); E(); st("Esc 3"); snap("f9"); lg7()
print("== / "); key("35"); time.sleep(.4); st("/"); snap("fa"); x(); lg7()
sh_("q72"+A,5,400)
