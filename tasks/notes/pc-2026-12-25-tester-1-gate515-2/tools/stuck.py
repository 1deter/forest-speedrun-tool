from pm import *
import hashlib
CFG=r'C:\ForestCopies\2\BepInEx\config\com.deter.forestoverlay.cfg'
h=lambda:hashlib.sha1(open(CFG,'rb').read()).hexdigest()
size(1024,768); page('open settings keys'); B='OverlayPlugin._host._modules[settings]._frame.S'
T=lambda n:[(round(k[0]),round(k[1]),r.text) for r,k in frame(n).texts() if k[1]>165]
h0=h()
for steps,band in ((5,'PRACTICE AND RUNS'),(34,None)):
    rr('call %s %s.Step -999'%(e2e.PLUGIN,B),'call %s %s.Step %d'%(e2e.PLUGIN,B,steps),'wait .3',errors_ok=True); a=T('s0')
    t=[x for x in a if x[2].isupper() and x[0]<90 and x[1]<200][0]; y=t[1]+5; print('stuck title',t)
    for x in (76,530):
        real('click',0.1,x,y); rr('wait .4'); b=T('s%d'%x); print('  click',x,y,'page the same',a==b,[z for z in b if z not in a][:4]); shot('stuck-%d-%d'%(steps,x),700)
        real('key',0.1,'25','0.06'); rr('wait .3'); c=T('s%dk'%x); print('  then K pressed: page the same',a==c,[z for z in c if z not in a][:4])
print('settings file the same',h()==h0)
sheet('stuck',*['stuck-%d-%d'%(s,x) for s in(5,34) for x in(76,530)],w=700)
