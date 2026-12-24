from t70 import *
from PIL import ImageDraw
def hv():
    r=G.run("get static:UICamera hoveredObject","get static:UICamera currentScheme","get static:UnityEngine.Input mousePosition",errors_ok=True); m=re.search(r"#-?\d+",str(r[0].lines)); q="none"
    if m:
        q=G.run("get %s transform.parent.name"%m.group(0),errors_ok=True)[0].lines[0].split('"')[1]
    return q,[(b.lines or ["?"])[-1].split(" = ")[-1][:24] for b in r[1:]]
def go2(n,*c): st(n,*c); print(n,c[-1:] ,*hv(),flush=True)
if __name__=="__main__":
    m=t.log.mark()
    if e2e.in_game(G): e2e.to_title(t); time.sleep(2)
    click(190,632); time.sleep(1); hover(1500,900); go2("00"); [go2("d%d"%i,D) for i in range(1,5)]
    grid("one",cols=3); N.clear()
    hover(660,540); go2("e0"); go2("e1",D); go2("e2",D); hover(660,330); go2("e3"); go2("e4",U); hover(1500,900); go2("e5"); go2("e6",D)
    grid("two",cols=3); print("\n".join(l[:200] for l in t.log.since(m).splitlines() if re.search("currentScheme|xception",l) and "Bridge #" not in l))
