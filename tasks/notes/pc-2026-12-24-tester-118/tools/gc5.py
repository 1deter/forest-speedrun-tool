from gc4 import br
from g2n import *
B="An8Pin An8P.G"; box=(300,180,700,420)
seek(32,True); R(["call %s.SetActive true"%B,"wait .8"]); S("gcH",w=1000); br("gcH"); print(Z("call static:An8 EndOf")[:200]); Z("call static:An8 Away"); R(["wait .5"]); S("gc0",w=1000); br("gc0"); print("cave hidden vs empty",dif("gcH","gc0"),"|",dif("gcHb","gc0b"))
esc()
def sky(spot,tag):
    open_(spot,"650 95.4 -693",(690,110,-693))
    for k in("lb_","goose"):
        r=Z("call static:An8 Pin %s 1.5 0 0 false 0"%k)
        if "none" not in r: break
    print(tag,r)
    for n,c in(("s",(690,110,-693,-35,270)),("f",(640,130,-693,4,180)),("w",(690,101,1035,8,90))):
        free(*c); R(["wait 1"]); S(tag+n,w=900); e=Z("call static:An8 EndOf")[:230]; print(n,e); 
        if spot!="e2e-burnB": R(["set An8Pin An8P.D -30","wait .4"]); S(tag+n+"0",w=900); print("   vs empty",dif(tag+n,tag+n+"0",box)); R(["set An8Pin An8P.D 1.5"])
    esc()
sky("e2e-hitC","ghH"); sky("e2e-burnB","ghC")
join(["ghHs","ghCs","ghHf","ghCf","ghHw","ghCw"],"ghx",620); join(["gcHb","gc0b"],"gcy",620)
