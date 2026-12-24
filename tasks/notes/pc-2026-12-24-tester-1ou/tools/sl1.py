from p507 import *
def btn(part):
    for l in R(["type UIButton 5000 all"]).splitlines():
        if part in l and "inactive" not in l: return re.search(r"#-?\d+",l).group(0)
for part in ("Panel - Main/Button - S","Panel - SP NewGame/Continue/SubTween/Button - C"):
    h=btn(part); print(part,h)
    if h: R(["call %s GameObject.SendMessage OnClick"%h,"wait 1.5"])
S("sl",w=900)
