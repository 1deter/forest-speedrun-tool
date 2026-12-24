"""cell.py <x y z,...>: in the cave, a jump to places; per place the visited count, and the changing colours over 2 s"""
import sys,os; sys.path.insert(0,os.path.abspath(r"..\t\tools")); os.chdir(r"..\t\tools"); from h import *
O=r"C:/Users/user/AppData/Local/Temp/claude/s/409635819196/scratchpad/mp/"; EL="get static:UnityEngine.Time time"
def rd(f): return [tuple(map(float,l.split()[1:])) for l in open(O+f)]
def cnt(): return re.findall(r'returned "(cave[^"]*)',R(["call static:Mp1 Count"]))
def fade(label,cmds,n=36,gap=.08):
    a0=cnt(); L=["call static:Mp1 Dump %sc_a.txt"%O]+list(cmds)
    for i in range(n): L+=[EL,"call static:Mp1 Dump %sc_%d.txt"%(O,i),"wait %s"%gap]
    t=R(L,60); ts=[float(v) for v in re.findall(r"time = ([\d.]+)",t)]; a=rd("c_a.txt"); fr=[rd("c_%d.txt"%i) for i in range(n)]
    ch=[k for k in range(len(a)) if max(abs(p-q) for p,q in zip(a[k],fr[-1][k]))>.02]; print("==",label,a0,"->",cnt(),"corners changed",len(ch),re.findall(r"IsInCaves = (\w+)",R(["get static:TheForest.Utils.LocalPlayer IsInCaves"])))
    for k in ch[:3]:
        s=[(round(ts[i]-ts[0],2),tuple(round(v,2) for v in fr[i][k])) for i in range(n)]; o=[s[0]]+[y for x,y in zip(s,s[1:]) if y[1]!=x[1]]; print("   corner",k,"from",a[k]," ".join("%s:%s"%(t_,v[3] if a[k][3]!=fr[-1][k][3] else v) for t_,v in o[:24]))
    return ch
if __name__=="__main__":
    R(["tp 598.94 69.11 940.89 104","wait 4","axis Vertical 1 2.5","wait 2.7","press Take","wait 9"]); print("in",cnt(),P())
    for i,p in enumerate(sys.argv[1:]): fade(p,["tp "+p]); 
    key("32"); time.sleep(1.8); S("cellmap",None,800,.05); key("32")
