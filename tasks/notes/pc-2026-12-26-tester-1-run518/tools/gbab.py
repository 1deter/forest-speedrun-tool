# babies before WATCH and after ESC, cave player, surface start; tries RESTARTs until some babies are there. gbab.py <esc>
from g9in import *
S=startset('e2e-g-cld')
for k in range(6):
    foes(); rs('e2e-g-ax3',2); n=len(live('activeBabies')); print('restart',k,'babies',n,flush=True)
    if n: break
go_in(); time.sleep(5); L=Log2(); b0=live('activeBabies'); look('before'); print('  babies at',list(b0.values())[:4]); T=esc_watch('e2e-g-cld',sys.argv[1],L); at=At(T); at(4); look('+4'); at(12); look('+12'); b=live('activeBabies'); print('  babies at',list(b.values())[:4])
logs_(L)
