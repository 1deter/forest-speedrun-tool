g.run("tp 650 95.2 -693 270","wait 2.5"); QS="static:TheForestQualitySettings"
def shad(): return [l[:120] for l in g.run("type Light 6 max=8",errors_ok=True)[0].lines][:4]
ls_=shad(); show(ls_); hs=[re.search(r"#-?\d+",l).group(0) for l in ls_ if l.strip().startswith("#")]
for lv in ("VeryHigh","UltraLow"):
    g.run("set %s UserSettings.ShadowLevel %s"%(QS,lv),"wait 1"); show(lv,[sb.value(b_) or b_.error for b_ in g.run(*["get %s Light.shadows"%h for h in hs],errors_ok=True)])
g.run("call %s Inventory.StashLeftHand"%sb.ME,"wait 0.5"); 
# Game off: god mode, no blood, no stagger ticked, then the feature off
S46=r.shared("46_switched_off"); S46.ready(r); show("first",[sb.value(b_) for b_ in g.run("setting game.godmode","setting game.noblood","setting game.nostagger","setting features.Game",errors_ok=True)]); end()
