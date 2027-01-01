import gzip
p=S.lib(r).files(r).runs("e2e-s8-caps3")[-1]; d=open(str(p),"rb").read(); d=gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d
L_=d.decode("utf-8","replace").splitlines(); show(len(L_),[l[:200] for l in L_ if re.match(r"(w|ws|wc|p)\|",l) and re.search(r"pick|276|\|57\|",l,re.I)][:8])
show([l[:200] for l in r.said(0).splitlines() if "ickup gone" in l or "Picked up" in l][-8:])
g.run("tp 690 44 -320 0","wait 2"); show("RaftPush",S.nearest(r,"RaftPush",80)[:3]); show(ghosts(40)); show([BB.said(q)[:160] for q in g.run(BB.probe("Make","Raft"),"wait 0.8",BB.probe("Place"),"wait 0.8",errors_ok=True)]); show(ghosts(40)); r.shot("raft0"); show([BB.said(q)[:160] for q in g.run(BB.probe("Build",690,-320,24),"wait 2",errors_ok=True)]); show("RaftPush",S.nearest(r,"RaftPush",80)[:3]); r.shot("raft1")
