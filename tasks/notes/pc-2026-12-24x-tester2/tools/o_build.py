from ob import *
t0=time.time(); m=t.log.mark()
houses(); put("Dock",672,375,6,8,True,12); R("shot b4")
time.sleep(1); print("\n".join(l[:230] for l in t.log.since(m).splitlines() if re.search(r"Replay: |Game event|valid|VALID",l)))
sheet(["b1","b2","b3","b4"],2); print(round(time.time()-t0))
