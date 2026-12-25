from k import *
god(); T='c-5'
def full(sid): 
    b=rr('restore %s-src load'%sid,'wait 4',timeout=60,errors_ok=True); print('Full',sid,(b[0].error or b[0].lines[-1:]),flush=True); god()
for w in (sys.argv[1:] if __name__=="__main__" else []):
    if w=='2to0': rs('e2e-g-log2',2.5); full('e2e-g-ax3')
    if w=='0to2': rs('e2e-g-ax3',2.5); full('e2e-g-log2')
    if w=='swim': rs('e2e-g-ax3',2.5); rr('tp 620 40.5 -150 270','wait 3',errors_ok=True); print('swimming',val(rr('get %s FpCharacter.swimming'%ME)[0])); full('e2e-g-log2')
    st(T+'-'+w)
