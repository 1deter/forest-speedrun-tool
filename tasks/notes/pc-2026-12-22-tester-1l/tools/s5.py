from wt import *
z.PRE="hl"; i="s-8e87ffda4195"; H=q.HELD
SET=["set %s FpCharacter.allowFallDamage true"%LP]
def fall(y,after=()):
    return R(["restart "+i,"wait 1.2","setting game.godmode false","set static:Cheats GodMode false","tp 428 %s -4"%y,"wait .3"]+SET+["wait .9"]+["get player Transform.position","get player Rigidbody.velocity","get %s FpCharacter.jumpLand"%LP,"get %s Stats.Health"%LP,"wait 0.05"]*24+list(after))
if __name__=="__main__":
  for y in (106,112):
      t=fall(y); jl=re.findall(r"jumpLand = (\w+)",t); print(y,"first True",jl.index("True") if "True" in jl else None,"min vy",min([float(v) for v in re.findall(r"velocity = \([-\d.]+, ([-\d.]+)",t)]),"health",re.findall(r"Health = ([\d.]+)",t)[-1])
      if "True" in jl: open("HY","w").write(str(y)); break
