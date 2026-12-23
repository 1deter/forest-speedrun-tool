"""zmk.py: T-1348's spots -> segments/zz-t1348.txt (ids zt-*)"""
C=(650.0,-683.0); O=[]
def seg(i,spawn,end,start="event first-input",checks=()):
    O.append("[segment]\nid       = %s\nname     = %s\ncategory = Zones\nspawn    = %.2f 95.05 %.2f %.2f 0.00\nstart    = %s\n%send      = %s\n"%(i,i,*spawn,start,"".join("check    = %s\n"%c for c in checks),end))
SH={"box":"box 650.00 95.05 -683.00 1.50 2.00 1.50","sph":"zone 650.00 95.05 -683.00 1.50","pol":"poly 95.05 2.00 648.50 -684.50 651.50 -684.50 651.50 -681.50 648.50 -681.50"}
D={"S":((650,-688),0),"N":((650,-678),180),"W":((645,-683),90),"E":((655,-683),270)}
for s in SH:
    for d in D: seg("zt-%s-%s"%(s,d),(*D[d][0],D[d][1]),SH[s])
S=(650,-688,0); FAR="box 650.00 95.05 -660.00 10.00 5.00 1.00"
seg("zt-over",S,"box 650.00 97.60 -683.00 1.50 0.70 1.50")
seg("zt-start",S,"box 650.00 95.05 -680.00 3.00 3.00 1.00","box 650.00 95.05 -688.00 2.00 3.00 2.00")
seg("zt-gap",S,"box 650.00 95.05 -685.20 1.50 3.00 1.00","box 650.00 95.05 -688.00 1.50 3.00 1.50")
Z="box 650.00 95.05 -683.00 1.50 3.00 1.50"
seg("zt-loop",S,Z,Z)
B="box 650.00 95.05 %.2f 3.00 3.00 0.50"
seg("zt-cp",S,B%-679,"event first-input",[B%-685,B%-683,B%-681])
open(r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\segments\zz-t1348.txt","w",newline="\n").write("# T-1348 in game\n\n"+"\n".join(O)); print(len(O))
O=[]
F="box 650.00 95.00 -664.00 30.00 60.00 3.00"
for i in("zb-ground","zb-air"): seg(i,(650,-693,0),F)
seg("zi-none",(650,-693,0),F)
for i,t in(("zi-chg","item 29 change"),("zi-plus","item 29 >= +1"),("zi-cp",F)): seg(i,(650,-693,0),t,"event first-input",["item 29 change"] if i=="zi-cp" else ())
open(r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\segments\zz-t1349.txt","w",newline="\n").write("# T-1349\n\n"+"\n".join(O).replace("spawn    = 650.00 95.05 -693.00 0.00 0.00\nstart","spawn    = 650.00 95.05 -693.00 0.00 0.00\nstart"))
