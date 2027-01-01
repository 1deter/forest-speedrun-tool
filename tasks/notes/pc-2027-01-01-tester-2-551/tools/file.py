import sys,collections
L=open(sys.argv[1],encoding='utf-8',errors='replace').read().splitlines()
mol={l.split('|')[1]:l for l in L if l.startswith('o|') and 'olotov' in l}
op=collections.defaultdict(list)
for l in L:
    if l.startswith('op|'): op[l.split('|')[1]].append(l)
for k,l in mol.items(): print(l[:120],'| op',len(op[k]),op[k][0][:70] if op[k] else '','->',op[k][-1][:70] if op[k] else '')
print([l[:80] for l in L if l.startswith(('oe|','os|')) and l.split('|')[1] in mol][:12])
