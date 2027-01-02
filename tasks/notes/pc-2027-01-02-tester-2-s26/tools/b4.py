# the platform set to the ground's height, Take at it, moved, its own way out by Take
c=CT[0][0]
g.run("call %s CraneTrigger._platformTr.Translate 0 %.2f 0"%(c,97.9-44.54),"wait 1",errors_ok=True); ct(c,"lifted")
def tc():
    return [float(v) for v in S.PLACE.search("\n".join(g.run("get %s CraneTrigger.transform.position"%c)[0].lines)).groups()]
PC=["get %s SpecialActions.GetComponent(playerCraneClimbAction)._onCrane"%LP]
def cs(t):
    q=g.run("get %s CraneTrigger._state"%c,"get %s CraneTrigger._grabbed"%c,"get %s CraneTrigger.enabled"%c,"get static:Grabber Filter","get %s CraneTrigger._platformTr.position.y"%c,errors_ok=True); show(t,me(),"crane",[(v.error or " ".join(v.lines).split("=",1)[-1]).strip()[:22] for v in q]); fr_("   he")
def atc():
    p_=tc(); g.run("tp %.2f %.2f %.2f 0"%(p_[0]+.3,p_[1]+1.3,p_[2]-6),"wait 0.6","tp %.2f %.2f %.2f 0"%(p_[0],p_[1]+1.4,p_[2]-1.1),"wait 1.2")
atc(); cs("at it"); r.shot("k0"); T_(); cs("Take"); r.shot("k1"); g.run("axis Vertical -1 2","wait 2.1"); cs("down 2 s"); g.run("axis Vertical 1 2","wait 2.1"); cs("up 2 s"); r.shot("k2"); T_(); cs("Take again"); walk()
sheet("k",["k0","k1","k2"],3,".png"); i=Image.open(r.folder/"k.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s26-k.jpg")
