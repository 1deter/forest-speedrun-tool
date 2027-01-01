# 7: Group's list: letter, the list dragged, pointer left on the bar and moved, ENTER
show("window open still",texts("f0")[:3]); i=find("f1v","Group"); v=[t[0] for t in fr("f1v2").texts()]; j=[t for t in v if abs(t.ink[1]-i[1])<12 and t.ink[0]>i[0]+20]; show([(t.text,[round(q) for q in t.ink]) for t in j]); t=j[-1].ink
r.real("click",0.1,int(t[0]+t[2]/2),int(t[1]+t[3]/2)); g.run("wait 0.6"); o=ds("group"); r.shot("f1"); cr("f1c","f1",(1000,150,1920,850),700); K("01",0.5)
