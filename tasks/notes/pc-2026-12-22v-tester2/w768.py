"""w768.py: T-1131, the waiting notice at 1366x768 with the menu closed / open, then 1920x1080 back"""
import b
import sys
S="restart "+(sys.argv[1] if len(sys.argv)>1 else "s-3a58ac22f1ef")
def res(w,h): return ["call static:UnityEngine.Screen SetResolution %d %d false"%(w,h),"wait 1.5"]
z=["get static:UnityEngine.Screen width","get static:UnityEngine.Screen height"]
L=["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","wait 1"]+res(1366,768)+z+["tab close",S,"wait 1.8","shot n0","wait 0.3",S,"wait 1.5","tab Practice","wait 0.5","shot n1","wait 0.3","tab Settings","wait 0.5","shot n2","wait 0.3","tab close",S,"wait 1.8","shot n3","wait .3"]
b.show(b.run("\n".join(L),60))
