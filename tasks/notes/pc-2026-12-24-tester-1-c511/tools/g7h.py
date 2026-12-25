from g7 import *
R(["go e2e-burnA","wait 1.5","tab close"]); watch(); print("on",on()); B=None
seek(55.2,"false"); R(["wait 1"]); R(["set %s.Paused true"%CK]); print("T",G(CK+".T")); R(["wait .2"])
fl=R(["find AnimalFire 40"]); h=re.findall(r"(#-?\d+)  (\S*AnimalFire\S*)  \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",fl); print(h)
for i,x in enumerate(h[:2]):
    p=list(map(float,x[2:])); free(p[0],p[1]+1.3,p[2]-1.4,38,0); S("n%d"%i,w=1300,wait=.4)
print(Z("call static:Fl1 State zzz"))
free(651.4,95.6,-683.2,30,0); print(Z("call static:An8 Pin deer 3.2 0 0 true 0"),Z("call static:Fl1 Start deer")); seek(4,"false"); print(Z("call static:Fl1 Light deer 3"))
for i in range(4): S("d%d"%i,w=1300,wait=.7); print(Z("call static:Fl1 State deer")[-150:])
get("body"); grid(["n0","n1"]+["d%d"%i for i in range(4)],"g7run2"); Z("call static:An8 Un"); Z("call static:Fl1 Stop"); esc()
