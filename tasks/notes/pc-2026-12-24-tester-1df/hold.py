from b import *
def hold(c,s):
    """a key held as a keyboard does: down, after .4 s repeated every 33 ms, up"""
    dn(c); t=time.time(); time.sleep(.4)
    while time.time()-t<s: I.key(int(c,16),False); time.sleep(.033)
    up(c); time.sleep(.2)
PR=M%"practice"
def st(l): print("%-34s line %s menu %s spots %s"%(l,G(CLM+".PanelOpen"),OPEN(),[re.search(r"'([^']*)'",x).group(1) for x in spots()]))
