"""pf2.py <spot> <tag> <T...>: WATCH from where the runner stands; at each T a picture, the cave state, plants; then back: same place?"""
from p507 import *
def who(): return [P(),re.findall(r" = (.*)",R(["get camera Transform.eulerAngles","get static:TheForest.Utils.LocalPlayer IsInCaves","get static:TheForest.Utils.LocalPlayer Inventory.RightHand","get static:TheForest.Utils.LocalPlayer Inventory.CurrentView"]))]
def see(id_,tag,Ts):
    p0=os.path.getsize(LG); a=who(); R(["call %s.ToggleReplayCamera"%M,"wait 1.5"]); print("cam",G(M+"._camOn"),"length",G(M+"._clock.Duration")); n=[]
    for T in Ts:
        R(["set %s._clock.Paused true"%M,"set %s._clock.T %s"%(M,T),"wait 1.2"]); k="%s_%s"%(tag,str(T).replace(".","_")); S(k,w=650); n.append(k); print(T,G("static:TheForest.Utils.LocalPlayer IsInCaves"),G("camera Transform.position"))
    R(["call %s.ToggleReplayCamera"%M,"wait 2"]); b=who(); print("cam",G(M+"._camOn")); print("before",a); print("after ",b); S(tag+"_back",w=650); n.append(tag+"_back")
    print("\n".join(lines(p0,"cave switch|captured|xception|not found|Error|rror")[:25]))
    from PIL import Image
    ims=[Image.open("../shots/%s.jpg"%k) for k in n]; h=ims[0].height; o=Image.new("RGB",(1300,(h+4)*((len(n)+1)//2)))
    for i,m in enumerate(ims): o.paste(m,(i%2*650,i//2*(h+4)))
    o.save("../shots/%s_all.jpg"%tag,quality=85)
if __name__=="__main__": see(sys.argv[1],sys.argv[2],[float(x) for x in sys.argv[3:]])
