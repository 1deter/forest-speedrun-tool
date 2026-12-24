from h import *
def fin():
    p=os.path.getsize(q.LOG); 
    for d in (6,7,8,9,10,5):
        R(["set player Transform.position %.2f,69.6,%.2f"%(598.94+.97*d,940.89-.24*d),"wait .8","press Take","wait 3"])
        if "True" in R(["get static:TheForest.Utils.LocalPlayer IsInCaves"]): print("door at",d); break
    R(["wait 3"]); print(P(),R(["get static:TheForest.Utils.LocalPlayer IsInCaves"])[60:200]); print("\n".join(x[:420] for x in log(p,"Replay runner|finished|not recorded|xception|un over|eplay file|saved")))
if __name__=="__main__": fin()
