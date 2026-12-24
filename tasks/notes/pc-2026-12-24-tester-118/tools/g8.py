from g6 import *
import g1
def an(kind,tag,cam=None):
    x=R(["call static:An8 Pin %s 1.8 0.1 -0.5 false 0"%kind]).split("returned")[-1].split("\n")[0]; R(["wait .4"]); S(tag,w=900); e=R(["call static:An8 EndOf"]).split("returned")[-1].split("\n")[0][:230]; print(tag,x.strip(),e,flush=True); R(["call static:An8 Un"]); return x
def bill(): return " ".join(re.findall(r"#-?\d+|\(56\S+ \S+ \S+\)",R(["type SheenBillboard 6"]).split("\n",1)[1])[:8])
