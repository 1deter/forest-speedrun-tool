"""step 7: on foot on a raft that glides (its body given 3 m/s), standing and walking"""
from s7wr import *
with Session("s7f",[]) as S:
    T=S.T; T.centre=T.gate=(690,-425); T.width={}; T.plots={}; T.spot(); R=Rec(S,None); R.begin()
    B=Boat(R,"raft",-320,"Raft"); B.root="RaftBuilt"; B.c=(692,-308); B.runs=[]
    R.do("tp 690 44 -320 0","wait 1.2",probe("Make","Raft"),"wait .5",probe("Place"),"wait .3",probe("Build",690,-320,24),"wait 2")
    o,p=near("RaftPush",690,-306,24)[0]; root=re.search(r"(#-?\d+)",R.do("get %s RaftPush._raft"%o)[0].lines[0]).group(1); seat=vec(R.do("get %s RaftPush._driverPos.position"%o)[0]); print(root,seat)
    R.do("tp %.2f %.2f %.2f 0"%(seat[0],seat[1]+1.6,seat[2]-.3),"wait 1.5"); go="set %s Rigidbody.velocity 0,0,3"%root
    for name,pre in (("glide",[]),("glidewalk",["axis Vertical .4 1"])):
        B.runs.append(len(B.smp)); B.smp+=B.sample(8,name,[go,"wait .15",go]+pre); R.do("wait 1.2"); B.c=tuple(vec(R.do("get %s Transform.position"%root)[0])[i] for i in(0,2)); print(B.c,vec(R.do(ME)[0]))
    shots(R.f,["run_"+a for a,_ in B.shots]); R.at=[]; R.finish(); replay(R,[B])
    # which way the camera is off, and the runner against his raft in both
    for k in B.runs:
        for i in (k,k+4): 
            q=B.smp[i]; r=R.do("set %s %s.T %.4f"%(P,R.c,q["tc"]),"set %s %s._camSnap true"%(P,S.M),"wait .2","get %s %s._replayCam.Camera.transform.position"%(P,S.M)); print("  camera off by",[round(v,3) for v in sub(vec(r[-1]),q["cam"])],"t",round(q["t"],2),"run's camera went",round(ln(sub(B.smp[k+7]["cam"],B.smp[k]["cam"])),2),"in",round(B.smp[k+7]["t"]-B.smp[k]["t"],2))
    T.stop(); print(S.f)
