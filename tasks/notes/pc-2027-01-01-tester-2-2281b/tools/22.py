exec(open(str(e2e.ROOT/"tasks"/"notes"/"pc-2027-01-01-tester-2-2281b"/"tools"/"20.py"),encoding="utf-8").read())
def sticks(n,nm):
    def do(r_,out): q=g.run(S.add(int(K_),n) if n>0 else "call %s.RemoveItem %s %d true false"%(INV,K_,-n),errors_ok=True)[0]; show("   ",n,("|".join(q.lines)+str(q.error or ""))[-60:]); g.run("wait 0.3"); pic(nm)
    return do
film60("e2e-t1603-change2",[(4,sticks(-1,"c04"),None),(8,sticks(1,"c08"),None),(12,sticks(-3,"c12"),None),(16,sticks(2,"c16"),None),(20,sticks(1,"c20"),None),(33,("wait 0.1",),"late")])
