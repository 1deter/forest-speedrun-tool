from r5 import *
import click
CAM=["player","get player_BASE Transform.position","get MainCamNew Transform.position","get static:UnityEngine.Time timeScale","get %s %s._timer.Status"%(P,M)]
def run():
    R("release all","tab close","restart r5in","waitidle 10","wait .3"); R("axis Vertical 1 2.2","wait 2.6"); print("ran:",g(M+"._timer.Status"),pos(),flush=True)
def where(n):
    r=R("shot "+n,*CAM); print(n,[ (re.search(r"\(-?[\d.]+, .*?\)",b.lines[0]) or re.search(r"= (.*)",b.lines[0])).group(0)[:60] for b in r[1:]],flush=True)
def cl(*p): click.clicks([p])
if __name__=="__main__":
    run(); where("p0"); R("tab practice","wait .6","shot p1"); shot("p0","p1"); sheet(["p0","p1"],"p.jpg",900,1)
