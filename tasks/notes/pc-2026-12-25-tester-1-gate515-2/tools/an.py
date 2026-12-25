import sys,glob,re,pathlib; sys.path.insert(0,r'C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\gate515-t1\scripts')
import page_measure as M
def go(tag,verbose=False):
    own={}; bad=[]; prev=None; bare=[]; same=0; fs=sorted(glob.glob('tsv/'+tag+'-[0-9]*.tsv')); fs.sort(key=lambda p:int(re.search(r'-(\d+)\.tsv',p)[1])); lines=[]
    for i,p in enumerate(fs):
        f=M.read(pathlib.Path(p)); W,H=f.w,f.h; nm=pathlib.Path(p).stem; cols={}
        it=[(r,k) for r,k in f.texts() if r.anchor=='l' and k[1]>165*H/768 and k[1]<0.9*H]
        for r,k in it: cols.setdefault(round(r.field[0]/(W/8)),[]).append((k[1],r.text,k[1]+k[3],r))
        pos=[(round(k[0]),round(k[1]),r.text) for r,k in f.texts()]
        if pos==prev: same+=1; continue
        if same: bad.append((nm,'%d notches before it changed nothing'%same)); same=0
        prev=pos
        for c in sorted(cols):
            v=sorted(cols[c],key=lambda x:x[0]); cur=None; n=0; seq=[]
            for y,t,y2,r in v:
                if t.isupper() and len(t)>2:
                    if seq and not seq[-1][1]: bad.append((nm,'band alone',cur))
                    cur=t; seq.append([t,0])
                elif cur is None: bad.append((nm,'no title over',t)); seq.append(['-',1])
                else:
                    if own.setdefault((c,t),cur)!=cur: bad.append((nm,t,'under',cur,'was',own[(c,t)]))
                    seq[-1][1]+=1
            if not seq[-1][1]: bad.append((nm,'ends on a title alone',cur))
            r=v[-1][3]; bare.append((round((r.clip[1]+r.clip[3]-v[-1][2])*1080/H),nm,c))
            lines.append(nm+' c%d '%c+' / '.join('%s %d'%tuple(s) for s in seq))
        ct=M.cut(f)
        if ct: bad.append((nm,'cut',ct[:2]))
    if verbose: print('\n'.join(lines))
    print('==',tag,len(fs),'frames, unchanged at the end',same,'| most bare ground below the last row (1080 px)',sorted(bare)[-3:],'| least',min(bare)[0]); print('  BAD',bad or 'none')
for a in sys.argv[1:]: go(a)
