from t70 import *
A="press Take"; B="press Back"
hover(1500,900); st("a0")                       # still on EYE ADAPTATION; a move off rows: none
hover(660,540); st("a1")                        # pointer on WINDOW MODE: lit alone
st("a2",D); st("a3",D)                          # steps away: stepped row alone
hover(660,330); st("a4")                        # moved: PRESET alone
hover(1500,900); st("a5")                       # off: none
grid("two"); N.clear()
hover(660,330); time.sleep(.2); hover(1500,900); st("b0",D); 
for i in range(1,9):
    v=G.run("get static:UICamera hoveredObject",errors_ok=True)[0].lines[-1][-70:]; m=re.search(r"#-?\d+",v); q=G.get(m.group(0),"transform.parent.name") if m else ""; print(i,v,q)
    if "reset" in str(q): break
    st("b0",D); N.pop()
st("b1",A); st("b2",D); st("b3",B); st("b4",A); st("b5",B)
click(696,434); time.sleep(.2); hover(1500,900); st("b6")
grid("three")
