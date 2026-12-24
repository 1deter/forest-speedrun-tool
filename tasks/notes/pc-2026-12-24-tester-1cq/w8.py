"""T-1079 7 and 8: one practice run (hurt, dive with the lamp, axe, a load in the middle, walking on after it), pictures of run and replay side by side, first and third person"""
from cam5 import *
I="static:TheForest.Utils.LocalPlayer Inventory."; V="static:TheForest.Utils.LocalPlayer WaterViz."
LQ=["get %sLightGO.activeInHierarchy"%V,"get %sLight1.enabled"%V,"get %sLight1.intensity"%V]
def lamp(R,n): print("   lamp",n,[re.sub(r".*= ","",b.lines[0]).split("  (")[0] if b.lines else b.error for b in R.do(*LQ)],flush=True)
with Session("w8",[]) as S:
    T=S.T; x,_,z=G.pos(); T.centre=T.gate=(round(x),round(z)); T.width={}; T.plots={}; T.spot(); R=Rec(S,None); L=[]
    R.do("set static:Cheats GodMode false","call %sAddItem 143 1 true false null"%I,"call %sEquip 143 false"%I,"call static:TheForest.Utils.LocalPlayer Stats.UseRebreather true"); R.begin()
    def shot(n,*pre): r=R.do(*pre,R.T.clock(),"shot run_"+n,"wait .1",R.T.clock()); L.append((n,num(r[-4]))); print("  ",n,"%.2f"%L[-1][1],flush=True)
    st=lambda y: R.do(probe("Stand",T.centre[0],T.centre[1],y),"wait .6")
    st(0); shot("walk","axis Vertical 1 1.5","wait .8"); R.do("wait .9")
    R.do("call %sEquip 80 false"%I,"wait 1.3"); shot("axe","press Fire1","wait .4"); R.do("wait .8")
    shot("hurt","call static:TheForest.Utils.LocalPlayer Stats.Hit 25 true Physical","wait .35"); R.do("wait 1")
    b=G.pos(); shot("dive","tp 330 33 1405 0","wait .2","hold Crouch 2","wait 1.6"); lamp(R,"in the run"); R.do("wait .6","tp %.2f %.2f %.2f 0"%tuple(b),"wait 1")
    st(0); R.do("capture w8c","waitidle 30","wait .5"); shot("before","axis Vertical 1 2.2","wait 1.9"); p1=G.pos()
    R.do("restore w8c","waitidle 40","wait .6"); shot("loaded"); p2=G.pos(); shot("after","axis Vertical 1 1.8","wait 1.2"); p3=G.pos(); shot("after2","press Jump 3","wait .25"); R.do("wait 1")
    print("   before",p1,"loaded",p2,"after",p3); R.finish(); n=0
    for view in ("FirstPerson","ThirdPerson"):
        R.do("set %s %s._camView %s"%(P,S.M,view),"wait .2")
        for a,t0 in L:
            r=R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,t0),"set %s %s._camSnap true"%(P,S.M),"wait .6","get %s %s._replayCam.Camera.transform.position"%(P,S.M),"shot %s_%s"%(view[:2],a),"wait .1"); view=="FirstPerson" and print("   rep",a,[round(v,1) for v in vec(r[-3])])
    # played through the load
    t=dict(L)["loaded"]; R.do("set %s %s._camView FirstPerson"%(P,S.M),"set %s %s.T %.3f"%(P,R.c,t-.8),"set %s %s._camSnap true"%(P,S.M),"wait .2","set %s %s.Paused false"%(P,R.c))
    for k in range(6): r=R.do("get %s %s.T"%(P,R.c),"get %s %s._replayCam.Camera.transform.position"%(P,S.M),"wait .5"); print("   1x %.2f"%num(r[0]),[round(v,1) for v in vec(r[1])])
    shots(R.f,[p+"_"+a for p in("run","Fi","Th") for a,_ in L])
    from PIL import Image,ImageDraw
    w,h=420,236; o=Image.new("RGB",(3*w,len(L)*h))
    for i,(a,_) in enumerate(L):
        for j,p in enumerate(("run","Fi","Th")): im=Image.open(R.f/("%s_%s.png"%(p,a))).convert("RGB").resize((w,h)); ImageDraw.Draw(im).text((6,4),p+" "+a,fill="yellow"); o.paste(im,(j*w,i*h))
    o.save(R.f/"w8.jpg",quality=82); print(R.f/"w8.jpg")
    T.stop(); R.do("wait .5"); lamp(R,"replay off, dry"); R.do("tp 330 33 1405 0","wait .2","hold Crouch 2","wait 1.6","shot dive2","wait .1"); lamp(R,"dive after the replay"); shots(R.f,["dive2"]); print(S.f)
