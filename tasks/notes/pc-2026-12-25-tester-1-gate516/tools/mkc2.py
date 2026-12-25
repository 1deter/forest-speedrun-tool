from c3 import *
x,y,z=map(float,sys.argv[1:4]); foes(); rr('tp %s %s %s'%(x,y,z),'wait 4',errors_ok=True)
for k in range(4):
    c=show('t%d'%k)
    if len([1 for d,_ in c if d<60])>=2: break
    time.sleep(3)
print('cave',val(rr('get %s IsInCaves'%ME)[0])); shot('cave2')
