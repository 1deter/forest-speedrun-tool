# step 7's end: only the twin that is named goes
L.open_line(r); L.put(r,"deletespot Twin"); a=[x_[0].split()[-1] for x_ in L.rows(r)[:2]]; L.close(r); show(a,L.do(r,"deletespot "+a[0],2),[xf.in_list(r,i) for i in a]); show("starthere at a spot with times, one Enter",L.do(r,"starthere "+w17.MINE)); show("errs",errs(0)[-4:])
