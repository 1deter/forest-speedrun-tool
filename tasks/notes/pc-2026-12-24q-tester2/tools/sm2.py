from sm import *
tag=[a for a in A0 if a!="x"][0]; J=json.load(open(O+"/%s.json"%tag)); b=(J[0],{tuple(k):v for k,v in J[1]}); tw=J[2]
if "ctl" in A0: r=R(TM)[0]; te=tw   # no replay in between
h=slot(); t0=time.time(); m=mark(); a=own(state(tag+"_x0"))
r=(R(TM,*save_lines(h)) if "ctl" in A0 else R(TM,"call %s %s.ToggleReplayCamera"%(P,M),*save_lines(h)))
for q in r:
    if q.error: print("ERR",q.cmd[:80],q.error)
te=tw if "ctl" in A0 else tv(r[0]); saved(t0); print("stands",pos(),"cam",on()); n0=bag(show=False)
bagx(b,tw,te,tag); R("shot %s_esc"%tag); s1=state(tag+"_x1"); print("s since ESC",round(float(s1["time"][0])-tv(r[0]),1),"\n before",a,"\n after ",own(s1))
snap(tag+"_post"); diff(tag+"_pre",tag+"_post"); since(m); shot(tag+"_esc"); json.dump(tv(r[0]),open(O+"/%s.te"%tag,"w"))
