# many Quick loads: of the new bodies within 60 m of him (13 to 15), each one's height against its place up to about 4 s
def many(k,god=True,full=False,ix=(13,14,15)):
    o=[]; bad=[]
    for z in range(k):
        q=g.run("release all","restore %s-src%s"%(SN," load" if full else ""),"wait 0.1",*["get %s _it._all[%d].%s"%(PH,i,k_) for i in ix for k_ in ("Body","At")],"set static:Cheats GodMode %s"%("true" if god else "false"),errors_ok=True,timeout=300)[3:]
        X=[(re.search(r"#-?\d+",str(q[2*i].lines)).group(0),nums(q[2*i+1])) for i in range(len(ix))]; w=g.run(*(["wait 1"]+["get %s Transform.position"%h for h,a in X])*4,errors_ok=True); s_=len(X)+1
        tr_=[[nums(w[j*s_+1+i]) if not w[j*s_+1+i].error else None for j in range(4)] for i in range(len(X))]; dy=[round(min(p[1]-X[i][1][1] for p in tr_[i] if p),1) for i in range(len(X))]; o.append(dy)
        for i in range(len(X)):
            if dy[i]<-4: bad.append((z,X[i],[[round(c,1) for c in p] for p in tr_[i] if p]))
    g.run("set static:Cheats GodMode true"); show("loads",k,"god",god,"lowest against its place, m:",o,"BAD",bad)
many(9,god=False)
