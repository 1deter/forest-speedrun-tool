from g7 import *
p0=os.path.getsize(q.LOG)
if on(): esc()
Z("call static:An8 Un")
# gate 8: every own animal, player's eyes playing, then free camera paused; materials before and after
R(["go e2e-hitC","wait 1","tab close"]); print("keep",Z("call static:An8 Keep"))
watch(); Z("call static:Fl1 Start all"); S("m0",w=900,wait=1); get("all_eyes"); free(650,95.6,-689,12,270); seek(4,"true"); R(["wait .3"]); Z("call static:Fl1 Start all"); S("m1",w=900,wait=1); get("all_free"); esc(); print("cmp",Z("call static:An8 Cmp")); Z("call static:Fl1 Start all"); R(["wait .5"]); get("all_after")
# a body that dies burning
# the run's own burning animals
R(["call static:Fl1 Stop","go e2e-burnB","wait 1.5","tab close"]); watch(); print("burnB on",on())
for t in range(2,66,4):
    seek(t,"true"); R(["wait .15"]); print(t,Z("call static:Fl1 State zzz")[-140:])
print(*log(p0,"xception|not drawn|drawn again|Loaded|fire"),sep="\n")
