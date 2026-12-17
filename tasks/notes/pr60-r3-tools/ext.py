import json,glob,sys,os,re
def one(f):
    h={};ctl=None;pl=None;hdr=None
    for l in open(f,encoding='utf-8'):
        d=json.loads(l)
        if d['type']=='heavy': h[d['reason']]=d
        if d['type']=='event' and d['what']=='control': ctl=d['detail']
    d=h.get('control+35') or list(h.values())[-1]
    by=d['census']['by_type']
    def c(n):
        v=by.get(n); 
        return v if not isinstance(v,dict) else v.get('active',v.get('n',v))
    p=h.get('control+5',d)['player'];pv=round(p['fpc']['prevVelocity'],3)
    m=re.search(r'since_plane=([\d.]+) tsl=([\d.]+)',ctl or '')
    pp=p
    return dict(f=os.path.basename(f)[16:30],trees=c('TreeHealth'),cgr=c('TheForest.Utils.CullingGridRenderer'),mut=c('mutantAI'),slots=d['greebles']['slots'],pos=[round(x,3) for x in pp['pos']][::2],pv=pv,since=m and m.group(1),tsl=m and m.group(2))
for f in sorted(glob.glob(sys.argv[1]+'/**/*.jsonl',recursive=True)):
    if 'p12-drive' in f: continue
    try: print(one(f))
    except Exception as e: print(f,'ERR',repr(e))
