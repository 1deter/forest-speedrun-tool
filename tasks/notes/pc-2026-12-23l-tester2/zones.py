"""zones.py: T-1226: PlayerLoc = replay camera for a long run, zone states kept at WATCH and put back after ESC, then a game save and load"""
from br import *
O=Path("C:/ForestCopies/t50/zones"); O.mkdir(exist_ok=True); Z="call static:Zp1 "
X1=-50; ZZ=-693; MID=250
def z(*l,timeout=90):
    r=G.run(*l,errors_ok=True,timeout=timeout)
    for b in r:
        if b.cmd.startswith(("call","get")) or b.error: print("  ",b.cmd[-70:],"|",(b.error or " / ".join(b.lines))[-170:],flush=True)
    return r
def mid(n): z("tp %d %.1f %d 270 0"%(MID,GY,ZZ),"wait 5",Z+"Plants %s/%s.txt"%(O.as_posix(),n),"player")
def cheat(): G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")])
def rd(n): return {l.split("|")[0]:l.split("|")[1:] for l in (O/(n+".txt")).read_text().splitlines()}
def diff(a,b):
    A,B=rd(a),rd(b); d=[k for k in B if A.get(k,[0]*4)[1:3]!=B[k][1:3]]; print("== %s -> %s: %d of %d zones differ"%(a,b,len(d),len(B)),[(A.get(k,["-"])[0],A[k][1],A[k][2][:23],"->",B[k][1],B[k][2][:23],B[k][3]) for k in d[:5]],flush=True)
def pl(a,b):
    A,B=[set((O/(n+".txt")).read_text().splitlines()) for n in(a,b)]; print("== plants %s %d, %s %d, only in one: %d"%(a,len(A),b,len(B),len(A^B)),sorted(A^B)[:4],flush=True)
with Session("zones",["Shelter"]) as S:
    T=S.T; z("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t50/probe/out/Zp1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear",Z+"Low 650 %d %d"%(X1,ZZ))
    GY=float(re.findall(r"-?[\d.]+",said(G.run(Z+"Gy %d %d"%(MID,ZZ))[0]))[-1])+2.4
    snap=lambda n:z(Z+"Snap %s/%s.txt"%(O.as_posix(),n))
    mid("p0"); T.spread(); T.spot(); R=Rec(S,None); R.begin()
    z(Z+"Go %d %d 25"%(X1,ZZ),"wait 31"); m=t.log.mark(); G.run("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("run",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1))
    e2e.to_title(t); e2e.load_slot(t,5); cheat(); C=S.M+"._clock"
    G.run("select "+ab.SPOT,"go "+ab.SPOT,"wait 4"); snap("s0"); z(Z+"Keep","call %s %s.ToggleReplayCamera"%(P,S.M),"wait 2.5","get %s %s._camOn"%(P,S.M),"get %s %s.Duration"%(P,C),Z+"Loc true","set %s %s.Paused false"%(P,C),"wait 34","get %s %s.T"%(P,C)); snap("sr")
    z(Z+"Loc false","call %s %s.ToggleReplayCamera"%(P,S.M),"wait 6","player"); snap("s1"); z(Z+"Back","wait 5"); snap("s2")
    diff("s0","sr"); diff("s0","s1"); diff("s0","s2")
    z("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1.5"); h=re.search(r"(#-?\d+)",G.run("type SaveSlotSelectionScreen",errors_ok=True)[0].lines[0]).group(1)
    z("call %s SaveSlotSelectionScreen.OnSlotSelection Slot5"%h,"wait 4","player"); snap("s2b"); diff("s0","s2b"); mid("p1"); pl("p0","p1")
    e2e.to_title(t); e2e.load_slot(t,5); cheat(); G.run("wait 3"); snap("s3"); diff("s0","s3"); mid("p2"); pl("p0","p2"); T.stop(); logs()
