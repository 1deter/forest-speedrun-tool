"""mkrun.py: run-save spots (from Slot 1) and the test categories into ../gw"""
import hashlib,os
SL=r"C:\Users\user\AppData\LocalLow\SKS\TheForest\76561197966559397\SinglePlayer\Slot%d\__RESUME__"
def state(slot):
    r=open(SL%slot,encoding="utf-8").read().strip(); return r,"ForestOverlay savestate 1\nname = zz run save\nlevel = ForestMain_v08\ndifficulty = Normal\ncreated = 2026-12-23 08:00:00\nplugin = 0.24.492\nposition = 0 0 0\ncave = 0\nstreaming = kept\nresume = %s\ndata = NOCOMPRESSIONQUJDRA==\n"%r
def spot(i,name,slot):
    r,t=state(slot); h=hashlib.sha256(r.encode()).hexdigest()
    open("../gw/%s.foseg"%i,"w",encoding="utf-8",newline="\n").write("ForestOverlay segment 1\nexported = 2026-12-23 08:00:00\nplugin   = website\n\n[segment]\nid       = %s\nname     = %s\ncategory = Website\nspawn    = 428.00 78.48 -4.00 0.00 0.00\nstart    = event first-input\nend      = event end-button\nstartstate = %s\n\n[startstate]\n%s"%(i,name,h,t)); return h
def cat(i,name,v=1,**k):
    return "[category]\nid = %s\nname = %s\nversion = %d\nstatus = published\ndifficulty = any\ncreative = any\nmultiplayer = any\n"%(i,name,v)+"".join("%s = %s\n"%(a.replace("_"," "),b) for a,b in k.items())+"antisplice = on\namber = accepted\n\n"
if __name__=="__main__":
    a=spot("s-0000000000a1","zz save one",1); b=spot("s-0000000000a2","zz save two",1)
    import sys; V=int(sys.argv[1]) if len(sys.argv)>1 else 1
    t=cat("zz-ng","ZZ new game",V,start="newgame",end="event cave-enter")
    t+=cat("zz-save","ZZ save",1,spot="s-0000000000a1",starthash=a,end="event cave-enter")
    t+=cat("zz-save-2","ZZ save",1,spot="s-0000000000a2",starthash=b,end="event cave-enter")
    t+=cat("zz-new","ZZ newer",1,spot="s-0000000000a1",starthash=a,end="event not-known-yet")
    t+=cat("zz-hund","ZZ hundred save",1,spot="s-0000000000a1",starthash=a,end="event cave-enter",requires="100-percent")
    t+=cat("zz-hundng","ZZ hundred new",1,start="newgame",end="event cave-enter",requires="100-percent")
    open("../gw/cats.txt","w",newline="\n").write(t); print("ok")
