h=r.shared("edit_hud"); h49=r.shared("49_screen_sizes"); h48=r.shared("48_hud_pieces")
def rect(page):
    h.to(r,page); g.run("wait 0.2"); v=[float(h.hud(r,"PickedRect."+f)) for f in ("x","y","width","height")]; w=float(h.get(r,"HudUi.VW","runresults")); t=float(h.get(r,"HudUi.VH","runresults"))
    return [round(a,1) for a in v],w,t
def sh_(page):
    v,w,t=rect(page); return {"left":round(v[0]),"mid":round(v[0]+v[2]/2-w/2),"right":round(w-v[0]-v[2]),"top":round(v[1]),"bottom":round(t-v[1]-v[3]),"wh":(round(v[2]),round(v[3])),"VW":round(w),"cut":v[0]<0 or v[1]<0 or v[0]+v[2]>w+1 or v[1]+v[3]>t+1}
def px(page,fx=0.5,fy=0.5):
    """a point of the piece in the window's pixels"""
    v,w,t=rect(page); W=int(g.get("static:UnityEngine.Screen","width")); return int((v[0]+v[2]*fx)*W/w),int((v[1]+v[3]*fy)*W/w),W/w
def drag_(x,y,x2,y2,sec=0.8): r.real("drag",0.1,int(x),int(y),int(x2),int(y2),sec); g.run("wait 0.4")
PG=("timer","inputs","ShowSpeed")
