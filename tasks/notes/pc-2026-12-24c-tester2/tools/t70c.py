from t70 import *
def hv():
    r=G.run("get static:UICamera hoveredObject","get static:UICamera selectedObject","get static:UICamera controllerNavigationObject","get static:UICamera currentScheme",errors_ok=True); o=[]
    for b in r:
        v=(b.lines or [b.error])[-1].split(" = ")[-1]; m=re.search(r"#-?\d+",v); o.append(G.get(m.group(0),"transform.parent.name").replace("Option - ","") if m else v[:20])
    return o
hover(660,540); st("c0"); print("rest on WINDOW",hv())
for i in range(1,5): st("c%d"%i,D); print("step",i,hv())
hover(1500,900); st("c5"); print("moved off",hv()); st("c6",D); print("step",hv()); st("c7",D); print("step",hv())
grid("four",(60,240,860,800),4,470)
