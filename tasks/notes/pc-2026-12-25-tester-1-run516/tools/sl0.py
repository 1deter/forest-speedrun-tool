from sl import *
R.window(1920,1080); R._undo=[]
print('keys',keys())
b=rr('fields static:PlayerPreferences',errors_ok=True)[0]; json.dump(b.lines,open('sl/prefs0.json','w')); print([l.strip() for l in b.lines if re.search('Fov|Bright|Contrast|Gamma|Volume|Sens|Smooth|Opac',l,re.I)])
s=None
for p in M.TABS:
    page(p); s=state(); print(p,s['page'],[ (round(t['x0']),round(t['x1']),round(t['y']),t['num'] and (t['num'][0],[round(q) for q in t['num'][1]]),t['lab'] and (t['lab'][0],round(t['lab'][1][0]))) for t in bars(p)])
print(s); json.dump(s,open('sl/start.json','w'))
sheet('sl0','../sl/bars-display','../sl/bars-controls','../sl/bars-gameplay','../sl/bars-graphics') if 0 else None
from PIL import Image
im=[Image.open(FO/('bars-%s.png'%p)).convert('RGB').resize((960,540)) for p in M.TABS]; o=Image.new('RGB',(1920,1080)); [o.paste(q,((k%2)*960,(k//2)*540)) for k,q in enumerate(im)]; o.save('shots/sl0.jpg',quality=85)
