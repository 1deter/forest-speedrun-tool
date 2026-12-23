from h import *
RUN="get BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Run."
def smp(n,w=.5):
    t=R(sum([[RUN+"Elapsed",RUN+"Splits.Count",q.HELD,"wait %s"%w] for _ in range(n)],[]),n*3+40)
    e=re.findall(r"Elapsed = (\S+)",t); s=re.findall(r"Splits.Count = (\d+)",t); h=[ " ".join(re.findall(r"\] (\d+)",b)[:2]) for b in t.split("HeldIds() returned")[1:]]
    return [(round(float(a),2),int(b),c) for a,b,c in zip(e,s,h)]
def go(spot,cmd=None,tag="",shots=True):
    p=os.path.getsize(q.LOG); R([cmd or "restart "+spot,"waitidle","wait .8"],200); w=smp(2,.3); R(["axis Vertical 1 .15"]); a=smp(10); 
    if shots: S(tag+"a",w=900)
    R(["axis Vertical 1 .75","wait 1"]); b=smp(6)
    if shots: S(tag+"b",w=900)
    print("==",spot,tag,"\n wait",w,"\n moved",a,"\n zone",b); print("\n".join("  "+x[:170] for x in log(p,"checkpoint|split|RefreshHeld|re-equip|settl|\\[Warn|xception") if "Site" not in x))
if __name__=="__main__":
    go("zzal",tag="q1"); go("zzal",tag="q2",shots=False)
