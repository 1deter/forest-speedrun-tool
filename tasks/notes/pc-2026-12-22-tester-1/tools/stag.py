"""stagger helpers: trigger, restart after a delay, reads at ~0.1 s and 1 s"""
import quick as q,re,sys,os,time
from mk import mk
LP="static:TheForest.Utils.LocalPlayer"
R=[("clamp","FpCharacter.clampInputVal"),("CanJump","FpCharacter.CanJump"),("jumpLand","FpCharacter.jumpLand"),("cool","FpCharacter.jumpCoolDown"),("walk","FpCharacter.walkSpeed"),("run","FpCharacter.runSpeed"),("look","MainRotator.rotationSpeed"),("isExplode","Stats.isExplode"),("down","AnimControl.knockedDown"),("vel","Rigidbody.velocity"),("pos","Transform.position"),("dmgFSM","Stats.pmDamage.ActiveStateName"),("fpOn","FpCharacter.enabled")]
READ=["get %s %s"%(LP,p) for _,p in R]+["call %s Animator.GetLayerWeight %d"%(LP,i) for i in (1,2,3,4)]
def vals(text):
    """list of dicts, one per READ group"""
    b=[(c,r) for c,r in q.blocks(text)]; out=[]; keys={"get %s %s"%(LP,p):n for n,p in R}; keys.update({"call %s Animator.GetLayerWeight %d"%(LP,i):"L%d"%i for i in (1,2,3,4)})
    for c,r in b:
        if c not in keys: continue
        if not out and keys[c]!="clamp": continue
        if keys[c]=="clamp": out.append({})
        s=" ".join(r); m=re.search(r"(?:returned|=)\s*(.+?)(?:\s+\([A-Za-z0-9.]+\))?\s*$",s); out[-1][keys[c]]=(m.group(1) if m else s)[:40]
    return out
def fmt(d): return " ".join("%s=%s"%(k,v) for k,v in d.items())
