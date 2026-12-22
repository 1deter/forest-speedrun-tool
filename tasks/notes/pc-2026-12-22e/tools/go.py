"""go.py: expands M[x] and GO lines, runs through b.py"""
import sys,re,b
D="BepInEx_Manager OverlayPlugin._host._modules[%s]."
out=[]
for l in sys.stdin.read().splitlines():
    l=l.strip()
    if l=="VIEWS": out+=["call "+D%"mainwindow"+"OpenTabAt debugview 0 null","wait 0.7"]
    elif l.startswith("TEXT "): out+=['set '+D%"debugview"+'_goText "%s"'%l[5:],"wait 0.4"]
    elif l=="ENTER": out+=["call "+D%"debugview"+"GoToTyped","wait 1.5"]
    elif l=="STATE": out+=["player","get "+D%"mainwindow"+"PanelOpen"]+["get "+D%"debugview"+p for p in("_goReady","_goBad","_goText","_freeCamOn")]+["get "+D%"practice"+p for p in("_status","_current.Name")]
    else:
        import re; out.append(re.sub(r"M\[(\w+)\]\.",lambda m:"BepInEx_Manager OverlayPlugin._host._modules[%s]."%m[1],l))
for c,r in b.run("\n".join(out),150):
    r=[x for x in r if not x.startswith("ok (") and "__done" not in x]
    print(re.sub(r"BepInEx_Manager OverlayPlugin._host._modules","M",c)[:90],"=>"," / ".join(x.split("_modules")[-1] for x in r)[:700]) if not c.startswith(("wait","echo")) else None
