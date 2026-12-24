from n import *
m=t.log.mark(); N=[]
def s(n): go("shot "+n,q=True); N.append(n)
go("asked off",q=True); k("f2",1); k("enter",.1); s("k1"); go("asked restore",q=True)
click(160,265); s("k2"); k("esc"); s("k3"); click(1059,399); s("k4"); k("esc"); s("k5"); k("esc"); s("k6")
k("f2"); click(1770,55); s("k7")
pic(*N,cols=3,w=640); print("\n".join(notes(m)))
