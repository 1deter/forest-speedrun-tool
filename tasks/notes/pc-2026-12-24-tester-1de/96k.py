from b import *
import ctypes
u=ctypes.windll.user32; NL=lambda: u.GetKeyState(0x90)&1
def nl(on):
    if NL()!=on: key("45",.06); time.sleep(.2)
    print("num lock",NL())
if "prep" in sys.argv:
    p=pos(); print([l for l in spots("")][:12]); B('rebind abort run "keypad 5"'); shut(); said(p,"ommand line|ebound|Keys:")
else:
    i=[l for l in spots("") if "t28 flat" in l or "zzn" in l][0].split()[0]; p=pos(); w=NL(); front(); cmd('rebind abort run "keypad 5"'); said(p,'ommand line: (ran|not)|ebound'); p=pos()
    try:
        for on in (0,1):
            nl(on); R(["restart "+i,"wait .4","axis Vertical 1 1.6","wait .3"]); sh("k%da"%on); key("4C",.08); time.sleep(.5); sh("k%db"%on); print("on" if on else "off","\n".join(log(p,r"Run '|bort"))); p=pos()
    finally: nl(w)
    sheet("K",c=2,w=640)
