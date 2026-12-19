# minimal bridge client: write a batch to in.txt, collect out.txt until the end marker
import os,sys,time,random
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge"
def run(lines,timeout=120,save=None,poll=0.3):
    inp=os.path.join(D,"in.txt"); out=os.path.join(D,"out.txt")
    t0=time.time()
    while os.path.exists(inp) and time.time()-t0<10: time.sleep(0.2)
    if os.path.exists(inp): raise RuntimeError("in.txt still there")
    start=os.path.getsize(out) if os.path.exists(out) else 0
    marker="__done_%d_%d"%(os.getpid(),random.randint(0,1<<30))
    tmp=os.path.join(D,"in.tmp")
    with open(tmp,"w",encoding="utf-8") as f:
        f.write("\n".join(lines)+"\necho "+marker+"\n")
    os.replace(tmp,inp)
    end=time.time()+timeout
    carry=""
    while time.time()<end:
        if os.path.exists(out):
            size=os.path.getsize(out)
            if size<start:
                # rotated: the part before is the tail of out.old.txt
                try:
                    with open(os.path.join(D,"out.old.txt"),"rb") as fo:
                        fo.seek(start); carry+=fo.read().decode("utf-8","replace")
                except OSError: pass
                start=0
            with open(out,"rb") as f:
                f.seek(start); data=carry+f.read().decode("utf-8","replace")
            if marker in data:
                data=data.replace(marker,"")
                if save: open(save,"w",encoding="utf-8").write(data)
                return data
        time.sleep(poll)
    raise RuntimeError("timeout; in.txt exists=%s"%os.path.exists(inp))
if __name__=="__main__":
    print(run(sys.argv[1:]))
