from h import *
KW=1300/1920.
def c2(x,y): click(int(x/KW),int(y/KW))
LPs="static:TheForest.Utils.LocalPlayer "
Q=["Transform.position","Transform.name","Rigidbody.position","Rigidbody.interpolation","Rigidbody.isKinematic","CamFollowHead.enabled","CamFollowHead.headJnt.position","CamFollowHead.transform.position","CamFollowHead.transform.name","MainCamTr.position","MainCamTr.name","Animator.transform.position","Animator.transform.name","Animator.updateMode","Animator.enabled","Animator.cullingMode","ScriptSetup.playerBase.transform.position","FpCharacter.Locked"]
QQ=["get "+LPs+x for x in Q]+["get static:UnityEngine.Time timeScale","find LookObject 5","find player_BASE 5","find MainCamNew 5"]
def st(l):
    t=R(QQ); o=[x for x in t.splitlines() if x.strip() and not x.startswith(("< ","> ")) and "__done" not in x]
    open("../../rp.txt","a").write("\n== %s\n%s\n"%(l,"\n".join(o))); return o
def short(l):
    t=R(["get "+LPs+x for x in ("Transform.position","CamFollowHead.headJnt.position","MainCamTr.position")]+["get static:UnityEngine.Time timeScale"]); print(l,[x.split(" = ")[1][:28] for x in t.splitlines() if " = " in x])
