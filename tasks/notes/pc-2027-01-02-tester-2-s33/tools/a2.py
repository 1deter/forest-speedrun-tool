# T-1551 6 and 9 again, aimed: the house behind the bar's keys (-41, -43) and behind the splits panel (yaw -66, down 40)
b.clean(r)
N="e2e-s33-icon%s"%time.strftime("%M%S")
def at_(yaw_,pit):
    return lambda r_,o: g.run(P_("Stand",636,-724,0),"wait 1","tp %.2f %.2f %.2f %.0f"%(*me(),yaw_),*S.tilt(pit),"wait 1")
O=S.film(r,N,[(1,("wait 0.5",),None),(0,at_(0,-41),"k41"),(0,at_(0,-43),"k43"),(0,at_(294,40),"hud"),(0,at_(298,38),"hud2"),(0,("wait 0.3",),"end")],state={"hands":True})
mk=S.show(r,N)
for n in ("k41","k43","hud","hud2"):
    g.run(*S.stand(r,O["at"][n]["t"])); g.run("call %s.TouchBar"%RC,"wait 0.3"); r.shot("bar-"+n)
    k=n[0]=="k"; sm("bar-"+n,(.2,.8,.7,1) if k else (.7,0,1,.25),w=900 if k else 600)
r.window(1280,720); g.run(*S.stand(r,O["at"]["k41"]["t"])); g.run("call %s.TouchBar"%RC,"wait 0.3"); r.shot("small-k41"); sm("small-k41",(.2,.8,.7,1),w=900)
r.window(*m.BIG); x.leave(r); show(errs(mk))
import glob
a=[Image.open("C:/ForestCopies/s32-%s.jpg"%n) for n in ("bar-k41","bar-k43","small-k41","bar-hud","bar-hud2")]
o=Image.new("RGB",(1200,3*205+340)); [o.paste(i,(0,205*k)) for k,i in enumerate(a[:3])]; [o.paste(i,(600*k,615)) for k,i in enumerate(a[3:])]; o.save("C:/ForestCopies/s33-sheet.jpg")
