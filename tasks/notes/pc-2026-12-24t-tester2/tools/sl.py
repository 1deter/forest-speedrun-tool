from z import *
def btn(part):
    for l in R("type UIButton 5000 all")[0].lines:
        if part in l and "inactive" not in l: return re.search(r"#-?\d+",l).group(0)
    return None
def ck(part):
    h=btn(part); print(part,h); R("call %s GameObject.SendMessage OnClick"%h,"wait 1.5")
if __name__=="__main__":
    print([l.split("Menu/")[-1][:60] for l in R("type UIButton 5000 all")[0].lines if "Panel - Main" in l])
    ck("Panel - Main/Button - S"); ck("Panel - SP NewGame/Continue/SubTween/Button - C") if btn("Panel - SP NewGame/Continue/SubTween/Button - C") else print([l.split("Menu/")[-1][:90] for l in R("type UIButton 5000 all")[0].lines if "inactive" not in l])
    R("shot sl"); shot("sl"); sheet(["sl"],"sl.jpg",900,1)
