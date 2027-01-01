import shutil,pathlib
R2=P.load_file(e2e.ROOT/"tests"/"rounds"/"02_clean_run.py","r2h"); k=r.mark(); R2.craft(r,R2.BOMB); r.until("the run's end",lambda: G("runresults","_resultsOpen")=="True",20); g.run("wait 2"); pic("13-fin")
show([l.split("] ",1)[-1][:200] for l in r.log.since(0).splitlines() if "Replay buildings" in l][-2:]); n=e2e.CONFIG/"runs"/"newgame-zz-two"; show([(p.name,p.stat().st_size) for p in n.glob("*")] if n.exists() else "no runs folder")
K_=pathlib.Path("C:/ForestCopies/keep-tester2-0101-545f-run"); K_.mkdir(exist_ok=True)
if n.exists(): shutil.copytree(n,K_/"newgame-zz-two",dirs_exist_ok=True); show("kept")
show(errs(k))
