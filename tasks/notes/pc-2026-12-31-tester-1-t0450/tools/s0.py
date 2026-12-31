y=x.calm(r); P1=(f.X,y,f.Z); r.cheats(GodMode=True,NoEnemies=True); show("P1",P1); g.run("tp %.2f %.2f %.2f 270"%P1,"wait 0.8")
N1=burnkill(); C=drops(N1); show("club(s)",[(k,pos(k)) for k in C])
def prep(r):
    g.run("tp %.2f %.2f %.2f 270"%P1,"wait 0.5")
    c=[k for k,v in N1.items() if "Club_Dynamic" in v][0]; g.run("set %s Transform.position %.2f,%.2f,%.2f"%(c,P1[0]-3,P1[1]+.15,P1[2]+.9))
    drop(57,-3,0); drop(53,-3,-.9); g.run("wait 4"); return ["tp %.2f %.2f %.2f 270"%P1,"wait 0.5"]
x.clock(r).make_state(r,S,P1,narrow=True,prepare=prep)
HOME={k:p for k,_,p in loose()}; show("HOME",HOME); g.run(*s.tilt(30)); g.run("wait 0.3"); pic("s0-captured"); check("captured")
show("DROPPED LINE in the log",*["\n  "+l[:400] for l in r.said(m00).splitlines() if "captured" in l][-3:])
