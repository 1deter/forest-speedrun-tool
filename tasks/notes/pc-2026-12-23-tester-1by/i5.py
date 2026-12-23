from i4 import *
import math
def aim(px,pz,tx,ty,tz,ey,name,*pre,after=.8):
    d=math.hypot(tx-px,tz-pz); yaw=math.degrees(math.atan2(tx-px,tz-pz)); p=math.degrees(math.atan2(ey-ty,d)); return look(px,ey-1.6 if 0 else 95.3,pz,"%.0f"%yaw,"%.0f"%p,name,*pre,after=after)
OFF="call %sStashEquipedWeapon false"%LP
if __name__=="__main__":
    say(["tp 646.7 95.3 -688.5 0 0","wait .5","get camera Transform.position","get DryingRackLiteBuilt(Clone)/Trigger BoxCollider.bounds","get WeaponRackBuilt(Clone)/Slot BoxCollider.bounds","get GardenBuilt(Clone)/Trigger BoxCollider.bounds","get FireBuilt(Clone)/Trigger Fire2.Lit","find DryingRackLiteBuilt(Clone)/ 80 max=14"],900)
    L=[]
    for k,(tx,ty,tz,px,pz) in {"dry":(625.6,97,-713.6,625.6,-711),"rack":(646.65,94.9,-686.4,646.65,-689),"gard":(656.5,93.5,-681.1,656.5,-684),"fire":(664,92.9,-686.1,664,-688.6)}.items():
        L+=aim(px,pz,tx,ty,tz,96.6,k+"_none",OFF)+aim(px,pz,tx,ty,tz,96.6,k+"_item",E_%{"dry":123,"rack":80,"gard":123,"fire":123}[k])
    q(L,60); sheet4([a+b for a in("dry","rack","gard","fire") for b in("_none","_item")],"i5")
