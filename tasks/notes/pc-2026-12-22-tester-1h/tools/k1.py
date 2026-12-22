from z import *
import z; z.PRE="k"
IN="BepInEx_Manager OverlayPlugin._host._modules[inputs]"
n=int(re.search(r"\d+",G(IN+"._cells.Count")).group())
KS=[G("%s._cells[%d].Spot.Key"%(IN,i)).strip('"') for i in range(n)]
def cells():
    t=R([x for i in range(n) for x in("get %s._cells[%d].Down"%(IN,i),"get %s._cells[%d].Unused"%(IN,i))])
    v=re.findall(r" = (True|False)",t); return [k+("" if v[2*i+1]=="False" else "~") for i,k in enumerate(KS) if v[2*i]=="True"]+["unused:"]+[k for i,k in enumerate(KS) if v[2*i+1]=="True"]
if __name__=="__main__":
    R(["set %s._onlyPressed.Value false"%IN,"set %s._namesCfg.Value true"%IN]); print(KS)
    key("13"); time.sleep(1.2)
    for _ in range(3): key("2F")
    key("39"); time.sleep(.3); st("paused free"); a=cells(); print("paused",a)
    p0=G("camera Transform.position")
    for lab,ks in(("W",["11"]),("A",["1E"]),("LSHIFT+S",["2A","1F"]),("TAB",["0F"]),("CTRL",["1D"]),("D",["20"])):
        for k in ks: dn(k)
        time.sleep(.4); b=cells(); 
        if lab in("W","TAB"): st("held "+lab)
        for k in ks: up(k)
        print("held",lab,b,"SAME" if a==b else "DIFF")
    for f,l in((2,"M1"),(8,"M2")):
        front(); I.mouse(0,0,0,f); time.sleep(.4); b=cells(); I.mouse(0,0,0,f*2); print("held",l,b,"SAME" if a==b else "DIFF"); time.sleep(.3)
    st("end"); print("cam",p0,G("camera Transform.position"),"player",P()); sheet(2)
