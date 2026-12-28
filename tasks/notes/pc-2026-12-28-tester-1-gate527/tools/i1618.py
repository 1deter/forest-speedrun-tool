exec(open("C:/ForestCopies/t99/rr.py").read())
H=r.shared("edit_hud"); m=mark()
try:
    for p in("list","timer","inputs"):
        H.to(r,p); shot("e-"+p); print(p,"page",H.hud(r,"_page"))
    print(run("get %s"%H.path(r,"IsActive","inputs"),"fields %s"%H.path(r,"","inputs").rstrip("."))[1].lines[:40])
finally: H.close(r); run("tab close")
shot("e-shut"); sheet("e-list","e-timer","e-inputs","e-shut"); time.sleep(2.2); print("LOG",[l[:250] for l in said(m,"[Error","xception","[Warning","isabled")])
