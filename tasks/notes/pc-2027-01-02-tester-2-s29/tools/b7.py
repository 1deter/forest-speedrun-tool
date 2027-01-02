a=[Image.open(r.folder/(k+n+".png")).convert("RGB") for n in("l0","l2","l5","l6") for k in("run-","re-")]; W0,H0=a[0].size
def cr_(i,c,s): return i.crop((int(c[0]-s),int(c[1]-s*.6),int(c[0]+s),int(c[1]+s*.6))).resize((400,240),Image.LANCZOS)
K=.32*W0/560; X0,Y0=W0*.34,H0*.34
C=[(265,208),(270,193),(287,182),(278,187)]; o=Image.new("RGB",(1600,960))
for k in range(4):
    for s_ in (0,1): o.paste(cr_(a[2*k+s_],(X0+C[k][0]*K,Y0+C[k][1]*K),70),(s_*400+(k%2)*800,(k//2)*240))
DK=[(205,65),(225,25),(233,5)]
for k in range(3): o.paste(cr_(a[2*k+1],(X0+DK[k][0]*K,Y0+DK[k][1]*K),80),(k*400,480)); o.paste(cr_(a[2*k],(X0+DK[k][0]*K,Y0+DK[k][1]*K),80),(k*400,720))
o.save("C:/ForestCopies/s29-b7.jpg",quality=88)
