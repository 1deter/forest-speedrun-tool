"""ld1.py <tag> [restart delay after playable | -] [spot]: title -> Slot 4 with Ld on, tight poll; optional restart"""
import b,sys,re,time
tag=sys.argv[1]; d=sys.argv[2] if len(sys.argv)>2 else "-"; sp=sys.argv[3] if len(sys.argv)>3 else ""
t=" ".join(x for _,l in b.run("type TitleScreen",30) for x in l); h=re.search(r"#-?\d+",t).group(0)
b.run("call static:RD202Ld On %s\ncall %s TitleScreen.OnLoad\nwait 1\ncall %s TitleScreen.OnSlotSelection 4"%(tag,h,h),40)
t0=time.time(); n=0
while time.time()-t0<60:
    try: s=" ".join(x for _,l in b.run("get static:TheForest.Utils.LocalPlayer Transform",20) for x in l)
    except SystemExit: continue
    if "'player'" in s: break
    time.sleep(.05)
print("player at",round(time.time()-t0,2),s[:120])
if d!="-": b.show(b.run("wait %s\ncall static:RD202Ld Note restart\nrestart %s\nwait 0.3\nshot L%s"%(d,sp,tag),60))
time.sleep(11); b.show(b.run("shot E%s\nwait 0.2\ncall static:RD202Ld Off"%tag,30))
