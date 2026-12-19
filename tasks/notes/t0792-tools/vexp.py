# vanilla-style New Game through the title's own calls, aimed at a site by the clock; every-frame Random reads
import os,sys,time,json,glob,re,importlib.util
import br
from exp import CYCLE,path,final,SD
spec=importlib.util.spec_from_file_location("pd",r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\agent-a293f9e6cf6347379\scripts\parity-drive.py"); pd=importlib.util.module_from_spec(spec); spec.loader.exec_module(pd)
def go(tag,n,site,lead,late=(),nread=5400,wait_s=3.3,presses=160):
    path(tag,n)
    T="TitleSceneMain/TitleScreen TitleScreen."
    br.run(["call "+T+"OnSinglePlayer"],timeout=30)
    now=time.time()
    target=pd.next_second_for_site(site,int(now+lead+2.5)+1)
    click=target-lead            # plane begins at target (+-0.5 allowed; aim at the middle)
    lines=["call "+T+"OnNewNormalGame","wait %.2f"%wait_s]+list(late)+["press Jump 1"]*presses+list(late)+CYCLE*(nread//15)
    inp=os.path.join(br.D,"in.txt")
    # write so that the pickup (poll every 0.2 s) lands near `click`
    while time.time()<click-0.12: time.sleep(0.005)
    t_write=time.time()
    import threading
    res={}
    def runit(): res["out"]=br.run(lines,timeout=300,save="%s-%d.out"%(tag,n))
    th=threading.Thread(target=runit); th.start()
    t_pick=None
    t0=time.time()
    while time.time()-t0<5:
        if not os.path.exists(inp) and time.time()-t_write>0.02: t_pick=time.time(); break
        time.sleep(0.003)
    th.join()
    time.sleep(3)
    st=open(os.path.join(SD,"state.txt"),encoding="utf-8").read()
    f=re.search(r"file=(\S+)",st)
    info={"target":target,"t_write":t_write,"t_pick":t_pick}
    if f:
        for line in open(os.path.join(SD,"tool",f.group(1)),encoding="utf-8"):
            if '"what"' in line[:40]:
                d=json.loads(line)
                if d["what"] in("planecrash","control"): info[d["what"]]=d["detail"]
        m=re.search(r"utc=(\S+)",info.get("planecrash",""))
        if m:
            import datetime
            s=m.group(1).rstrip("Z"); frac=s.split(".")[1] if "." in s else "0"
            dt=datetime.datetime.strptime(s.split(".")[0],"%Y-%m-%dT%H:%M:%S").replace(tzinfo=datetime.timezone.utc).timestamp()+float("0."+frac)
            info["plane_utc"]=dt; info["lead"]=dt-(t_pick or t_write)
    print(json.dumps(info))
    print(st.replace("\n"," "))
    final(tag,n)
if __name__=="__main__":
    cap=[a for a in sys.argv[5:] if a.startswith("set ")]
    go(sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),float(sys.argv[4]),late=cap,nread=1650 if cap else 5400,presses=24 if cap else 160)
