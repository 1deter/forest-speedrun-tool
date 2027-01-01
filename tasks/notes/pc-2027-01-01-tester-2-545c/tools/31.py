g.run("tab Developer","wait 0.5"); i=None
for W,H,n in ((1024,768,"43"),(2560,1440,"1440")):
    r.window(W,H); g.run("wait 1")
    for sec in ("PERFORMANCE FIXES","LOAD FIXES"):
        if n=="43": clk("31-%s-%s"%(n,sec[:4]),sec)
        i=find("31-%s-f"%n,"Load times as in official runs",part=True)
        if i: break
    if i: r.real("hover",0,int(i[0]+20),int(i[1]+i[3]/2)); g.run("wait 1.2")
    pic("31-tip-"+n)
g.run("tab close"); r.window(1920,1080)
