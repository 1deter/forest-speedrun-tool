"""mk.py <name> <pre-command>... : base spot restart, pre commands, capture, new spot with that start state -> id"""
import sys,re,os,shutil; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
ST=os.path.join(os.path.dirname(q.DIR),"savestates")
def mk(name,pre,base="s-ccc913b05e0d"):
    n0=name; k=1
    while os.path.exists(os.path.join(ST,name+".fosave")): k+=1; name="%s-%d"%(n0,k)
    t=q.bridge((["restart "+base,"wait 3"] if base else [])+pre+["capture "+name,"newspot "+name],200)
    i=re.search(r"^(s-[0-9a-f]{12})\s*$",t,re.M).group(1)
    shutil.copy(os.path.join(ST,name+".fosave"),os.path.join(ST,"segments",i+".fosave")); return i
if __name__=="__main__": print(mk(sys.argv[1],sys.argv[2:]))
