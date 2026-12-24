from b import *
import sys
RM="BepInEx_Manager OverlayPlugin._host._modules[runmode]"
def go(line,n):
    p=pos(); t0=time.time(); B(line); sh(n+"0",.2)
    while time.time()-t0<40:
        t="".join(log(p,r"Run mode: .*(tart|attempt)|New game|plane|rash site|ifficulty"))
        if G(RM+".AttemptOpen")=="True": break
        time.sleep(1)
    time.sleep(1.5); sh(n+"1"); print("==",line,"%.0f s"%(time.time()-t0),"attempt",G(RM+".AttemptOpen"),"difficulty",G("static:TheForest.Utils.Settings.GameSettings Survival"),R(["get static:TheForest.Commons.Enums.GameSetup Difficulty"])[-60:].strip().splitlines()[0:1],"pos",P())
    print("\n".join(log(p,r"ommand line|Run mode|un mode|ew game|rash|xception"))[:1100])
if __name__=="__main__": go(sys.argv[1],sys.argv[2]); sheet("F"+sys.argv[2],c=2,w=640)
