# The first try asked GitHub itself: the practice file's download has an address of its own (_packFetch), and the switch started the MAIN install.
# Now that address is set and read back, and what is served is no plugin at all: the download can only fail.
# T-2198 8, T-2199 8 (ENTER in the switch box): the run file alone; the practice file's download is slow and its hash is another file's, so the switch ends by itself and nothing is started again
import re,time
from PIL import Image
g=r.g; m=r.shared("pages"); U=lambda q: g.get(e2e.PLUGIN,g.mod("update")+"."+q).strip('"'); PO=lambda: g.get(e2e.PLUGIN,g.mod("mainwindow")+".PanelOpen")
K=lambda c,w_=.5: (r.real("key",0,c,.06),g.run("wait %g"%w_))
h42=P.load_file(e2e.ROOT/"tests"/"rounds"/"42_updates.py","r42h")
from pathlib import Path; pk=Path('./bin/Dev/net35/ForestOverlay.Practice.dll'); show(pk,e2e.expected_version())
r.releases=h42.Releases({h42.RUN:(e2e.GAME_ROOT/"BepInEx"/"plugins"/h42.RUN).read_bytes(),h42.PACK:b'no plugin '*160000}); R=r.releases
h42.to(r,R.base); g.run('set %s %s._packFetch.BaseOverride %s'%(e2e.PLUGIN,g.mod('update'),R.base)); safe=U('_packFetch.BaseOverride')==R.base; show('the download asks',U('_packFetch.BaseOverride'),safe); r.window(*m.BIG); R.offer(e2e.expected_version(),h42.OK,pack_seconds=14.0,wrong=True)
m.typed(r,"tool practice"); g.run("wait 0.5"); r.shot("sw-1"); show("box",U("_confirmSwitch"),U("_boxTitle.text"),U("_boxGo.text"),"download",U("_boxDownload"))
if safe and U("_boxDownload")=="True":
    mk=r.mark(); K("1c",.8); show("ENTER: switching",U("_switching"),"downloading",U("_downloading"),U("_percentShown")); r.shot("sw-2")
    m.typed(r,"update"); r.shot("sw-3"); a=U("_percentShown"); g.run("wait 1.5"); show("after / update: switching",U("_switching"),a,"->",U("_percentShown"))
    r.until("the switch to end",lambda: U("_switching")=="False",40); g.run("wait 0.5"); r.shot("sw-4"); show("end",U("_switchErrorText.text"),"box",U("_confirmSwitch"),[q[21:190] for q in r.said(mk).splitlines() if re.search("Update|switch|Command",q) and "Bridge" not in q and "BepInEx_M" not in q][:10],R.asked)
