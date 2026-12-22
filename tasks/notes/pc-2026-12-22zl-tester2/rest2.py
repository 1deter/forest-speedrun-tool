import b,quick,os,re,subprocess,sys,glob,time
P="call static:RD611"; S="s-28a000000008"; H="s-34a000000001"; M="BepInEx_Manager OverlayPlugin._host._modules"; ST=M+"[practicerun]._timer.Store"
F=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\segments\my-segments.txt"; t=open(F,encoding="utf-8-sig").read()
if H not in t: open(F,"a",encoding="utf-8").write("\n[segment]\nid       = %s\nname     = t34 hold\ncategory = Segments\nspawn    = 650 95.05 -693 0 0\nstart    = event %s\nend      = box 650 95 -664 30 60 3\n"%(H,sys.argv[1]))
pos=os.path.getsize(quick.LOG)
def go(L,t=60):
    o=[]
    for c,r in b.run("\n".join(L),t):
        x=" / ".join(y for y in r if not y.startswith("ok (") and "__done" not in y); o.append((c,x))
        if (c.startswith(("call","get")) and "Count" not in c and "timeScale" not in c) or "rror" in x: print(c[-44:],"|",x.split("returned ")[-1][-180:])
    return o
go(["call %s[practice].Reload"%M,"set %s[practice]._page Local"%M,"setting features.Views off","select "+S,"restart "+S,"waitidle 20","tab Practice","wait .6",P+"Ti Pick 1","wait .2","call %s[practice].PinPicked"%M,"wait .3","shot q0",P+"Ti Enter","wait 3",P+"Rep State","shot q1",P+"Rep Stop","setting features.Views on","wait .5"])
go(["select "+H,"restart "+H,"waitidle 20","wait .5","get static:UnityEngine.Time timeScale","shot q2","press Jump 3","wait 1","tp 655 95.3 -686 0",P+"Kd Spawn amount_male=4 660 -680","wait 2",P+"Tr WakeAll 75","wait 12","tp 650 95.3 -664 0","wait .15","call static:ForestOverlay.Game.FrameTimer Spikes"])
o=go(["restart "+H,"waitidle 20"]+["get static:UnityEngine.Time timeScale","get %s._toPack.Count"%ST,"get %s._ready.Count"%ST,"wait .4"]*14+["shot q3"])
v=[re.search(r"= ([\d.]+)",x)[1] for c,x in o if "Count" in c or "timeScale" in c]; print("timeScale/toPack/ready",[ "/".join(v[i:i+3]) for i in range(0,len(v),3)])
subprocess.run([sys.executable,"img.py","../out/rest2.jpg","800","q0","q1","q2","q3"])
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|disabled| held|Spikes",l) and "Bridge" not in l: print("LOG",l[:260])
