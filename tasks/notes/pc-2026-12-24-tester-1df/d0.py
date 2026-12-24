"""d0.py: three throwaway spots, DELETE's page shown (bridge only)"""
from b import *
PR=M%"practice"
R(["wait .5"]); RES(1920,1080)
for i,n in enumerate(("Type one","Type two","Type three")): print(R(["tp %d 95.05 -680 0"%(640+i*4),"wait .4","newspot "+n])[-90:])
print(spots()); i=[l for l in spots() if "two'" in l][0].split()[0]
B("edit Type two"); shut(); R(["wait .3"]); sh("d0"); print(P())
