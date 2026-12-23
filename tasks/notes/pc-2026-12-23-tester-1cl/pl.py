"""pl.py: where the pieces are drawn: timer panel, input overlay, placed values, finish screen (virtual pixels) and the GUI factor"""
from h import *
O="BepInEx_Manager OverlayPlugin._host."
def pl(show=True):
    L=["get static:UnityEngine.Screen width","get static:UnityEngine.Screen height","get %s_modules[runtimer]._panelDrawn"%O,"get %s_modules[inputs]._blockRect"%O,"get %sHud.Widgets._rects[0]"%O,"get %sHud.Widgets._rects[3]"%O,"get %s_modules[runresults]._resDrawn"%O]
    t=R(L); o=[]
    for l in t.splitlines():
        if " = " in l or "rror" in l or "no " in l[:20]: o.append(re.sub(r"^.*?(_\w+|width|height)(\[\d\])? = ",r"\1\2 = ",l.strip())[:110])
    if show: print("\n".join(o))
    return o
if __name__=="__main__": pl()
