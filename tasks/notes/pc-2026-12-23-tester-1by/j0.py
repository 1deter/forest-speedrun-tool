from i5 import *
F="FireStandBuilt(Clone)/Trigger"
o=val(q(["get %s Fire2.waterCleaningItem._cookPrefab"%F,"get %s Fire2.Lit"%F])); print(o[:300]); h=re.search(r"#-?\d+",o)
q(["restart "+S,"waitidle 20",OFF,"call %s Fire2.Action_LightFire"%F,"wait 1"])
say(["call %s Fire2.SpawnFoodPrefab %s true None"%(F,h.group(0) if h else "null"),"wait 1","type CookStew 60"],300)
o=val(q(["type CookStew 60"])); m=re.search(r"\(([-\d.]+), ([-\d.]+), ([-\d.]+)\)",o)
if m:
    q(look(672,95.4,-688,0,0,"s0",OFF)+['axis "Mouse Y" -1 .05',"wait .5","shot i4_s1","wait .1",'axis "Mouse Y" -1 .05',"wait .6","shot i4_s2","wait .1","press Rotate 3","wait .5","shot i4_s3","wait .2"]); sheet4(["s0","s1","s2","s3"],"j0")
