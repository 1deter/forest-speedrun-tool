N=780
def col(f,ix): 
    o=[]; ix=list(ix)
    for a in range(0,len(ix),130):
        o+=[None if q.error else S.value(q).strip('"') for q in g.run(*["get "+DD+f%i for i in ix[a:a+130]],errors_ok=True,timeout=60)]
    return o
hd=[i for i,v in enumerate(col("_items[%d].Header",range(N))) if str(v).lower()=="true"]; show("groups",list(zip(hd,col("_text[%d].text",hd))))
r.real("hover",0.1,1450,640); at_=0; im=[]
for k,h in enumerate(hd):
    if h>at_: r.real("wheel",0.05,h-at_,-120,0.012); g.run("wait 0.3")
    at_=int(S.value(g.run("get "+DD+"_pick.Window.First")[0])); show("group",k,"row",h,"first",at_); r.shot("g%d"%k); im.append(Image.open(r.folder/("g%d.png"%k)).convert("RGB").crop((1210,455,1715,765)))
r.real("wheel",0.05,N-at_,-120,0.012); g.run("wait 0.3"); ds("end")
s_=Image.new("RGB",(3*510,4*314))
for k,i in enumerate(im): s_.paste(i,(k%3*510,k//3*314))
s_.save(r.folder/"groups.jpg",quality=80); show(r.folder/"groups.jpg")
c_=col("_rowCut[%d].text",range(N)); cut=[i for i,v in enumerate(c_) if v]; show("ever cut",len(cut),[(i,c_[i],t) for i,t in zip(cut,col("_text[%d].text",cut))])
