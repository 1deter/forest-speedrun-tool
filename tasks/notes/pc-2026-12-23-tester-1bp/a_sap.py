from t import *
def st(): t=R(["type CutBush2 4 max=3","find Stick 3 max=9","find Sapling1_Cut 6 max=4"]); return re.findall(r"(\d+) object",t)
def rs(i): p=pos(); Q("restart "+i,t=60); key("11",.05); time.sleep(1.5); print("%-4s bushes/sticks/cut %s fdt %s |"%(i,st(),FD()),re.findall(r"bushes: [^|]*",L(p,"bushes:",w=5000))[:3])
if __name__=="__main__":
    R(["tp 448.7 76 109.6 0","wait 3"]); print(P(),st()); mk("zsB"); S("c1",w=640)
    h=re.search(r"(#-?\d+)  \S*",R(["type CutBush2 4 max=1"])); print(h.group(0)); R(["call %s CutBush2.CutDown"%h.group(1),"wait 1.5"]); print("cut",st()); mk("zsA"); S("c2",w=640)
    rs("zsB"); S("c3",w=640); rs("zsA"); S("c4",w=640); sheet(["c1","c2","c3","c4"])
