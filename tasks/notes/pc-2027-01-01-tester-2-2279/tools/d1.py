def rs(tag,n,poke=0,pics=False,**k):
    for i in range(n): go(SID,"%s%d"%(tag,i+1),poke=poke,picw=pics,after=4.5,**k)
rs("m",2)
