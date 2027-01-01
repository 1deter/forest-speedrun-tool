g.run("tab Developer","wait 0.5")
for W,H,n in ((1024,768,"43"),(2560,1440,"1440")):
    r.window(W,H); g.run("wait 1"); r.real("hover",0,W//2,H//2); i=None
    for j in range(8):
        i=find("33-%s-f"%n,"Load times as in official runs",part=True)
        if i: break
        r.real("wheel",0.1,3,-120,0.1); g.run("wait 0.4")
    if i: r.real("hover",0,int(i[0]+20),int(i[1]+i[3]/2)); g.run("wait 1.2")
    pic("33-"+n)
    if not i: show(texts("33-x")[-14:])
g.run("tab close"); r.window(1920,1080)
