from lab import *
o=[]
for sid in ('e2e-g-suit','e2e-g-arm')*3:
    rr('restart e2e-g-ax3','wait 2.5',errors_ok=True); go_flat(); time.sleep(2.6); l=e2e.Log(); m=l.mark(); watch(sid); time.sleep(2.7)
    t=[x for x in l.since(m).splitlines() if 'Spikes:' in x and 'Bridge #' not in x]; v=[int(x) for x in re.findall(r'(\d+) ms \(frame',t[-1])] if t else []; o.append((sid,max(v) if v else None,len(v))); leave()
print('WORST',o)
