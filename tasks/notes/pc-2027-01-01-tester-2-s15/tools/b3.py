h29=r.shared("29_used_heard"); c2=r.shared("02_clean_run"); SP="mi-marks3"; RM=lambda i,n_=1: "call %s Inventory.RemoveItem %d %d true false"%(sb.ME,i,n_)
f=lp.first(r); y=lp.calm(r); bombs=sb.many(r,29); show("bombs",bombs)
def craft2(q):
    def do(r_,out):
        g.run(*sb.STASH); c2.craft(r_,q,room=True)
    return do
def pause_(r_,out):
    g.run("call %s Inventory.TogglePauseMenu"%sb.ME,"wait 0.7","call %s Inventory.TogglePauseMenu"%sb.ME,"wait 0.5",errors_ok=True)
A=[(1.2,craft2(c2.BOMB),None),(5,craft2(c2.CRAFTED_AXE),None),(10,pause_,None),(12,("tp %.2f %.2f %.2f 270"%(f.X-4.5,y+0.1,f.Z),"wait 0.4"),None),(13,craft2(c2.BOMB),None),(16,pause_,"end")]
out=sb.film(r,SP,A,state={"hands":True}); show(out["said"][:1]); end()
