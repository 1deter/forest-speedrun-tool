# T-1588.md 33: a lit fire broken in the run, the state loaded 6 s later (counted through the load) and once more 90 s later; two buildings that stay beside it
b.clean(r); R38=r.shared("38_hit_broken"); STT="e2e-s32-33"; FA=(636.0,-712.0); SA=(648.0,-712.0); SB=(624.0,-712.0); BX=(636,-712,20)
def litf(r_,o): g.run(*b.look_at(*FA,back=6)); o["lit"]=b.light(r,*FA); g.run("wait 2")
def cap(r_,o): e2e.remove([e2e.CONFIG/"savestates"/(STT+".fosave")]); g.run("capture "+STT,timeout=100)
def brk(r_,o): o.setdefault("broken",[]).append(b.smash(r,*FA)); g.run("wait 0.3")
def ld1(r_,o): o["near6"]=[q.error for q in b.through(r,o,"load6",(636,-712),20,["restore "+STT],26,.06)]
def ld2(r_,o): g.run("restore "+STT,timeout=100)
F6="e2e-s32-load%s"%time.strftime("%M%S")
O6=S.film(r,F6,[(1.2,litf,None),(0,SN("lit",*BX),None),(0,cap,None),(0,brk,None),(0,("wait 5.5",),None),(0,SN("gone",*BX),None),(0,ld1,None),(0,SN("back",*BX),None),(0,brk,None),(0,("wait 45",),None),(0,("wait 44",),None),(0,SN("gone90",*BX),None),(0,ld2,None),(0,SN("back90",*BX,picture=False),None),(0,SN("back90b",*BX),None),(0,("wait 0.3",),"end")],state={"hands":True,"prepare":R38.before(("Fire",FA),("LeafShelter",SA),("LeafShelter",SB))})
show(O6.get("lit"),O6.get("broken"),O6.get("near6"),{k:round(v["t"],2) for k,v in O6["lists"].items()},"load6",O6["through"]["load6"]["t"][:3],O6["through"]["load6"]["many"])
