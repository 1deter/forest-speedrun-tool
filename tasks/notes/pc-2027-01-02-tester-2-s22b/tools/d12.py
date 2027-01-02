# a third run, one tortoise, no picture in the way: particles to the end, and the replay's
def burn1(r,out):
    l=[q for q in g.run("type animalHealth 90",errors_ok=True)[0].lines if "tortoise" in q]; h=re.search(r"#-?\d+",l[0]).group(0); at=[b_ for a_,b_ in S.nearest(r,"animalHealth",120) if a_==h][0]; fh=hnd(g.run("get %s animalHealth.Fire"%h)[0])
    out.update({"onemid":1,"onelate":1}); g.run("set %s animalHealth.Health 500"%h,*S.before_it(at,3,25),"wait 0.4","call %s animalHealth.Burn"%h); watchp(r,h,fh,13,out,"one",5)
oe=S.film(r,"e2e-s22-fire5",[(1.0,burn1,None),(0,("wait 0.5",),"end")],state={"hands":True}); mk=S.show(r,"e2e-s22-fire5"); S.view(r,"FirstPerson"); e_=ends(oe["one"]); rp=plays(e_["first"][0]+7,5.5); x.leave(r)
pick=lambda o:[v for v in o if v[0]>e_["last"][0]-2.6][::3]
show("run",e_,pick(oe["one"])); show("replay",ends(rp),pick(rp))
