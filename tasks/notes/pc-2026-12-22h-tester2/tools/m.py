"""m.py: bridge lines from stdin; M[id]. = a module, H. = the HUD widgets; SHOT name"""
import sys,re,b
D="BepInEx_Manager OverlayPlugin._host."
out=[]
for l in sys.stdin.read().splitlines():
    l=re.sub(r"M\[(\w+)\]\.",lambda m:D+"_modules[%s]."%m[1],l.strip()); l=re.sub(r"(?<= )H\.",D+"_hud.Widgets.",l)
    out.append(l)
for c,r in b.run("\n".join(out),100):
    r=[re.sub(r"OverlayPlugin\._host\._(modules|hud\.Widgets)","~",x) for x in r if not x.startswith("ok (") and "__done" not in x and "screenshot ->" not in x]
    if c.startswith(("wait","echo","shot")): continue
    c=re.sub(r"BepInEx_Manager OverlayPlugin\._host\._modules","M",c)
    print(c[:110],"=>"," / ".join(r)[:500])
