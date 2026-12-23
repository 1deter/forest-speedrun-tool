from d import *
def openrun(i,y,row=237):
    """Practice open on spot row y with run row clicked; checks WATCH is there by the footer's yellow at 893-937"""
    R(["tab Practice","wait .5"]); u(120,y); 
    for _ in range(2):
        u(760,row); S("w0",w=1100); im=Image.open(SH+"/w0.jpg").crop((890,578,940,592)); 
        if sum(1 for a in im.getdata() if a[0]>150 and a[2]<90)>20: return True
    return False
