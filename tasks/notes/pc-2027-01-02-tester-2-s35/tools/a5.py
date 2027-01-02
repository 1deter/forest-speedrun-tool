# T-2894 5: more categories on the local site, so the list scrolls
s=[getattr(r,k) for k in dir(r) if not k.startswith("__") and hasattr(getattr(r,k,None),"category")] ; show("site",s, [k for k in dir(r) if "site" in k.lower()])
if s:
    for i in range(14): s[0].category("zz-more%02d"%i,"name = ZZ More %02d\ndifficulty = any\n"%i+w._NEW+"clock = control\nend = event first-input")
    g.run("call %s %s.FetchCategories"%(e2e.PLUGIN,g.mod("runmode")),"wait 3",errors_ok=True); w.call(r,"GoToList"); g.run("wait 1"); show(V("_lrows.Length","_listFirst")); cr("a5",(0,0,1920,1080),800)
