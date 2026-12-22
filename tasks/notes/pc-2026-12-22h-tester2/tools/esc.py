from say import go
import sys
P="BepInEx_Manager OverlayPlugin._host._modules[optionmenus]"
K="static:ForestOverlay.Core.MenuRows"; O="static:ForestOverlay.Game.OptionMenus"
r=go("\n".join("get %s Sliders[%d].Spec.Key"%(O,i) for i in range(4))+f"\nget {P}._sOwner.Length")
import re
idx=[i for i,(c,l) in enumerate(x for x in r if "Spec.Key" in x[0]) if re.search("fov|field",' '.join(l),re.I)]
i=idx[0] if idx else 0; print("row",i)
go(f"""call {K} CancelTyping
call {P}._sOwner.SetValue "" {i}
call {K} KitBegin "" 95 true 6
set {K} _kitEdit.Text 90
wait 0.4
get {K} _kitEdit.Active
get {K} _kitEdit.Text
call {P}.SliderTyping
shot {sys.argv[1]}-typing
press Esc
wait 0.6
get {K} _kitEdit.Active
get static:PlayerPreferences Fov
shot {sys.argv[1]}-esc1
type MenuOptions
press Esc
wait 1
type MenuOptions
get static:UnityEngine.Time timeScale
shot {sys.argv[1]}-esc2""")
