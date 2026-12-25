from k import *
import pathlib
sys.path.insert(0,REPO+r'\scripts')
import page_measure as M
PR='static:ForestOverlay.Core.TextProbe'; OUT=pathlib.Path('tsv'); OUT.mkdir(exist_ok=True)
def size(w,h): rr('call static:UnityEngine.Screen SetResolution %d %d false'%(w,h),'wait 2',errors_ok=True); print('window',[val(x) for x in many(['get static:UnityEngine.Screen width','get static:UnityEngine.Screen height'])])
def page(line,pic=None): 
    rr('tab close',errors_ok=True); ask(line); 
    if pic: shot(pic+'-typed')
    rr('call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),'wait 0.8',errors_ok=True)
def frame(n):
    p=OUT/(n+'.tsv'); p.unlink(missing_ok=True)
    rr('call %s Arm'%PR,'wait 0.3','call %s Save "%s"'%(PR,p.resolve().as_posix()),errors_ok=True); return M.read(p)
