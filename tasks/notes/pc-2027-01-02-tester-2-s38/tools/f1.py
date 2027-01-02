# T-1589: a lit bonfire and a lit fireplace, hit so lightly that they stand and burn on
r.step="s38f1"; b.clean(r); AT={}; SID="e2e-s38-fires"
def build(k,kind,x_):
    def act(r,out):
        AT[k]=up(kind,x_,-711); show(k,"lit",b.light(r,*AT[k]),b.lit(r,*AT[k])); g.run("wait 1.5",*b.look_at(*AT[k],back=4),*S.tilt(20),"wait .5"); b.seen(k,*AT[k],7)(r,out)
    return act
def hit(k):
    def act(r,out):
        a=AT[k]; hp=lambda:[g.run("get %s BuildingHealth.Hp"%h[0],errors_ok=True)[0].lines for h in b.of(r,"BuildingHealth",*a,5)][:1]; w=hp(); n=0; ax=None
        g.run(P_("Stand",a[0],a[1]-1.6,0),"wait .5",*S.tilt(30),"press Fire1","wait 1.3",errors_ok=True); b.drawn(r,"run-%s-ax"%k,*a,7); ax=(b.changed(r,k,k+"-ax"),hp())
        for j in range(12):
            if b.changed(r,k,"%s-h%d"%(k,j-1) if j else k+"-ax")>=2: break
            g.run(P_("Use",*a,3,r.folder/"fuse.log"),"wait .6",errors_ok=True); n+=1; b.drawn(r,"run-%s-h%d"%(k,j),*a,7)
        g.run(*b.look_at(*a,back=4),*S.tilt(20),"wait .8"); b.seen(k+"-hit",*a,7)(r,out); show(k,"health",w,"after the axe",ax,"script hits",n,hp(),"changed",b.changed(r,k,k+"-hit"),"still lit",b.lit(r,*a))
    return act
out=S.film(r,SID,[(1.5,build("bon","BonFire",636),None),(0,build("place","FirePlace",654),None),(0,hit("bon"),None),(0,hit("place"),None),(0,("wait .5",),"end")],state={"hands":True})
NN=("bon","place","bon-hit","place-hit"); mk=S.show(r,SID); b.same(r,out,NN,"two lit fires hit, standing and burning"); S.beside(r,out,NN,"burns on, crooked",crop=None); S.over(r,mk); show(errs(mk)[:4])
def sheet2(names,o,tag="replay"):
    im=Image.new("RGB",(len(names)*400,600))
    for i,n in enumerate(names):
        for j,t in enumerate(("run",tag)):
            a=Image.open(r.folder/("%s-%s.png"%(t,n))).convert("RGB"); w,h=a.size; im.paste(a.crop((int(w*.15),int(h*.05),int(w*.85),int(h*.95))).resize((400,300)),(i*400,j*300))
    im.save("C:/ForestCopies/%s.jpg"%o,quality=85)
sheet2(NN,"s38-f1")
