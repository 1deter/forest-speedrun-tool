# T-1258 and T-2331 once more: birds and geese by their own names only; then motion blur on, the watcher's own hidden birds looked up in the picture
WORD=re.compile(r"^(lb_(crow|redBird|blueBird|sparrow|robin|chickadee|seagull|finch)|gooseGo)",re.I)
find0=find_
def find1(name,at,m): return [v for v in find0(name,at,m) if WORD.match(v[2])]
find_=find1
g.run("tp 642 66 402.7 90","wait 2"); show("at the shore",me(),"geese",[(round(v[0]),tuple(round(c) for c in v[1]),v[2]) for v in find_("goose",me(),400)][:8])
def act_g(r,out): g.run("tp 642 66 402.7 90","wait 2"); aim("goose",3,out,"goose",150)
ow=S.film(r,"t1258-aimed2",[(1.5,act_b,None),(0,act_g,None),(0,("wait 0.5",),"end")],state={"hands":True}); show(ow.get("aimed"),{k:round(v["t"],1) for k,v in ow["at"].items()})
mk=S.show(r,"t1258-aimed2"); S.view(r,"FirstPerson"); nn=[n for n in ow["at"] if n!="end"]
for n in nn: g.run(*S.stand(r,ow["at"][n]["t"])); r.shot("rep-"+n); show(n,r.shared(P39).copies(r))
x.leave(r); show(errs(mk)); pairs=[]
for n in nn:
    for k in ("run-","rep-"):
        i=Image.open(r.folder/(k+n+".png")).convert("RGB"); i.crop((660,340,1260,740)).resize((600,400)).save(r.folder/("z"+k+n+".png"))
    pairs+=["zrun-"+n,"zrep-"+n]
sheet("aimed-z",pairs,2,".png")
