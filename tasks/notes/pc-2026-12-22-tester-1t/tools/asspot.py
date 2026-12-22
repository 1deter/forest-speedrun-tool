"""asspot.py <id> <run file> [base spot file]: a run as the only run of its own new spot, so WATCH can only play that one"""
import sys,os,re,shutil
import quick as q
D=os.path.dirname(q.DIR)
def asspot(i,f,base="zz-bm.txt",old="zzbm"):
    b=open(os.path.join("..","keep",base)).read(); open(os.path.join(D,"segments","zz-%s.txt"%i),"w").write(b.replace(old,i).replace("zz bombs","zz "+i))
    r=os.path.join(D,"runs",i); os.makedirs(r,exist_ok=True); t=open(f,encoding="utf-8",newline="").read(); open(os.path.join(r,os.path.basename(f)),"w",encoding="utf-8",newline="").write(t.replace(old,i))
    q.bridge(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"])
if __name__=="__main__": asspot(*sys.argv[1:])
