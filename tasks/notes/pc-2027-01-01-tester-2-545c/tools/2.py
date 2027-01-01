def mid():
    t=CF.read_text("utf-8-sig"); CF.write_text(t.rstrip("\n")+"\nbind y noclip\n","utf-8"); show("file while closed",CF.read_text("utf-8"))
r.restart_game(mid)
k=0; show([l[:220] for l in r.said(0).splitlines() if "ommand" in l and "Bridge" not in l][:8])
m.typed(r,"open settings keys"); show("row",[t for t in texts("2-after") if t in("F9","/","X","Y","open settings","noclip")]); pic("2-keys"); g.run("tab close","wait 0.3"); L.close(r)
K("43",0.8); show("F9 opens:",OPEN()); pic("2-f9"); L.close(r); K("35",0.8); show("/ opens:",OPEN()); L.close(r)
