"""ren.py helpers: state of the rename field"""
from wt import *
HW=None
def hw():
    global HW
    if HW is None:
        t=R(["fields BepInEx_Manager OverlayPlugin._host"]); HW=t
    return HW
def rs(path,l=""):
    t=R(["get %s._renaming"%path,"get %s._renameEdit.Active"%path,"get %s._renameText"%path,"get %s._profileDd.IsOpen"%path,"get %s._renameProblem"%path,"get %s._activeCfg.Value"%path,"get static:UnityEngine.GUIUtility keyboardControl","get static:UnityEngine.GUIUtility hotControl"])
    print(l,re.findall(r" = (.*?)(?:  \(|$)",t,re.M),flush=True)
