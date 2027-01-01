exec(open(str(e2e.ROOT/"tasks"/"notes"/"pc-2027-01-01-tester-2-2281b"/"tools"/"20.py"),encoding="utf-8").read())
def sticks(how,n):
    def do(r_,out): q=g.run("call %s.%s %s %d"%(INV,how,K_,n),errors_ok=True)[0]; show("   ",how,n,("|".join(q.lines)+str(q.error or ""))[-90:]); pic("ch-%s"%how)
    return do
film60("e2e-t1603-change",[(4,sticks("RemoveItem",1),None),(8,sticks("AddItem",1),None),(12,sticks("RemoveItem",3),None),(16,sticks("AddItem",1),None),(20,sticks("AddItem",1),None),(28,("wait 0.1",),"late")])
