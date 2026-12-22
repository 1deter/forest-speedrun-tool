"""ww.py <n>: WATCH started during the first-move wait, n times; the log lines of each"""
import wp,quick,os,re,sys
n=int(sys.argv[1]); S="s-51a000000003"; P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]."
D=[0.8,1.5,2.3,3,4]
for i in range(n):
    pos=os.path.getsize(quick.LOG); w=D[i%5]
    r=wp.go("\n".join(["select "+S,"restart "+S,"waitidle 30","wait %s"%w,"get %s_restartHold.Holding"%P,"get static:UnityEngine.Time timeScale","R.Watch C:/ForestCopies/x3/runs/ww.run "+S,"wait 2.5","R.State"]+(["shot ww%d"%i] if i in(0,4) else [])+["R.Stop","wait 1","get static:UnityEngine.Time timeScale"]),60,True)
    L=open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines()
    bad=[l for l in L if re.search(r"xception|\[Error|\[Warn",l) and "destination host" not in l]
    print(i+1,"wait",w,"|"," | ".join(t.split("= ")[-1][:150] for c,t in r if "get" in c or "State" in c or "Watch" in c),"| bad lines",len(bad),flush=True)
    for l in bad[:4]:
        k=L.index(l); print("   ",*[x[:260] for x in L[k:k+7]],sep="\n    ")
