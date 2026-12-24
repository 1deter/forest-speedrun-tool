from cl import *
def rows(line):
    o(); t(line); n=int(re.search(r"= (\d+)",R(["get %s.Rows.Count"%S_])).group(1))
    r=re.findall(r'Label = "(.*?)"',R(["get %s.Rows[%d].Label"%(S_,i) for i in range(n)])); x(); return r,r
if __name__=="__main__":
    r,v=rows("set "); print(len(r),"dups",[a for a in set(r) if r.count(a)>1]); print(", ".join("%s=%s"%(a,b) for a,b in zip(r,v)))
    run('open "edit hud"',wait=1,n="h5"); key(ESC); time.sleep(.5); print("menu",OPEN(),OP()); 
    if OPEN()=="True": key(ESC); time.sleep(.4); print("menu",OPEN())
    LG()
