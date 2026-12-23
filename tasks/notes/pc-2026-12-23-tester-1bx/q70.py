from cl import *
MW=MD%"mainwindow"
def st(l): print("  %-26s search %s boxFocused %s open %s cmd %s help %s"%(l,G(MW+"._search"),G(MW+"._boxFocused"),G(MW+".PanelOpen"),OP(),G(MW+"._help"))[:200],"pause",V(R(["get static:TheForest.Utils.Scene HudGui.PauseMenu.activeInHierarchy"]),"activeInHierarchy"),flush=True)
def lg7():
    global p7
    time.sleep(2.2); print(L(p7,"UiMode|Command line|Pause|xception",30,150)); p7=pos()
p7=pos()
