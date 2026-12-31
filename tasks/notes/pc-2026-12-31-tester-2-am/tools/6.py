for kind,flag in (("LOD_SimpleToggle","MpCheckAllPlayers"),("LOD_SimpleToggleGO","MpCheckAllPlayers"),("LOD_GroupToggleMultiPoint","_mpCheckAllPlayers"),("GreebleZone","MpSync")):
    q=g.run("type %s all max=6000"%kind,errors_ok=True,timeout=120)[0]
    hs=[]
    for l in q.lines:
        h=re.match(r"\s*(#-?\d+)\s+(.*)",l)
        if h: hs.append(h.groups())
    show(kind,"listed",len(hs),q.error or q.lines[-1][:120])
    on=[]; bad=0
    for i in range(0,len(hs),100):
        for (h,n),v in zip(hs[i:i+100],vals(*["get %s %s.%s"%(h,kind,flag) for h,n in hs[i:i+100]])):
            if v=="True": on.append(n[:110])
            elif v!="False": bad+=1; last=v
    show("  ",flag,"on:",len(on),"not read:",bad,(last if bad else ""),on[:5])
