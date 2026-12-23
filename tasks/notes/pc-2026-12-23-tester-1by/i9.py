from i5 import *
q(["set static:Cheats GodMode true","set static:Cheats NoEnemies true"])
def dn(t): return ['axis "Mouse Y" -1 %s'%t,"wait .6"]
r=Script("id",S)
def st(name,*pre,after=.5): r.do(*pre); r.shot(name,after)
r.do(OFF,"tp 656.5 95.4 -683.2 0 0","wait .4",*dn(.13)); r.do("get camera Transform.eulerAngles.x"); st("garden"); st("garden, next seed","press Rotate 3"); st("garden, planted","press Craft 3",after=.9)
r.do("tp 646.65 95.4 -688.6 0 0","wait .5"); st("rack, empty hand"); st("rack, hung","press Craft 3",after=1.0); st("rack, next item","press Rotate 3"); st("rack, taken","press Take 3",after=1.0)
r.do("tp 664 95.4 -688 0 0","wait .5",*dn(.06)); st("fire, unlit"); st("fire, E held","press Take 3",after=.15); st("fire, lit","wait 2.5",after=.3); st("fire, next","press Rotate 3"); st("fire, food on","press Craft 3",after=1.0)
r.do("tp 672 95.4 -688 0 0","wait .5"); st("stand"); 
for i in range(4): st("stand, next %d"%(i+1),"press Rotate 3")
st("stand, put","press Craft 3",after=1.2)
r.do('axis "Mouse X" 1 .25'); st("turning",after=.0); r.do("wait .5",'axis "Mouse X" -1 .25'); st("turned back",after=.0)
r.go(end="tp 650 95.3 -664 0",w=120)
