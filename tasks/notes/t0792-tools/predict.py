import sys
def stream(seed,n):
    M=1812433253
    x=seed&0xFFFFFFFF; y=(x*M+1)&0xFFFFFFFF; z=(y*M+1)&0xFFFFFFFF; w=(z*M+1)&0xFFFFFFFF
    out=[]
    for k in range(n):
        t=(x^(x<<11))&0xFFFFFFFF
        x,y,z,w=y,z,w,(w^(w>>19)^t^(t>>8))&0xFFFFFFFF
        out.append(w)
    return out   # out[k-1] = the k-th draw's w (state index k after it)
def setup_at(ws,k):
    """setupSkinnySpawn starting when the state index is k (k draws made): returns (female, male, leader, draws used)"""
    f=ws[k]%2
    used=1
    if f==0: m=2
    else: m=1+ws[k+1]%2; used=2
    v=(ws[k+used]&0x7FFFFF)/8388607.0
    used+=1
    return f,m,(v>0.1 and m>0),used,v
def matches(ws,lo,hi,want):
    """k in (lo,hi] such that the setup that starts at state index k gives want=(f,m,leader)"""
    out=[]
    for k in range(lo,hi+1):
        f,m,l,used,v=setup_at(ws,k)
        if (f,m,l)==want: out.append((k,used,round(v,3)))
    return out
if __name__=="__main__":
    seed=int(sys.argv[1]); ws=stream(seed,20000)
    obs=[(1,2,True),(1,2,True),(1,1,True),(0,2,True),(0,2,True),(1,1,False)]
    wins=[(329,365),(329,365),(365,387),(387,411),(421,467),(421,467)]
    for o,(lo,hi) in zip(obs,wins):
        print(o,(lo,hi),matches(ws,lo,hi-1,o))
