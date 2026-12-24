from ob import *
"""zz10.py <tag> : T-2310 2, the last run of zzn watched with ACTIONS on; a picture 0.4 s after each kill"""
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; tag=ARG[0]
if G.get(P,M+"._camOn")=="True": R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1")
R("call %s OverlayPlugin._host._modules[practice].Reload"%P,"select zzn","go zzn","wait 1.5","call %s %s._timer.SelectComparison Last"%(P,M)); print(R("get %s %s._timer.ReferenceAttempt"%(P,M))[0].lines[:1])
R("call %s %s.ToggleReplayCamera"%(P,M),"wait 2.5"); print("on",G.get(P,M+"._camOn"),G.get(P,C+".Duration"))
for q in ("_replaySplitsCfg","_replayActionsCfg"): R("set %s %s.%s.Value true"%(P,M,q))
n=len(re.findall(r"\[\d+\]","\n".join(R("get %s %s._actions"%(P,M))[0].lines))); print("groups",n)
print("\n".join(R("get %s %s._actions"%(P,M))[0].lines[:30])[:2500]); f=R("fields %s %s._actions[0]"%(P,M))[0].lines; print("\n".join(f)[:900])
kills=[]
for i in range(n):
    b=[x.lines[0].split(" = ",1)[-1] for x in R(*["get %s %s._actions[%d].%s"%(P,M,i,k) for k in("T","Kind","Detail","Plain","Upper")])]; print("  ",i,b); b[1].strip('"  (String)').startswith("kill") and kills.append(float(b[0].split()[0]))
s=[]
for i,T_ in enumerate(kills[:4]):
    R("set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.2f"%(P,C,T_-1.2),"wait .4","set %s %s.Paused false"%(P,C),"wait 1.6","set %s %s.Paused true"%(P,C),"wait .2","shot %s%d"%(tag,i)); print("bar:",R("get %s %s._barAction.text"%(P,M))[0].lines); s.append("%s%d"%(tag,i))
if s: 
    from PIL import Image
    shots(Path(D+"shots"),s); o=Image.new("RGB",(1200,675*len(s)))
    for i,k in enumerate(s): o.paste(Image.open(D+"shots/%s.png"%k).convert("RGB").resize((1200,675)),(0,675*i))
    o.save(D+"shots/%s.jpg"%tag,quality=80)
R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1")
