import zipfile
H=e2e.CONFIG/"problems"/"held"; was=set(H.glob("*.zip")) if H.exists() else set(); b("problems"); show("held before",len(was)); PM=g.mod("problems"); on=g.get(e2e.PLUGIN,PM+".SendOn"); show("send on",on)
if on!="False": r.stop("sending is on")
b("problemtest hand check of the kept log"); new=set()
for i in range(30):
    g.run("wait 1"); new=(set(H.glob("*.zip")) if H.exists() else set())-was
    if new: break
b("problems"); show("pending",len(list((e2e.CONFIG/"problems"/"pending").glob("*.zip"))) if (e2e.CONFIG/"problems"/"pending").exists() else 0)
for z in new: show(z.name,z.stat().st_size,[(i.filename,i.file_size) for i in zipfile.ZipFile(z).infolist()],"bad:",zipfile.ZipFile(z).testzip())
L_=sorted((e2e.CONFIG/"logs").glob("LogOutput-*.log"),key=lambda p:p.stat().st_mtime); show("kept logs",len(L_),L_[-1].name,L_[-1].stat().st_size)
g.run("tab close","wait 0.5"); pic("2-title"); show([l[:220] for l in r.log.since(0).splitlines() if "roblem report" in l][-6:] if 0 else "")
