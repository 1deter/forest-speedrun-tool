from tl import *
t=q.bridge(["restart s-79b99e651da0","wait 1.5","shot capb-late","wait 0.2","call %s Animator.GetLayerWeight 2"%LP,"restart "+s,"wait 1.5","type PlayerHangGliderAction all"]); print(t[-700:])
h=re.search(r"(#-?\d+)  \S*[^\n]*",t[t.index("type PlayerHangGliderAction"):]).group(1)
G="%s PlayerHangGliderAction."%h
R2=["get static:UnityEngine.Time time","get %sflyingGlider"%G,"get %s FpCharacter.enforceHighDrag"%LP,"get %s FpCharacter.jumpLand"%LP,"get %s Rigidbody.velocity"%LP,"get player Transform.position"]
t=q.bridge(["call %spickupGlider"%G,"wait 0.5","tp 428 150 -4"]+(R2+["wait 0.15"])*28+["shot gl","wait 2"],60); print(re.findall(r"error[^\n]*",t)[:3])
v=re.findall(r"(?m)^\S+ = (\([^)]*\)|\S+)",t)
for i in range(0,len(v)-5,6): print(*v[i:i+6])
