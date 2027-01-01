t0=time.time(); r.window(1920,1080); SP="e2e-2875-pot3"
p.show(r,SP,p.EDIT); g.run("wait 0.5"); fr_=fr("u1"); show([(t[0].text.strip()[:26],[round(v) for v in t[0].ink[:2]]) for t in fr_.texts() if t[0].ink[0]>1000 and t[0].text.strip()][:60]); pic("u1")
show([ (q,G("practice",q)) for q in ("_caveDd.IsOpen","_selected.Cave")]); show(round(time.time()-t0))
