now=roots(); left={k:(now[k][9:]) for d in LEFT.values() for k in d if k in now}; show("still there",*["\n  "+v for v in left.values()]); g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.3")
def one(w): return ([k for k,v in now.items() if re.search(w,v) and "inactive" not in v and k in left] or [k for k,v in now.items() if re.search(w,v) and "inactive" not in v] or [None])[0]
had=set(roots()); N5=burnkill(kind="female"); now=roots(); left.update(N5); te=[k for k in N5 if "Teeth" in N5[k]]; te=te[0] if te and te[0] in now else one("TeethPickup"); fe=one("Feather_High"); cl=one("Club_Dynamic")
AT=(645.5,92.98,-693.0); tri=[("teeth",te,-0.5),("feather",fe,0.0),("club",cl,0.6)]
for n,h,dz in tri:
    if h: g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,AT[0],AT[1]+.15,AT[2]+dz),errors_ok=True)
g.run("wait 1.5"); show("beside each other",[(n,pos(h) if h else None) for n,h,_ in tri])
ends("s5",W,AT); show("teeth after",pos(te) if te else None)
t=r.said(m00); show("errors",*sorted({l.split("] ",1)[-1][:170] for l in t.splitlines() if "Exception" in l or "[Error" in l})[:30])
