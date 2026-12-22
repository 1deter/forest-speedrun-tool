import b,time,re,subprocess
P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
t0=time.time(); k=0
while time.time()-t0<48:
    try: r=b.run("status\nget %s._camOn\nget %s._watchPending\nshot q%d"%(P,P,k),40)
    except SystemExit as e: print("no answer"); continue
    s=" ".join(x for _,l in r for x in l); sc=re.search(r"scene '(\w+)'",s); 
    print("%.1f"%(time.time()-t0),"q%d"%k,sc and sc[1],re.findall(r"player \([^)]*\)",s)[:1],"cam",re.findall(r"_camOn = (\w+)",s),"pend",re.findall(r"_watchPending = (\w+)",s)); k+=1
    if "_camOn = True" in s and k>2: break
    time.sleep(1.2)
