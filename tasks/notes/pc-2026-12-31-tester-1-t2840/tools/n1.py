W="e2e-clubA"
out=s.film(r,W,[(8,("wait 0.1",),"end")],state=None); P1=out["place"]; show("film",P1,out["said"])
N1=burnkill(); C1=drops(N1); show("drops",[(k,pos(k)) for k in C1])
# which renderers a club has, and whether they are on: read live and in the replay
def ren(h): return rd("get %s MeshRenderer.enabled"%h,"get %s GameObject.activeInHierarchy"%h)
