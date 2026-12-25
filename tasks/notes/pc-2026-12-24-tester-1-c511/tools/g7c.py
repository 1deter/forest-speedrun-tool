from g7 import *
K=sys.argv[1]; HP=sys.argv[2] if len(sys.argv)>2 else "0"; p0=os.path.getsize(q.LOG); F=Z
def cam(): free(650,95.6,-689,12,270)
def fresh():
    if on(): esc()
    Z("call static:An8 Un"); R(["go e2e-hitC","wait 1","tab close"]); print(Z("call static:An6 Put %s 650 -699"%K))
def pin(): print("pin",Z("call static:An8 Pin %s 3.6 0 0 true 0"%K))
# A: lit during WATCH, the whole burn
fresh(); watch(); print("on",on()); cam(); seek(4,"true"); pin(); Z("call static:Fl1 Start %s"%K); S("a0",w=900,wait=.3)
print("light",Z("call static:Fl1 Light %s %s"%(K,HP)))
for i in range(6): S("a%d"%(i+1),w=900,wait=.6)
print(Z("call static:Fl1 State "+K)); get(K+"A")
# B: burning before WATCH opens; then ESC while it burns
fresh(); pin(); S("b0",w=900,wait=.3); print("light",Z("call static:Fl1 Light %s %s"%(K,HP))); S("b1",w=900,wait=.5)
R(["call static:Fl1 Start %s"%K,"call %s.ToggleReplayCamera"%PM]); S("b2",w=900,wait=.05); cam(); S("b3",w=900,wait=.1); get(K+"B")
R(["call %s.ToggleReplayCamera"%PM]); Z("call static:Fl1 Start %s"%K); S("b4",w=900,wait=.3); print(Z("call static:Fl1 State "+K)); get(K+"C")
print(*log(p0,"xception|not drawn|drawn again"),sep="\n"); grid(["a%d"%i for i in range(7)]+["b%d"%i for i in range(5)],"g7"+K,4)
