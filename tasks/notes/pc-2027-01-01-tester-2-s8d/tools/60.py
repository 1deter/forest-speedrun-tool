# T-2296 5 (a burnt start) and 12's rest (a cooked piece on a fire that is out; lit again)
t0=time.time(); W={}
def out_cooked(r):
    R33.cook(r,W); BB.call(r,"Fire2",*FA,"Off"); g.run("wait 1",R33.home(r)); show("lit",BB.lit(r,*FA)); return []
SC="e2e-r33-food-cookedout"; R33.food_state(r,SC,out_cooked); f0=R33.foods(r,FA); s0=stat(); show("captured",f0,"stats",s0)
g.run("wait 20"); f1=R33.foods(r,FA); R33.again(r,SC); show("20 s later",f1,"RESTART",R33.foods(r,FA),"lit",BB.lit(r,*FA),"stats",stat(),"s",round(time.time()-t0))
