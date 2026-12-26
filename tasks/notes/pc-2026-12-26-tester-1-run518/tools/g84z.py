# step 4, second half: nothing alive in the cave before WATCH, surface start, ESC, out on foot <out> s after ESC. g84z.py <out> <esc>
from g9in import *
out,d=float(sys.argv[1]),sys.argv[2]; tag='g84z-%d'%out; S=startset('e2e-g-cld')
rs('e2e-g-ax3',2); go_in(); time.sleep(31); L=Log2(); it=items(); b=look('before',start=S); T=esc_watch('e2e-g-cld',d,L); at=At(T); at(4); look('+4',b,None,S,tag+'-in'); at(out-3); look('in end',b,None,S)
at(out); go_out(284); at=At(time.time()); at(2); look('out +2',None,None,S); at(10); look('out +10',None,None,S,tag+'-out'); print('  bag',idiff(it,items())); logs_(L); sheet(tag,tag+'-in',tag+'-out',w=640)
