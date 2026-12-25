from pm import *
size(1920,1080); page('open settings keys'); B='OverlayPlugin._host._modules[settings]._frame.S'
rr('call %s %s.Step -999'%(e2e.PLUGIN,B),'call %s %s.Step 5'%(e2e.PLUGIN,B),'wait .3',errors_ok=True)
T=lambda n:[(round(i[0]),round(i[1]),r.text) for r,i in frame(n).texts() if i[1]>200]
a=T('c0'); print('stuck band',[x for x in a if x[2]=='PRACTICE AND RUNS'])
y=[x[1] for x in a if x[2]=='PRACTICE AND RUNS'][0]+6
for x in (102,752): real('click',0.2,x,y); rr('wait .5'); b=T('c%d'%x); print(x,y,'same page',a==b,[z for z in b if z not in a][:4])
shot('i6-click',960); rr('tab close',errors_ok=True)
