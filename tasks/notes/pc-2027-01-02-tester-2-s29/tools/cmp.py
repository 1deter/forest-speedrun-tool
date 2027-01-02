import sys,math,glob
R=sys.argv[1]
def rd(f): return [l.rstrip("\n").split("|") for l in open(f,encoding="utf-8",errors="replace") if l.count("|")>6]
for k,s in (("WallDoorway","used"),("WallDoorway","after"),("RaftEx","built"),("RaftEx","used"),("Raft","used"),("WallDefensiveGate","used"),("TrapSpikedWall","built"),("WallEx","built"),("WallEx","used"),("FirePlace","built"),("Decoration_WallPlantPot","after")):
    a=rd("%s/%s.run.%s.txt"%(R,k,s)); b=rd("%s/%s.now.%s.txt"%(R,k,s)); print("==",k,s,len(a),len(b))
    def match(x,Y):
        try: p=[float(v) for v in x[4:11]]
        except: return None
        best=None
        for y in Y:
            if y[1]!=x[1] or y[0]!=x[0]: continue
            try: q=[float(v) for v in y[4:11]]
            except: continue
            d=math.dist(p[:3],q[:3]); dot=min(1,abs(sum(u*w for u,w in zip(p[3:],q[3:])))); an=2*math.degrees(math.acos(dot))
            if best is None or d+an/20<best[0]+best[1]/20: best=(round(d,3),round(an,2))
        return best
    for x in a:
        m=match(x,b)
        if m is None or m[0]>0.1 or m[1]>1.5: print("  run only/off",m,"|".join(x)[:170])
