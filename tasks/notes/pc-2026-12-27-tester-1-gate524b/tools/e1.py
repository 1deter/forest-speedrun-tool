exec(open("C:/ForestCopies/t91/k.py").read())
B=lambda: [(h,n,p) for h,n,p in near("PickUp",9) if "Booze" in n]
run("tp 149.0 -122 -150.4 135","wait 2"); b=B(); print(b)
h,n,p=b[0]; ID=run("get %s PickUp._itemId"%h)[0].lines[0].split("=")[1].split()[0]
held=lambda: re.findall(r"-?\d+",run("call %s Inventory.AmountOf %s false"%(ME,ID))[0].lines[0])[-1]
pp=lambda:sorted(q for _,_,q in B())
if int(held())>1: run("call %s Inventory.RemoveItem %s 2 false false"%(ME,ID),"wait .5")
def go(): run("tp %.2f %.2f %.2f 270"%(p[0]+.9,p[1]+1.3,p[2]),*tilt(50),"wait 1")
go(); print("item",ID,"held",held()); run("capture e2e-t91-E","wait 1"); a=pp(); shot("E1")
subprocess.run([sys.executable,"scripts/sendinput.py","key","0.2","12","0.4"],capture_output=True); time.sleep(1); c=pp(); shot("E2")
print("after E held",held(),"gone",[q for q in a if q not in c])
run("restore e2e-t91-E","wait 1"); go(); print("quick load: held",held(),"all back",pp()==a); shot("E3")
errs(); sheet("E1","E2","E3")
