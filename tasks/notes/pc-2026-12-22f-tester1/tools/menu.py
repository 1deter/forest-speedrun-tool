"""menu.py <a|b|c>...: bomb, pause menu 0.2 s after it for 1 s, closed and in the same moment teleport / kept restart / Quick load; velocity after 1, 5, 20 frames"""
from tl import *
MENU="call static:Scene HudGui.TogglePauseMenu %s"; V="get %s Rigidbody.velocity"%LP; P="get player Transform.position"; F="get static:UnityEngine.Time frameCount"
KEEP="set BepInEx_Manager OverlayPlugin._host._modules[practice]._current.StartRestoreWithLoad false"
for a in sys.argv[1:]:
    act={"ref":"echo none","tp":"tp 428 78.48 -4","a":"go "+s,"c":"call "+PR+" "+s,"b":"call "+PR+" "+s}[a]
    q.bridge(["restart "+s,"wait 1"]+(["set BepInEx_Manager OverlayPlugin._host._modules[practice]._current.KeepLoaded true","restart "+s,"wait 1"] if a=="b" else []))
    p=os.path.getsize(q.LOG)
    t=q.bridge(["restart "+s,"wait 1.2"]+BOMB+["wait 0.2",MENU%"true","get static:UnityEngine.Time timeScale","wait 1",MENU%"false",act]+[F,V,P]*3+["wait 0.05",F,V,P,"wait 0.1",F,V,P,"wait 0.5",F,V,P,"shot menu-"+a,"wait 1.5",F,V,P],90)
    e=re.findall(r"error[^\n]*",t); print("==",a,[x for x in t.splitlines() if x.startswith("went") or "ended" in x][:2],e[:3],re.findall(r"timeScale = (\S+)",t))
    f=[int(x) for x in re.findall(r"frameCount = (\d+)",t)]; v=re.findall(r"velocity = (\([^)]*\))",t); o=re.findall(r"position = (\([^)]*\))",t)
    for x,y,z in zip(f,v,o): print("  frame +%d vel %s pos %s"%(x-f[0],y,z))
    for l in q.log_since(p).splitlines():
        if "kept loaded -" in l: print("   log:",l[24:330]); continue
        m=re.search(r"(?:knockback|hard landing)[^|]*ended[^|]*",l)
        if m and "Bridge #" not in l: print("   log:",l[24:110],"...",m.group(0)[:200])
    if a=="b": q.bridge(["set BepInEx_Manager OverlayPlugin._host._modules[practice]._current.KeepLoaded false"])
