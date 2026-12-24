from n import *
m=t.log.mark(); N=[]
def s(n): go("shot "+n,q=True); N.append(n)
click(300,153); s("m1"); k("esc"); s("m2"); k("esc"); s("m3"); k("esc"); s("m4")
go(*typ("watch T57 run"),"wait 2.5",q=True); k("f2",1); s("m5"); k("esc"); s("m6"); k("esc",1); s("m7")
k("f5"); s("m8"); go(*typ("do show or hide hud"),q=True); s("m9")
print(G.get(P,"OverlayPlugin._host._modules[practicerun]._camOn")); pic(*N,cols=3,w=640); print("\n".join(notes(m)))
