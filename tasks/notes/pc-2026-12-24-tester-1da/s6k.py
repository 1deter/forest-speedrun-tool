from d import *
p=log_size()
t=bridge(["restart zzk","wait 1.5","tp 598.94 69.11 940.89 104","wait .3","player","axis Vertical 1 2.5","wait 2.7","press Take","wait 0.6","player","restart zzk","player","wait 2","player","wait 2","player",HELD]); print("\n".join(raw(t)),held(t)); lg(p,r"xception|MoveWatch|ended|keep loaded|kept loaded|Restart")
for s in ("zza","zzn"):
    p=log_size(); t=bridge(["restart "+s,"wait 1.5","axis Vertical 1 5.5","wait 6","player"]); print("\n".join(raw(t))); lg(p,r"xception|Run '|finished|saved")
