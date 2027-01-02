import re
MR="static:TheForest.Utils.LocalPlayer"
show(*[l[:170] for l in g.run("fields %s Stats.PlayerVariations"%MR,errors_ok=True)[0].lines if re.search("lood|ropert|amage|kin",l)][:20]); show(*[l[:170] for l in g.run("fields %s Stats"%MR,errors_ok=True)[0].lines if re.search("lood|ropertyBl|kinDam|kinBl|Arms",l)][:20])
show(vl("get static:BleedBehavior BloodAmount","get %s Stats.Health"%MR,"get %s Stats.IsBloody"%MR))
show([l[21:180] for l in r.said(0).splitlines() if "currentAttacker" in l or "hit by" in l][-5:] if 0 else "")
r.shot("e2"); small("e2",w=700)
