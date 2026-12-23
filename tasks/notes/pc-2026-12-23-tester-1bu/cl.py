"""cl.py: the typed command line. o() open, x() close, t(text) type, e() Enter, T() its text, C(n) picture of the bar, run(line) = open, type, Enter, log + notice"""
from t import *
from h import _mine,_u,_w
CM=MD%"commandline"; S_=CM+"._s"
_B=dict(zip("1234567890-=","02 03 04 05 06 07 08 09 0A 0B 0C 0D".split())); _B.update(zip("qwertyuiop[]","10 11 12 13 14 15 16 17 18 19 1A 1B".split())); _B.update(zip("asdfghjkl;'`","1E 1F 20 21 22 23 24 25 26 27 28 29".split())); _B.update(zip("zxcvbnm,./","2C 2D 2E 2F 30 31 32 33 34 35".split())); _B.update({" ":"39"})
_H=dict(zip('!@#$%^&*()_+{}:"~<>?',"1234567890-=[];'`,./"))
def t(s):
    front()
    for c in s:
        sh=c in _H or c.isupper(); k=_B[_H.get(c,c.lower())]
        if sh: dn("2A")
        dn(k); time.sleep(.008); up(k)
        if sh: up("2A")
        time.sleep(.008)
    time.sleep(.08)
OP=lambda: "rue" in G(CM+".PanelOpen")
T=lambda: G(S_+".Edit.Text")
def o():
    if not OP(): key("35"); time.sleep(.25)
def x():
    for _ in range(4):
        if not OP(): return
        key(ESC); time.sleep(.1)
def e(shift=False):
    if shift: dn("2A"); key(ENT); up("2A")
    else: key(ENT)
    time.sleep(.25)
def C(n,h=640,w=700): S(n,crop=(520,150,1400,150+h),w=w,wait=.1)
def N(n,w=700): S(n,w=w,wait=.05)
def run(line,n=None,wait=.35,pat=""):
    p=pos(); o(); t(line)
    if n: C(n+"a")
    e(); time.sleep(wait)
    if n: N(n+"b")
    print(">",line,"| open",OP(),flush=True)
T0=pos()
def LG(pat=""):
    """everything the command line logged since the last LG (the log is written every 2 s)"""
    global T0
    time.sleep(2.2); print("LOG",L(T0,r"Command line: (?!opened)|xception|Error|UiMode: Esc"+("|"+pat if pat else ""),60,330)); T0=pos()
def jo(ns,o_="j",cols=3,w=430):
    ims=[Image.open(SH+"/%s.jpg"%n) for n in ns]; hs=[i.height*w//i.width for i in ims]; rows=[max(hs[k:k+cols]) for k in range(0,len(hs),cols)]
    im=Image.new("RGB",(cols*w,sum(rows)),(60,0,60))
    for k,a in enumerate(ims): im.paste(a.resize((w,hs[k])),((k%cols)*w,sum(rows[:k//cols])))
    im.save(SH+"/%s.jpg"%o_,quality=80)
import subprocess
def ps(c,i=None): return subprocess.run(["powershell","-NoProfile","-Command","[Console]::InputEncoding=[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false);"+c],input=i.encode("utf-8") if i is not None else None,capture_output=True).stdout.decode("utf-8","replace")
def gc(): return ps("[Console]::Out.Write((Get-Clipboard -Raw))")
def sc(s): ps("Set-Clipboard -Value ([Console]::In.ReadToEnd())",s)
def ctl(k,h=.05): dn("1D"); key(k,h); up("1D"); time.sleep(.08)
_run0=run
def run(line,n=None,wait=.35,pat="",keep=False):
    _run0(line,n,wait,pat)
    if not keep and OP(): print("   refused:",re.sub(r"\s+"," "," ".join(re.findall(r'Text = "(.*?)"',R(["get %s.Hint[%d].Text"%(S_,i) for i in range(3)]))))); x()

from PIL import ImageGrab
def GR(w=300):
    """the game window's own picture, straight off the screen (the game has the focus)"""
    for _ in range(20):
        i=_mine()
        if i and i[4]-i[2]>400: break
        time.sleep(.1)
    im=ImageGrab.grab((i[2],i[3],i[4],i[5]),all_screens=True); return im.resize((w,im.height*w//im.width))
