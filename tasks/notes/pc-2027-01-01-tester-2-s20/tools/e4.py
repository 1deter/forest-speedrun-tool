t0=time.time(); mk=r.mark(); show("box",p.box(r)); clk("h3","SAVE"); g.run("wait 1.5"); show("box",p.box(r),"after",sp(),"runs",len(xf.runs(w17.MINE)),"start pick",G("practice","_selected.Name")); words("h4w"); show([l[22:170] for l in r.said(mk).splitlines() if re.search(r"start|avestate",l) and "Bridge" not in l][:4])
ry=f.where(g)[0]; g.run("tab close","tp %.1f %.1f %.1f 0"%(f.X,f.ground(g,f.X,f.Z)+1,f.Z),"wait 0.6","restart "+w17.MINE,"wait 2",timeout=200); show("restart at",f.where(g)[0],"saved at",ry); r.shot("h5")
# TIMES of the spot after the save
p.show(r,w17.MINE); words("h6w"); r.shot("h6"); w17.online(r,w17.MINE) if False else None
s_=Image.new("RGB",(1446,811),"white")
for k,n in enumerate(("h3","h5","h6")): s_.paste(Image.open(r.folder/(n+".png")).convert("RGB").resize((720,405),Image.LANCZOS),(k%2*726,k//2*406))
s_.save(str(r.folder/"save.jpg"),quality=85); show(errs(mk),round(time.time()-t0))
