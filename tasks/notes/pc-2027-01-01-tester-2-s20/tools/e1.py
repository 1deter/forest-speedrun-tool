t0=time.time(); mk=r.mark()
# T-2197 7
show(L.do(r,"savespot Twin"),"|",L.do(r,"savespot Twin")); L.open_line(r); L.put(r,"deletespot Twin"); show(L.state(r)["hint"]); a=[q for q in L.rows(r)[:4]]; r.shot("t1"); L.close(r); show(a)
ids_=[q[0].split()[-1].strip("()") for q in a[:2]]; show(ids_,[xf.in_list(r,i) for i in ids_])
pick_=a[1][0]; show("one Enter",L.do(r,"deletespot "+pick_),[xf.in_list(r,i) for i in ids_]); show("two",L.do(r,"deletespot "+pick_,2),[xf.in_list(r,i) for i in ids_]); r.shot("t2")
show(errs(mk),round(time.time()-t0))
