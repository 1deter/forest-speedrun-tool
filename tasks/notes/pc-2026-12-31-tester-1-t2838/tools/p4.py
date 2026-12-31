for n in ("burn1","burn2","burn3"):
    s.played(r,out3["at"][n]["t"],2); pic("s4-played-"+n); show(n,*["\n   "+q for q in ps()])
x.leave(r); show("log",[l for l in r.said(m3).splitlines() if "Replay actors" in l or "flame" in l or "Exception" in l or "[Error" in l or "[Warning" in l][-10:])
