"""h.py shot <name> [x0 y0 x1 y1] [scale] | <sendinput args>: the game window's picture, or one real input, no bridge."""
import sys,os,ctypes
from ctypes import wintypes
from pathlib import Path
H=Path(__file__).resolve().parent; sys.path.insert(0,str(H.parents[3]/"scripts"))
import sendinput as S
from PIL import ImageGrab
def shot(n,box=None,scale=0.4):
    h=S._game_window(); p=wintypes.POINT(0,0); S.user32.ClientToScreen(h,ctypes.byref(p)); r=wintypes.RECT(); S.user32.GetClientRect(h,ctypes.byref(r))
    im=ImageGrab.grab((p.x,p.y,p.x+r.right,p.y+r.bottom),all_screens=True); full=im.size
    if box: im=im.crop(box)
    im=im.resize((int(im.width*scale),int(im.height*scale))); out=Path(os.environ.get("SHOTS",str(H)))/(n+".jpg"); im.convert("RGB").save(out,quality=80); print(out,full)
a=sys.argv[1:]
if a[0]=="shot":
    v=[float(x) for x in a[2:]]; box=tuple(v[:4]) if len(v)>=4 else None; sc=v[-1] if len(v) in (1,5) else 0.4
    S.bring_to_front(); import time; time.sleep(0.3); shot(a[1],box,sc)
elif a[0]=="go":   # go <from x y> <to x y>, in the 0.4 picture's pixels, then a click where the game's own pointer is
    import time; f=[float(v) for v in a[1:5]]; S.bring_to_front(); dx,dy=[(f[i+2]-f[i])*2.5/1.35 for i in (0,1)]
    for k in range(20): S.mouse(round(dx*(k+1)/20)-round(dx*k/20),round(dy*(k+1)/20)-round(dy*k/20),0,S.MOUSEEVENTF_MOVE); time.sleep(0.01)
    time.sleep(0.2); S.mouse(0,0,0,S.MOUSE_DOWN_UP["left"][0]); time.sleep(0.1); S.mouse(0,0,0,S.MOUSE_DOWN_UP["left"][1])
elif a[0]=="lc":
    import time; S.bring_to_front(); S.mouse(0,0,0,S.MOUSE_DOWN_UP["left"][0]); time.sleep(float(a[1]) if len(a)>1 else 0.1); S.mouse(0,0,0,S.MOUSE_DOWN_UP["left"][1])
else: S.main(a)
