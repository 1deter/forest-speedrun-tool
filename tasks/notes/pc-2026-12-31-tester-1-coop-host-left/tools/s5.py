from endlib import *
for x in (h,j): real(x,"key",0.2,"11",0.3)
b={h:lab(h,0),j:lab(j,1.5)}; a=marks("s5")
for x in (h,j): take(x,b[x])
print(logwait(j,a[1],r"Co-op run: every player at the end panel[^\n]*",12)); print("cutscene:",logwait(j,a[1],r"Game event: end-crash[^\n]*",12)); time.sleep(2); pic("s5-a"); time.sleep(10); pic("s5-b")
