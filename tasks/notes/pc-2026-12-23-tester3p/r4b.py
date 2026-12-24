import rp,act,b,time,threading,re
for k in range(3):
    b.run("restart s-81a000000001\nwaitidle 20\nwait .5",30); res=[]
    def poll():
        for c,r in b.run("\n".join(["get MainCamNew Transform.position","get player Transform.position"]*110),30):
            m=re.search(r"= \((.*?)\)"," ".join(r)); res.append([float(x) for x in m[1].split(",")] if m else None)
    t=threading.Thread(target=poll); act.run("hover 640 600"); t.start(); act.run("sleep .1\ndown 11\nsleep .9\nup 11"); t.join()
    out=[(round(res[i][2],2),round(res[i+1][2],2),round(res[i][0]-res[i+1][0],2)) for i in range(0,len(res)-1,2) if res[i] and res[i+1]]
    mv=[i for i in range(1,len(out)) if out[i][:2]!=out[i-1][:2]]
    if not mv: print("no move, again"); continue
    a=mv[0]; print("first change at",a,out[max(0,a-2):a+16]); print("biggest cam step",round(max(abs(out[i][0]-out[i-1][0]) for i in range(1,len(out))),2),"player",round(max(abs(out[i][1]-out[i-1][1]) for i in range(1,len(out))),2)); rp.look("t1"); break
# auto-restart on
act.run("key 41 .1\nsleep .6\nkey 3c .1\nsleep .9\nhover 200 500\nwheel -10\nsleep .4\nclick 95 620\nsleep .6\nclick 741 379\nsleep .5\nb shot t2")
