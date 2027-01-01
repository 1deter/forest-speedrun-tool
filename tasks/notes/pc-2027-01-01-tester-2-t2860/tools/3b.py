# step 3b: pot, 20 s, a thing, 15 s, a thing, 10 s: captured as a spot's start, and WATCH for 15 s at once
T={}
def prep(r):
    litfire(); put_pot(); T["pot"]=now_(); g.run("wait 20"); ingredient(); T["one"]=now_(); g.run("wait 14"); ingredient(True); T["two"]=now_(); g.run("wait 8"); g.run(R33.home(r)); T["cap"]=now_(); return []
R33.food_state(r,"e2e-t2860-young",prep); show("times",T,food_line("e2e-t2860-young"))
b0=clock_(); mk=S.show(r,SPOT); tog(); g.run("wait 13"); x.leave(r); c=clock_(); show("before WATCH",b0,"after ESC",c); d,e=done_by(T["two"]); show("done",e,"s in the state",c[0][2],"+ after the load",round(e[0][0]-e[0][1],1) if e else None,said_(mk))
