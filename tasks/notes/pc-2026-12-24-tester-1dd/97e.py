from b import *
PR=M%"practice"; p=pos()
R(["go zzn","wait .8"]); print(R(["newspot Type timed"])[-120:]); R(["tp 650 95.05 -684 0","wait .4"]); print(R(["setend"])[-150:])
i=[l for l in spots() if "timed'" in l][0].split()[0]
def run(): R(["restart "+i,"wait .4","axis Vertical 1 2.2","wait 2.8"]); 
run(); run(); print(R(["golds"])[-500:])
B("edit Type timed"); R(["call "+PR+".ShowPage 0","set "+PR+"._view Times","wait .5"]); sh("e1"); tab()
B("cleartimes Type timed",after=.2); sh("e2") if 0 else None; print(G(CLM+".PanelOpen")); sh("e2"); R([CL+".Enter false","wait .4"]); sh("e3"); print(R(["golds"])[-500:])
tab("practice"); sh("e4"); tab()
B("cleartimes Type timed","e5",twice=True)
said(p,r"ommand line: (ran|not)|xception|Practice:|Run '"); sheet("B",c=2,w=640)
