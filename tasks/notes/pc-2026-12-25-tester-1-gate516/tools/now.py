from c3 import *
for k in range(int(sys.argv[1])):
    c=cann(); print('%.0f'%float(val(rr('get static:UnityEngine.Time time')[0])),'cave',val(rr('get %s IsInCaves'%ME)[0]),'live',len(c),'cave list',val(rr('get %s MutantControler.activeCaveCannibals.Count'%W)[0]),[p for d,p in c],flush=True)
    if k+1<int(sys.argv[1]): time.sleep(float(sys.argv[2]))
