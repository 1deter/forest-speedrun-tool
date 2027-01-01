# sitting 10, T-1101: an own online spot, the page as the runner has it
t0=time.time(); w17=P.load_file(e2e.ROOT/"tests"/"rounds"/"17_practice_online.py","r17h"); p=w17.lib(r); w17.ready(r); w17.online(r); w17.pick(r,w17.MINE) if hasattr(w17,"MINE") else None
show([k for k in dir(w17) if k.isupper()],getattr(w17,"MINE",None)); show("DELETE ONLINE seen",[tuple(round(v) for v in t[0].ink) for t in p.frame(r,"own").texts() if "DELETE ONLINE" in t[0].text]); r.shot("own"); show(round(time.time()-t0))
