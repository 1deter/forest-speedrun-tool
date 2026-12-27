exec(open("C:/ForestCopies/t91/k.py").read())
yaw,pitch=int(sys.argv[1]),int(sys.argv[2])
go=lambda: run("tp -1297.13 -180.76 1225.08 %d"%yaw,*tilt(pitch),"wait 1")
P5=lambda: {(n.split("/")[-1],tuple(round(v,1) for v in p)) for h,n,p in near("BreakWoodSimple",8)}
go(); a=P5(); print("panels",len(a)); print(run("capture e2e-t91-P","wait 1")[0].error); shot("P1")
for i in range(1,7):
    click(); time.sleep(1.2); b=P5()
    if len(b)<len(a): break
print("hits",i,"panels",len(b),"gone",a-b); shot("P2")
run("restore e2e-t91-P","wait 1"); go(); c=P5(); print("after quick load",len(c),"same places",c==a); shot("P3")
print("again:"); 
for i in range(1,7):
    click(); time.sleep(1.2); b=P5()
    if len(b)<len(a): break
print("hits",i,"panels",len(b),"gone",a-b); shot("P4")
run("restore e2e-t91-P","wait 1"); go(); print("after",P5()==a)
errs(); sheet("P1","P2","P3","P4")
