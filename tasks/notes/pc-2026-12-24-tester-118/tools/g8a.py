from g8 import *
SPK="lb_"
R(["select "+SP,"restart "+SP,"wait .5"]); dll5(); ref=st("r0"); show("own",ref); kill(); p=os.path.getsize(q.LOG); R(["restore zzcap5","wait 1"]); a=st("r1"); print("Quick load, anew:",off(a,ref)); lp("An8"); dll5(); lp("An8")
an("lb_","h0"); print("bill",bill()); R(["call static:An8 Keep"])
wopen(); 
R(["call static:An8 Pin lb_ 1.8 0.1 -0.5 false 0"])
for i,t in enumerate((3,12,3,12)): seek(t,True); R(["wait .6"]); S("h%d_%d"%(i+1,t),w=900); print(t,R(["call static:An8 EndOf"]).split("returned")[-1].split("\n")[0][:220])
seek(12,True); R(["set %s._camView Free"%PM,"wait .3","call %s._replayCam.Place 565.1,71.6,893.6 10 25"%PM,"wait .5"]); S("h5_free12",w=900); seek(3,True); R(["wait .5"]); S("h6_free3",w=900)
R(["call static:An8 Un"]); esc(); R(["wait .5"]); print("ESC",R(["call static:An8 Cmp"]).split("returned")[-1].split("\n")[0]); an("lb_","h7"); show("own after",st("r2")); print("bill",bill())
R(["restore zzcap5","wait 1"]); b=st("r3"); print("Quick load:",off(b,ref)); an("lb_","h8"); print("bill",bill())
sheet(["h0","h1_3","h2_12","h3_3","h4_12","h5_free12","h6_free3","h7","h8"],"g8s"); print("\n".join(l[:230] for l in log(p,"live animals|drawn again|FoodKeeper|Warning|xception|rror")[-14:]))
