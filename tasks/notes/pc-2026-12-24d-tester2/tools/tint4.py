"""tint4.py: item 4 step 4: own menu opened by PlayerInventory.TogglePauseMenu (the path F2 takes; the game's Esc read is hidden in a replay), closed by Esc"""
from tint import *; from r2b import Tail
f,sp=open("lastpm.txt").read().split("\n"); f=Path(f); M=S.M; C=M+"._clock"; tg="call %s %s.ToggleReplayCamera"%(P,M); at=dict(json.loads((f/"at.json").read_text())); L=Tail()
OPT=click('"HudGui/PauseMenu/Panel - Main/Button - Options"'); TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"
if G.get(P,M+"._camOn")!="True": G.run("tab close","select "+sp,tg,"wait 3")
n=[]
def go(k,*pre): n.append(k); return list(pre)+["shot "+k,"wait .15"]
for v,a in(("first",["_camView FirstPerson"]),("third",["_camView ThirdPerson"]),("free",["_camView FreeCam","_camView Free"])):
    r=G.run("set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,at["boom"]+.01),*["set %s %s.%s"%(P,M,q) for q in a],"wait .8",*go("u4_%s_a"%v),*go("u4_%s_menu"%v,TG,"wait .9"),*(go("u4_%s_opt"%v,OPT,"wait .9",click(D%"Display/Button - GamePlay"),"wait .7")+["press Esc","wait .8"] if v=="first" else []),*go("u4_%s_b"%v,"press Esc","wait .9"),timeout=60,errors_ok=True); [print(b.cmd,b.error) for b in r if b.error]
shots(f,n)
from PIL import Image,ImageDraw
o=Image.new("RGB",(2400,-(-len(n)//3)*450))
for i,k in enumerate(n):
    im=Image.open(f/(k+".png")).convert("RGB").resize((800,450),Image.LANCZOS); ImageDraw.Draw(im).text((5,430),k,fill="yellow"); o.paste(im,(i%3*800,i//3*450))
o.save("C:/ForestCopies/t55/u4.jpg",quality=85); print("on",G.get(P,M+"._camOn")); print([l[:250] for l in L() if re.search("Exception|\\[Error",l)])
