show([l for l in g.run("setting",errors_ok=True)[0].lines if "gameloads" in l])
for W,H,n in ((1024,768,"43"),(2560,1440,"1440")):
    r.window(W,H); g.run("wait 1"); m.typed(r,"open settings general"); r.real("hover",0,W//2,H//2); i=None
    for j in range(8):
        i=find("34-%s-f"%n,"Load times as in official runs",part=True)
        if i and i[1]<H*0.85: break
        r.real("wheel",0.1,2,-120,0.1); g.run("wait 0.4")
    if i: r.real("hover",0,int(i[0]+20),int(i[1]+i[3]/2)); g.run("wait 1.2"); pic("34-"+n); show("box",[round(v) for v in i])
g.run("tab close"); r.window(1920,1080)
