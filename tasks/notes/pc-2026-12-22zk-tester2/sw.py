"""sw.py: Timing, 100%, Paint, Game, black boxes off in turn, with shots"""
import b,subprocess,sys
F="s-28a000000008"; D="BepInEx_Manager OverlayPlugin._host._modules"; HP="call static:RD610Hf Hp"; HIT="call static:TheForest.Utils.LocalPlayer Stats.hitFromEnemy 12"
def sh(L,pic=None,n=()):
    for c,r in b.run(L,55):
        x=" / ".join(y for y in r if not y.startswith("ok (") and "__done" not in y)
        if c.startswith(("call","get","player")) or "rror" in x: print(c[-52:],"|",x.split("returned ")[-1].split(" = ")[-1][-170:])
    if pic: subprocess.run([sys.executable,"img.py","../out/"+pic,"900"]+list(n))
def part(p):
    if p=="timing": sh("""tab close
setting features.Timing on
select %s
restart %s
waitidle 20
tp 650 95.3 -697 0
wait 1
shot e0
wait .2
setting features.Timing off
wait .4
shot e1
wait .2
setting features.Timing on
wait .5
restart %s
waitidle 20
wait .5
call %s[practicerun].ToggleReplayCamera
wait 1
call static:RD610Rep State
shot e2
setting features.Timing off
wait .5
call static:RD610Rep State
player
axis Vertical 1 .6
wait .8
player
shot e3
setting features.Timing on
wait .2"""%(F,F,F,D),"sw-timing.jpg",("e0","e1","e2","e3"))
    if p=="hundred": sh("""restart %s
waitidle 20
get %s[collectibles]._timerLinesCfg.Value
call %s[collectibles].ToggleTimerLine TOTAL
wait 2
shot h0
setting features.Collectibles off
wait .3
shot h1
setting features.Collectibles on
wait 1.5
shot h2
call static:RD610Se Run paint.undo
setting features.Paint off
call static:RD610Se Run paint.undo
call static:RD610Se Run debug.freecam
wait .5
call static:RD610Se Run debug.freecam
setting features.Views off
call static:RD610Se Run debug.freecam
setting features.Paint on
setting features.Views on
wait .2"""%(F,D,D),"sw-hundred.jpg",("h0","h1","h2"))
    if p=="game":
        L="set static:Cheats GodMode false\ntab close\nrestart %s\nwaitidle 20\nsetting game.godmode on\nsetting game.noblood on\nsetting game.nostagger on\nwait .5\n"%F
        for i,(f) in enumerate(("on","off","on")):
            L+="setting features.Game %s\nwait .4\n%s\n%s\nwait .12\nshot g%d\n%s\nwait .3\nget static:ForestOverlay.Game.DeathTools NoStagger\nget static:Cheats GodMode\n"%(f,HP,HIT,i,HP)
        L+="setting features.Game off\nwait .4\ntp 650 96 -693 0\n%s[debugview].ToggleNoclip\nwait .5\n%s\n%s\nwait .3\n%s\n%s[debugview].ToggleNoclip\nwait .5\nsetting features.Game on\nsetting game.godmode off\nsetting game.noblood off\nsetting game.nostagger off\nset static:Cheats GodMode true"%("call "+D,HP,HIT,HP,"call "+D)
        sh(L,"sw-game.jpg",("g0","g1","g2"))
    if p=="boxes": sh("""setting features.Views on
set %s[caveblockers]._hideCfg.Value true
tp 1277.6 -69.9 588 30
wait 2.5
get %s[caveblockers].HiddenOn
setting features.Views off
wait .1
get %s[caveblockers].HiddenOn
setting features.Views on
wait 1.5
get %s[caveblockers].HiddenOn
set %s[caveblockers]._hideCfg.Value false
wait 1.5
get %s[caveblockers].HiddenOn"""%((D,)*6))
for p in sys.argv[1:]: print("==",p); part(p)
