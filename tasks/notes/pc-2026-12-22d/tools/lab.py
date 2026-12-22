import sys,re; SP=sys.argv[1]; sys.path.insert(0,SP+"/tools"); import b
sys.argv=["mk",SP]; exec(open(SP+"/mk.py").read().split("night=")[0])
b.show(b.run("restart s-82bcc808d1c3\nwaitidle\nwait 3",150))
r=b.run("type AreaMembers\ntype ImageEffectOptimizer"); t=" ".join(sum((x[1] for x in r[:1]),[])); 
h=[re.search(r"(#-?\d+)\s+Sections/%s\b"%n,t).group(1) for n in ("CorridorBasic","Lab Corridor","Meetingrooms")]
cam=re.search(r"#-?\d+"," ".join(r[1][1])).group(0)
P="ImageEffectOptimizer.postProcessingProfile.colorGrading.settings.basic.postExposure"
on=["call %s AreaMembers.TurnOnMembers"%x for x in h]
L=["set player Rigidbody.isKinematic true","tp -256.66 -360 814.2 45"]+on+["wait 2"]
L+=["get static:TheForest.Utils.LocalPlayer IsInEndgame","get static:TheForestAtmosphere Instance.gameObject.activeInHierarchy","get static:UnityEngine.RenderSettings ambientProbe.shr0","get %s PostProcessingBehaviour.profile.colorGrading.enabled"%cam,"type SHlighting","shot f5-base"]
L+=probe(("0.02","0.08"),"f5")+["wait 4","shot f5-back","set %s ImageEffectOptimizer.enabled false"%cam]
for e in ("4","6"): L+=["set %s %s %s"%(cam,P,e),"wait 1.2","shot f5-e"+e]
L+=["set %s %s 2.5"%(cam,P),"set %s ImageEffectOptimizer.enabled true"%cam]
b.show([x for x in b.run("\n".join(L)) if not re.match("wait|shot|set .*Color",x[0])])
