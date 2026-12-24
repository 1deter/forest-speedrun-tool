import sys; W_=sys.argv[1]; sys.argv=["z5","x"]
from z5 import *
gy=lambda x,y:float(re.search(r"returned (-?[\d.]+)",R(["call static:Zq1 Gy %s %s"%(x,y)])).group(1))
CV="get static:TheForest.Utils.LocalPlayer IsInCaves"
inc=lambda: re.search(r"= (\w+)",R([CV])).group(1)
SC_=lambda: re.findall(r"scene\w*",R(["get static:Zq1 none"]))
if W_=="rec":
    a=gy(500,965)+2.35; b=gy(470,972)
    open(os.path.join(SEG,"zz-cave.txt"),"w").write("[segment]\nid       = zzc\nname     = zzc\ncategory = zz\nspawn    = 500 %.2f 965 104 0\nstart    = box 500 %.1f 965 3 60 3\nend      = box 470 %.1f 972 3 200 40\n"%(a,a,b)); R(["call %s.Reload"%PR])
    R(["go zzc","wait 4","select zzc"]); print(P()); m=mark()
    z("call static:Zp1 Go 597 941 25",show=False); time.sleep(4.6); R(["tp 598.94 69.11 940.89 104","wait 1","axis Vertical 1 2.5","wait 2.7","press Take","wait 6"]); print("in cave",inc(),P()); S("cv_in",None,900)
    R(["axis Vertical 1 1.5","wait 2.5","axis Vertical -1 3.5","wait 3.6","press Take","wait 5"]); print("out: in cave",inc(),P()); S("cv_out",None,900)
    z("call static:Zp1 Go 467 972 25",show=False); time.sleep(7); print(P()); since(m,"finished|aborted|xception|cave")
if W_=="see":
    R(["go zzc","wait 4","select zzc"]); m=mark(); snap("v_0"); c0=near("v_0")
    watch(); R(["set %s._clock.Speed 1"%M]); play(); seen=set(); t0=time.time()
    for k,at in enumerate((9,14,20,27,33)):
        while time.time()-t0<60 and float(G(M+"._clock.T"))<at: time.sleep(.3)
        n="v_%d"%at; S(n,None,640); snap("w_%d"%at); print("  T",G(M+"._clock.T"),"cam",G("camera Transform.position"),"cave",inc(),P())
    esc(); time.sleep(1); snap("v_1"); print("  after",P(),"cave",inc()); time.sleep(14); snap("v_2"); c2=near("v_2")
    diff("v_0","v_1"); diff("v_0","v_2"); print("plants near lost",[(k,v,c2[1].get(k)) for k,v in c0[1].items() if c2[1].get(k)!=v]); print(z("call static:Zq1 Left 500 965 60",show=False)[-330:-60]); since(m,"far views|xception|not all|not put back|cave|put back at")
if W_=="esc":   # ESC while the runner is in the cave
    R(["go zzc","wait 4"]); m=mark(); snap("u_0"); watch(); seek(12); play(); time.sleep(4); print("  T",G(M+"._clock.T"),"cam",G("camera Transform.position")); snap("u_r"); esc(); time.sleep(1); snap("u_1"); print("  after",P(),"cave",inc()); time.sleep(14); snap("u_2"); diff("u_0","u_r"); diff("u_0","u_1"); diff("u_0","u_2"); print(near("u_2")[1]); since(m,"far views|xception|not all|not put back|put back at")
