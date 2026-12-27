src=open("C:/ForestCopies/t91/e1r.py").read(); exec(src[:src.index("h,n,p=b[0]")])
ID=run("get %s PickUp._itemId"%b[0][0])[0].lines[0].split("=")[1].split()[0]; print("item",ID); held=lambda: re.findall(r"-?\d+",run("call %s Inventory.AmountOf %s false"%(ME,ID))[0].lines[0])[-1]
pp=lambda:sorted(q for _,_,q in B())
done=False
n0=int(held()); print("held",n0)
if n0>1: run("call %s Inventory.RemoveItem %s %d false false"%(ME,ID,n0-1),"wait .5")
for h,n,p in sorted(b,key=lambda x:x[2][2]):
  for dx,dz,yaw in ((-.8,0,90),(0,.8,180),(0,-.8,0)):
    go=lambda: run("tp %.2f %.2f %.2f %d"%(p[0]+dx,p[1]+1.4,p[2]+dz,yaw),*tilt(60),"wait 1")
    go(); a=pp(); h0=held(); run("capture e2e-t91-E","wait 1"); shot("E1")
    subprocess.run([sys.executable,"scripts/sendinput.py","key","0.2","12","0.4"],capture_output=True); time.sleep(1); c=pp()
    if len(c)<len(a): done=True; break
  if done: break
shot("E2"); print("held",h0,"-> after E",held(),"gone",[q for q in a if q not in c])
run("restore e2e-t91-E","wait 1"); go(); print("quick load: held",held(),"all back",pp()==a); shot("E3")
errs(); sheet("E1","E2","E3")
