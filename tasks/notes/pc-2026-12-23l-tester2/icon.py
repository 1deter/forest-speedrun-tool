"""icon.py: T-1551 live read of the white house icon at a new hut, by distance"""
from br import *
KEYS="_showing _type _subtype _offset _relativePosition <IsInCaves>k__BackingField <IgnoreInCaveStatus>k__BackingField <BreakGroup>k__BackingField <BreakGroupAlpha>k__BackingField <TargetPosition>k__BackingField <FinalTargetPosition>k__BackingField <GroupTargetPosition>k__BackingField <ShouldRefreshTargetPosition>k__BackingField".split()
def v(*l):
    return [(b.cmd,b.error or " / ".join(b.lines)[:170]) for b in G.run(*l,errors_ok=True)]
if __name__=="__main__":
    with Session("icon",["Shelter"]) as S:
        T=S.T; T.spread(); layout(T,{"hut":"Shelter"}); R=Rec(S,None)
        x,z,w=put(R,"hut","Shelter"); h=near("HomeIcon",x,z,12); print("HomeIcon",h)
        i=h[0][0]
        for c,r in v("get static:TheForest.Utils.LocalPlayer MainCam.fieldOfView","get static:TheForest.Buildings.World.OverlayIconManager _instance","fields %s"%i): print(c,"=>",r)
        g=re.search(r"(#-?\d+)",v("get %s HomeIcon._iconGo"%i)[0][1])
        print("iconGo",v("get %s HomeIcon._iconGo"%i,"inspect %s HomeIcon._iconGo"%i,"get %s HomeIcon._color"%i,"get %s HomeIcon.enabled"%i,"get %s HomeIcon._type"%i))
        I=i+" HomeIcon._iconGo"
        for c,r in v("get static:TheForest.PlayerPreferences ShowOverlayIcons","get static:TheForest.PlayerPreferences OverlayIconsGrouping",*["get static:TheForest.Buildings.World.OverlayIconManager _instance.%s"%k for k in("_hFovRatio","_groupingRange","_superGroupingRange","_groupingBreakRange","_superGroupingBreakRange","_groupingBreakExpandDuration","_legacy")],"get static:TheForest.Buildings.World.OverlayIconManager _hFOV"): print(c,"=>",r)
        for d in (2,5,9,15,40):
            G.run(probe("Stand",x,z-d,0),"wait 1.2"); print("== ",d,"m")
            for c,r in v("get camera Transform.position","get camera Transform.eulerAngles","get %s HomeIcon.enabled"%i,"get %s.activeSelf"%I,"get %s.transform.position"%I,"get %s.transform.localScale"%I,"get %s HomeIcon._guiTex.color"%i,"get %s HomeIcon._guiTex.pixelInset"%i,"get %s HomeIcon._guiTex.enabled"%i,"get %s HomeIcon._guiTex.texture"%i,"get %s HomeIcon.transform.position"%i,"shot icon_%d"%d): print("  ",c.split(" ",2)[-1],"=>",r)
            shots(S.f,["icon_%d"%d])
        G.run("tree %s"%i,errors_ok=True)
        print("folder",S.f); (S.f/"h.json").write_text(json.dumps([i,x,z]))
