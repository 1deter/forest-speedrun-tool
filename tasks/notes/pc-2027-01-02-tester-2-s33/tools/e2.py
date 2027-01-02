# T-0700 1's hold with times, 10 by real keys, 6's box: B closes, A plays
LK=lambda: sm_("x")
def crop_(n,b_,w=700): i=Image.open(r.folder/(n+".png")).convert("RGB").crop(b_); i.resize((w,int(i.height*w/i.width))).save("C:/ForestCopies/s33-%s.jpg"%n)
w.open_runs(r); w.rows(r); r.real("hover",0,*w.at(r,500,-40)); g.run("set %s 0"%w.path(r,"_nav.Focus"),"wait 0.4"); r.shot("e2-one")
q=g.run("axis Vertical -1 1.5",*(["get static:UnityEngine.Time unscaledTime","get "+w.path(r,"_nav.Focus")]*60),errors_ok=True); nn=[float(re.findall(r"-?\d+(?:\.\d+)?",b_.lines[0].split("=",1)[-1])[0]) for b_ in q[1:]]
o=[]; 
for a,b_ in zip(nn[::2],nn[1::2]):
    if not o or o[-1][1]!=b_: o.append((round(a-nn[0],2),b_))
show("1 held: (s, row)",o,"over",round(nn[-2]-nn[0],2))
E_,U_,BK,EN,ES="E050","E048","0e","1c","01"
def k_(c): r.real("key",0,c,.08); g.run("wait 0.35")
g.run("set %s 0"%w.path(r,"_nav.Focus"),"wait 0.2"); o=[]
for c in (E_,E_,U_): k_(c); o.append(FO()[1])
k_(EN); a=FO()[0]; k_(BK); b=(FO()[:2],PO()); k_(EN); k_(ES); c=(FO()[:2],PO()); show("10 keys: D D U",o,"ENTER page",a,"BACKSPACE",b,"ENTER, ESC",c); k_(ES); show("ESC",PO())
w.open_runs(r); w.page(r,"zz-any"); r.real("click",0.1,*w.at(r,*w.middle(r,"_ddDiff._rowRect"))); g.run("wait 0.4"); k_(U_); u_=dv(); k_(EN); show("option list UP, ENTER",u_,dv(),FO()[0])
r.real("click",0.1,*w.at(r,*w.middle(r,"_ddSpawn._rowRect"))); g.run("wait 0.4"); sv=lambda: V("_ddSpawn._value.text","_ddSpawn.IsOpen"); go(dn); go(A,w_=.6); show("spawn by the pad",sv(),FO()[0])
w.other_mod(r,True); mk=r.mark(); go(A,w_=.7); a=FO(); r.shot("e2-box"); go(B,w_=.6); show("6 A: box",a[3],"B: box",FO()[3],"page",FO()[0],"overlay",PO(),said_(mk)); 
crop_("e2-one",(0,0,1920,500)); crop_("e2-box",(0,0,1920,1080))
