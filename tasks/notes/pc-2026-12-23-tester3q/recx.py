"""recx.py: rec(name, lines): runs lines from the x1 meadow spot, finds the new run file, keeps it as runs/<name>.run"""
import wp,glob,shutil,time,os
R=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\runs"; S="s-51a000000003"
def rec(name,L,spot=S,pre=(),timeout=110):
    old=set(glob.glob(R+r"\**\*.run*",recursive=True))
    r=wp.go("\n".join(["set static:Cheats GodMode true","W.Rain off"]+list(pre)+["restart "+spot,"waitidle 30","wait 3"]+L),timeout,True)
    time.sleep(1.5); f=sorted(set(glob.glob(R+r"\**\*.run*",recursive=True))-old,key=os.path.basename)
    if f: shutil.copy(f[-1],r"C:\ForestCopies\x3\runs\%s.run"%name+(".fpk" if f[-1].endswith(".fpk") else ""))
    print(name,"run",[os.path.basename(x) for x in f]); return r
def show(r,keys=("Wx","Info","Sky","Brief","St","View","Cost")):
    for c,t in r:
        w=c.split()
        if any(k==x for k in keys for x in w) or "rror" in t: print(" ".join(w[1:])[-24:],"=>",t[:900])
