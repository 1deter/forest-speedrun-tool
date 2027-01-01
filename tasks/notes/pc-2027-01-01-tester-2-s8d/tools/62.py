# T-2296 5: a burnt start; the piece changed (taken away by the game's own break of the fire), RESTART
t0=time.time(); W={}
def burnt(r):
    R33.cook(r,W); W["burnt"]=R33.turned(r,FA,"burnt",(W["raw"],W["cooked"]),150); g.run(R33.home(r),"wait 0.5"); return []
SB="e2e-r33-food-burnt"; R33.food_state(r,SB,burnt); f0=R33.foods(r,FA); s0=stat(); show("captured",f0,"stats",s0); BB.smash(r,*FA); g.run("wait 2"); show("fire broken",R33.foods(r,FA))
mk=r.mark(); R33.again(r,SB); show("RESTART",R33.foods(r,FA),"lit",BB.lit(r,*FA),"stats",stat(),[l[-130:] for l in r.said(mk).splitlines() if "FoodKeeper" in l],errs(mk)[:2]); g.run(*BB.look_at(*FA,back=2.6),*S.tilt(40),"wait 1"); pic("burnt-back"); show("s",round(time.time()-t0))
