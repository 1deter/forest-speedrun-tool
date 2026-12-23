from i5 import *
def go(px,pz,tx,ty,tz):
    d=math.hypot(tx-px,tz-pz); return ["tp %s 95.4 %s %.0f %.0f"%(px,pz,math.degrees(math.atan2(tx-px,tz-pz)),math.degrees(math.atan2(96.8-ty,d))),"wait .6"]
q(["set static:Cheats GodMode true","set static:Cheats NoEnemies true"])
r=Script("ic",S)
def st(name,*pre,after=.5): r.do(*pre); r.shot(name,after)
r.do(OFF); r.do(*go(625.6,-711,625.6,97,-713.6)); st("dry, empty hand"); st("dry, raw meat",E_%123); st("dry, hung","press Take 3",after=.8)
r.do(*go(646.65,-689,646.65,94.9,-686.4)); st("rack, empty hand",OFF); st("rack, axe",E_%80); st("rack, axe hung","press Take 3",after=1.0)
r.do(*go(656.5,-683.2,656.5,93.3,-681.8)); st("garden",OFF); st("garden, next seed","press Rotate 3"); st("garden, planted","press Take 3",after=1.0)
r.do(*go(664,-687.5,664,92.9,-686.1)); st("fire, unlit"); st("fire, E held","hold Take 1.2",after=.4); st("fire, later","wait 2",after=.8)
r.do(*go(672,-688,671.96,94.5,-686.3)); st("stand, unlit"); st("stand, lit","hold Take 1.2","wait 2.5",after=1.0); st("stand, meat",E_%123); st("stand, meat on","press Take 3",after=1.0); st("stand, pot",E_%142); st("stand, pot on","press Take 3",after=1.0)
r.do(*go(672,-690.5,671.96,94.5,-686.3)); st("stand, 4 m"); r.do("axis Horizontal 1 .3"); st("stand, stepping",after=.05)
r.go(end="tp 650 95.3 -664 0",w=170)
