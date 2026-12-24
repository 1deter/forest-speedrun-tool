import sys; src=open("rb7.py").read().split('L=Tail()')[0]; exec(src); from bur import bdl
Z.watch(); Z.seek(17.5); Z.play(); until(20.5); Z.esc(); t0=time.time()
def ids(): return sorted(re.findall(r"\((-?[\d.]+, -?[\d.]+, -?[\d.]+)\)","\n".join(R_("type LOD_Bush 60 all")[0].lines)))
a=ids(); h=Z.slot(); R_(*Z.save_lines(h),timeout=30); Z.saved(t0-2); look("aftersave")
e2e.to_title(t); e2e.load_slot(t,5); fdll(); bdl(); cheats(); R_("tp 729.1 86.8 -663.8 0","wait 2"); look("reload"); b=ids(); print("bushes within 60 m",len(a),len(b),len(set(a)&set(b)))
