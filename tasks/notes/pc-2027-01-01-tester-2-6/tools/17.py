# T-1670 watched as the first thing after a new start
SID="e2e-6-pause"; out=S.known(r,SID); o=R28.options(r); N=("list","options","drag1","drag2","drag3","dragged","graphics","shut")
OWN=["get %s %s"%(o.PREFS,f) for f in ("Fov","Volume","MusicVolume","MouseSensitivityX","Brightness","GammaWorldAndDay","Contrast")]+["get static:UnityEngine.AudioListener volume","get static:UnityEngine.Time timeScale","get %s"%R28.LENS]
rd=lambda: [S.value(b_) if not b_.error else "-" for b_ in g.run(*OWN,errors_ok=True)]
a=rd(); mk=S.show(r,SID); S.beside(r,out,N,"the runner's pause menu, the slider moving, GRAPHICS, back",tag="new")
t=out["at"]["drag1"]["t"]
for i,z in enumerate((-1.5,0.7,2.2)): g.run(*S.stand(r,t+z)); r.shot("sl%d"%i)
for v in ("ThirdPerson","Free"): S.view(r,v); g.run(*S.stand(r,out["at"]["list"]["t"])); r.shot("no-"+v)
S.view(r,"FirstPerson"); g.run(*S.stand(r,out["at"]["graphics"]["t"]),"call static:ForestOverlay.Game.FrameTimer Spikes","wait 3"); show("longest frame paused on GRAPHICS",S.longest(r))
g.run(*S.stand(r,out["at"]["list"]["t"])); S.lib(r).leave(r); r.shot("left"); z=rd(); show("own values same",a==z,[(OWN[i][-20:],a[i],z[i]) for i in range(len(a)) if a[i]!=z[i]],"read",sum(v not in("-",None) for v in a))
K("01",1.2); show("own menu",S.lib(r).paused_menu(r)); r.shot("own-esc"); r.real("click",0.1,216,547); g.run("wait 1.2"); r.shot("own-options"); o.shut(r)
for l in r.said(mk).splitlines():
    if re.search(r"Replay cards:|Replay pause menu:|were not found|Can't remove|Replay camera: on|Exception|\[Error",l): show(l.split("] ",1)[-1][:330])
