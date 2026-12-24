from h import *
from hv2 import pt
from sheet2 import grid
C=(90,240,860,560); n=[0]; N=[]
def hv():
    t=R(["get static:UICamera hoveredObject"]); m=re.search(r"#(-?\d+)",t.split("hoveredObject = ")[1]); 
    if not m: return "null"
    return re.findall(r'"(.*?)"',R(["get #%s transform.parent.name"%m.group(1)]))[-1:]
def st(l,*c,shot=True):
    R(list(c)+["wait .3"]); print(l,hv())
    if shot: k="w%d"%n[0]; n[0]+=1; N.append(k); S(k,C,1300,.0)
D="axis Vertical -1 0.2"; U="axis Vertical 1 0.2"; A="press Take"; B="press Back"
if __name__=="__main__":
    click(190,632); time.sleep(.7); pt(1330,900)
    for i in range(8):
        st("down",D,shot=False)
        if "Resolution" in str(hv()): break
    st("A",A); st("down",D); st("down",D); st("up",U); st("B",B); st("A",A); st("B",B)
    grid(N,"W1",3,620)
