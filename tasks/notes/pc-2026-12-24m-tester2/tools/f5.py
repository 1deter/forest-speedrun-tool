from z import *
IT="call static:TheForest.Utils.LocalPlayer Inventory."
R(IT+"RemoveItem 80 1 true false","tp 650 95 -693 270","wait 2"); print("axe owned",z(IT+"AmountOf 80 false",show=False))
spot("zzh","650 95.05 -693 270 0","650 95 -693 3 60 3","600 95 -693 3 200 30"); R("go zzh","wait 3","select zzh"); m=mark(); go(635,-693,20); time.sleep(1.2)
at={}; A="tp 386 %.1f 1062 290"%(gy(386,1062)+2.4); X="tp 355 73.6 1062.6 50"
def s(n): at[n]=rt(); R("shot h_"+n)
R(A,"wait 5"); s("1stand"); tr=near1("TreeHealth","(373.97",30); lod=near1("LOD_Trees","(373.97",30); bu=near1("BushDamage","Chicory",16); print(tr,lod,bu)
R("call %s TreeHealth.Hit"%tr,"wait .6"); print(z(*["call %s LOD_Trees.CurrentView.Hit"%lod]*4,show=False)); time.sleep(1); s("2falls"); time.sleep(5); s("3down"); print(z("call %s BushDamage.Hit 5"%bu,show=False)); time.sleep(1); s("4bush")
R(X,"wait 3"); s("5axe"); h=None
for l in R("type PickUp 8")[0].lines:
    if "Axe_Plane_High/" in l: h=re.search(r"#-?\d+",l).group(0)
print("axe",h,z("call %s PickUp.Collect"%h,show=False)); time.sleep(1.5); s("6taken"); print("owned",z(IT+"AmountOf 80 false",show=False))
R("tp -110 %.1f 1062 90"%(gy(-110,1062)+2.4),"wait 6"); print("away",pos()); s("7away"); R(A,"wait 6"); s("8back"); R(X,"wait 2.5"); s("9back")
R("tp 635 95 -693 270","wait .7"); go(597,-693,20); time.sleep(3.5); since(m,"finished|aborted|not recorded|xception"); print(at); json.dump(at,open("h.json","w")); n=["h_"+k for k in at]; shot(*n); sheet(n,"h.jpg",w=480,c=3)
