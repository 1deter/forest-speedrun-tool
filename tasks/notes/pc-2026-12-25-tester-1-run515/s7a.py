from q import *
T=sys.argv[1]; god(); go_flat(); logs(0); logs(2); rr('wait 1.5'); st('s7-%s-carry'%T); json.dump([items(),sha(),ground()],open('s7-%s.json'%T,'w'))
print('save',[(x.error or x.lines[-1:]) for x in rr(SAVE,'wait 1.5',errors_ok=True)]); shot('s7-%s-menu'%T)
sys.path.insert(0,r'C:\Users\user\AppData\Local\Temp\claude\s\006612269868\scratchpad\t\tools'); from h import click
click(1555,672); time.sleep(1.2); shot('s7-%s-click'%T); time.sleep(5); shot('s7-%s-after'%T); h=json.load(open('s7-%s.json'%T))[1]; h1=sha(); print('files changed',[k for k in h1 if h.get(k)!=h1[k]]); print('logs',loghands()); sheet('s7a-'+T,*['s7-%s-%s'%(T,x) for x in('carry','menu','click','after')])
