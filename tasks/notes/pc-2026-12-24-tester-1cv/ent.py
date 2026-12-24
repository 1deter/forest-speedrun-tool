"""ent.py <label> <n>: n entries, only the frames of 3 s after the door; ~17 s each"""
import sys; sys.path.insert(0,r"../mp"); from br import *
for i in range(int(sys.argv[2])):
    bridge(["tp 598.94 69.11 940.89 104","wait 5"]); pos=log_size()
    b=blocks(bridge([SPK,"axis Vertical 1 2.5","wait 2.7",FR,"press Take","wait 4",SPK,"axis Vertical -1 1.5","wait 1.7","press Take","wait 3"])); f0=[num(x[1]) for x in b if x[0]==FR][0]
    time.sleep(1.5); sp=log_since(pos,"Spikes: ")[-1]
    print(sys.argv[1],i,", ".join("%+d:%s"%(int(q)-f0,m) for m,q in re.findall(r"(\d+) ms \(frame (\d+)\)",sp)),"|",[re.sub(r"^\[\w+\s*:\s*\w+\] ","",l)[:120] for l in log_since(pos,r"Performance: |xception")],flush=True)
    open('door_%s_%d.txt'%(sys.argv[1],i),'w',encoding='utf-8').write(open(LOG,'rb').read()[pos:].decode('utf-8','replace'))
