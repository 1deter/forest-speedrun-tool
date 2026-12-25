"""rs.py: the round's local site with three categories and a made-up board for zz-bravo; prints the game's address, runs until killed"""
import sys,time
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\t512c"; sys.path.insert(0,W+r"\scripts")
import round_site as RS
H="version = 0\nstart = newgame\ndifficulty = any\ncreative = any\nstatus = published\nclock = control\n"
C={"e2e-new-game":"name = Test: new game (e2e)\nsrc = cat1test/val1test\nfeature bridge = allowed\nend = event cave-enter\n"+H,
   "zz-alpha":"name = ZZ Alpha\nend = event first-input\n"+H,"zz-charlie":"name = ZZ Charlie\nend = event cave-enter\n"+H,"zz-bravo":"name = ZZ Bravo\nend = event first-input\n"+H}
def board(d,view):
    now=int(time.time()*1000); n=[] if view=="mine" else [(350000+i*4321,w) for i,w in enumerate(("Foxtrot","Golf","Hotel"))]
    r=["run|%d|a-%016x|r-%016x|%d|%d|%d|green|%d|%s"%(i,0x100+i,0x4000+i,t,now-i*86400000,i,t,w) for i,(t,w) in enumerate(n,1)]
    return "forest-category-board 1\nboard|zz-bravo|%s|%s|%d|-\n%s\n"%(d or "-",view,len(r),"\n".join(r))
s=RS.Site(C,{"zz-bravo":board}); open("../../surl.txt","w").write(s.url); print(s.url,flush=True)
try:
    while not __import__("os").path.exists("../../sstop"): time.sleep(1)
finally: s.stop()
